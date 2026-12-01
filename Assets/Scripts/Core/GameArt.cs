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
