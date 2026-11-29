using System;
using TMPro;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Panel UI yang hidup lintas scene (jeda, Options, info, dialog, panduan, Toko Alat) dimuat dari prefab
    /// di Assets/Resources/UI/&lt;nama&gt;.prefab supaya bisa diedit di Editor (Canvas + TextMeshPro biasa).
    /// Prefabnya dibuat sekali lewat menu Rolling Kitchen &gt; Buat Prefab UI. Bila prefab belum ada,
    /// tata letak bawaan dibangun dari kode (fungsi Layout yang sama yang dipakai untuk membuat prefabnya).
    /// </summary>
    public static class UiPrefab
    {
        public const string ResourceFolder = "UI";

        /// <summary>Nama prefab + fungsi tata letak bawaannya (dipakai menu pembuat prefab).</summary>
        public static readonly (string name, Action<Transform, UiRefs> layout)[] All =
        {
            (PauseMenu.PrefabName, PauseMenu.Layout),
            (OptionsMenu.PrefabName, OptionsMenu.Layout),
            (InfoPanel.PrefabName, InfoPanel.Layout),
            (DialogueOverlay.PrefabName, DialogueOverlay.Layout),
            (SceneGuide.PrefabName, SceneGuide.Layout),
            (ToolShop.PrefabName, ToolShop.Layout),
            (ActivityChoice.PrefabName, ActivityChoice.Layout),
        };

        /// <summary>Buat UI dari prefab Resources/UI/name (atau dari layout bila prefab belum ada) di bawah parent.</summary>
        public static UiRefs Spawn(string name, Transform parent, Action<Transform, UiRefs> layout)
        {
            var prefab = Resources.Load<GameObject>($"{ResourceFolder}/{name}");
            GameObject go;
            if (prefab != null)
            {
                go = UnityEngine.Object.Instantiate(prefab, parent, false);
                go.name = name;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                layout(go.transform, go.AddComponent<UiRefs>());
            }
            var refs = go.GetComponent<UiRefs>();
            if (refs == null) refs = go.AddComponent<UiRefs>();

            // Skala teks dari Options juga berlaku untuk teks di prefab.
            if (Application.isPlaying)
                foreach (var t in go.GetComponentsInChildren<TMP_Text>(true)) GameSettings.ApplyTextScale(t);
            return refs;
        }
    }
}
