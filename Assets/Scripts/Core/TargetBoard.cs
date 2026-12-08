using System.Text;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Papan target di dinding Rumah: target hari ini, ambang bintang, target akhir, hari gagal.</summary>
    public class TargetBoard : Interactable
    {
        [Header("Teks")]
        [SerializeField] private string teksPrompt = "E: Lihat papan target";
        [SerializeField] private string teksJudul = "Papan Target";
        [Tooltip("{0} = hari ini, {1} = jumlah hari.")]
        [SerializeField] private string teksHari = "<b>Hari {0} dari {1}</b>";
        [Tooltip("{0} = target poin hari ini.")]
        [SerializeField] private string teksTargetPoin = "Target poin hari ini: <b>{0}</b>";
        [Tooltip("{0} = nomor bintang (1-3), {1} = poin yang dibutuhkan.")]
        [SerializeField] private string teksBintang = "   Bintang {0}: {1} poin";
        [Tooltip("Ditempel setelah baris Bintang 3.")]
        [SerializeField] private string teksBonusBintang3 = "  (bonus 10% pendapatan)";
        [Tooltip("{0} = poin hari ini sejauh ini.")]
        [SerializeField] private string teksPoinSejauhIni = "Poin sejauh ini: {0}";
        [SerializeField, TextArea(1, 3)] private string teksPenjelasanPoin = "Poin = pendapatan penjualan hari ini (termasuk tip).";
        [Tooltip("{0} = hari terakhir, {1} = target uang akhir, {2} = uang sekarang.")]
        [SerializeField, TextArea(1, 3)] private string teksTargetAkhir = "Target akhir (hari {0}): <b>Rp {1:N0}</b>   Uangmu: Rp {2:N0}";
        [Tooltip("{0} = hari gagal sejauh ini, {1} = batas hari gagal.")]
        [SerializeField] private string teksHariGagal = "Hari gagal (0 bintang): {0} / maks {1}";

        public override string GetPrompt() => teksPrompt;

        public override void Interact()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var sb = new StringBuilder();
            sb.AppendLine(Teks.F(teksHari, gm.Day, gm.TotalDays));
            sb.AppendLine();
            sb.AppendLine(Teks.F(teksTargetPoin, gm.DailyTarget));
            for (int i = 0; i < 3; i++)
                sb.AppendLine(Teks.F(teksBintang, i + 1, Mathf.CeilToInt(gm.DailyTarget * gm.StarThreshold(i))) +
                              (i == 2 ? teksBonusBintang3 : ""));
            sb.AppendLine(Teks.F(teksPoinSejauhIni, gm.TodayPoints));
            sb.AppendLine(teksPenjelasanPoin);
            sb.AppendLine();
            sb.AppendLine(Teks.F(teksTargetAkhir, gm.TotalDays, gm.FinalTarget, gm.Money));
            sb.AppendLine(Teks.F(teksHariGagal, gm.FailedDays, gm.MaxFailedDays));
            InfoPanel.Show(teksJudul, sb.ToString());
        }
    }
}
