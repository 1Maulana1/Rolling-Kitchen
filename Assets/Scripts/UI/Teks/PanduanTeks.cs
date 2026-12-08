using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Kalimat petunjuk di atas layar (tutorial hari 1-2) dan peringatan bahan basi.
    /// Ada di objek akar prefab Resources/UI/SceneGuide; edit di sana.
    /// </summary>
    public class PanduanTeks : MonoBehaviour
    {
        [Header("Peringatan bahan basi (Rumah, pagi)")]
        [Tooltip("{0} = daftar bahan.")]
        [TextArea(1, 3)] public string basiPagiIni = "Basi dan dibuang pagi ini: {0}.";
        [Tooltip("{0} = daftar bahan.")]
        [TextArea(1, 3)] public string besokBasi = "Pakai hari ini, besok basi: {0}.";
        [Tooltip("Satu bahan di daftar. {0} = nama, {1} = jumlah.")]
        public string bahanDanJumlah = "{0} x{1}";

        [Header("Tutorial (hari 1-2)")]
        [TextArea(2, 4)] public string pasar =
            "Dekati lapak dan tekan E untuk belanja. Toko Alat ada di ruko kanan atas. Klik \"Selesai Belanja\" untuk pulang.";
        [TextArea(2, 4)] public string foodTruck =
            "Seret bahan ke alat > tekan huruf QTE > seret alat ke wadah > seret hidangan ke pelanggan. Kain ke alat kotor. (Klik juga bisa.)";
        [TextArea(2, 4)] public string rumahPagi =
            "Pagi: belanja bahan di Pasar lewat pintu KIRI. Papan target dan buku resep ada di ruang tamu.";
        [TextArea(2, 4)] public string rumahSiangSore =
            "Siang/Sore: servis ringan di Food Truck lewat pintu KANAN. Kompor di dapur untuk eksperimen resep spesial.";
        [TextArea(2, 4)] public string rumahMalam =
            "Malam: servis utama di Food Truck (pintu KANAN). Setelahnya hari ditutup dan disimpan.";
    }
}
