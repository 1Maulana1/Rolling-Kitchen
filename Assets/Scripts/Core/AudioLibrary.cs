using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Efek suara yang dipakai game. Tiap efek boleh punya beberapa variasi (dipilih acak).</summary>
    public enum Sfx
    {
        Klik, Hover, Angkat, BukaTutupMenu, Notifikasi, StokHabis,
        UangMasuk, UangKeluar, HasilPesanan,
        PelangganSenang, PelangganMarah, HidanganJadi,
        TombolBenar, TombolSalah, ComboNaik, ComboPutus, SkillAktif,
        Tuang, PanciBerdenting, Aduk,
        EksperimenMenunggu, EksperimenBerhasil, EksperimenGagal,
    }

    /// <summary>
    /// Semua klip suara game di satu aset (Resources/AudioLibrary), seperti GameArt untuk gambar.
    /// Ganti suara cukup dengan menukar klip di Inspector atau menimpa file WAV/OGG-nya.
    /// Daftar yang kosong = tanpa suara (game tetap jalan).
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Musik (BGM), dipilih acak bila lebih dari satu")]
        public AudioClip[] titleScreen;
        public AudioClip[] pagi;
        public AudioClip[] siangSore;
        [Tooltip("Food Truck saat Siang-Sore.")]
        public AudioClip[] servisSiang;
        [Tooltip("Food Truck saat Malam: lapisan 1 selalu bunyi, lapisan 2 dan 3 masuk saat makin ramai/combo.")]
        public AudioClip malamLayer1, malamLayer2, malamLayer3;
        public AudioClip[] eksperimenDapur;
        public AudioClip[] rekapHarian;
        public AudioClip[] menang;
        public AudioClip[] kalah;

        [Header("Suasana (diputar berulang di bawah musik)")]
        public AudioClip[] suaraPasar;
        public AudioClip[] mesinFoodTruck;
        public AudioClip[] jangkrikMalam;

        [Header("Memasak (berulang selama alat memasak)")]
        public AudioClip[] menggoreng;
        public AudioClip[] rebus;
        public AudioClip[] potong;

        [Header("Efek suara")]
        public AudioClip[] klik;
        [Tooltip("Kursor masuk ke tombol atau kotak item yang bisa ditekan.")]
        public AudioClip[] hover;
        [Tooltip("Item mulai diseret (bahan, hidangan, kain, alat).")]
        public AudioClip[] angkat;
        public AudioClip[] bukaTutupMenu;
        public AudioClip[] notifikasi;
        public AudioClip[] stokHabis;
        public AudioClip[] uangMasuk;
        public AudioClip[] uangKeluar;
        public AudioClip[] hasilPesanan;
        public AudioClip[] pelangganSenang;
        public AudioClip[] pelangganMarah;
        public AudioClip[] hidanganJadi;
        public AudioClip[] tombolBenar;
        public AudioClip[] tombolSalah;
        public AudioClip[] comboNaik;
        public AudioClip[] comboPutus;
        public AudioClip[] skillAktif;
        public AudioClip[] tuang;
        public AudioClip[] panciBerdenting;
        public AudioClip[] aduk;
        public AudioClip[] eksperimenMenunggu;
        public AudioClip[] eksperimenBerhasil;
        public AudioClip[] eksperimenGagal;

        private static AudioLibrary cached;
        private static bool loaded;

        /// <summary>Aset Resources/AudioLibrary, atau null bila belum dibuat.</summary>
        public static AudioLibrary Instance
        {
            get
            {
                if (!loaded) { cached = Resources.Load<AudioLibrary>("AudioLibrary"); loaded = true; }
                return cached;
            }
        }

        public AudioClip[] Clips(Sfx s)
        {
            switch (s)
            {
                case Sfx.Klik: return klik;
                case Sfx.Hover: return hover;
                case Sfx.Angkat: return angkat;
                case Sfx.BukaTutupMenu: return bukaTutupMenu;
                case Sfx.Notifikasi: return notifikasi;
                case Sfx.StokHabis: return stokHabis;
                case Sfx.UangMasuk: return uangMasuk;
                case Sfx.UangKeluar: return uangKeluar;
                case Sfx.HasilPesanan: return hasilPesanan;
                case Sfx.PelangganSenang: return pelangganSenang;
                case Sfx.PelangganMarah: return pelangganMarah;
                case Sfx.HidanganJadi: return hidanganJadi;
                case Sfx.TombolBenar: return tombolBenar;
                case Sfx.TombolSalah: return tombolSalah;
                case Sfx.ComboNaik: return comboNaik;
                case Sfx.ComboPutus: return comboPutus;
                case Sfx.SkillAktif: return skillAktif;
                case Sfx.Tuang: return tuang;
                case Sfx.PanciBerdenting: return panciBerdenting;
                case Sfx.Aduk: return aduk;
                case Sfx.EksperimenMenunggu: return eksperimenMenunggu;
                case Sfx.EksperimenBerhasil: return eksperimenBerhasil;
                default: return eksperimenGagal;
            }
        }

        /// <summary>Klip acak dari daftar (null bila kosong).</summary>
        public static AudioClip Pick(AudioClip[] list)
        {
            if (list == null || list.Length == 0) return null;
            int n = 0;
            foreach (var c in list) if (c != null) n++;
            if (n == 0) return null;
            int k = Random.Range(0, n);
            foreach (var c in list)
            {
                if (c == null) continue;
                if (k-- == 0) return c;
            }
            return null;
        }
    }
}
