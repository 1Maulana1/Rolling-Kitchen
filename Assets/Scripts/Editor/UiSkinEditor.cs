using UnityEditor;
using UnityEngine;

namespace RollingKitchen.EditorTools
{
    /// <summary>Alat bantu builder untuk penanda gambar UI (UiSkinTarget) pada prefab yang sudah ada.</summary>
    internal static class UiSkinEditor
    {
        /// <summary>
        /// Pastikan objek di prefab (akar, atau anak di childPath) punya UiSkinTarget dengan peran ini.
        /// Prefab lama yang dibuat sebelum ada penanda ikut diperbarui.
        /// </summary>
        public static void EnsurePrefabTag(string prefabPath, UiRole role, string childPath = null)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var t = string.IsNullOrEmpty(childPath) ? root.transform : root.transform.Find(childPath);
                if (t == null) return;
                var tag = t.GetComponent<UiSkinTarget>();
                if (tag != null && tag.role == role) return;
                UiSkin.Tag(t.gameObject, role);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
