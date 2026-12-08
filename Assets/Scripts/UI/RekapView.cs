using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Rekap harian: pendapatan, bintang, hari gagal, dan hasil akhir bila permainan berakhir.
    /// Latar dan gambar bintang diambil dari GameArt (kosong = warna polos dan belah ketupat).
    /// </summary>
    public class RekapView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private Image background;
        [SerializeField] private Image[] stars = new Image[3];

        [Header("Teks rekap harian")]
        [Tooltip("{0} = nomor hari.")]
        [SerializeField] private string teksJudul = "Rekap Hari {0}";
        [Tooltip("{0} = pendapatan, {1} = poin, {2} = target poin, {3} = baris bonus (kolom bawah; kosong bila tidak ada), " +
                 "{4} = laba bersih, {5} = hari gagal, {6} = batas hari gagal, {7} = uang sekarang.")]
        [SerializeField, TextArea(4, 10)] private string teksIsi =
            "Pendapatan penjualan: Rp {0:N0}\nPoin: {1} / target {2}\n{3}Laba bersih (setelah belanja): Rp {4:N0}\n" +
            "Hari gagal: {5}/{6}\nUang sekarang: Rp {7:N0}";
        [Tooltip("Baris bonus bila dapat 3 bintang. {0} = bonus.")]
        [SerializeField, TextArea(1, 3)] private string teksBonus = "Bonus bintang 3: Rp {0:N0}\n";
        [Tooltip("Ditempel bila permainan berakhir. {0} = hasil (kolom Hasil di bawah).")]
        [SerializeField, TextArea(1, 3)] private string teksHasilAkhir = "\n\n== {0} ==";
        [SerializeField] private string teksTombolPenutup = "Lanjut (penutup)";
        [SerializeField] private string teksTombolTidurSimpan = "Tidur & simpan (hari berikutnya)";
        [Tooltip("Main tanpa slot simpan.")]
        [SerializeField] private string teksTombolTidur = "Tidur (hari berikutnya)";
        [SerializeField, TextArea(1, 3)] private string teksTanpaGameManager = "GameManager belum ada. Mulai dari TitleScreen.";

        [Header("Hasil")]
        [SerializeField] private string teksMenang = "MENANG! Food truck-mu sukses";
        [SerializeField] private string teksBangkrut = "BANGKRUT";
        [SerializeField] private string teksKalah = "KALAH";

        [Header("Ringkasan akhir permainan (setelah cerita penutup)")]
        [Tooltip("{0} = hari dimainkan, {1} = total pendapatan, {2} = uang akhir, {3} = target uang, {4} = total bintang, " +
                 "{5} = bintang maksimal, {6} = hidangan terlaris, {7} = porsinya (kolom bawah), {8} = eksperimen, " +
                 "{9} = persen sajian berhasil, {10} = salah saji, {11} = gosong, {12} = pelanggan dilayani, " +
                 "{13} = pelanggan pergi, {14} = bahan basi.")]
        [SerializeField, TextArea(6, 14)] private string teksStatistik =
            "Hari dimainkan: {0}\n" +
            "Total pendapatan: <b>Rp {1:N0}</b>\n" +
            "Uang akhir: Rp {2:N0}  (target Rp {3:N0})\n" +
            "Total bintang: <b>{4}</b> dari {5}\n" +
            "Hidangan terlaris: <b>{6}</b>{7}\n" +
            "Keberhasilan eksperimen resep: {8}\n" +
            "Hidangan berhasil disajikan: {9}  (salah saji {10}, gosong {11})\n" +
            "Pelanggan dilayani: {12}, pergi: {13}\n" +
            "Bahan basi terbuang: {14} unit";
        [Tooltip("{0} = jumlah porsi hidangan terlaris.")]
        [SerializeField] private string teksPorsi = " ({0} porsi)";
        [Tooltip("{0} = berhasil, {1} = dicoba, {2} = persen.")]
        [SerializeField] private string teksEksperimen = "{0}/{1} ({2:0}%)";
        [SerializeField] private string teksBelumEksperimen = "belum pernah mencoba";
        [Tooltip("{0} = persen.")]
        [SerializeField] private string teksPersen = "{0:0}%";
        [SerializeField] private string teksKembaliKeTitle = "Kembali ke Title";

        private static readonly Color StarOn = new Color(1f, 0.82f, 0.25f);
        private static readonly Color StarOff = new Color(0.35f, 0.35f, 0.4f);

        private void Start()
        {
            ApplyBackground();
            var gm = GameManager.Instance;
            if (gm == null)
            {
                bodyText.text = teksTanpaGameManager;
                ShowStars(0);
                return;
            }

            bool over = gm.Outcome != GameOutcome.Berjalan;
            ShowStars(gm.LastDayStars);

            titleText.text = Teks.F(teksJudul, gm.LastDayNumber);
            bodyText.text = Teks.F(teksIsi, gm.LastDayRevenue, gm.LastDayPoints, gm.DailyTarget,
                gm.LastDayBonus > 0 ? Teks.F(teksBonus, gm.LastDayBonus) : "",
                gm.LastDayNet, gm.FailedDays, gm.MaxFailedDays, gm.Money);

            if (over)
            {
                bodyText.text += Teks.F(teksHasilAkhir, OutcomeText(gm.Outcome));
                continueLabel.text = teksTombolPenutup;
            }
            else continueLabel.text = gm.CurrentSlot >= 0 ? teksTombolTidurSimpan : teksTombolTidur;
        }

        private void ApplyBackground()
        {
            var art = GameArt.Instance;
            if (background == null || art == null || art.rekapBackground == null) return;
            background.sprite = art.rekapBackground;
            background.color = Color.white;
        }

        // Bintang hari ini: gambar penuh/kosong dari GameArt, atau belah ketupat emas/abu.
        private void ShowStars(int count)
        {
            var art = GameArt.Instance;
            for (int i = 0; i < stars.Length; i++)
            {
                var img = stars[i];
                if (img == null) continue;
                bool on = i < count;
                var sprite = art == null ? null : on ? art.starFull : art.starEmpty;
                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    img.rectTransform.localRotation = Quaternion.identity;
                    img.rectTransform.sizeDelta = new Vector2(96, 96);
                }
                else
                {
                    img.color = on ? StarOn : StarOff;
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f); // belah ketupat
                    img.rectTransform.sizeDelta = new Vector2(56, 56);
                }
            }
        }

        /// <summary>Ringkasan statistik akhir permainan.</summary>
        public string FinalStats(GameManager gm)
        {
            var s = gm.Stats;
            var best = s.BestSeller();
            int dishesTotal = s.customersServed + s.wrongServes + s.burntDishes;
            string expRate = s.experimentsTried > 0
                ? Teks.F(teksEksperimen, s.experimentsSucceeded, s.experimentsTried, 100f * s.experimentsSucceeded / s.experimentsTried)
                : teksBelumEksperimen;
            string cookRate = dishesTotal > 0 ? Teks.F(teksPersen, 100f * s.customersServed / dishesTotal) : "-";
            int days = gm.LastDayNumber > 0 ? gm.LastDayNumber : gm.Day;
            return Teks.F(teksStatistik, days, s.totalRevenue, gm.Money, gm.FinalTarget, s.totalStars, days * 3,
                best.name, best.count > 0 ? Teks.F(teksPorsi, best.count) : "", expRate,
                cookRate, s.wrongServes, s.burntDishes, s.customersServed, s.customersLost, s.spoiledUnits);
        }

        private string OutcomeText(GameOutcome o)
        {
            switch (o)
            {
                case GameOutcome.Menang: return teksMenang;
                case GameOutcome.Bangkrut: return teksBangkrut;
                default: return teksKalah;
            }
        }

        /// <summary>
        /// Tombol lanjut: tidur (autosave hari baru) lalu ke Rumah. Bila permainan berakhir,
        /// slotnya dikosongkan dan kembali ke Title.
        /// </summary>
        public void Continue()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Outcome != GameOutcome.Berjalan)
            {
                // Permainan berakhir: cutscene penutup -> ringkasan statistik -> Title.
                if (DialogueOverlay.IsOpen || InfoPanel.IsOpen) return;
                DialogueOverlay.Play(Story.Ending(gm), () =>
                    InfoPanel.Show(OutcomeText(gm.Outcome), FinalStats(gm), teksKembaliKeTitle, () =>
                    {
                        gm.ClearCurrentSlot();
                        gm.ResetGame();
                        SceneLoader.Load(GameScene.TitleScreen);
                    }, false));
                return;
            }
            if (gm != null) gm.SaveCurrent(); // hari sudah maju di EndDay: yang tersimpan = pagi hari berikutnya
            SceneLoader.Load(GameScene.Rumah);
        }
    }
}
