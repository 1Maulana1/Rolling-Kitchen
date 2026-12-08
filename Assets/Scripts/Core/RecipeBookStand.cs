using System.Linq;
using System.Text;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Buku resep di ruang tamu: resep dasar lengkap, resep spesial terbuka, dan petunjuk samar yang belum.</summary>
    public class RecipeBookStand : Interactable
    {
        [SerializeField] private RecipeData[] recipes;

        [Header("Teks")]
        [SerializeField] private string teksPrompt = "E: Baca buku resep";
        [SerializeField] private string teksJudul = "Buku Resep";
        [Tooltip("Baris resep yang sudah diketahui. {0} = nama, {1} = tanda spesial (kolom bawah), {2} = harga, {3} = alat.")]
        [SerializeField, TextArea(1, 3)] private string teksResep = "<b>{0}</b>{1}  Rp {2}  [{3}]";
        [Tooltip("Ditempel setelah nama resep spesial yang sudah terbuka.")]
        [SerializeField] private string teksTandaSpesial = " <color=#FFD24D>(spesial)</color>";
        [Tooltip("Baris bahan di bawah nama resep. {0} = daftar bahan.")]
        [SerializeField] private string teksBahan = "   {0}";
        [Tooltip("Pemisah antar bahan.")]
        [SerializeField] private string teksPemisahBahan = " + ";
        [Tooltip("Bahan yang dibutuhkan lebih dari satu. {0} = jumlah, {1} = nama bahan.")]
        [SerializeField] private string teksBahanBanyak = "{0} {1}";
        [Tooltip("Resep spesial yang belum terbuka. {0} = jumlah bahan, {1} = salah satu bahan.")]
        [SerializeField, TextArea(1, 3)] private string teksRahasia =
            "<color=#999999><b>??? (resep spesial)</b>  {0} bahan, salah satunya {1}. Coba di Dapur.</color>";

        public override string GetPrompt() => teksPrompt;

        public override void Interact()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var list = recipes != null && recipes.Length > 0 ? recipes
                     : ItemDatabase.Instance != null ? ItemDatabase.Instance.recipes : new RecipeData[0];

            var sb = new StringBuilder();
            foreach (var r in list.Where(r => r != null).OrderBy(r => r.isSpecial).ThenBy(r => r.sellPrice))
            {
                bool known = !r.isSpecial || gm.Recipes.IsUnlocked(r);
                if (known)
                {
                    string items = r.ingredients == null ? "" : string.Join(teksPemisahBahan,
                        r.ingredients.Where(e => e.ingredient != null)
                                     .Select(e => e.amount > 1 ? Teks.F(teksBahanBanyak, e.amount, e.ingredient.displayName) : e.ingredient.displayName));
                    sb.AppendLine(Teks.F(teksResep, r.displayName, r.isSpecial ? teksTandaSpesial : "", r.sellPrice, r.tool));
                    sb.AppendLine(Teks.F(teksBahan, items));
                }
                else
                {
                    // Petunjuk samar: jumlah bahan dan satu bahan pertama.
                    int n = r.ingredients?.Count(e => e.ingredient != null) ?? 0;
                    var first = r.ingredients?.FirstOrDefault(e => e.ingredient != null).ingredient;
                    sb.AppendLine(Teks.F(teksRahasia, n, first ? first.displayName : "?"));
                }
            }
            InfoPanel.Show(teksJudul, sb.ToString());
        }
    }
}
