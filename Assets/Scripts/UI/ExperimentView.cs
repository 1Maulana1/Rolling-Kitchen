using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Layar Eksperimen Dapur (layar dapur 2D statis): bahan di kiri, wajan dengan 3 slot di tengah.
    /// Masukkan 2-3 bahan dengan klik atau seret ke wajan, lalu Masak (diaduk sebentar).
    /// Bila kombinasi cocok dengan Resep Spesial yang belum terbuka, peluang berhasilnya acak.
    /// Bahan terpakai apa pun hasilnya. Menutup layar setelah memasak memajukan fase ke Malam.
    /// Latar dan gambar wajan diambil dari GameArt (kosong = warna polos).
    /// </summary>
    public class ExperimentView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image background;
        [SerializeField] private Transform itemParent;
        [SerializeField] private Button itemButtonPrefab;
        [Tooltip("Slot bahan di atas wajan (klik untuk mengeluarkan bahan).")]
        [SerializeField] private Button[] slots;
        [SerializeField] private Image pot;
        [SerializeField] private TMP_Text potLabel;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Image resultIcon;
        [SerializeField] private Button cookButton;
        [SerializeField] private TMP_Text closeLabel;
        [SerializeField] private RecipeData[] specialRecipes;
        [SerializeField, Min(1)] private int minItems = 2;
        [SerializeField, Min(1)] private int maxItems = 3;
        [Tooltip("Lama mengaduk sebelum hasil keluar (detik).")]
        [SerializeField, Min(0f)] private float stirSeconds = 1.2f;

        [Header("Teks")]
        [Tooltip("{0} = minimal bahan, {1} = maksimal bahan.")]
        [SerializeField, TextArea(1, 3)] private string teksPetunjuk = "Pilih {0}-{1} bahan: klik, atau seret ke wajan. Lalu tekan Masak.";
        [SerializeField] private string teksTutup = "Tutup";
        [SerializeField] private string teksSelesai = "Selesai";
        [SerializeField] private string teksMengaduk = "Mengaduk...";
        [Tooltip("{0} = nama resep spesial.")]
        [SerializeField, TextArea(1, 3)] private string teksBerhasil = "Berhasil! Resep Spesial terbuka: <color=#FFD24D>{0}</color>";
        [Tooltip("Kombinasi benar tapi gagal karena peluang.")]
        [SerializeField, TextArea(1, 4)] private string teksHampir =
            "Hampir! Kombinasinya tepat, tapi kali ini gagal. Bahan terbuang.\nPercobaan berikutnya lebih mungkin berhasil.";
        [SerializeField, TextArea(1, 3)] private string teksGagal = "Gagal. Bahan terbuang.";
        [Tooltip("{0} = maksimal bahan.")]
        [SerializeField] private string teksWajanPenuh = "Wajan penuh: maksimal {0} bahan.";
        [Tooltip("Slot wajan kosong yang wajib diisi.")]
        [SerializeField] private string teksSlotWajib = "+";
        [Tooltip("Slot wajan kosong yang boleh tidak diisi.")]
        [SerializeField] private string teksSlotOpsional = "(+)";
        [Tooltip("Tanda di depan bahan yang sudah masuk wajan.")]
        [SerializeField] private string teksTandaDipilih = "[x] ";
        [Tooltip("{0} = jumlah bahan.")]
        [SerializeField] private string teksJumlah = "x{0}";

        private readonly List<IngredientData> selected = new List<IngredientData>();
        private readonly List<GameObject> itemButtons = new List<GameObject>();
        private GameManager gm;
        private bool cooked, stirring;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (panelRoot) panelRoot.SetActive(false);

            for (int i = 0; i < slots.Length; i++)
            {
                int idx = i;
                slots[i].onClick.AddListener(() => RemoveAt(idx));
                slots[i].gameObject.AddComponent<DropZone>().OnDrop = OnDropIngredient;
            }
            if (pot) pot.gameObject.AddComponent<DropZone>().OnDrop = OnDropIngredient;
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (IsOpen && !stirring && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        public void Open()
        {
            gm = GameManager.Instance;
            if (gm == null) return;

            ApplyArt();
            cooked = stirring = false;
            selected.Clear();
            if (resultText) resultText.text = Teks.F(teksPetunjuk, minItems, maxItems);
            if (resultIcon) resultIcon.gameObject.SetActive(false);
            if (potLabel) potLabel.gameObject.SetActive(true);
            if (progressFill) progressFill.fillAmount = 0f;
            if (closeLabel) closeLabel.text = teksTutup;
            panelRoot.SetActive(true);
            GameInput.Locked = true;
            AudioManager.Play(Sfx.BukaTutupMenu);
            var lib = AudioLibrary.Instance;
            if (lib != null) AudioManager.SetMusicOverride(lib.eksperimenDapur);
            Refresh();
        }

        /// <summary>Tutup layar. Jika sudah memasak, siang-sore selesai dan fase maju ke Malam.</summary>
        public void Close()
        {
            if (stirring) return;
            panelRoot.SetActive(false);
            GameInput.Locked = false;
            AudioManager.Play(Sfx.BukaTutupMenu);
            AudioManager.ClearMusicOverride();
            if (cooked && gm != null) gm.AdvancePhase();
            cooked = false;
        }

        public void Cook()
        {
            if (cooked || stirring || gm == null || selected.Count < minItems) return;
            StartCoroutine(Stir());
        }

        // Aduk sebentar (bar progres) lalu tentukan hasilnya.
        private IEnumerator Stir()
        {
            stirring = true;
            if (resultText) resultText.text = teksMengaduk;
            AudioManager.Play(Sfx.Aduk);
            AudioManager.Play(Sfx.EksperimenMenunggu, 0.6f);
            UpdateButtons();
            for (float t = 0f; t < stirSeconds; t += Time.deltaTime)
            {
                if (progressFill) progressFill.fillAmount = t / stirSeconds;
                yield return null;
            }
            if (progressFill) progressFill.fillAmount = 1f;
            stirring = false;
            Resolve();
        }

        private void Resolve()
        {
            var picks = selected.ToArray();
            foreach (var p in picks) gm.Inventory.TryConsume(p);

            var match = FindMatch(picks);
            // Peluang berhasil memakai pity global di GameManager (naik tiap gagal dengan kombinasi benar).
            bool success = match != null && Random.value <= gm.ExperimentChance;
            if (match != null) gm.RegisterExperiment(success);
            gm.Stats.experimentsTried++;
            if (success) gm.Stats.experimentsSucceeded++;

            if (success)
            {
                gm.Recipes.Unlock(match);
                AudioManager.Play(Sfx.EksperimenBerhasil);
                resultText.text = Teks.F(teksBerhasil, match.displayName);
                if (resultIcon && match.icon)
                {
                    resultIcon.sprite = match.icon;
                    resultIcon.preserveAspect = true;
                    resultIcon.gameObject.SetActive(true);
                    if (potLabel) potLabel.gameObject.SetActive(false); // tulisan wajan tidak mengintip di balik ikon
                }
            }
            else
            {
                resultText.text = match != null
                    ? teksHampir
                    : teksGagal;
                AudioManager.Play(Sfx.EksperimenGagal);
            }

            cooked = true;
            selected.Clear();
            if (closeLabel) closeLabel.text = teksSelesai;
            Refresh();
        }

        // Resep Spesial belum terbuka yang himpunan bahannya persis sama dengan pilihan pemain.
        private RecipeData FindMatch(IngredientData[] picks)
        {
            var db = ItemDatabase.Instance;
            // Normalnya dari ItemDatabase (semua resep spesial), jadi resep spesial baru langsung bisa ditemukan.
            var specials = db != null && db.recipes != null && db.recipes.Length > 0 ? db.recipes : specialRecipes;
            foreach (var r in specials)
            {
                if (r == null || !r.isSpecial || gm.Recipes.IsUnlocked(r) || r.ingredients == null) continue;
                var need = r.ingredients.Select(e => e.ingredient).Where(i => i != null).Distinct().ToList();
                if (need.Count == picks.Length && picks.All(need.Contains)) return r;
            }
            return null;
        }

        // ---------- Memilih bahan ----------

        private void Toggle(IngredientData item)
        {
            if (cooked || stirring) return;
            if (!selected.Remove(item)) Add(item);
            Refresh();
        }

        private void Add(IngredientData item)
        {
            if (cooked || stirring || item == null || selected.Contains(item)) return;
            if (selected.Count >= maxItems) { if (resultText) resultText.text = Teks.F(teksWajanPenuh, maxItems); return; }
            if (!gm.Inventory.Has(item)) return;
            selected.Add(item);
        }

        private void RemoveAt(int index)
        {
            if (cooked || stirring || index < 0 || index >= selected.Count) return;
            selected.RemoveAt(index);
            Refresh();
        }

        private void OnDropIngredient(DragSource src)
        {
            if (src != null && src.Payload is IngredientData item)
            {
                Add(item);
                Refresh();
            }
        }

        // ---------- Tampilan ----------

        private void ApplyArt()
        {
            var art = GameArt.Instance;
            if (art == null) return;
            if (background && art.experimentBackground)
            {
                background.sprite = art.experimentBackground;
                background.color = Color.white;
            }
            if (pot && art.experimentPot)
            {
                pot.sprite = art.experimentPot;
                pot.preserveAspect = true;
                pot.color = Color.white;
                // Ukuran piksel sama dengan latar (tidak melar), tetap jadi tempat melepas bahan.
                pot.rectTransform.sizeDelta = art.experimentPot.rect.size * art.uiPixelScale;
                if (potLabel) potLabel.text = "";
            }
        }

        private void Refresh()
        {
            RebuildItems();
            for (int i = 0; i < slots.Length; i++)
            {
                var item = i < selected.Count ? selected[i] : null;
                if (item != null) ItemTile.Set(slots[i], item.icon, item.displayName, "");
                else ItemTile.Set(slots[i], null, i < minItems ? teksSlotWajib : teksSlotOpsional, "");
                slots[i].interactable = true;
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (cookButton) cookButton.interactable = !cooked && !stirring && selected.Count >= minItems;
        }

        private void RebuildItems()
        {
            foreach (var b in itemButtons)
                if (b)
                {
                    b.SetActive(false);
                    Destroy(b);
                }
            itemButtons.Clear();

            foreach (var kv in gm.Inventory.Items.OrderBy(k => k.Key.displayName))
            {
                var item = kv.Key;
                bool picked = selected.Contains(item);
                var btn = Instantiate(itemButtonPrefab, itemParent);
                btn.name = item.displayName;
                ItemTile.Set(btn, item.icon, (picked ? teksTandaDipilih : "") + item.displayName, Teks.F(teksJumlah, kv.Value), cooked, hoverName: item.displayName);
                if (picked) btn.GetComponent<Image>().color = new Color(1f, 0.9f, 0.2f, 0.45f);
                btn.onClick.AddListener(() => Toggle(item));
                var drag = btn.gameObject.AddComponent<DragSource>();
                drag.Payload = item;
                drag.GhostText = item.displayName;
                drag.CanDrag = () => !cooked && !stirring;
                itemButtons.Add(btn.gameObject);
            }
        }
    }
}
