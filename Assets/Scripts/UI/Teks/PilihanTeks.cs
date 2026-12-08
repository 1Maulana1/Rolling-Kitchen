using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Kalimat yang diisi kode di kartu pilihan Siang-Sore (perkiraan dan tombol Eksperimen).
    /// Judul, penjelasan kartu, dan tombol lain ada langsung di objek teks prefab Resources/UI/ActivityChoice.
    /// </summary>
    public class PilihanTeks : MonoBehaviour
    {
        [Header("Kartu Operasional")]
        [TextArea(1, 3)] public string stokKosong = "<color=#E64D4D>Stok kosong: belum ada hidangan yang bisa dimasak.</color>";
        [Tooltip("{0} = perkiraan porsi, {1} = perkiraan pendapatan.")]
        [TextArea(2, 5)] public string perkiraanOperasional =
            "Bahan cukup untuk ±{0} porsi.\nPerkiraan pendapatan: <color=#8CE07A>Rp {1:N0}</color>\nBiaya: bahan dari stok (sudah dibeli).";

        [Header("Kartu Eksperimen")]
        [Tooltip("{0} = biaya terendah, {1} = biaya tertinggi.")]
        [TextArea(1, 3)] public string biayaKisaran = "Biaya: 2-3 bahan dari stok, sekitar Rp {0:N0}-{1:N0}.";
        [Tooltip("Dipakai bila stok kurang dari 2 jenis bahan.")]
        [TextArea(1, 3)] public string biayaUmum = "Biaya: 2-3 bahan dari stok.";
        [Tooltip("{0} = persen peluang berhasil.")]
        [TextArea(1, 3)] public string peluang = "Peluang berhasil bila kombinasinya tepat: <color=#FFD24D>{0}%</color>";
        [Tooltip("{0} = jumlah resep spesial yang belum terbuka.")]
        public string resepTerkunci = "Resep spesial belum terbuka: {0}";

        [Header("Tombol Eksperimen")]
        public string tombolPilih = "Pilih Eksperimen";
        [Tooltip("{0} = hari eksperimen mulai tersedia.")]
        public string mulaiHari = "Mulai hari {0}";
        public string tidakTersedia = "Tidak tersedia";
        public string semuaTerbuka = "Semua resep sudah terbuka";
        public string bahanKurang = "Bahan kurang (min. 2 jenis)";
    }
}
