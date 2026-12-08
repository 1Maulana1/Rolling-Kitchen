using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace RollingKitchen.EditorTools
{
    /// <summary>
    /// Membuat font asset TMP dari Pixelify Sans, menjadikannya font default TMP, lalu memakai font itu
    /// di semua scene dan prefab game (menggantikan Press Start 2P / LiberationSans).
    /// Angka 0-9 diambil dari Press Start 2P (cadangan) karena angka 5 Pixelify Sans mirip huruf S.
    /// Aman dijalankan ulang: asset yang sudah ada dipakai lagi, skala diperbarui.
    /// </summary>
    public static class ApplyPixelFont
    {
        private const string TtfPath = "Assets/Fonts/PixelifySans/PixelifySans.ttf";
        internal const string AssetPath = "Assets/Fonts/PixelifySans/PixelifySans SDF.asset";
        private const string OldPixelPath = "Assets/Fonts/PressStart2P/PressStart2P SDF.asset";
        private const string LiberationPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private static readonly string[] Scenes =
        {
            "Assets/Scenes/TitleScreen.unity", "Assets/Scenes/Rumah.unity", "Assets/Scenes/Pasar.unity",
            "Assets/Scenes/FoodTruck.unity", "Assets/Scenes/Rekap.unity",
        };
        private static readonly string[] PrefabFolders = { "Assets/Prefabs", "Assets/Resources/UI" };

        // Pembesar semua teks yang memakai font ini, tanpa mengubah fontSize di scene/kode.
        // 1 = ukuran asli font. Naikkan bila teks masih terlalu kecil, lalu jalankan ulang menu.
        internal const float FaceScale = 1.3f;

        private const string Ascii =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~“”‘’…–—·×";

        [MenuItem("Rolling Kitchen/Terapkan Font Pixelify Sans")]
        public static void Apply()
        {
            var font = GetOrCreateFontAsset();
            if (font == null) return;
            SetDefaultFont(font);

            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", PrefabFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = Swap(root.GetComponentsInChildren<TMP_Text>(true), font);
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                changed += n;
            }

            // Scene dibuka tambahan (additive) supaya scene yang sedang dibuka tidak tertutup.
            // Scene yang sudah terbuka dan punya perubahan belum disimpan: hanya diubah, simpan sendiri (Ctrl+S).
            var unsaved = new List<string>();
            foreach (var path in Scenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                bool wasDirty = wasOpen && scene.isDirty;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                var texts = new List<TMP_Text>();
                foreach (var go in scene.GetRootGameObjects()) texts.AddRange(go.GetComponentsInChildren<TMP_Text>(true));
                int n = Swap(texts, font);
                changed += n;
                if (n > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (wasDirty) unsaved.Add(scene.name);
                    else EditorSceneManager.SaveScene(scene);
                }
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Rolling Kitchen: font Pixelify Sans diterapkan ke {changed} teks (skala {FaceScale}).");
            if (unsaved.Count > 0)
                Debug.LogWarning("Rolling Kitchen: scene ini sudah punya perubahan belum disimpan, font-nya diganti tapi belum disimpan: "
                                 + string.Join(", ", unsaved) + ". Simpan sendiri dengan Ctrl+S.");
        }

        private static TMP_FontAsset GetOrCreateFontAsset()
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (fa == null)
            {
                var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
                if (ttf == null)
                {
                    Debug.LogError($"Rolling Kitchen: file font tidak ditemukan di {TtfPath}.");
                    return null;
                }
                fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
                fa.name = "PixelifySans SDF";
                AssetDatabase.CreateAsset(fa, AssetPath);
                fa.material.name = fa.name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                fa.atlasTexture.name = fa.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            }

            // Isi semua huruf dulu (mode dinamis), lalu kunci (statis) supaya angka yang dibuang tidak ditambah lagi.
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.TryAddCharacters(Ascii, out _);

            var fallbacks = new List<TMP_FontAsset>();
            var digits = DigitFont();
            if (digits != null)
            {
                // Angka 5 Pixelify Sans mirip huruf S: semua angka diambil dari Press Start 2P (cadangan pertama).
                fa.characterTable.RemoveAll(c => c.unicode >= '0' && c.unicode <= '9');
                fallbacks.Add(digits);
            }
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            fa.ReadFontAssetDefinition();

            // Glyph yang tidak ada di kedua font (mis. ▲ ▼) diambil dari LiberationSans.
            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationPath);
            if (liberation != null) fallbacks.Add(liberation);
            fa.fallbackFontAssetTable = fallbacks;

            var so = new SerializedObject(fa);
            so.FindProperty("m_FaceInfo.m_Scale").floatValue = FaceScale;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        // Tinggi angka Press Start 2P (0,875 em) disamakan dengan tinggi angka Pixelify Sans (0,643 em x FaceScale).
        private const float DigitScale = 0.643f * FaceScale / 0.875f * 0.97f;

        /// <summary>Font asset Press Start 2P yang dipakai khusus untuk angka.</summary>
        private static TMP_FontAsset DigitFont()
        {
            var ps = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldPixelPath);
            if (ps == null) return null;
            ps.TryAddCharacters("0123456789", out _);
            // Angka Press Start 2P melayang 1/8 em di atas garis dasar (ruang ekor huruf): turunkan ke garis dasar
            // supaya sejajar dengan huruf Pixelify Sans.
            for (char ch = '0'; ch <= '9'; ch++)
            {
                if (!ps.characterLookupTable.TryGetValue(ch, out var c)) continue;
                var m = c.glyph.metrics;
                c.glyph.metrics = new UnityEngine.TextCore.GlyphMetrics(m.width, m.height, m.horizontalBearingX, m.height, m.horizontalAdvance);
            }
            var so = new SerializedObject(ps);
            so.FindProperty("m_FaceInfo.m_Scale").floatValue = DigitScale;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ps);
            return ps;
        }

        private static void SetDefaultFont(TMP_FontAsset font)
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings == null)
            {
                Debug.LogWarning("Rolling Kitchen: TMP Settings tidak ditemukan; font default tidak diubah.");
                return;
            }
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        // Ganti font lama (Press Start 2P, LiberationSans, atau kosong). Font lain yang sengaja dipilih dibiarkan.
        private static int Swap(IEnumerable<TMP_Text> texts, TMP_FontAsset font)
        {
            var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldPixelPath);
            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationPath);
            int n = 0;
            foreach (var t in texts)
            {
                if (t.font == font) continue;
                if (t.font != null && t.font != old && t.font != liberation) continue;
                t.font = font;
                t.fontSharedMaterial = font.material;
                EditorUtility.SetDirty(t);
                n++;
            }
            return n;
        }
    }
}
