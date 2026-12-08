using System;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Pemandangan yang berganti mengikuti jam (pagi, siang, sore, malam). Di zona transisi, gambar waktu
    /// sebelumnya memudar ke gambar waktu berikutnya. Dipakai di jendela Food Truck; jamnya diisi
    /// FoodTruckController selama servis. Ubah "Jam" di Inspector untuk melihat hasilnya tanpa main.
    /// </summary>
    [ExecuteAlways]
    public class LatarWaktu : MonoBehaviour
    {
        [Serializable]
        public class Waktu
        {
            public string nama;
            [Tooltip("Jam mulai (0-24). Zona transisi dimulai di jam ini: gambar waktu sebelumnya memudar ke gambar ini.")]
            [Range(0f, 24f)] public float jamMulai;
            [Tooltip("Gambar untuk waktu ini. Kosong = gambar di belakangnya (latar asli scene) yang terlihat.")]
            public Sprite gambar;
        }

        [Tooltip("Urutkan dari jam paling awal. Waktu terakhir berlanjut sampai waktu pertama keesokan harinya.")]
        public Waktu[] daftar =
        {
            new Waktu { nama = "Pagi", jamMulai = 5f },
            new Waktu { nama = "Siang", jamMulai = 10f },
            new Waktu { nama = "Sore", jamMulai = 15f },
            new Waktu { nama = "Malam", jamMulai = 18f },
        };

        [Tooltip("Lama zona transisi (jam). 0 = langsung berganti tanpa memudar.")]
        [Min(0f)] public float zonaTransisi = 1.5f;

        [Tooltip("Jam sekarang. Saat main diisi Food Truck; ubah di sini untuk mencoba tampilan tiap jam.")]
        [Range(0f, 24f)] public float jam = 12f;

        [SerializeField] private Image bawah;
        [SerializeField] private Image atas;

        private float appliedJam = -1f;

        /// <summary>Jam sekarang (0-24, lebih dari 24 berputar ke hari berikutnya).</summary>
        public float Jam
        {
            get => jam;
            set { jam = Mathf.Repeat(value, 24f); Terapkan(); }
        }

        /// <summary>Nama waktu yang sedang tampil penuh atau sedang dituju (mis. "Sore").</summary>
        public string NamaSekarang => daftar != null && daftar.Length > 0 ? daftar[IndexAt(jam)].nama : "";

        private void OnEnable() => Terapkan();

        // Perubahan di Inspector diterapkan di Update (mengubah Image di dalam OnValidate memicu peringatan Unity).
        private void OnValidate() => appliedJam = -1f;

        private void Update()
        {
            if (!Mathf.Approximately(appliedJam, jam)) Terapkan();
        }

        /// <summary>Buat dua lapisan gambar (bawah dan atas) bila belum ada. Dipakai builder dan Editor.</summary>
        public void BuatLapisan()
        {
            if (bawah == null) bawah = Lapisan("Gambar Bawah");
            if (atas == null) atas = Lapisan("Gambar Atas");
            atas.transform.SetAsLastSibling();
        }

        private Image Lapisan(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        // Indeks waktu terakhir yang jamMulai-nya sudah lewat; sebelum waktu pertama = waktu terakhir (kemarin).
        private int IndexAt(float hour)
        {
            int idx = daftar.Length - 1;
            for (int i = 0; i < daftar.Length; i++)
                if (daftar[i] != null && daftar[i].jamMulai <= hour) idx = i;
            return idx;
        }

        /// <summary>Pasang gambar dan tingkat pudar sesuai jam sekarang.</summary>
        public void Terapkan()
        {
            appliedJam = jam;
            if (bawah == null || atas == null || daftar == null || daftar.Length == 0) return;

            int now = IndexAt(jam);
            int prev = (now - 1 + daftar.Length) % daftar.Length;

            // Berapa jam sejak waktu ini mulai (berputar melewati tengah malam).
            float sejak = jam - daftar[now].jamMulai;
            if (sejak < 0f) sejak += 24f;
            float t = zonaTransisi <= 0f ? 1f : Mathf.Clamp01(sejak / zonaTransisi);

            Sprite lama = daftar[prev] != null ? daftar[prev].gambar : null;
            Sprite baru = daftar[now] != null ? daftar[now].gambar : null;
            if (baru != null)
            {
                // Gambar baru muncul perlahan di atas gambar lama (atau di atas latar asli bila lama kosong).
                Set(bawah, lama, t < 1f ? 1f : 0f);
                Set(atas, baru, t);
            }
            else
            {
                // Waktu baru tanpa gambar = latar asli: gambar lama yang memudar hilang.
                Set(bawah, lama, 1f - t);
                Set(atas, null, 0f);
            }
        }

        private static void Set(Image img, Sprite sprite, float alpha)
        {
            img.sprite = sprite;
            img.enabled = sprite != null && alpha > 0.001f;
            var c = img.color;
            c.a = alpha;
            img.color = c;
        }
    }
}
