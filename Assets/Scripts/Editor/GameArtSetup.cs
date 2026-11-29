using UnityEditor;
using UnityEngine;

namespace RollingKitchen.EditorTools
{
    /// <summary>
    /// Aset GameArt (Resources/GameArt) tempat semua gambar UI yang bisa diganti, dan menu untuk membuatnya.
    /// </summary>
    public static class GameArtSetup
    {
        public const string AssetPath = "Assets/Resources/GameArt.asset";

        [MenuItem("Rolling Kitchen/Gambar UI (Game Art)")]
        public static void OpenOrCreate()
        {
            Selection.activeObject = EnsureAsset();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        /// <summary>Buat Resources/GameArt.asset bila belum ada (semua slot gambar kosong).</summary>
        public static GameArt EnsureAsset()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(AssetPath);
            if (art != null) return art;
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            art = ScriptableObject.CreateInstance<GameArt>();
            AssetDatabase.CreateAsset(art, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Rolling Kitchen: {AssetPath} dibuat. Isi gambar tombol, panel, pelanggan, dan latar di sana.");
            return art;
        }
    }

    /// <summary>
    /// Gambar baru di dalam Assets/Art otomatis diimpor sebagai sprite pixel art
    /// (filter Point, tanpa kompresi dan mipmap) supaya tetap tajam saat diperbesar.
    /// Hanya saat pertama diimpor: pengaturan yang diubah sendiri sesudahnya tidak ditimpa.
    /// </summary>
    public class PixelArtImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") || !assetImporter.importSettingsMissing) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 25f; // sama dengan latar (ArtLayout)
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(s);
        }
    }

    /// <summary>
    /// Suara di Assets/Audio: musik dan suasana (BGM, SFX/Ambient) di-stream dari disk agar hemat memori;
    /// efek pendek dimuat langsung supaya tanpa jeda. Hanya saat pertama diimpor.
    /// </summary>
    public class AudioImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/") || !assetImporter.importSettingsMissing) return;
            AudioImportSettings.Apply((AudioImporter)assetImporter, assetPath);
        }
    }

    public static class AudioImportSettings
    {
        public static bool IsLong(string path) => path.Contains("/BGM/") || path.Contains("/Ambient/");

        public static void Apply(AudioImporter imp, string path)
        {
            var s = imp.defaultSampleSettings;
            if (IsLong(path))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            imp.defaultSampleSettings = s;
        }
    }

    /// <summary>Bangun ulang semua scene dari kode (dipakai juga dari baris perintah: -executeMethod).</summary>
    public static class BuildAllScenes
    {
        [MenuItem("Rolling Kitchen/Bangun Ulang Semua Scene")]
        public static void Run()
        {
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            GameArtSetup.EnsureAsset();
            UiPrefabBuilder.CreateMissing();
            if (!BuildGuard.ConfirmAll()) { Debug.Log("Rolling Kitchen: bangun ulang scene dibatalkan."); return; }
            BuildGuard.ConfirmedForAll = true;
            try
            {
                BuildTitleScene.Run();
                BuildPasarScene.Run();
                BuildRumahScene.Run();
                BuildFoodTruckScene.Run();
                BuildFoodTruckScene.RunRekap();
            }
            finally
            {
                BuildGuard.ConfirmedForAll = false;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Rolling Kitchen: semua scene dibangun ulang.");
        }
    }

    /// <summary>
    /// Membuat prefab panel UI di Assets/Resources/UI dari tata letak bawaan (UiPrefab.All).
    /// Prefab yang sudah ada tidak ditimpa, supaya hasil editan di Editor aman.
    /// </summary>
    public static class UiPrefabBuilder
    {
        public const string Folder = "Assets/Resources/UI";

        [MenuItem("Rolling Kitchen/Buat Prefab UI (yang belum ada)")]
        public static void CreateMissing() => Create(false);

        [MenuItem("Rolling Kitchen/Buat Ulang Prefab UI (timpa editan)")]
        public static void RecreateAll()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Buat ulang semua prefab UI?",
                    "Prefab di Assets/Resources/UI (jeda, Options, info, dialog, panduan, Toko Alat) diganti tata letak bawaan. " +
                    "Perubahan yang dibuat manual di prefab itu akan HILANG.", "Buat ulang", "Batal")) return;
            Create(true);
        }

        private static void Create(bool overwrite)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "UI");
            int made = 0;
            foreach (var (name, layout) in UiPrefab.All)
            {
                string path = $"{Folder}/{name}.prefab";
                if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
                var root = new GameObject(name);
                try
                {
                    layout(root.transform, root.AddComponent<UiRefs>());
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    made++;
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Rolling Kitchen: {made} prefab UI dibuat di {Folder}.");
        }
    }
}
