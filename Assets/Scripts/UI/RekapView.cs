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

        private static readonly Color StarOn = new Color(1f, 0.82f, 0.25f);
        private static readonly Color StarOff = new Color(0.35f, 0.35f, 0.4f);

        private void Start()
        {
            ApplyBackground();
            var gm = GameManager.Instance;
            if (gm == null)
            {
                bodyText.text = "GameManager belum ada. Mulai dari TitleScreen.";
                ShowStars(0);
                return;
            }

            bool over = gm.Outcome != GameOutcome.Berjalan;
            ShowStars(gm.LastDayStars);

            titleText.text = $"Rekap Hari {gm.LastDayNumber}";
            bodyText.text =
                $"Pendapatan penjualan: Rp {gm.LastDayRevenue:N0}\n" +
                $"Poin: {gm.LastDayPoints} / target {gm.DailyTarget}\n" +
                (gm.LastDayBonus > 0 ? $"Bonus bintang 3: Rp {gm.LastDayBonus:N0}\n" : "") +
                $"Laba bersih (setelah belanja): Rp {gm.LastDayNet:N0}\n" +
                $"Hari gagal: {gm.FailedDays}/{gm.MaxFailedDays}\n" +
                $"Uang sekarang: Rp {gm.Money:N0}";

            if (over)
            {
                bodyText.text += $"\n\n== {OutcomeText(gm.Outcome)} ==";
                continueLabel.text = "Lanjut (penutup)";
            }
            else continueLabel.text = gm.CurrentSlot >= 0 ? "Tidur & simpan (hari berikutnya)" : "Tidur (hari berikutnya)";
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
        public static string FinalStats(GameManager gm)
        {
            var s = gm.Stats;
            var best = s.BestSeller();
            int dishesTotal = s.customersServed + s.wrongServes + s.burntDishes;
            string expRate = s.experimentsTried > 0
                ? $"{s.experimentsSucceeded}/{s.experimentsTried} ({100f * s.experimentsSucceeded / s.experimentsTried:0}%)" : "belum pernah mencoba";
            string cookRate = dishesTotal > 0 ? $"{100f * s.customersServed / dishesTotal:0}%" : "-";
            int days = gm.LastDayNumber > 0 ? gm.LastDayNumber : gm.Day;
            return
                $"Hari dimainkan: {days}\n" +
                $"Total pendapatan: <b>Rp {s.totalRevenue:N0}</b>\n" +
                $"Uang akhir: Rp {gm.Money:N0}  (target Rp {gm.FinalTarget:N0})\n" +
                $"Total bintang: <b>{s.totalStars}</b> dari {days * 3}\n" +
                $"Hidangan terlaris: <b>{best.name}</b>" + (best.count > 0 ? $" ({best.count} porsi)" : "") + "\n" +
                $"Keberhasilan eksperimen resep: {expRate}\n" +
                $"Hidangan berhasil disajikan: {cookRate}  (salah saji {s.wrongServes}, gosong {s.burntDishes})\n" +
                $"Pelanggan dilayani: {s.customersServed}, pergi: {s.customersLost}\n" +
                $"Bahan basi terbuang: {s.spoiledUnits} unit";
        }

        private static string OutcomeText(GameOutcome o)
        {
            switch (o)
            {
                case GameOutcome.Menang: return "MENANG! Food truck-mu sukses";
                case GameOutcome.Bangkrut: return "BANGKRUT";
                default: return "KALAH";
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
                    InfoPanel.Show(OutcomeText(gm.Outcome), FinalStats(gm), "Kembali ke Title", () =>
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
