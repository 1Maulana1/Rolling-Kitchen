using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RollingKitchen
{
    /// <summary>
    /// Toko Alat di Pasar (pagi): upgrade alat masak. Level 1 memilih satu keunggulan
    /// (masak cepat ATAU QTE longgar), level 2 mendapat keduanya. Bingkai panel dari prefab Resources/UI/ToolShop.
    /// </summary>
    public class ToolShop : Interactable
    {
        private GameObject root;
        private Transform list;
        private TMP_Text moneyText, noteText;
        private GameManager gm;

        [Header("Teks (judul, penjelasan, tombol Tutup ada di prefab Resources/UI/ToolShop)")]
        [SerializeField] private string teksPrompt = "E: Masuk Toko Alat (upgrade alat masak dan truk)";
        [Tooltip("Nama alat. Urutan: Penggorengan, Panci, Talenan.")]
        [SerializeField] private string[] namaAlat = { "Penggorengan", "Panci", "Talenan" };
        [SerializeField] private string namaMasakCepat = "Masak cepat";
        [SerializeField] private string namaQteLonggar = "QTE longgar";
        [Tooltip("{0} = uang.")]
        [SerializeField] private string teksUang = "Uangmu: Rp {0:N0}";
        [Tooltip("{0} = level truk, {1} = level maksimal, {2} = kapasitas stok.")]
        [SerializeField, TextArea(1, 3)] private string teksJudulTruk =
            "<b>Food Truck</b>  Lv {0}/{1}  <color=#BBBBBB>(kapasitas stok {2} bahan)</color>";
        [Tooltip("Tombol upgrade truk. {0} = kapasitas baru, {1} = harga.")]
        [SerializeField] private string teksTombolTruk = "Kapasitas jadi {0}  Rp {1}";
        [Tooltip("{0} = nama alat, {1} = level, {2} = level maksimal, {3} = keunggulan (kolom di bawah).")]
        [SerializeField, TextArea(1, 3)] private string teksJudulAlat = "<b>{0}</b>  Lv {1}/{2}  <color=#BBBBBB>({3})</color>";
        [SerializeField] private string teksBelumUpgrade = "belum di-upgrade";
        [SerializeField] private string teksKeduanya = "masak cepat + QTE longgar";
        [SerializeField] private string teksLevelMaks = "Level maksimal";
        [Tooltip("Tombol level 1. {0} = nama keunggulan, {1} = harga.")]
        [SerializeField] private string teksTombolPerk = "{0}  Rp {1}";
        [Tooltip("Tombol level 2. {0} = nama keunggulan yang ditambah (huruf kecil), {1} = harga.")]
        [SerializeField] private string teksTombolTambah = "Tambah {0}  Rp {1}";
        [Tooltip("{0} = nama alat, {1} = level baru.")]
        [SerializeField] private string teksAlatNaik = "{0} naik ke level {1}!";
        [Tooltip("{0} = level truk baru, {1} = kapasitas stok baru.")]
        [SerializeField, TextArea(1, 3)] private string teksTrukNaik = "Food truck naik ke level {0}! Kapasitas stok jadi {1}.";
        [SerializeField] private string teksUangKurang = "Uang tidak cukup.";
        [SerializeField] private string teksTidakBisa = "Tidak bisa dibeli.";

        private string ToolName(ToolType t) =>
            namaAlat != null && (int)t < namaAlat.Length && !string.IsNullOrEmpty(namaAlat[(int)t]) ? namaAlat[(int)t] : t.ToString();

        private string PerkName(ToolPerk p) => p == ToolPerk.MasakCepat ? namaMasakCepat : p == ToolPerk.QteLonggar ? namaQteLonggar : "-";

        public override string GetPrompt() => teksPrompt;

        public override void Interact()
        {
            gm = GameManager.Instance;
            if (gm == null) return;
            if (root == null) Build();
            root.SetActive(true);
            GameInput.Locked = true;
            AudioManager.Play(Sfx.BukaTutupMenu);
            noteText.text = "";
            gm.MoneyChanged += OnMoney;
            Refresh();
        }

        public void Close()
        {
            if (root == null || !root.activeSelf) return;
            AudioManager.Play(Sfx.BukaTutupMenu);
            root.SetActive(false);
            GameInput.Locked = false;
            if (gm != null) gm.MoneyChanged -= OnMoney;
        }

        private void OnDisable() => Close();
        private void OnMoney(int _) => Refresh();

        private void Update()
        {
            var kb = Keyboard.current;
            if (root != null && root.activeSelf && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private void Buy(ToolType t, ToolPerk perk)
        {
            int price = gm.Upgrades.NextPrice(t);
            if (gm.Upgrades.TryBuy(gm, t, perk))
                noteText.text = Teks.F(teksAlatNaik, ToolName(t), gm.Upgrades.Level(t));
            else
                Fail(price);
            Refresh();
        }

        private void BuyTruck()
        {
            int price = gm.NextTruckPrice;
            if (gm.TryBuyTruckUpgrade())
                noteText.text = Teks.F(teksTrukNaik, gm.TruckLevel, gm.StockCapacity);
            else
                Fail(price);
            Refresh();
        }

        // Pembelian gagal: beri tahu alasannya dan bunyikan suara gagal (hanya saat gagal).
        private void Fail(int price)
        {
            noteText.text = price > gm.Money ? teksUangKurang : teksTidakBisa;
            AudioManager.Play(Sfx.StokHabis);
        }

        private void Refresh()
        {
            if (gm == null || list == null) return;
            moneyText.text = Teks.F(teksUang, gm.Money);
            RuntimeUi.Clear(list);

            // Food truck: kapasitas stok bahan (berapa unit bahan yang bisa dibawa).
            var art = GameArt.Instance;
            int tl = gm.TruckLevel;
            RuntimeUi.IconHeading(list, art != null ? art.truckIcon : null,
                Teks.F(teksJudulTruk, tl, GameManager.TruckMaxLevel, gm.StockCapacity), 26, HeadingHeight);
            var truckRow = RuntimeUi.Row(list, 60f);
            int truckPrice = gm.NextTruckPrice;
            if (truckPrice < 0) RuntimeUi.Text(truckRow, teksLevelMaks, 24);
            else
                RuntimeUi.Button(truckRow, Teks.F(teksTombolTruk, GameManager.TruckCapacity[tl + 1], truckPrice), RuntimeUi.Green,
                    BuyTruck, 60f, 24f).interactable = gm.Money >= truckPrice;

            foreach (ToolType t in Enum.GetValues(typeof(ToolType)))
            {
                var tool = t;
                int lv = gm.Upgrades.Level(t);
                string perks = lv == 0 ? teksBelumUpgrade : lv >= ToolUpgrades.MaxLevel ? teksKeduanya
                             : PerkName(gm.Upgrades.Perk(t)).ToLower();
                RuntimeUi.IconHeading(list, art != null ? art.ToolIcon(t) : null,
                    Teks.F(teksJudulAlat, ToolName(t), lv, ToolUpgrades.MaxLevel, perks), 26, HeadingHeight);

                var row = RuntimeUi.Row(list, 60f);
                int price = gm.Upgrades.NextPrice(t);
                if (price < 0)
                {
                    RuntimeUi.Text(row, teksLevelMaks, 24);
                    continue;
                }
                bool afford = gm.Money >= price;
                if (lv == 0)
                {
                    RuntimeUi.Button(row, Teks.F(teksTombolPerk, namaMasakCepat, price), RuntimeUi.Green, () => Buy(tool, ToolPerk.MasakCepat), 60f, 24f).interactable = afford;
                    RuntimeUi.Button(row, Teks.F(teksTombolPerk, namaQteLonggar, price), RuntimeUi.Blue, () => Buy(tool, ToolPerk.QteLonggar), 60f, 24f).interactable = afford;
                }
                else
                {
                    var other = gm.Upgrades.Perk(t) == ToolPerk.MasakCepat ? ToolPerk.QteLonggar : ToolPerk.MasakCepat;
                    RuntimeUi.Button(row, Teks.F(teksTombolTambah, PerkName(other).ToLower(), price), RuntimeUi.Green,
                        () => Buy(tool, ToolPerk.None), 60f, 24f).interactable = afford;
                }
            }
        }

        // ---------- UI (prefab Resources/UI/ToolShop, bisa diedit di Editor) ----------
        // Bingkai panel dari prefab; baris upgrade di dalam "Daftar" tetap dibuat dari kode karena isinya berubah.

        public const string PrefabName = "ToolShop";
        /// <summary>Nama pembicara untuk potret pemilik toko (kolom Potret di GameArt).</summary>
        public const string OwnerName = "Pemilik Toko Alat";
        private const float HeadingHeight = 56f; // ikon 28 px x 2, tetap tajam

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            moneyText = r.Get<TMP_Text>("uang");
            noteText = r.Get<TMP_Text>("catatan");
            list = r.Get<Transform>("daftar");
            r.Get<UnityEngine.UI.Button>("tutup").onClick.AddListener(Close);
            // Potret pemilik toko di sisi kiri panel (panel = induk teks uang).
            var art = GameArt.Instance;
            RuntimeUi.SidePortrait(moneyText.transform.parent, art != null ? art.PortraitFor(OwnerName) : null);
            root.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Toko Alat Canvas", 50, parent);
            var root = RuntimeUi.Backdrop(canvas.transform, "Toko Alat");
            var panel = RuntimeUi.Panel(root.transform, new Vector2(900, 900), RuntimeUi.PanelColor);

            RuntimeUi.Text(panel, "Toko Alat", 44, TextAlignmentOptions.Center, 60f);
            RuntimeUi.Text(panel,
                $"Masak cepat: waktu masak x{ToolUpgrades.FastCookMultiplier:0.##}.  QTE longgar: waktu tekan x{ToolUpgrades.WideQteMultiplier:0.#}.\n" +
                "Level 1 pilih salah satu, level 2 dapat keduanya. Upgrade truk menambah kapasitas stok.",
                22, TextAlignmentOptions.Center, 64f).color = new Color(1f, 1f, 1f, 0.75f);
            var money = RuntimeUi.Text(panel, "Uangmu: Rp 0", 26, TextAlignmentOptions.Center, 36f);

            var listGo = new GameObject("Daftar", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            listGo.transform.SetParent(panel, false);
            listGo.GetComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;
            var v = listGo.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            v.spacing = 8f;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var note = RuntimeUi.Text(panel, "", 24, TextAlignmentOptions.Center, 34f);
            note.color = new Color(1f, 0.85f, 0.3f);
            var close = RuntimeUi.Button(panel, "Tutup (Esc)", RuntimeUi.Gray, null, 56f);

            r.Set("root", root);
            r.Set("uang", money);
            r.Set("daftar", listGo.transform);
            r.Set("catatan", note);
            r.Set("tutup", close);
            root.SetActive(false);
        }
    }
}
