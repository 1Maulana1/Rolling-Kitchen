using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// HUD: hari, fase, uang (berkedip hijau/merah saat berubah), bar poin dengan 3 penanda bintang,
    /// dan bar stok bahan (ikon meredup saat habis, oranye bila basi besok). Bar dibangun dari kode.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text moneyText;
        [Tooltip("Tampilkan bar stok bahan (Food Truck tidak perlu: raknya sudah menampilkan stok).")]
        [SerializeField] private bool showStock = true;
        [SerializeField] private bool showPoints = true;

        [Header("Teks")]
        [Tooltip("{0} = hari ini, {1} = jumlah hari.")]
        [SerializeField] private string teksHari = "Hari {0}/{1}";
        [Tooltip("Nama fase. Urutan: Pagi, Siang-Sore, Malam.")]
        [SerializeField] private string[] namaFase = { "Pagi", "Siang/Sore", "Malam" };
        [Tooltip("{0} = uang.")]
        [SerializeField] private string teksUang = "Rp {0:N0}";
        [Tooltip("Uang bertambah. {0} = selisih.")]
        [SerializeField] private string teksUangNaik = "+Rp {0:N0}";
        [Tooltip("Uang berkurang. {0} = selisih.")]
        [SerializeField] private string teksUangTurun = "-Rp {0:N0}";
        [Tooltip("{0} = poin hari ini, {1} = target poin.")]
        [SerializeField] private string teksPoin = "Poin {0} / {1}";
        [Tooltip("Jumlah di kotak stok yang punya ikon. {0} = jumlah.")]
        [SerializeField] private string teksStokIkon = "x{0}";
        [Tooltip("Kotak stok tanpa ikon. {0} = nama bahan, {1} = jumlah.")]
        [SerializeField, TextArea(1, 3)] private string teksStokNama = "{0}\nx{1}";

        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color StarOff = new Color(0.4f, 0.4f, 0.45f);
        private static readonly Color MoneyUp = new Color(0.35f, 0.95f, 0.45f);
        private static readonly Color MoneyDown = new Color(1f, 0.4f, 0.35f);
        private static readonly Color ChipColor = new Color(0.12f, 0.12f, 0.15f, 0.85f);
        private static readonly Color ChipWarn = new Color(0.85f, 0.45f, 0.1f, 0.95f);
        private static readonly Color ChipWarnTint = new Color(1f, 0.6f, 0.25f);

        private GameManager gm;
        private int lastMoney;
        private float flashTime;
        private Color flashColor;
        [Header("Bagian HUD (dibuat builder, bisa diedit di scene)")]
        [SerializeField] private TMP_Text deltaText;
        [SerializeField] private Image pointsFill;
        [SerializeField] private TMP_Text pointsText;
        [Tooltip("3 penanda bintang di bar poin; posisi kirinya diatur kode sesuai ambang bintang.")]
        [SerializeField] private Image[] stars = new Image[3];
        [Tooltip("Wadah bar stok (Grid). Kotak per bahan diisi kode saat main.")]
        [SerializeField] private RectTransform stockBar;
        [Tooltip("Papan di belakang hari/fase dan uang (gambar dari GameArt > Hud Plate).")]
        [SerializeField] private Image dayPlate, moneyPlate;
        [Tooltip("Papan di kiri papan uang tempat tanda +Rp / -Rp (gambar dari GameArt > Hud Plate).")]
        [SerializeField] private CanvasGroup deltaPlate;
        [Tooltip("Lama tanda +Rp / -Rp tampil (detik), termasuk memudar di akhir.")]
        [SerializeField] private float lamaTandaUang = 2.5f;

        // Bagian akhir lama tampil yang dipakai untuk memudar.
        private const float DeltaFade = 0.6f;

        private readonly Dictionary<IngredientData, (Image bg, TMP_Text label, Image icon)> chips = new Dictionary<IngredientData, (Image, TMP_Text, Image)>();

        private void Awake()
        {
            // Scene lama yang belum punya bagian-bagian ini: buat dari kode.
            BuildMissingParts(null);
            if (stockBar) stockBar.gameObject.SetActive(showStock);
            if (showStock) BuildStockChips();
        }

        /// <summary>
        /// Buat bagian HUD yang belum ada (teks selisih uang, bar poin + bintang, wadah bar stok).
        /// Dipanggil builder di Editor agar semuanya tersimpan di scene dan bisa diedit.
        /// fillSprite: sprite untuk isi bar poin (Image Filled butuh sprite); null = sprite putih buatan kode.
        /// </summary>
        public void BuildMissingParts(Sprite fillSprite)
        {
            if (moneyText && !deltaText) BuildMoneyDelta();
            if (deltaText && !deltaPlate) BuildDeltaPlate();
            if (showPoints && !pointsFill) BuildPointsBar(fillSprite);
            if (showStock && !stockBar) BuildStockBar();
            if (dayText && !dayPlate) dayPlate = BuildPlate("Papan Hari", dayText.rectTransform, new Vector2(0, 1), new Vector2(12, -12), new Vector2(300, 104));
            if (moneyText && !moneyPlate) moneyPlate = BuildPlate("Papan Uang", moneyText.rectTransform, new Vector2(1, 1), new Vector2(-12, -12), new Vector2(360, 62));
            // Bar poin: bingkai + isi memakai gambar GameArt (Bar Frame / Bar Fill) bila ada.
            if (pointsFill)
            {
                TagOnce(pointsFill.transform.parent, UiRole.BarFrame);
                TagOnce(pointsFill.transform, UiRole.BarFill);
                pointsFill.rectTransform.offsetMin = new Vector2(4, 4);
                pointsFill.rectTransform.offsetMax = new Vector2(-4, -4);
            }
        }

        private static void TagOnce(Transform tr, UiRole role)
        {
            if (tr != null && tr.GetComponent<UiSkinTarget>() == null) UiSkin.Tag(tr.gameObject, role);
        }

        // Papan di belakang teks HUD (gambar GameArt > Hud Plate; kosong = kotak gelap transparan).
        private Image BuildPlate(string name, RectTransform text, Vector2 corner, Vector2 pos, Vector2 size)
        {
            var img = NewImage(name, transform, new Color(0.05f, 0.05f, 0.07f, 0.55f));
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            img.transform.SetAsFirstSibling(); // di belakang teks
            TagOnce(img.transform, UiRole.HudPlate);
            return img;
        }

        private void OnEnable()
        {
            gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogWarning("HudView: GameManager belum ada di scene.", this);
                return;
            }

            gm.DayChanged += OnDayChanged;
            gm.PhaseChanged += OnPhaseChanged;
            gm.MoneyChanged += OnMoneyChanged;
            gm.PointsChanged += OnPointsChanged;
            gm.Inventory.Changed += OnStockChanged;

            // Tampilkan nilai awal.
            lastMoney = gm.Money;
            OnDayChanged(gm.Day);
            OnPhaseChanged(gm.Phase);
            if (moneyText) moneyText.text = Teks.F(teksUang, gm.Money);
            OnPointsChanged(gm.TodayPoints);
            RefreshStock();
        }

        private void OnDisable()
        {
            if (gm == null) return;
            gm.DayChanged -= OnDayChanged;
            gm.PhaseChanged -= OnPhaseChanged;
            gm.MoneyChanged -= OnMoneyChanged;
            gm.PointsChanged -= OnPointsChanged;
            gm.Inventory.Changed -= OnStockChanged;
            gm = null;
        }

        private void Update()
        {
            if (flashTime <= 0f || !moneyText) return;
            flashTime -= Time.unscaledDeltaTime;
            // Tampil penuh dulu, lalu memudar di DeltaFade detik terakhir.
            float k = Mathf.Clamp01(flashTime / DeltaFade);
            moneyText.color = Color.Lerp(Color.white, flashColor, k);
            if (deltaPlate) deltaPlate.alpha = k;
            else if (deltaText) deltaText.alpha = k;
        }

        private void OnDayChanged(int day)
        {
            if (dayText) dayText.text = Teks.F(teksHari, day, gm.TotalDays);
            OnPointsChanged(gm.TodayPoints); // target berganti tiap hari
            RefreshStock();
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            int i = (int)phase;
            if (phaseText) phaseText.text = namaFase != null && i < namaFase.Length ? namaFase[i] : phase.ToString();
        }

        private void OnMoneyChanged(int money)
        {
            if (!moneyText) return;
            int delta = money - lastMoney;
            lastMoney = money;
            moneyText.text = Teks.F(teksUang, money);
            if (delta == 0) return;

            var c = delta > 0 ? MoneyUp : MoneyDown;
            moneyText.color = flashColor = c;
            if (deltaText)
            {
                deltaText.text = delta > 0 ? Teks.F(teksUangNaik, delta) : Teks.F(teksUangTurun, -delta);
                deltaText.color = c;
                deltaText.alpha = 1f;
            }
            flashTime = Mathf.Max(lamaTandaUang, DeltaFade);
        }

        // ---------- Bar poin ----------

        private void OnPointsChanged(int points)
        {
            if (!pointsFill || gm == null) return;
            float top = Mathf.Max(1f, gm.DailyTarget * gm.StarThreshold(2));
            pointsFill.fillAmount = Mathf.Clamp01(points / top);
            if (pointsText) pointsText.text = Teks.F(teksPoin, points, gm.DailyTarget);

            var art = GameArt.Instance;
            for (int i = 0; i < stars.Length; i++)
            {
                float at = gm.StarThreshold(i) / gm.StarThreshold(2);
                if (stars[i] == null) continue;
                var srt = stars[i].rectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(at, 0.5f);
                bool on = points >= gm.DailyTarget * gm.StarThreshold(i);
                var sprite = art == null ? null : on ? art.hudStarOn : art.hudStarOff;
                if (sprite != null)
                {
                    // Gambar bintang seukuran piksel latar (tidak diputar).
                    stars[i].sprite = sprite;
                    stars[i].color = Color.white;
                    srt.localRotation = Quaternion.identity;
                    srt.sizeDelta = sprite.rect.size * art.uiPixelScale;
                }
                else stars[i].color = on ? Gold : StarOff;
            }
        }

        private void BuildPointsBar(Sprite fillSprite)
        {
            var bg = NewImage("Bar Poin", transform, new Color(0.08f, 0.08f, 0.1f, 0.85f));
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -22);
            rt.sizeDelta = new Vector2(560, 26);

            pointsFill = NewImage("Isi", rt, new Color(0.3f, 0.8f, 0.45f));
            RuntimeUi.Stretch(pointsFill.rectTransform);
            pointsFill.rectTransform.offsetMin = new Vector2(3, 3);
            pointsFill.rectTransform.offsetMax = new Vector2(-3, -3);
            pointsFill.sprite = fillSprite != null ? fillSprite : WhiteSprite();
            pointsFill.type = Image.Type.Filled;
            pointsFill.fillMethod = Image.FillMethod.Horizontal;

            for (int i = 0; i < 3; i++)
            {
                stars[i] = NewImage($"Bintang {i + 1}", rt, StarOff);
                var sr = stars[i].rectTransform;
                sr.pivot = new Vector2(0.5f, 0.5f);
                sr.sizeDelta = new Vector2(22, 22);
                sr.localRotation = Quaternion.Euler(0, 0, 45f); // belah ketupat sebagai penanda bintang
                sr.anchoredPosition = Vector2.zero;
            }

            pointsText = RuntimeUi.Text(rt, "", 22);
            var tr = pointsText.rectTransform;
            tr.anchorMin = new Vector2(0, 0);
            tr.anchorMax = new Vector2(1, 0);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0, -2);
            tr.sizeDelta = new Vector2(0, 30);
        }

        // ---------- Bar stok ----------

        private void OnStockChanged(IngredientData _, int __) => RefreshStock();

        private void RefreshStock()
        {
            if (gm == null) return;
            foreach (var kv in chips)
            {
                int n = gm.Inventory.Get(kv.Key);
                bool warn = n > 0 && gm.Inventory.CountExpiringAfter(kv.Key, gm.Day) > 0;
                bool skinned = kv.Value.bg.sprite != null; // gambar Stock Chip: putih = apa adanya, oranye = basi besok
                kv.Value.bg.color = skinned ? (warn ? ChipWarnTint : Color.white) : warn ? ChipWarn : ChipColor;
                // Dengan ikon: teks hanya jumlahnya; tanpa ikon: nama + jumlah.
                kv.Value.label.text = kv.Value.icon ? Teks.F(teksStokIkon, n) : Teks.F(teksStokNama, kv.Key.displayName, n);
                kv.Value.label.alpha = n > 0 ? 1f : 0.35f;
                if (kv.Value.icon) kv.Value.icon.color = new Color(1f, 1f, 1f, n > 0 ? 1f : 0.3f);
                var c = kv.Value.bg.color;
                if (n == 0) kv.Value.bg.color = new Color(c.r, c.g, c.b, 0.35f);
            }
        }

        private void BuildStockBar()
        {
            var go = new GameObject("Bar Stok", typeof(RectTransform), typeof(GridLayoutGroup));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            // Kiri bawah, di atas baris petunjuk kontrol (atas tengah dipakai bar poin dan panduan).
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(24, 66);
            stockBar = rt;
            ApplyStockGrid(rt);
        }

        /// <summary>
        /// 10 kolom x 2 baris (19 bahan muat tanpa menimpa petunjuk kontrol); kotak cukup lebar untuk "x15".
        /// Dipakai juga oleh Editor untuk memperbarui bar stok yang sudah tersimpan di scene.
        /// </summary>
        public static void ApplyStockGrid(RectTransform rt)
        {
            var grid = rt.GetComponent<GridLayoutGroup>();
            if (grid == null) return;
            const int columns = 10;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.cellSize = new Vector2(90, 50);
            grid.spacing = new Vector2(4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            rt.sizeDelta = new Vector2(columns * 94, 2 * 54);
        }

        // Satu kotak per bahan di wadah bar stok (saat main; jumlah bahan bisa bertambah).
        private void BuildStockChips()
        {
            var db = ItemDatabase.Instance;
            if (db == null || db.ingredients == null || !stockBar) return;
            var rt = stockBar;
            foreach (var item in db.ingredients)
            {
                if (item == null) continue;
                var bg = NewImage(item.displayName, rt, ChipColor);
                UiSkin.Apply(bg, UiRole.StockChip);
                Image icon = null;
                if (item.icon != null)
                {
                    // Ikon di kiri kotak, jumlah di kanan.
                    icon = NewImage("Ikon", bg.transform, Color.white);
                    icon.sprite = item.icon;
                    icon.preserveAspect = true;
                    var irt = icon.rectTransform;
                    irt.anchorMin = new Vector2(0f, 0f);
                    irt.anchorMax = new Vector2(0.45f, 1f);
                    irt.offsetMin = new Vector2(3, 3);
                    irt.offsetMax = new Vector2(0, -3);
                    // Nama bahan muncul di sebelah kursor saat ikonnya disorot.
                    bg.raycastTarget = true;
                    HoverName.Set(bg.gameObject, item.displayName);
                }
                var label = RuntimeUi.Text(bg.transform, "", 16);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                RuntimeUi.Stretch(label.rectTransform);
                if (icon)
                {
                    label.alignment = TextAlignmentOptions.Right;
                    label.rectTransform.offsetMax = new Vector2(-4, 0);
                }
                label.lineSpacing = -10f;
                chips[item] = (bg, label, icon);
            }
        }

        private void BuildMoneyDelta()
        {
            deltaText = RuntimeUi.Text(moneyText.transform, "", 24, TextAlignmentOptions.TopRight);
            var rt = deltaText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
            rt.anchoredPosition = new Vector2(0, -34);
            rt.sizeDelta = new Vector2(300, 30);
            deltaText.alpha = 0f;
        }

        // Pita gelap di kiri papan uang; teks +Rp / -Rp dipindah ke dalamnya supaya terbaca di latar ramai.
        private void BuildDeltaPlate()
        {
            var img = NewImage("Papan Selisih", transform, new Color(0.05f, 0.05f, 0.07f, 0.85f));
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-380, -12); // papan uang: 360 lebar, mulai 12 dari kanan
            rt.sizeDelta = new Vector2(210, 62);
            TagOnce(img.transform, UiRole.HudPlate); // gambar papan yang sama dengan papan uang (tidak tembus pandang)
            deltaPlate = img.gameObject.AddComponent<CanvasGroup>();
            deltaPlate.alpha = 0f;
            deltaPlate.blocksRaycasts = deltaPlate.interactable = false;

            deltaText.transform.SetParent(img.transform, false);
            var trt = deltaText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.offsetMin = new Vector2(10, 0);
            trt.offsetMax = new Vector2(-10, 0);
            deltaText.alignment = TextAlignmentOptions.Center;
            deltaText.fontSize = 32;
            deltaText.enableAutoSizing = true;
            deltaText.fontSizeMin = 18;
            deltaText.fontSizeMax = 32;
            deltaText.textWrappingMode = TextWrappingModes.NoWrap;
            deltaText.alpha = 1f;
        }

        // ---------- Util ----------

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Sprite white;
        // Image.Type.Filled butuh sprite; buat sprite putih 4x4 sekali.
        private static Sprite WhiteSprite()
        {
            if (white) return white;
            var tex = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return white;
        }
    }
}
