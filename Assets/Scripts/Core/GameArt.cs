using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Semua gambar yang bisa diganti tanpa mengubah kode atau scene: tombol, panel, kotak item,
    /// pelanggan, potret, ikon Toko Alat, latar Rekap, bintang, dan layar Eksperimen Dapur. Ada satu aset di Resources/GameArt.
    /// Slot yang kosong memakai tampilan bawaan (kotak warna), jadi game tetap jalan tanpa gambar.
    /// Ikon bahan dan masakan tidak di sini: isi kolom Icon di tiap aset bahan/resep (Assets/Data).
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen/Game Art", fileName = "GameArt")]
    public class GameArt : ScriptableObject
    {
        [Header("Tombol dan panel")]
        [Tooltip("Gambar tombol. Atur Border di Sprite Editor agar tepinya tidak melar (9-slice).")]
        public Sprite button;
        [Tooltip("Opsional: gambar tombol saat ditekan.")]
        public Sprite buttonPressed;
        [Tooltip("Centang bila gambar tombol netral (putih/abu): warnanya diganti sesuai fungsi tombol (hijau, merah, biru).")]
        public bool tintButtons = true;
        [Tooltip("Gambar panel/jendela (pedagang, jeda, Options, ringkasan, Rekap).")]
        public Sprite panel;
        [Tooltip("Centang bila gambar panel netral dan ingin diwarnai seperti panel bawaan.")]
        public bool tintPanels;
        [Tooltip("Gambar kotak item (rak bahan, wadah, bar stok, baris pedagang, slot simpan).")]
        public Sprite slot;

        [Header("Pelanggan Food Truck (seluruh badan, sekitar 48 x 96 piksel, kaki di bawah)")]
        [Tooltip("Tipe Sabar. Boleh lebih dari satu gambar: dipilih acak.")]
        public Sprite[] customerSabar;
        [Tooltip("Tipe Terburu-buru. Boleh lebih dari satu gambar: dipilih acak.")]
        public Sprite[] customerTerburuBuru;
        [Tooltip("Tipe Royal. Boleh lebih dari satu gambar: dipilih acak.")]
        public Sprite[] customerRoyal;
        [Tooltip("Tipe Pemilih. Boleh lebih dari satu gambar: dipilih acak.")]
        public Sprite[] customerPemilih;
        [Tooltip("Cadangan untuk tipe yang daftarnya kosong (dipilih acak).")]
        public Sprite[] customers;

        /// <summary>Gambar acak untuk tipe pelanggan ini; bila daftar tipenya kosong, dari daftar cadangan; null bila semua kosong.</summary>
        public Sprite PickCustomer(CustomerType type)
        {
            Sprite[] list;
            switch (type)
            {
                case CustomerType.Sabar: list = customerSabar; break;
                case CustomerType.TerburuBuru: list = customerTerburuBuru; break;
                case CustomerType.Royal: list = customerRoyal; break;
                default: list = customerPemilih; break;
            }
            return Pick(list) ?? Pick(customers);
        }

        [Header("Potret (dialog, panel pedagang, Toko Alat), sekitar 48 x 48 piksel")]
        [Tooltip("Satu gambar per pembicara. Nama harus sama dengan yang tampil di game: Kamu, Ibu, " +
                 "Pedagang Sayur, Pedagang Daging, Pedagang Ikan, Pedagang Bumbu, Pemilik Toko Alat.")]
        public Portrait[] portraits;

        [System.Serializable]
        public class Portrait
        {
            public string speaker;
            public Sprite sprite;
        }

        /// <summary>Potret untuk nama pembicara ini (huruf besar/kecil diabaikan), atau null.</summary>
        public Sprite PortraitFor(string speaker)
        {
            if (portraits == null || string.IsNullOrEmpty(speaker)) return null;
            foreach (var p in portraits)
                if (p != null && p.sprite != null && string.Equals(p.speaker, speaker, System.StringComparison.OrdinalIgnoreCase))
                    return p.sprite;
            return null;
        }

        [Header("Toko Alat (ikon sekitar 28 x 28 piksel)")]
        [Tooltip("Urutan sama dengan jenis alat: Penggorengan, Panci, Talenan.")]
        public Sprite[] toolIcons = new Sprite[3];
        public Sprite truckIcon;

        /// <summary>Ikon alat ini, atau null.</summary>
        public Sprite ToolIcon(ToolType t)
        {
            int i = (int)t;
            return toolIcons != null && i < toolIcons.Length ? toolIcons[i] : null;
        }

        [Header("Food Truck: QTE (tombol + slider)")]
        [Tooltip("Tombol keyboard QTE; hurufnya (Q/W/E/R) ditulis di atasnya. Sekitar 16 x 16.")]
        public Sprite qteKey;
        [Tooltip("Lintasan slider QTE (9-slice). Sekitar 16 x 8.")]
        public Sprite qteTrack;
        [Tooltip("Zona \"pas\" di slider: tekan saat penanda di sini = masak lebih cepat (9-slice).")]
        public Sprite qteZone;
        [Tooltip("Penanda yang bergerak di slider. Sekitar 5 x 12.")]
        public Sprite qteMarker;

        [Header("Food Truck: bar, papan, label")]
        [Tooltip("Bingkai bar (kesabaran pelanggan, progres masak, bar poin HUD). 9-slice, tepi 1 piksel.")]
        public Sprite barFrame;
        [Tooltip("Isi bar. Gambar netral (putih/abu): warnanya diatur kode (hijau, kuning, merah).")]
        public Sprite barFill;
        [Tooltip("Sorotan alat yang sedang dipilih (bingkai, tengahnya transparan). 9-slice.")]
        public Sprite toolHighlight;
        [Tooltip("Kertas tiket pesanan di kanan atas. 9-slice.")]
        public Sprite ticket;
        [Tooltip("Papan nama + pesanan di atas kepala pelanggan. 9-slice.")]
        public Sprite nameplate;
        [Tooltip("Pita label gelap: status alat, keterangan Kain, pesan, angka jumlah di kotak bahan. 9-slice.")]
        public Sprite labelStrip;
        [Tooltip("Kotak nama saat ikon disorot dan tulisan saat menyeret. 9-slice.")]
        public Sprite tooltip;

        [Header("HUD")]
        [Tooltip("Papan di belakang hari/fase (kiri atas) dan uang (kanan atas). 9-slice.")]
        public Sprite hudPlate;
        [Tooltip("Kotak stok bahan di bar stok. Gambar agak terang: kode mewarnainya oranye bila bahan basi besok. 9-slice.")]
        public Sprite stockChip;
        [Tooltip("Penanda bintang di bar poin: sudah tercapai. Sekitar 8 x 8.")]
        public Sprite hudStarOn;
        [Tooltip("Penanda bintang di bar poin: belum tercapai.")]
        public Sprite hudStarOff;

        [Header("Rekap")]
        [Tooltip("Latar layar Rekap harian (480 x 270 piksel, sama dengan latar lain).")]
        public Sprite rekapBackground;
        public Sprite starFull;
        public Sprite starEmpty;

        [Header("Eksperimen Dapur")]
        [Tooltip("Latar layar Eksperimen Dapur (480 x 270 piksel).")]
        public Sprite experimentBackground;
        [Tooltip("Gambar wajan/panci tempat bahan dicampur, di tengah layar.")]
        public Sprite experimentPot;

        [Header("Skala")]
        [Tooltip("1 piksel gambar = sekian satuan UI. Latar 480 x 270 di layar 1920 x 1080 berarti 4.")]
        [Min(1f)] public float uiPixelScale = 4f;

        private static GameArt cached;
        private static bool loaded;

        /// <summary>Aset Resources/GameArt, atau null bila belum dibuat.</summary>
        public static GameArt Instance
        {
            get
            {
                if (!loaded)
                {
                    cached = Resources.Load<GameArt>("GameArt");
                    loaded = true;
                }
                return cached;
            }
        }

        /// <summary>Sprite acak dari daftar (null bila kosong).</summary>
        public static Sprite Pick(Sprite[] list)
        {
            if (list == null || list.Length == 0) return null;
            int n = 0;
            foreach (var s in list) if (s != null) n++;
            if (n == 0) return null;
            int k = Random.Range(0, n);
            foreach (var s in list)
            {
                if (s == null) continue;
                if (k-- == 0) return s;
            }
            return null;
        }
    }
}
