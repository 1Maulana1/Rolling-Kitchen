using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Layar Food Truck (first-person, dimainkan dengan mouse + QTE keyboard).
    /// Alur: ambil bahan dari rak -> masukkan ke alat -> alat memasak (QTE) -> hidangan ke wadah -> sajikan ke pelanggan.
    /// Tiap langkah bisa dengan klik, atau seret: bahan ke alat, kain ke alat kotor, alat (siap) ke wadah, hidangan ke pelanggan.
    /// Siang-Sore = mode ringan (pelanggan sedikit, sabar lama, 1 QTE). Malam = mode penuh.
    /// </summary>
    public class FoodTruckController : MonoBehaviour
    {
        public enum ToolState { Idle, Filling, Cooking, Done, Dirty }

        [Serializable]
        public class ToolSlot
        {
            public ToolType tool;
            public Button button;
            public TMP_Text status;
            public Image progress;
            public Image highlight;
            public GameObject qtePrompt;
            public TMP_Text qteText;
            public Button qteButton;
            [Tooltip("Ikon hidangan yang sedang dimasak/siap (opsional).")]
            public Image dishIcon;
            [Tooltip("Zona \"pas\" di slider QTE (posisinya diatur kode tiap QTE).")]
            public RectTransform qteZone;
            [Tooltip("Penanda yang bergerak di slider QTE.")]
            public RectTransform qteMarker;

            [NonSerialized] public ToolState state;
            [NonSerialized] public List<IngredientData> contents;
            [NonSerialized] public RecipeData recipe;
            [NonSerialized] public float time;
            [NonSerialized] public float quality;   // 0..1 dari QTE yang berhasil
            [NonSerialized] public int nextQte;
            [NonSerialized] public float qteTimeLeft;
            [NonSerialized] public Key qteKey;
            [NonSerialized] public float qteWindowMax;      // lama penanda menyeberangi slider
            [NonSerialized] public float zoneMin, zoneMax;  // zona pas (0..1)
            [NonSerialized] public int failStreak;  // QTE gagal beruntun untuk hidangan ini (2 = gosong)
        }

        [Serializable]
        public class CustomerSlot
        {
            public GameObject root;
            [Tooltip("Tombol sosok pelanggan (klik/lepas hidangan di sini). Image-nya diisi gambar dari GameArt.")]
            public Button button;
            public Image figure;
            [Tooltip("Kepala + badan kotak, dipakai bila GameArt belum punya gambar pelanggan.")]
            public GameObject fallback;
            public Image fallbackBody;
            public TMP_Text nameText;
            public TMP_Text orderText;
            public Image orderIcon;
            public Image patienceFill;

            [NonSerialized] public bool active;
            [NonSerialized] public CustomerType type;
            [NonSerialized] public RecipeData order;
            [NonSerialized] public float patience;
            [NonSerialized] public float patienceMax;
            [NonSerialized] public string who;
        }

        /// <summary>Semua teks layar Food Truck (bisa diedit di Inspector, bagian Teks).</summary>
        [Serializable]
        public class TeksLayar
        {
            [Tooltip("Nama pelanggan, dipilih acak.")]
            public string[] namaPelanggan = { "Budi", "Sari", "Andi", "Rina", "Dewi", "Joko", "Maya", "Tono" };
            [Tooltip("Nama tipe pelanggan. Urutan: Sabar, Terburu-buru, Royal, Pemilih.")]
            public string[] namaTipe = { "Sabar", "Terburu-buru", "Royal", "Pemilih" };
            [Tooltip("Nama alat. Urutan: Penggorengan, Panci, Talenan.")]
            public string[] namaAlat = { "Penggorengan", "Panci", "Talenan" };
            [Tooltip("Label di atas pelanggan. {0} = nama, {1} = tipe.")]
            public string namaDanTipe = "{0} <size=80%><color=#FFD24D>{1}</color></size>";

            [Header("Pesan")]
            public string mulaiMalam = "Malam: sajikan sebanyak mungkin pesanan!";
            public string mulaiSiang = "Siang-Sore: servis ringan. Selamat berjualan!";
            [Tooltip("{0} = detik tersisa.")] public string waktu = "Waktu {0}s";
            [Tooltip("{0} = combo.")] public string combo = "Combo x{0}";
            [Tooltip("Tulisan saat kain diseret.")] public string kain = "Kain";
            [Tooltip("{0} = nama pelanggan.")] public string pelangganPergi = "{0} pergi karena kelamaan menunggu.";
            public string pilihHidangan = "Pilih hidangan di wadah dulu.";
            [Tooltip("{0} = nama pelanggan, {1} = pesanannya, {2} = yang disajikan, {3} = bayaran.")]
            [TextArea(1, 3)] public string salahSaji = "{0} memesan {1}, bukan {2}. Dibayar separuh: +Rp {3}";
            [Tooltip("{0} = bayaran, {1} = keterangan tip (kolom bawah; kosong bila tanpa tip).")]
            public string dibayar = "+Rp {0}{1}";
            [Tooltip("{0} = tip.")] public string tip = " (tip Rp {0})";
            [Tooltip("{0} = nama pelanggan, {1} = kalimat petunjuk.")]
            [TextArea(1, 3)] public string bisikan = "{0} berbisik: <color=#FFD24D>{1}</color>";
            public string alatKotorSeret = "Alat kotor! Seret kain ke alat ini dulu.";
            public string alatKotorKlik = "Alat kotor! Klik Kain untuk membersihkan.";
            public string alatTidakBisaDiisi = "Alat ini sedang tidak bisa diisi.";
            public string alatTidakKotor = "Alat ini tidak kotor.";
            public string alatDibersihkan = "Alat dibersihkan.";
            public string tidakAdaYangKotor = "Tidak ada yang kotor.";
            public string seretKeWadahDulu = "Pindahkan hidangan ke wadah dulu, lalu seret ke pelanggan.";
            public string bukanBahanMentah = "Pelanggan butuh hidangan matang, bukan bahan mentah.";
            public string wadahPenuh = "Wadah penuh.";
            public string bahanDibuang = "Bahan dibuang.";
            public string pilihAlatDulu = "Pilih alat dulu (penggorengan, panci, atau talenan).";
            [Tooltip("{0} = hidangan.")] public string memasak = "Memasak {0}...";
            [Tooltip("Huruf di tombol QTE. {0} = tombol (Q/W/E/R).")] public string tekanTombol = "{0}";
            [Tooltip("Tombol QTE ditekan saat penanda di zona pas.")] public string qtePas = "Pas! Masak lebih cepat.";
            [Tooltip("{0} = hidangan.")] public string siap = "{0} siap! Klik alat untuk memindahkan ke wadah.";
            [Tooltip("{0} = hidangan.")] public string gosong = "{0} GOSONG! Dibuang, alat kotor.";
            public string qteGagal = "QTE gagal! Sekali lagi bisa gosong.";

            [Header("Papan pesanan, alat, rak, wadah")]
            public string judulPesanan = "Pesanan:";
            [Tooltip("Satu pesanan. {0} = hidangan, {1} = nama alat, {2} = bahan.")]
            [TextArea(1, 3)] public string barisPesanan = "{0} ({1})\n  {2}";
            [Tooltip("{0} = nama alat.")] [TextArea(1, 3)] public string alatKosong = "{0}\nKosong";
            [Tooltip("{0} = nama alat, {1} = isi.")] [TextArea(1, 3)] public string alatIsi = "{0}\n{1}";
            [Tooltip("{0} = nama alat, {1} = hidangan.")] [TextArea(1, 3)] public string alatMemasak = "{0}\nMemasak {1}";
            [Tooltip("{0} = nama alat, {1} = hidangan.")] [TextArea(1, 3)] public string alatSiap = "{0}\nSIAP: {1}";
            [Tooltip("{0} = nama alat.")] [TextArea(1, 3)] public string alatKotor = "{0}\nKOTOR";
            [Tooltip("Jumlah di rak. {0} = jumlah.")] public string jumlahRak = "x{0}";
            [Tooltip("Tanda di depan hidangan yang dipilih di wadah.")] public string tandaPilih = "> ";

            [Header("Ringkasan akhir servis")]
            public string servisMalam = "Servis Malam";
            public string servisSiang = "Servis Siang-Sore";
            [Tooltip("{0} = nama servis, {1} = disajikan, {2} = pelanggan pergi, {3} = pendapatan, {4} = poin hari ini, {5} = target.")]
            [TextArea(3, 8)] public string ringkasan =
                "{0} selesai!\n\nDisajikan: {1}\nPelanggan pergi: {2}\nPendapatan: Rp {3:N0}\nPoin hari ini: {4} / target {5}";
            [Tooltip("Ditempel bila ada bisikan. {0} = bisikan terakhir.")]
            [TextArea(1, 3)] public string ringkasanBisikan = "\n\n<size=80%>Bisikan pelanggan: <color=#FFD24D>{0}</color></size>";

            [Header("Petunjuk resep spesial dari pelanggan")]
            [Tooltip(ExperimentHints.LinesTip)]
            [TextArea(1, 3)] public string[] petunjukPelanggan =
            {
                "Dengar-dengar, {dish} yang istimewa itu pakai {item}...",
                "Nenekku dulu bikin {dish} dengan {item}. Enak sekali!",
                "Kalau kamu bikin {dish}, coba tambah {item}.",
                "Temanku bilang rahasia {dish} ada di {item}.",
            };

            public static string Pick(string[] list, int i, string fallback) =>
                list != null && i >= 0 && i < list.Length && !string.IsNullOrEmpty(list[i]) ? list[i] : fallback;
        }

        [Header("Teks")]
        [SerializeField] private TeksLayar teks = new TeksLayar();

        private string ToolName(ToolType t) => TeksLayar.Pick(teks.namaAlat, (int)t, t.ToString());

        private class Dish
        {
            public RecipeData recipe;
            public float quality;
        }

        [Header("Tampilan")]
        [SerializeField] private ToolSlot[] tools;
        [SerializeField] private CustomerSlot[] customers;
        [SerializeField] private Transform[] shelfParents = new Transform[3];
        [SerializeField] private Transform dishParent;
        [SerializeField] private Button listItemPrefab;
        [SerializeField] private Button clothButton;
        [SerializeField] private TMP_Text ticketText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private GameObject summaryPanel;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button continueButton;

        [Header("Data")]
        [Tooltip("Cadangan bila ItemDatabase belum ada. Normalnya menu diambil dari ItemDatabase (semua aset resep), jadi resep baru langsung ikut.")]
        [SerializeField] private RecipeData[] allRecipes;

        // Semua resep (dasar + spesial) dari ItemDatabase; spesial hanya masuk menu bila sudah terbuka.
        private RecipeData[] AllRecipes
        {
            get
            {
                var db = ItemDatabase.Instance;
                return db != null && db.recipes != null && db.recipes.Length > 0 ? db.recipes : allRecipes;
            }
        }

        [Header("Penyetelan")]
        [SerializeField] private float nightSeconds = 100f;
        [SerializeField] private float daySeconds = 60f;
        [Tooltip("Lama penanda QTE menyeberangi slider (detik). Upgrade QTE longgar memperlambatnya.")]
        [SerializeField] private float qteWindow = 1.5f;
        [Tooltip("Lebar zona \"pas\" di slider (0..1 dari panjang slider).")]
        [SerializeField, Range(0.05f, 0.8f)] private float qteZoneWidth = 0.25f;
        [Tooltip("Tekan tombol yang benar saat penanda di zona pas: waktu masak dipotong sebagian ini (0,2 = 20%).")]
        [SerializeField, Range(0f, 0.6f)] private float qtePasBoost = 0.2f;
        [SerializeField] private int maxDishes = 4;
        [Tooltip("Tip = harga x (bagian ini x sisa kesabaran + 3% per combo, maks 6) x pengali tipe.")]
        [SerializeField] private float speedTip = 0.15f;
        [SerializeField] private float comboTip = 0.03f;

        [Header("Pemandangan jendela (jam berjalan selama servis)")]
        [Tooltip("Pemandangan di jendela truk. Gambar dan jam mulai tiap waktu diatur di komponennya.")]
        [SerializeField] private LatarWaktu pemandangan;
        [Tooltip("Jam saat servis Siang-Sore mulai (x) dan selesai (y). 9 -> 17,5 = pagi, siang, lalu sore.")]
        [SerializeField] private Vector2 jamServisSiang = new Vector2(9f, 17.5f);
        [Tooltip("Jam saat servis Malam mulai (x) dan selesai (y). 17,5 -> 22 = sore memudar ke malam.")]
        [SerializeField] private Vector2 jamServisMalam = new Vector2(17.5f, 22f);
        private float serviceSeconds;

        private static readonly Key[] QteKeys = { Key.Q, Key.W, Key.E, Key.R };

        private GameManager gm;
        private readonly List<RecipeData> menu = new List<RecipeData>();
        private readonly List<Dish> dishes = new List<Dish>();
        private readonly List<GameObject> dishButtons = new List<GameObject>();
        private ToolSlot selectedTool;
        private int selectedDish = -1;

        private bool night;
        private int maxCustomers, qteCount;
        private float timeLeft, spawnTimer, spawnInterval, patienceBase, messageTimer;
        private GameObject messageBg;
        private int combo, served, lost, revenue;
        private bool finished;

        // Petunjuk eksperimen dari pelanggan: maks satu per servis, tampil sesudah pesan bayaran.
        private bool hintGiven;
        private string lastHint, queuedMessage;
        private float queuedDelay;
        private const float HintSeconds = 7f;

        private static readonly Color PatienceFull = new Color(0.3f, 0.85f, 0.4f);
        private static readonly Color PatienceMid = new Color(1f, 0.82f, 0.25f);
        private static readonly Color PatienceLow = new Color(0.95f, 0.3f, 0.2f);

        // Scene lama yang belum punya slider QTE, bingkai bar, dsb.: buat dari kode.
        private void Awake() => BuildMissingParts();

        // ---------------- Bagian gambar (GameArt) ----------------

        /// <summary>
        /// Lengkapi bagian yang belum ada di scene: slider QTE (tombol + lintasan + zona pas + penanda),
        /// bingkai bar progres dan kesabaran, serta penanda gambar GameArt untuk sorotan alat, pita label,
        /// tiket, dan papan nama pelanggan. Aman dipanggil berkali-kali; dipakai juga oleh Editor agar
        /// hasilnya tersimpan di scene dan bisa diedit di Hierarchy.
        /// </summary>
        public void BuildMissingParts()
        {
            if (tools != null) foreach (var t in tools) if (t != null) BuildToolParts(t);
            if (customers != null) foreach (var c in customers) if (c != null) BuildCustomerParts(c);
            if (ticketText) TagOnce(ticketText.transform.parent, UiRole.Ticket);
            if (messageText) TagOnce(messageText.transform.parent.Find("Pesan BG"), UiRole.LabelStrip);
            if (clothButton) TagOnce(clothButton.transform.Find("Keterangan"), UiRole.LabelStrip);
            BuildWindowView();
        }

        // Jendela truk di gambar latar (piksel latar 480 x 270): x 171, y 32, ukuran 230 x 158.
        private static readonly Rect WindowPixels = new Rect(171, 32, 230, 158);

        /// <summary>Pemandangan jendela (LatarWaktu) tepat di atas jendela pada gambar latar.</summary>
        private void BuildWindowView()
        {
            if (pemandangan != null || messageText == null || messageText.canvas == null) return;
            var latar = messageText.canvas.rootCanvas.transform.Find("Latar");
            if (latar == null) return;
            pemandangan = latar.GetComponentInChildren<LatarWaktu>(true);
            if (pemandangan != null) return;

            var go = new GameObject("Pemandangan Jendela", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(latar, false);
            float s = GameArt.Instance != null ? GameArt.Instance.uiPixelScale : 4f;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(WindowPixels.x * s, -WindowPixels.y * s);
            rt.sizeDelta = WindowPixels.size * s;
            pemandangan = go.AddComponent<LatarWaktu>();
            pemandangan.BuatLapisan();
        }

        private static void TagOnce(Transform tr, UiRole role)
        {
            if (tr != null && tr.GetComponent<UiSkinTarget>() == null) UiSkin.Tag(tr.gameObject, role);
        }

        private static Image NewPart(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void BuildToolParts(ToolSlot t)
        {
            if (t.highlight) TagOnce(t.highlight.transform, UiRole.Highlight);
            if (t.status) TagOnce(t.status.transform.parent, UiRole.LabelStrip);

            // Bingkai bar progres masak (di bawah alat); isi bar masuk 1 piksel dari tepi.
            if (t.progress && t.progress.transform.parent.Find("Bingkai Progres") == null)
            {
                var frame = NewPart("Bingkai Progres", t.progress.transform.parent, new Color(0.08f, 0.08f, 0.1f, 0.85f));
                frame.transform.SetSiblingIndex(t.progress.transform.GetSiblingIndex());
                var fr = frame.rectTransform;
                fr.anchorMin = new Vector2(0, 0);
                fr.anchorMax = new Vector2(1, 0);
                fr.pivot = new Vector2(0.5f, 0);
                fr.offsetMin = Vector2.zero;
                fr.offsetMax = new Vector2(0, 20);
                var pr = t.progress.rectTransform;
                pr.offsetMin = new Vector2(4, 4);
                pr.offsetMax = new Vector2(-4, 16);
                if (t.status && t.status.transform.parent is RectTransform strip)
                    strip.offsetMin = new Vector2(strip.offsetMin.x, 20);
                TagOnce(frame.transform, UiRole.BarFrame);
            }
            if (t.progress) TagOnce(t.progress.transform, UiRole.BarFill);

            // QTE: tombol huruf di atas, slider (lintasan + zona pas + penanda) di bawahnya.
            if (t.qtePrompt && t.qteMarker == null)
            {
                var prt = (RectTransform)t.qtePrompt.transform;
                prt.sizeDelta = new Vector2(208, 112);
                var pimg = t.qtePrompt.GetComponent<Image>();
                if (pimg) pimg.color = new Color(1f, 1f, 1f, 0f); // tetap bisa diklik (pengganti keyboard)

                var key = NewPart("Tombol", prt, new Color(0.95f, 0.3f, 0.2f));
                var krt = key.rectTransform;
                krt.anchorMin = krt.anchorMax = krt.pivot = new Vector2(0.5f, 1f);
                krt.anchoredPosition = Vector2.zero;
                krt.sizeDelta = new Vector2(64, 64);
                TagOnce(key.transform, UiRole.QteKey);
                if (t.qteText)
                {
                    t.qteText.transform.SetParent(key.transform, false);
                    var trt = t.qteText.rectTransform;
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(0, 8); // huruf di muka tombol, di atas sisi bawahnya
                    trt.offsetMax = Vector2.zero;
                    t.qteText.fontSize = 32;
                    t.qteText.enableAutoSizing = false;
                    t.qteText.alignment = TMPro.TextAlignmentOptions.Center;
                    bool lightKey = GameArt.Instance != null && GameArt.Instance.qteKey != null;
                    t.qteText.color = lightKey ? new Color(0.11f, 0.1f, 0.13f) : Color.white;
                }

                var track = NewPart("Slider", prt, new Color(0.08f, 0.08f, 0.1f, 0.9f));
                var srt = track.rectTransform;
                srt.anchorMin = new Vector2(0, 0);
                srt.anchorMax = new Vector2(1, 0);
                srt.pivot = new Vector2(0.5f, 0);
                srt.offsetMin = new Vector2(0, 8);
                srt.offsetMax = new Vector2(0, 40);
                TagOnce(track.transform, UiRole.QteTrack);

                var zone = NewPart("Zona Pas", srt, new Color(0.3f, 0.85f, 0.4f));
                var zrt = zone.rectTransform;
                zrt.anchorMin = new Vector2(0.55f, 0f);
                zrt.anchorMax = new Vector2(0.8f, 1f);
                zrt.offsetMin = new Vector2(0, 4);
                zrt.offsetMax = new Vector2(0, -4);
                TagOnce(zone.transform, UiRole.QteZone);

                var marker = NewPart("Penanda", srt, Color.white);
                var mrt = marker.rectTransform;
                mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 0.5f);
                mrt.pivot = new Vector2(0.5f, 0.5f);
                mrt.anchoredPosition = Vector2.zero;
                mrt.sizeDelta = new Vector2(20, 48);
                TagOnce(marker.transform, UiRole.QteMarker);

                t.qteZone = zrt;
                t.qteMarker = mrt;
            }
        }

        private static void BuildCustomerParts(CustomerSlot c)
        {
            if (c.nameText) TagOnce(c.nameText.transform.parent, UiRole.Nameplate);
            if (c.patienceFill && c.patienceFill.transform.parent is RectTransform bg && bg.GetComponent<UiSkinTarget>() == null)
            {
                // Bar kesabaran sedikit lebih tinggi agar bingkai 1 piksel + isi tetap terlihat.
                bg.sizeDelta = new Vector2(bg.sizeDelta.x, 20);
                var f = c.patienceFill.rectTransform;
                f.offsetMin = new Vector2(4, 4);
                f.offsetMax = new Vector2(-4, -4);
                TagOnce(bg, UiRole.BarFrame);
                TagOnce(f, UiRole.BarFill);
            }
        }

        private void Start()
        {
            gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogWarning("FoodTruckController: GameManager belum ada di scene.", this);
                enabled = false;
                return;
            }

            night = gm.Phase == GamePhase.Malam;
            // Kesulitan diatur per hari lewat DayConfig; Siang-Sore = mode ringan.
            var cfg = gm.Config;
            maxCustomers = Mathf.Min(customers.Length, night ? cfg.maxCustomers : Mathf.Min(2, cfg.maxCustomers));
            qteCount = night ? 2 : 1;
            timeLeft = serviceSeconds = night ? nightSeconds : daySeconds;
            UpdateWindowClock();
            spawnInterval = night ? cfg.spawnInterval : cfg.spawnInterval * 1.5f;
            patienceBase = night ? cfg.patienceSeconds : cfg.patienceSeconds * 1.4f;
            spawnTimer = 1.5f;

            // Bisikan petunjuk lebih panjang dari pesan biasa: kecilkan otomatis agar muat satu baris.
            if (messageText)
            {
                messageText.enableAutoSizing = true;
                messageText.fontSizeMin = 14f;
                messageText.fontSizeMax = messageText.fontSize;
            }

            // Hanya untuk uji scene langsung (GameManager "(uji)"): beri stok bila kosong.
            if (gm.name.Contains("(uji)") && !gm.Inventory.Items.Any()) GrantTestStock();

            foreach (var r in AllRecipes)
                if (r != null && (!r.isSpecial || gm.Recipes.IsUnlocked(r))) menu.Add(r);

            foreach (var t in tools)
            {
                t.contents = new List<IngredientData>();
                var slot = t;
                t.button.onClick.AddListener(() => OnToolClicked(slot));
                t.qteButton.onClick.AddListener(() => ResolveQte(slot, true, InZone(slot)));
                t.qtePrompt.SetActive(false);
                if (t.highlight) t.highlight.enabled = false;

                // Seret: bahan/kain dilepas di alat; hidangan siap diseret dari alat ke wadah.
                t.button.gameObject.AddComponent<DropZone>().OnDrop = src => OnDropOnTool(slot, src);
                var drag = t.button.gameObject.AddComponent<DragSource>();
                drag.Payload = slot;
                drag.CanDrag = () =>
                {
                    if (slot.state != ToolState.Done || slot.recipe == null) return false;
                    drag.GhostSprite = slot.recipe.icon;
                    drag.GhostText = slot.recipe.displayName;
                    return true;
                };
            }
            for (int i = 0; i < customers.Length; i++)
            {
                int idx = i;
                customers[i].button.onClick.AddListener(() => OnCustomerClicked(idx));
                customers[i].root.AddComponent<DropZone>().OnDrop = src => OnDropOnCustomer(idx, src);
                customers[i].root.SetActive(false);
            }
            clothButton.onClick.AddListener(OnClothClicked);
            var clothDrag = clothButton.gameObject.AddComponent<DragSource>();
            clothDrag.Payload = ClothPayload;
            clothDrag.GhostText = teks.kain;

            // Wadah menerima hidangan yang diseret dari alat.
            var wadahImage = dishParent.GetComponent<Image>();
            if (wadahImage) wadahImage.raycastTarget = true;
            dishParent.gameObject.AddComponent<DropZone>().OnDrop = OnDropOnWadah;
            continueButton.onClick.AddListener(Continue);
            summaryPanel.SetActive(false);

            gm.Inventory.Changed += OnInventoryChanged;
            RebuildShelf();
            RebuildDishes();
            RefreshTools();
            Say(night ? teks.mulaiMalam : teks.mulaiSiang);
        }

        private void OnDestroy()
        {
            if (gm != null) gm.Inventory.Changed -= OnInventoryChanged;
        }

        private void GrantTestStock()
        {
            foreach (var r in AllRecipes)
            {
                if (r == null || r.ingredients == null) continue;
                foreach (var e in r.ingredients) gm.Inventory.Add(e.ingredient, 5);
            }
            Debug.Log("FoodTruck: stok uji diberikan (GameManager uji).");
        }

        // ---------------- Loop ----------------

        private void Update()
        {
            if (finished || PauseMenu.IsPaused) return;

            // Layar ini dimainkan dengan mouse: jangan biarkan tombol terpilih ikut "diklik" oleh Spasi/Enter.
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es && es.currentSelectedGameObject) es.SetSelectedGameObject(null);

            timeLeft -= Time.deltaTime;
            if (timerText) timerText.text = Teks.F(teks.waktu, Mathf.CeilToInt(Mathf.Max(0, timeLeft)));
            UpdateWindowClock();
            if (timeLeft <= 0f) { Finish(); return; }

            UpdateSpawning();
            UpdateCustomers();
            foreach (var t in tools) UpdateTool(t);

            if (messageText && messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f) messageText.text = "";
            }
            // Pita pesan hanya tampil saat ada pesan.
            if (messageText)
            {
                if (messageBg == null) messageBg = messageText.transform.parent.Find("Pesan BG")?.gameObject;
                bool show = !string.IsNullOrEmpty(messageText.text);
                if (messageBg && messageBg.activeSelf != show) messageBg.SetActive(show);
            }
            if (queuedMessage != null && (queuedDelay -= Time.deltaTime) <= 0f)
            {
                Say(queuedMessage, HintSeconds);
                AudioManager.Play(Sfx.Notifikasi);
                queuedMessage = null;
            }
            if (comboText) comboText.text = combo > 1 ? Teks.F(teks.combo, combo) : "";
            ComboSound();
            UpdateMusicIntensity();
        }

        // ---------------- Pelanggan ----------------

        // Jam di jendela maju dari jam mulai ke jam selesai servis seiring waktu servis habis.
        private void UpdateWindowClock()
        {
            if (pemandangan == null || serviceSeconds <= 0f) return;
            var range = night ? jamServisMalam : jamServisSiang;
            pemandangan.Jam = Mathf.Lerp(range.x, range.y, 1f - Mathf.Clamp01(timeLeft / serviceSeconds));
        }

        private void UpdateSpawning()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f || menu.Count == 0) return;

            int active = customers.Count(c => c.active);
            var free = customers.Take(maxCustomers).FirstOrDefault(c => !c.active);
            if (free != null && active < maxCustomers)
            {
                free.active = true;
                free.type = CustomerTypes.Roll(menu.Any(r => r.isSpecial));
                free.order = PickOrder(free.type);
                free.patienceMax = Mathf.Max(8f, patienceBase * CustomerTypes.Patience(free.type));
                free.patience = free.patienceMax;
                var names = teks.namaPelanggan;
                free.who = names != null && names.Length > 0 ? names[UnityEngine.Random.Range(0, names.Length)] : "?";
                free.nameText.text = Teks.F(teks.namaDanTipe, free.who,
                    TeksLayar.Pick(teks.namaTipe, (int)free.type, CustomerTypes.Label(free.type)));
                free.orderText.text = free.order.displayName;
                ShowOrderIcon(free);
                ApplyLook(free);
                free.root.SetActive(true);
                RefreshTickets();
            }
            spawnTimer = spawnInterval * UnityEngine.Random.Range(0.8f, 1.2f);
        }

        private void UpdateCustomers()
        {
            foreach (var c in customers)
            {
                if (!c.active) continue;
                c.patience -= Time.deltaTime;
                float ratio = Mathf.Clamp01(c.patience / c.patienceMax);
                c.patienceFill.fillAmount = ratio;
                // Hijau -> kuning -> merah saat kesabaran habis.
                c.patienceFill.color = ratio > 0.5f ? Color.Lerp(PatienceMid, PatienceFull, (ratio - 0.5f) * 2f)
                                                    : Color.Lerp(PatienceLow, PatienceMid, ratio * 2f);
                if (c.patience <= 0f)
                {
                    c.active = false;
                    c.root.SetActive(false);
                    lost++;
                    gm.Stats.customersLost++;
                    combo = 0;
                    Say(Teks.F(teks.pelangganPergi, c.who));
                    AudioManager.Play(Sfx.PelangganMarah);
                    RefreshTickets();
                }
            }
        }

        private void OnCustomerClicked(int index)
        {
            var c = customers[index];
            if (finished || !c.active) return;
            if (selectedDish < 0) { Say(teks.pilihHidangan); return; }

            var dish = dishes[selectedDish];
            string who = c.who;
            int basePay = Mathf.RoundToInt(dish.recipe.sellPrice * (0.8f + 0.4f * dish.quality));

            if (dish.recipe != c.order)
            {
                // Salah sajian tetap diterima, tapi dibayar separuh, tanpa tip, dan combo putus.
                int half = Mathf.Max(1, basePay / 2);
                gm.AddRevenue(half);
                gm.Stats.wrongServes++;
                AudioManager.Play(Sfx.PelangganMarah);
                revenue += half;
                served++;
                combo = 0;
                Say(Teks.F(teks.salahSaji, who, c.order.displayName, dish.recipe.displayName, half));
            }
            else
            {
                // Tip = bonus kecepatan (sisa kesabaran) + combo; Royal memberi dua kali lipat.
                float speed = Mathf.Clamp01(c.patience / c.patienceMax);
                int tip = Mathf.RoundToInt(dish.recipe.sellPrice * (speedTip * speed + comboTip * Mathf.Min(combo, 6))
                                           * CustomerTypes.Tip(c.type));
                int pay = basePay + tip;
                gm.AddRevenue(pay);
                gm.Stats.customersServed++;
                AudioManager.Play(Sfx.PelangganSenang);
                gm.Stats.AddDish(dish.recipe);
                revenue += pay;
                served++;
                combo++;
                string tipText = tip > 0 ? Teks.F(teks.tip, tip) : "";
                Say(Teks.F(teks.dibayar, pay, tipText));

                if (!hintGiven)
                {
                    string hint = ExperimentHints.TryCustomerHint(gm, c.type, teks.petunjukPelanggan);
                    if (hint != null)
                    {
                        hintGiven = true;
                        lastHint = hint;
                        queuedMessage = Teks.F(teks.bisikan, who, hint);
                        queuedDelay = 1.5f;
                    }
                }
            }

            dishes.RemoveAt(selectedDish);
            selectedDish = -1;
            c.active = false;
            c.root.SetActive(false);
            RebuildDishes();
            RefreshTickets();
        }

        // Gambar pelanggan dari GameArt sesuai tipenya; bila kosong, kepala + badan kotak berwarna sesuai tipe.
        private static void ApplyLook(CustomerSlot c)
        {
            var art = GameArt.Instance;
            var look = art != null ? art.PickCustomer(c.type) : null;
            if (c.figure)
            {
                c.figure.sprite = look;
                c.figure.preserveAspect = true;
                c.figure.color = look != null ? Color.white : new Color(1f, 1f, 1f, 0f); // tetap bisa diklik walau tak terlihat
            }
            if (c.fallback) c.fallback.SetActive(look == null);
            if (c.fallbackBody) c.fallbackBody.color = CustomerTypes.BodyColor(c.type);
        }

        // Ikon pesanan di papan atas kepala; teks digeser bila ikonnya ada.
        private static void ShowOrderIcon(CustomerSlot c)
        {
            var icon = c.order != null ? c.order.icon : null;
            if (c.orderIcon)
            {
                c.orderIcon.sprite = icon;
                c.orderIcon.preserveAspect = true;
                c.orderIcon.gameObject.SetActive(icon != null);
            }
            if (c.orderText) c.orderText.margin = new Vector4(icon != null && c.orderIcon ? 48f : 0f, 0f, 0f, 0f);
        }

        // ---------------- Seret dengan mouse ----------------

        private static readonly object ClothPayload = new object();

        private void OnDropOnTool(ToolSlot slot, DragSource src)
        {
            if (finished || src == null) return;
            if (src.Payload is IngredientData item)
            {
                if (slot.state == ToolState.Dirty) { Say(teks.alatKotorSeret); return; }
                if (slot.state != ToolState.Idle && slot.state != ToolState.Filling) { Say(teks.alatTidakBisaDiisi); return; }
                Select(slot);
                AddIngredient(item);
            }
            else if (src.Payload == ClothPayload)
            {
                if (slot.state != ToolState.Dirty) { Say(teks.alatTidakKotor); return; }
                slot.state = ToolState.Idle;
                Say(teks.alatDibersihkan);
                AudioManager.Play(Sfx.PanciBerdenting, 0.6f);
                RefreshTools();
            }
        }

        private void OnDropOnWadah(DragSource src)
        {
            if (finished || src == null) return;
            if (src.Payload is ToolSlot t && t.state == ToolState.Done) OnToolClicked(t);
        }

        private void OnDropOnCustomer(int index, DragSource src)
        {
            if (finished || src == null) return;
            if (src.Payload is Dish d)
            {
                int i = dishes.IndexOf(d);
                if (i < 0) return;
                selectedDish = i;
                OnCustomerClicked(index);
            }
            else if (src.Payload is ToolSlot) Say(teks.seretKeWadahDulu);
            else if (src.Payload is IngredientData) Say(teks.bukanBahanMentah);
        }

        private void RefreshTickets()
        {
            if (!ticketText) return;
            var lines = customers.Where(c => c.active).Select(c =>
            {
                var items = c.order.ingredients == null ? "" :
                    string.Join(", ", c.order.ingredients.Where(e => e.ingredient != null).Select(e => e.ingredient.displayName));
                return Teks.F(teks.barisPesanan, c.order.displayName, ToolName(c.order.tool), items);
            });
            ticketText.text = teks.judulPesanan + "\n" + string.Join("\n", lines);
        }

        // ---------------- Alat & memasak ----------------

        private void OnToolClicked(ToolSlot slot)
        {
            if (finished) return;
            switch (slot.state)
            {
                case ToolState.Dirty: Say(teks.alatKotorKlik); return;
                case ToolState.Cooking: return;
                case ToolState.Done:
                    if (dishes.Count >= maxDishes) { Say(teks.wadahPenuh); return; }
                    dishes.Add(new Dish { recipe = slot.recipe, quality = slot.quality });
                    AudioManager.Play(Sfx.PanciBerdenting, 0.6f);
                    slot.state = ToolState.Dirty;
                    slot.recipe = null;
                    slot.contents.Clear();
                    RebuildDishes();
                    break;
                case ToolState.Filling:
                    if (selectedTool == slot)
                    {
                        slot.contents.Clear();
                        slot.state = ToolState.Idle;
                        Say(teks.bahanDibuang);
                    }
                    else Select(slot);
                    break;
                default: // Idle
                    Select(slot);
                    break;
            }
            RefreshTools();
        }

        private void Select(ToolSlot slot)
        {
            selectedTool = slot;
            RefreshTools();
        }

        private void AddIngredient(IngredientData item)
        {
            if (finished) return;
            if (selectedTool == null) { Say(teks.pilihAlatDulu); return; }
            if (selectedTool.state != ToolState.Idle && selectedTool.state != ToolState.Filling) { Say(teks.alatTidakBisaDiisi); return; }
            if (!gm.Inventory.TryConsume(item)) return;

            selectedTool.contents.Add(item);
            AudioManager.Play(Sfx.Tuang, 0.7f);
            selectedTool.state = ToolState.Filling;

            var match = Match(selectedTool.tool, selectedTool.contents);
            if (match != null)
            {
                selectedTool.state = ToolState.Cooking;
                selectedTool.recipe = match;
                selectedTool.time = 0f;
                selectedTool.quality = 0f;
                selectedTool.nextQte = 0;
                selectedTool.failStreak = 0;
                Say(Teks.F(teks.memasak, match.displayName));
                AudioManager.StartLoop(selectedTool, CookingClips(selectedTool.tool));
            }
            RefreshTools();
        }

        private void UpdateTool(ToolSlot t)
        {
            if (t.state != ToolState.Cooking) return;

            t.time += Time.deltaTime;
            float total = CookTotal(t);
            if (t.progress) t.progress.fillAmount = Mathf.Clamp01(t.time / total);

            // Jendela QTE pada pecahan waktu masak yang rata.
            if (!t.qtePrompt.activeSelf && t.nextQte < qteCount && t.time >= total * (t.nextQte + 1f) / (qteCount + 1f))
                StartQte(t);

            if (t.qtePrompt.activeSelf)
            {
                t.qteTimeLeft -= Time.deltaTime;
                MoveMarker(t);
                var kb = Keyboard.current;
                if (kb != null)
                {
                    foreach (var k in QteKeys)
                    {
                        if (!kb[k].wasPressedThisFrame) continue;
                        bool right = k == t.qteKey;
                        ResolveQte(t, right, right && InZone(t));
                        break;
                    }
                }
                if (t.qtePrompt.activeSelf && t.qteTimeLeft <= 0f) ResolveQte(t, false);
            }

            if (t.state != ToolState.Cooking) return; // gosong saat QTE
            if (t.time >= total)
            {
                if (t.qtePrompt.activeSelf) ResolveQte(t, false);
                if (t.state != ToolState.Cooking) return;
                t.state = ToolState.Done;
                AudioManager.StopLoop(t);
                AudioManager.Play(Sfx.HidanganJadi);
                Say(Teks.F(teks.siap, t.recipe.displayName));
                RefreshTools();
            }
        }

        private float CookTotal(ToolSlot t) => Mathf.Max(0.5f, t.recipe.cookSeconds * gm.Upgrades.CookMultiplier(t.tool));

        // QTE baru: huruf acak, penanda mulai dari kiri, zona pas di posisi acak (selalu di depan penanda).
        private void StartQte(ToolSlot t)
        {
            t.qteKey = QteKeys[UnityEngine.Random.Range(0, QteKeys.Length)];
            t.qteWindowMax = t.qteTimeLeft = qteWindow * gm.Upgrades.QteMultiplier(t.tool);
            float w = Mathf.Clamp(qteZoneWidth, 0.05f, 0.8f);
            t.zoneMin = UnityEngine.Random.Range(0.3f, 0.95f - w);
            t.zoneMax = t.zoneMin + w;
            if (t.qteZone)
            {
                t.qteZone.anchorMin = new Vector2(t.zoneMin, t.qteZone.anchorMin.y);
                t.qteZone.anchorMax = new Vector2(t.zoneMax, t.qteZone.anchorMax.y);
            }
            t.qteText.text = Teks.F(teks.tekanTombol, t.qteKey);
            MoveMarker(t);
            t.qtePrompt.SetActive(true);
        }

        // Posisi penanda 0..1: bergerak dari kiri ke kanan selama jendela QTE.
        private static float MarkerPos(ToolSlot t) => t.qteWindowMax > 0f ? Mathf.Clamp01(1f - t.qteTimeLeft / t.qteWindowMax) : 0f;

        private static void MoveMarker(ToolSlot t)
        {
            if (!t.qteMarker) return;
            float p = MarkerPos(t);
            t.qteMarker.anchorMin = new Vector2(p, t.qteMarker.anchorMin.y);
            t.qteMarker.anchorMax = new Vector2(p, t.qteMarker.anchorMax.y);
        }

        private static bool InZone(ToolSlot t)
        {
            float p = MarkerPos(t);
            return p >= t.zoneMin && p <= t.zoneMax;
        }

        /// <summary>
        /// Hasil QTE. success = tombol benar sebelum waktu habis (kualitas naik).
        /// pas = sekaligus tepat di zona slider: waktu masak dipotong (qtePasBoost).
        /// </summary>
        private void ResolveQte(ToolSlot t, bool success, bool pas = false)
        {
            if (!t.qtePrompt.activeSelf) return;
            t.qtePrompt.SetActive(false);
            t.nextQte++;
            if (success)
            {
                AudioManager.Play(Sfx.TombolBenar);
                combo++;
                t.quality += 1f / qteCount;
                t.failStreak = 0;
                if (pas && t.state == ToolState.Cooking && t.recipe != null)
                {
                    t.time += CookTotal(t) * qtePasBoost;
                    Say(teks.qtePas, 1.5f);
                }
                return;
            }
            AudioManager.Play(Sfx.TombolSalah);

            combo = 0;
            t.failStreak++;
            if (t.failStreak >= 2)
            {
                // Gosong: hidangan dibuang, alat kotor, bahan (sudah terpakai) hilang.
                gm.Stats.burntDishes++;
                AudioManager.StopLoop(t);
                Say(Teks.F(teks.gosong, t.recipe.displayName));
                t.state = ToolState.Dirty;
                t.recipe = null;
                t.contents.Clear();
                RefreshTools();
                return;
            }
            Say(teks.qteGagal);
        }

        private void OnClothClicked()
        {
            if (finished) return;
            int cleaned = 0;
            foreach (var t in tools)
                if (t.state == ToolState.Dirty) { t.state = ToolState.Idle; cleaned++; }
            if (cleaned > 0) AudioManager.Play(Sfx.PanciBerdenting, 0.6f);
            Say(cleaned > 0 ? teks.alatDibersihkan : teks.tidakAdaYangKotor);
            RefreshTools();
        }

        private RecipeData Match(ToolType tool, List<IngredientData> contents)
        {
            var have = contents.GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
            foreach (var r in menu)
            {
                if (r.tool != tool || r.ingredients == null) continue;
                var need = new Dictionary<IngredientData, int>();
                foreach (var e in r.ingredients)
                {
                    if (e.ingredient == null) continue;
                    need.TryGetValue(e.ingredient, out int n);
                    need[e.ingredient] = n + Mathf.Max(1, e.amount);
                }
                if (need.Count == have.Count && need.All(kv => have.TryGetValue(kv.Key, out int n) && n == kv.Value)) return r;
            }
            return null;
        }

        private void RefreshTools()
        {
            foreach (var t in tools)
            {
                if (t.highlight) t.highlight.enabled = t == selectedTool;
                if (t.progress && t.state != ToolState.Cooking) t.progress.fillAmount = t.state == ToolState.Done ? 1f : 0f;
                if (t.dishIcon)
                {
                    var icon = (t.state == ToolState.Cooking || t.state == ToolState.Done) && t.recipe != null ? t.recipe.icon : null;
                    t.dishIcon.sprite = icon;
                    t.dishIcon.preserveAspect = true;
                    t.dishIcon.gameObject.SetActive(icon != null);
                    t.dishIcon.color = t.state == ToolState.Done ? Color.white : new Color(1f, 1f, 1f, 0.6f);
                }
                if (!t.status) continue;
                switch (t.state)
                {
                    case ToolState.Idle: t.status.text = Teks.F(teks.alatKosong, ToolName(t.tool)); break;
                    case ToolState.Filling:
                        t.status.text = Teks.F(teks.alatIsi, ToolName(t.tool), string.Join(", ", t.contents.Select(c => c.displayName))); break;
                    case ToolState.Cooking: t.status.text = Teks.F(teks.alatMemasak, ToolName(t.tool), t.recipe.displayName); break;
                    case ToolState.Done: t.status.text = Teks.F(teks.alatSiap, ToolName(t.tool), t.recipe.displayName); break;
                    default: t.status.text = Teks.F(teks.alatKotor, ToolName(t.tool)); break;
                }
            }
        }

        // ---------------- Rak bahan & wadah ----------------

        private void OnInventoryChanged(IngredientData _, int __) => RebuildShelf();

        private static int ShelfIndex(IngredientCategory c)
        {
            switch (c)
            {
                case IngredientCategory.Sayur: return 0;
                case IngredientCategory.Daging:
                case IngredientCategory.Ikan: return 1;
                default: return 2;
            }
        }

        private void RebuildShelf()
        {
            foreach (var p in shelfParents)
                for (int i = p.childCount - 1; i >= 0; i--)
                {
                    var c = p.GetChild(i).gameObject;
                    c.SetActive(false); // keluar dari layout sekarang; dihancurkan akhir frame
                    Destroy(c);
                }

            // Bahan yang dimiliki + bahan yang dipakai menu. Stok 0 tetap tampil, meredup (GDD: ikon meredup saat habis).
            var shown = new HashSet<IngredientData>(gm.Inventory.Items.Select(k => k.Key));
            foreach (var r in menu)
                if (r.ingredients != null)
                    foreach (var e in r.ingredients)
                        if (e.ingredient != null) shown.Add(e.ingredient);

            foreach (var item in shown.OrderBy(i => i.displayName))
            {
                int n = gm.Inventory.Get(item);
                var parent = shelfParents[Mathf.Min(ShelfIndex(item.category), shelfParents.Length - 1)];
                var b = Instantiate(listItemPrefab, parent);
                b.name = item.displayName;
                // Bahan yang basi setelah hari ini: kotak/angka oranye sebagai peringatan.
                bool expiring = n > 0 && gm.Inventory.CountExpiringAfter(item, gm.Day) > 0;
                ItemTile.Set(b, item.icon, item.displayName, Teks.F(teks.jumlahRak, n), n == 0, expiring);
                b.onClick.AddListener(() => AddIngredient(item));
                var drag = b.gameObject.AddComponent<DragSource>();
                drag.Payload = item;
                drag.GhostText = item.displayName;
            }
        }

        private void RebuildDishes()
        {
            foreach (var b in dishButtons)
                if (b)
                {
                    b.SetActive(false);
                    Destroy(b);
                }
            dishButtons.Clear();
            for (int i = 0; i < dishes.Count; i++)
            {
                int idx = i;
                var dish = dishes[i];
                var b = Instantiate(listItemPrefab, dishParent);
                b.name = dish.recipe.displayName;
                bool selected = selectedDish == i;
                ItemTile.Set(b, dish.recipe.icon, (selected ? teks.tandaPilih : "") + dish.recipe.displayName, "", hoverName: dish.recipe.displayName);
                if (selected && dish.recipe.icon != null) b.GetComponent<Image>().color = new Color(1f, 0.9f, 0.2f, 0.45f);
                b.onClick.AddListener(() => { selectedDish = selectedDish == idx ? -1 : idx; RebuildDishes(); });
                var drag = b.gameObject.AddComponent<DragSource>();
                drag.Payload = dish;
                drag.GhostText = dish.recipe.displayName;
                dishButtons.Add(b.gameObject);
            }
        }

        // ---------------- Selesai ----------------

        private void Finish()
        {
            AudioManager.StopAllLoops();
            AudioManager.Play(Sfx.HasilPesanan);
            finished = true;
            foreach (var c in customers)
            {
                if (!c.active) continue;
                c.active = false;
                c.root.SetActive(false);
                lost++;
                gm.Stats.customersLost++;
            }
            foreach (var t in tools) t.qtePrompt.SetActive(false);

            summaryText.text = Teks.F(teks.ringkasan, night ? teks.servisMalam : teks.servisSiang,
                                      served, lost, revenue, gm.TodayPoints, gm.DailyTarget) +
                               // Ulangi bisikan pelanggan supaya tidak terlewat bila tertimpa pesan lain.
                               (lastHint != null ? Teks.F(teks.ringkasanBisikan, lastHint) : "");
            summaryPanel.SetActive(true);
        }

        private void Continue()
        {
            // Setelah malam: hari berakhir (AdvancePhase memanggil EndDay) lalu ke Rekap.
            // Setelah siang-sore: maju ke Malam dan kembali ke Rumah.
            gm.AdvancePhase();
            SceneLoader.Load(night ? GameScene.Rekap : GameScene.Rumah);
        }

        // ---------------- Pesanan berbobot karakter ----------------

        /// <summary>
        /// Pilih pesanan dari menu terbuka sesuai tipe: Pemilih minta resep spesial, Terburu-buru suka yang cepat
        /// dimasak, Royal suka yang mahal, Sabar acak. Resep yang bahannya tersedia di rak diberi bobot lebih.
        /// </summary>
        private RecipeData PickOrder(CustomerType type)
        {
            var pool = type == CustomerType.Pemilih && menu.Any(r => r.isSpecial) ? menu.Where(r => r.isSpecial).ToList() : menu;
            var weights = pool.Select(r =>
            {
                float w = 1f;
                if (type == CustomerType.TerburuBuru) w = 10f / Mathf.Max(1f, r.cookSeconds);
                else if (type == CustomerType.Royal) w = Mathf.Max(1f, r.sellPrice) / 40f;
                return CanCook(r) ? w * 3f : w;
            }).ToList();

            float roll = UnityEngine.Random.value * weights.Sum();
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return pool[i];
            }
            return pool[pool.Count - 1];
        }

        private bool CanCook(RecipeData r)
        {
            if (r.ingredients == null) return false;
            foreach (var e in r.ingredients)
                if (e.ingredient != null && !gm.Inventory.Has(e.ingredient, Mathf.Max(1, e.amount))) return false;
            return true;
        }

        // ---------- Suara ----------

        private int lastCombo;

        // Combo naik (mulai x2) atau putus setelah sempat x2 ke atas.
        private void ComboSound()
        {
            if (combo == lastCombo) return;
            if (combo > lastCombo && combo >= 2) AudioManager.Play(Sfx.ComboNaik);
            else if (combo == 0 && lastCombo >= 2) AudioManager.Play(Sfx.ComboPutus);
            lastCombo = combo;
        }

        // Musik Malam berlapis: lapisan 2 saat ramai/combo, lapisan 3 saat combo tinggi atau waktu hampir habis.
        private void UpdateMusicIntensity()
        {
            if (!night) return;
            int active = customers.Count(c => c.active);
            int level = (active >= 2 || combo >= 2 ? 1 : 0) + (combo >= 4 || timeLeft < 20f ? 1 : 0);
            AudioManager.SetNightIntensity(level);
        }

        private static AudioClip[] CookingClips(ToolType tool)
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return null;
            switch (tool)
            {
                case ToolType.Penggorengan: return lib.menggoreng;
                case ToolType.Panci: return lib.rebus;
                default: return lib.potong;
            }
        }

        private void Say(string text, float seconds = 3f)
        {
            if (!messageText) return;
            messageText.text = text;
            messageTimer = seconds;
        }
    }
}
