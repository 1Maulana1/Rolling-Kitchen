using TMPro;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Satu lapak slot di Pasar. Kategorinya tetap (Market.CategoryForZone); yang berganti tiap hari
    /// hanya jenis bahan, stok, dan harganya. Gambar dagangan di meja dan papan nama mengikuti kategori.
    /// </summary>
    public class PasarZone : MonoBehaviour
    {
        [SerializeField] private int zoneIndex;
        [SerializeField] private TMP_Text label;
        [Tooltip("Gambar dagangan di meja lapak.")]
        [SerializeField] private SpriteRenderer goodsRenderer;
        [Tooltip("Urutan sama dengan IngredientCategory: Sayur, Daging, Ikan, Lainnya.")]
        [SerializeField] private Sprite[] goodsByCategory = new Sprite[4];

        [Header("Teks")]
        [Tooltip("Nama kategori di papan lapak. Urutan: Sayur, Daging, Ikan, Lainnya.")]
        [SerializeField] private string[] namaKategori = { "Sayur", "Daging", "Ikan", "Bumbu" };
        [Tooltip("Nama pedagang. {0} = nama kategori. Hasilnya juga dipakai mencari potret (kolom Speaker di GameArt), " +
                 "jadi bila diubah, ubah juga Speaker potretnya.")]
        [SerializeField] private string teksNamaPedagang = "Pedagang {0}";

        public IngredientCategory Category => Market.CategoryForZone(zoneIndex);

        public string Title => Teks.F(teksNamaPedagang, CategoryLabel(Category));

        /// <summary>Nama kategori untuk pemain (Lainnya dijual sebagai bumbu & bahan pokok).</summary>
        public string CategoryLabel(IngredientCategory c)
        {
            int i = (int)c;
            return namaKategori != null && i < namaKategori.Length && !string.IsNullOrEmpty(namaKategori[i])
                ? namaKategori[i] : c.ToString();
        }

        private void OnEnable() => Refresh();

        private void Refresh()
        {
            var cat = Category;
            if (label) label.text = CategoryLabel(cat);
            int i = (int)cat;
            if (goodsRenderer && goodsByCategory != null && i < goodsByCategory.Length)
                goodsRenderer.sprite = goodsByCategory[i];
        }
    }
}
