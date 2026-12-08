using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Panel beli: menampilkan dagangan satu pedagang (zona) dengan harga hari ini.</summary>
    public class MarketView : MonoBehaviour
    {
        [Tooltip("Semua bahan yang ada di game; tiap pedagang menjual subset acak per hari.")]
        [SerializeField] private IngredientData[] catalog;
        [SerializeField] private MarketRowView rowPrefab;
        [SerializeField] private Transform rowParent;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;

        [Header("Teks")]
        [Tooltip("Ditempel di bawah nama pedagang saat ada diskon. {0} = persen diskon.")]
        [SerializeField, TextArea(1, 3)] private string teksDiskon =
            "\n<size=70%><color=#FFD24D>Diskon langganan {0:0}% hari ini!</color></size>";
        [Tooltip("{0} = kalimat petunjuk dari pedagang.")]
        [SerializeField] private string teksPetunjuk = "<color=#CCCCCC>Pedagang:</color> {0}";
        [Tooltip("{0} = stok di truk, {1} = kapasitas.")]
        [SerializeField, TextArea(1, 3)] private string teksTrukPenuh =
            "<color=#E64D4D>Truk penuh: {0}/{1}</color> <size=80%>(upgrade di Toko Alat)</size>";
        [Tooltip("{0} = stok di truk, {1} = kapasitas.")]
        [SerializeField] private string teksStokTruk = "<color=#BBBBBB>Stok truk: {0}/{1}</color>";
        [Tooltip(ExperimentHints.LinesTip)]
        [SerializeField, TextArea(1, 3)] private string[] kalimatPetunjukPedagang =
        {
            "Koki-koki sering beli {item} buat {dish} istimewa, lho.",
            "Ini cocok sekali untuk {dish}. Rahasianya {item}!",
            "Kemarin ada yang borong {item}, katanya mau bikin {dish}.",
        };

        private readonly List<MarketRowView> rows = new List<MarketRowView>();
        private GameManager gm;
        private PasarZone currentZone;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (panelRoot) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogWarning("MarketView: GameManager belum ada di scene.", this);
                return;
            }
            gm.MoneyChanged += OnMoneyChanged;
            gm.Inventory.Changed += OnStockChanged;
        }

        private void OnDisable()
        {
            if (gm == null) return;
            gm.MoneyChanged -= OnMoneyChanged;
            gm.Inventory.Changed -= OnStockChanged;
            gm = null;
        }

        /// <summary>Buka panel untuk pedagang di zona ini.</summary>
        public void Open(PasarZone zone)
        {
            if (gm == null || zone == null) return;
            currentZone = zone;

            ClearRows();
            if (titleText)
            {
                string title = zone.Title;
                float disc = Market.DiscountFor(zone.Category, gm.Day);
                if (disc > 0f) title += Teks.F(teksDiskon, disc * 100f);
                titleText.text = title;
            }
            // Wajah pedagang di sisi kiri panel (kolom Potret di GameArt, nama = judul lapak, mis. "Pedagang Sayur").
            var art = GameArt.Instance;
            if (panelRoot) RuntimeUi.SidePortrait(panelRoot.transform, art != null ? art.PortraitFor(zone.Title) : null);
            foreach (var item in Market.StockFor(zone.Category, catalog, gm.Day))
            {
                var row = Instantiate(rowPrefab, rowParent);
                row.Bind(item, Buy);
                rows.Add(row);
            }
            // Petunjuk yang sudah diberikan pedagang ini hari ini tetap tampil bila panel dibuka lagi.
            ShowHint(hintsToday.TryGetValue(zone.Category, out var given) ? given : null);
            EnsureCapacityText();

            panelRoot.SetActive(true);
            GameInput.Locked = true;
            AudioManager.Play(Sfx.BukaTutupMenu);
            RefreshAll();
        }

        public void Close()
        {
            if (IsOpen) AudioManager.Play(Sfx.BukaTutupMenu);
            currentZone = null;
            if (panelRoot) panelRoot.SetActive(false);
            GameInput.Locked = false;
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (IsOpen && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private void ClearRows()
        {
            foreach (var r in rows) if (r) Destroy(r.gameObject);
            rows.Clear();
        }

        // Harga & sisa stok ikut diperbarui lewat event Inventory.Changed (dipicu setelah pembelian dicatat).
        private void Buy(IngredientData item)
        {
            if (!Market.TryBuy(item) || currentZone == null) { AudioManager.Play(Sfx.StokHabis); return; }

            // Pembelian pertama di lapak ini hari ini: pedagang mungkin membocorkan petunjuk resep spesial.
            string hint = ExperimentHints.TryVendorHint(gm, currentZone.Category, kalimatPetunjukPedagang);
            if (hint != null)
            {
                hintsToday[currentZone.Category] = hint;
                ShowHint(hint);
                AudioManager.Play(Sfx.Notifikasi);
            }
        }

        // ---------- Petunjuk pedagang ----------
        private readonly Dictionary<IngredientCategory, string> hintsToday = new Dictionary<IngredientCategory, string>();
        private TMP_Text hintText;

        private void ShowHint(string hint)
        {
            if (hintText == null)
            {
                hintText = RuntimeUi.Text(rowParent, "", 22);
                hintText.name = "Petunjuk Pedagang";
                hintText.alignment = TextAlignmentOptions.Center;
                hintText.color = new Color(1f, 0.82f, 0.3f);
            }
            hintText.transform.SetAsLastSibling(); // di bawah baris dagangan
            hintText.text = hint == null ? "" : Teks.F(teksPetunjuk, hint);
            hintText.gameObject.SetActive(hint != null);
        }

        // ---------- Kapasitas truk ----------
        private TMP_Text capacityText;

        private void EnsureCapacityText()
        {
            if (capacityText != null) return;
            capacityText = RuntimeUi.Text(rowParent, "", 22, TextAlignmentOptions.Center, 30f);
            capacityText.name = "Kapasitas Truk";
            capacityText.transform.SetSiblingIndex(titleText ? titleText.transform.GetSiblingIndex() + 1 : 0);
        }

        private void OnMoneyChanged(int _) => RefreshAll();
        private void OnStockChanged(IngredientData _, int __) => RefreshAll();

        private void RefreshAll()
        {
            if (gm == null) return;
            bool full = gm.StockFull;
            if (capacityText)
                capacityText.text = full
                    ? Teks.F(teksTrukPenuh, gm.Inventory.TotalCount, gm.StockCapacity)
                    : Teks.F(teksStokTruk, gm.Inventory.TotalCount, gm.StockCapacity);
            foreach (var row in rows)
            {
                if (!row) continue;
                var item = row.Ingredient;
                int basePrice = Market.GetPrice(item, gm.Day);
                int price = Market.GetSalePrice(item, gm.Day);
                int vendorStock = Market.VendorStock(item, gm.Day);
                row.Refresh(price, basePrice, Market.GetTrend(item, gm.Day), vendorStock, gm.Inventory.Get(item),
                            vendorStock > 0 && gm.Money >= price && !full);
            }
        }

        /// <summary>Tombol "Selesai Belanja": lanjut ke fase berikutnya dan kembali ke Rumah.</summary>
        public void FinishShopping()
        {
            if (gm == null) return;
            gm.AdvancePhase();
            SceneLoader.Load(GameScene.Rumah);
        }
    }
}
