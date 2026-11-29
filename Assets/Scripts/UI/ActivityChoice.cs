using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Pilihan aktivitas Siang-Sore (GDD): dua kartu, Operasional food truck atau Eksperimen Dapur,
    /// masing-masing dengan perkiraan biaya/hasil. Muncul sekali per hari saat masuk Rumah di fase Siang-Sore.
    /// "Nanti saja" menutupnya; pintu truk dan kompor di Rumah tetap bisa dipakai seperti biasa.
    /// Tampilannya dari prefab Resources/UI/ActivityChoice (bisa diedit di Editor).
    /// </summary>
    public class ActivityChoice : MonoBehaviour
    {
        public const string PrefabName = "ActivityChoice";
        // Sama dengan servis Siang-Sore di FoodTruckController (detik, jeda pelanggan x1,5).
        private const float DayServiceSeconds = 60f;

        public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

        private static ActivityChoice instance;
        private GameObject root;
        private TMP_Text opEstimate, exEstimate, exButtonLabel;
        private Button opButton, exButton;
        private int openedFrame;

        /// <summary>Tampilkan bila sekarang Siang-Sore di Rumah dan pilihan hari ini belum ditawarkan.</summary>
        public static void ShowIfNeeded()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.SiangSore || gm.ActivityPromptDay == gm.Day) return;
            if (Object.FindAnyObjectByType<ExperimentView>() == null) return; // hanya di Rumah
            Show();
        }

        public static void Show()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (instance == null)
            {
                var go = new GameObject("ActivityChoice");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ActivityChoice>();
                instance.Build();
            }
            gm.ActivityPromptDay = gm.Day;
            instance.Refresh(gm);
            instance.root.SetActive(true);
            instance.openedFrame = Time.frameCount;
            AudioManager.Play(Sfx.Notifikasi);
            GameInput.Locked = true;
        }

        private void Close()
        {
            AudioManager.Play(Sfx.BukaTutupMenu);
            root.SetActive(false);
            GameInput.Locked = false;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (IsOpen && Time.frameCount != openedFrame && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private void ChooseOperational()
        {
            Close();
            SceneLoader.Load(GameScene.FoodTruck);
        }

        private void ChooseExperiment()
        {
            Close();
            var view = Object.FindAnyObjectByType<ExperimentView>();
            if (view != null) view.Open();
        }

        // ---------- Perkiraan ----------

        private void Refresh(GameManager gm)
        {
            var db = ItemDatabase.Instance;
            var recipes = db != null && db.recipes != null ? db.recipes : new RecipeData[0];

            // Operasional: berapa porsi yang bisa dimasak dari stok (resep termahal dulu), dibatasi jumlah
            // pelanggan yang kira-kira datang dalam servis ringan.
            var menu = recipes.Where(r => r != null && (!r.isSpecial || gm.Recipes.IsUnlocked(r))).OrderByDescending(r => r.sellPrice);
            var stock = gm.Inventory.Items.ToDictionary(kv => kv.Key, kv => kv.Value);
            int cap = Mathf.Max(2, Mathf.CeilToInt(DayServiceSeconds / (gm.Config.spawnInterval * 1.5f)) + 1);
            int portions = 0, income = 0;
            foreach (var r in menu)
                while (portions < cap && CanMake(r, stock))
                {
                    Take(r, stock);
                    portions++;
                    income += r.sellPrice;
                }
            opEstimate.text = portions == 0
                ? "<color=#E64D4D>Stok kosong: belum ada hidangan yang bisa dimasak.</color>"
                : $"Bahan cukup untuk ±{portions} porsi.\nPerkiraan pendapatan: <color=#8CE07A>Rp {income:N0}</color>\nBiaya: bahan dari stok (sudah dibeli).";

            // Eksperimen: biaya = 2-3 bahan yang terpakai, peluang = pity global GameManager.
            var owned = gm.Inventory.Items.Select(kv => kv.Key.buyPrice).OrderBy(p => p).ToList();
            int locked = recipes.Count(r => r != null && r.isSpecial && !gm.Recipes.IsUnlocked(r));
            int low = owned.Take(2).Sum();
            int high = owned.OrderByDescending(p => p).Take(3).Sum();
            exEstimate.text =
                (owned.Count >= 2 ? $"Biaya: 2-3 bahan dari stok, sekitar Rp {low:N0}-{high:N0}.\n" : "Biaya: 2-3 bahan dari stok.\n") +
                $"Peluang berhasil bila kombinasinya tepat: <color=#FFD24D>{Mathf.RoundToInt(gm.ExperimentChance * 100)}%</color>\n" +
                $"Resep spesial belum terbuka: {locked}";

            string block = null;
            if (!gm.Config.allowExperiment) block = FirstExperimentDay(gm) is int d ? $"Mulai hari {d}" : "Tidak tersedia";
            else if (locked == 0) block = "Semua resep sudah terbuka";
            else if (owned.Count < 2) block = "Bahan kurang (min. 2 jenis)";
            exButton.interactable = block == null;
            exButtonLabel.text = block ?? "Pilih Eksperimen";
            opButton.interactable = true;
        }

        private static int? FirstExperimentDay(GameManager gm)
        {
            for (int d = gm.Day + 1; d <= gm.TotalDays; d++)
                if (gm.ConfigFor(d).allowExperiment) return d;
            return null;
        }

        private static bool CanMake(RecipeData r, Dictionary<IngredientData, int> stock)
        {
            if (r.ingredients == null) return false;
            foreach (var e in r.ingredients)
                if (e.ingredient == null || !stock.TryGetValue(e.ingredient, out int n) || n < Mathf.Max(1, e.amount)) return false;
            return true;
        }

        private static void Take(RecipeData r, Dictionary<IngredientData, int> stock)
        {
            foreach (var e in r.ingredients) stock[e.ingredient] -= Mathf.Max(1, e.amount);
        }

        // ---------- UI (prefab Resources/UI/ActivityChoice, bisa diedit di Editor) ----------

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            opEstimate = r.Get<TMP_Text>("operasionalPerkiraan");
            exEstimate = r.Get<TMP_Text>("eksperimenPerkiraan");
            opButton = r.Get<Button>("operasionalTombol");
            exButton = r.Get<Button>("eksperimenTombol");
            exButtonLabel = RuntimeUi.Label(exButton);
            opButton.onClick.AddListener(ChooseOperational);
            exButton.onClick.AddListener(ChooseExperiment);
            r.Get<Button>("nanti").onClick.AddListener(Close);
            root.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Pilihan Canvas", 70, parent);
            var root = RuntimeUi.Backdrop(canvas.transform, "Pilihan Siang-Sore");
            var panel = RuntimeUi.Panel(root.transform, new Vector2(1400, 820), RuntimeUi.PanelColor, 36, 18f);
            RuntimeUi.Text(panel, "Siang-Sore: mau apa?", 44, TextAlignmentOptions.Center, 64f);
            RuntimeUi.Text(panel, "Pilih satu kegiatan. Setelah selesai, hari berlanjut ke Malam.", 22, TextAlignmentOptions.Center, 34f)
                .color = new Color(1f, 1f, 1f, 0.7f);

            var row = RuntimeUi.Row(panel, 540f, 28f);
            Card(row, r, "operasional", "Operasional Food Truck",
                "Buka food truck untuk servis ringan: 60 detik, pelanggan lebih sedikit dan lebih sabar.",
                "Pilih Operasional", RuntimeUi.Green);
            Card(row, r, "eksperimen", "Eksperimen Dapur",
                "Campur 2-3 bahan di dapur untuk membuka Resep Spesial dengan harga jual lebih tinggi. Bahan terpakai apa pun hasilnya.",
                "Pilih Eksperimen", new Color(0.85f, 0.35f, 0.2f));

            var later = RuntimeUi.Button(panel, "Nanti saja (jalan sendiri)", RuntimeUi.Gray, null, 56f, 24f);
            r.Set("nanti", later);
            r.Set("root", root);
            root.SetActive(false);
        }

        // Satu kartu: judul, penjelasan, perkiraan (diisi kode), tombol pilih.
        private static void Card(Transform row, UiRefs r, string key, string title, string body, string button, Color color)
        {
            var card = RuntimeUi.Panel(row, new Vector2(600, 540), new Color(0.16f, 0.12f, 0.1f, 1f), 28, 14f);
            card.name = key;
            card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            RuntimeUi.Text(card, title, 32, TextAlignmentOptions.Center, 52f).color = new Color(1f, 0.85f, 0.4f);
            var b = RuntimeUi.Text(card, body, 22, TextAlignmentOptions.TopLeft, 110f);
            b.lineSpacing = 20f;
            var est = RuntimeUi.Text(card, "Perkiraan", 22, TextAlignmentOptions.TopLeft);
            est.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            est.lineSpacing = 20f;
            var btn = RuntimeUi.Button(card, button, color, null, 72f, 26f);
            r.Set(key + "Perkiraan", est);
            r.Set(key + "Tombol", btn);
        }
    }
}
