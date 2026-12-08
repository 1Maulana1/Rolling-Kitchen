using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Petunjuk samar resep spesial yang belum terbuka, diucapkan pelanggan (Food Truck) dan pedagang (Pasar).
    /// Hanya kalimat: tidak tercatat di buku resep, pemain harus mengingatnya sendiri.
    /// Nama hidangan disebut, tetapi bahannya diganti julukan samar (kolom Hint Phrase di aset bahan).
    /// Kalimatnya diedit di Inspector: Food Truck Controller (pelanggan) dan Market View (pedagang).
    /// </summary>
    public static class ExperimentHints
    {
        // Peluang pelanggan memberi petunjuk setelah pesanannya disajikan benar (maks 1 per servis).
        public const float CustomerChance = 0.25f;
        public const float RoyalChance = 0.5f;

        /// <summary>Tooltip untuk kolom kalimat petunjuk.</summary>
        public const string LinesTip = "Satu dipilih acak. {dish} = nama hidangan, {item} = julukan bahan (Hint Phrase di aset bahan).";

        /// <summary>Julukan bila bahan belum punya Hint Phrase. Urutan: Sayur, Daging, Ikan, Lainnya.</summary>
        public static readonly string[] DefaultCategoryPhrases =
            { "sesuatu dari kebun", "daging pilihan", "hasil tangkapan nelayan", "sesuatu dari dapur nenek" };

        // Hari terakhir tiap pedagang (kategori) memberi petunjuk: sekali per lapak per hari.
        private static readonly Dictionary<IngredientCategory, int> vendorHintDay = new Dictionary<IngredientCategory, int>();

        /// <summary>Resep spesial yang belum terbuka.</summary>
        public static List<RecipeData> LockedSpecials(GameManager gm)
        {
            var db = ItemDatabase.Instance;
            if (gm == null || db == null || db.recipes == null) return new List<RecipeData>();
            return db.recipes.Where(r => r != null && r.isSpecial && !gm.Recipes.IsUnlocked(r) && r.ingredients != null).ToList();
        }

        /// <summary>
        /// Petunjuk dari pelanggan setelah disajikan benar, atau null bila tidak kali ini.
        /// Royal lebih sering memberi petunjuk.
        /// </summary>
        public static string TryCustomerHint(GameManager gm, CustomerType type, string[] lines)
        {
            if (lines == null || lines.Length == 0) return null;
            float chance = type == CustomerType.Royal ? RoyalChance : CustomerChance;
            if (Random.value > chance) return null;

            var pairs = Candidates(LockedSpecials(gm), null);
            if (pairs.Count == 0) return null;
            var (recipe, item) = pairs[Random.Range(0, pairs.Count)];
            return Fill(lines[Random.Range(0, lines.Length)], recipe, item);
        }

        /// <summary>
        /// Petunjuk dari pedagang kategori ini setelah pembelian pertamanya hari ini, atau null bila
        /// sudah memberi hari ini / tidak ada resep spesial terkunci yang memakai dagangannya.
        /// </summary>
        public static string TryVendorHint(GameManager gm, IngredientCategory category, string[] lines)
        {
            if (gm == null || lines == null || lines.Length == 0) return null;
            if (vendorHintDay.TryGetValue(category, out int d) && d == gm.Day) return null;

            var pairs = Candidates(LockedSpecials(gm), category);
            if (pairs.Count == 0) return null;
            vendorHintDay[category] = gm.Day;

            // Deterministik per hari supaya pedagang tidak "berganti cerita" bila panel dibuka ulang.
            var rng = new System.Random(gm.Day * 7717 + (int)category * 131);
            var (recipe, item) = pairs[rng.Next(pairs.Count)];
            return Fill(lines[rng.Next(lines.Length)], recipe, item);
        }

        /// <summary>Lupakan petunjuk pedagang yang sudah diberikan (permainan baru / muat slot).</summary>
        public static void ResetVendorHints() => vendorHintDay.Clear();

        // Semua pasangan (resep, bahan) yang bisa dibocorkan; bila category diisi, hanya bahan kategori itu.
        private static List<(RecipeData, IngredientData)> Candidates(List<RecipeData> recipes, IngredientCategory? category)
        {
            var list = new List<(RecipeData, IngredientData)>();
            foreach (var r in recipes)
                foreach (var e in r.ingredients)
                    if (e.ingredient != null && (category == null || e.ingredient.category == category))
                        list.Add((r, e.ingredient));
            return list;
        }

        private static string Fill(string template, RecipeData recipe, IngredientData item) =>
            "“" + (template ?? "").Replace("{dish}", DishName(recipe)).Replace("{item}", Phrase(item)) + "”";

        // "Nasi Goreng Spesial" -> "nasi goreng": nama hidangan tanpa kata "Spesial".
        private static string DishName(RecipeData r)
        {
            string n = r.displayName ?? "";
            int i = n.IndexOf(" Spesial", System.StringComparison.OrdinalIgnoreCase);
            return (i > 0 ? n.Substring(0, i) : n).ToLowerInvariant();
        }

        private static string Phrase(IngredientData item) =>
            !string.IsNullOrEmpty(item.hintPhrase) ? item.hintPhrase : DefaultCategoryPhrases[(int)item.category];
    }
}
