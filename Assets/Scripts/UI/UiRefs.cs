using System;
using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Daftar objek penting di sebuah prefab UI, dicari lewat kunci (bukan nama GameObject).
    /// Objek di prefab boleh dipindah, diganti nama, diubah warna/ukuran/font di Editor;
    /// asal tidak dihapus, kodenya tetap menemukannya.
    /// </summary>
    public class UiRefs : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            public UnityEngine.Object value;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public void Set(string key, UnityEngine.Object value)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].key == key) { entries[i] = new Entry { key = key, value = value }; return; }
            entries.Add(new Entry { key = key, value = value });
        }

        /// <summary>Objek dengan kunci ini (komponen diambil dari GameObject-nya bila perlu), atau null.</summary>
        public T Get<T>(string key) where T : UnityEngine.Object
        {
            foreach (var e in entries)
            {
                if (e.key != key || e.value == null) continue;
                if (e.value is T t) return t;
                var go = e.value is Component c ? c.gameObject : e.value as GameObject;
                if (go == null) return null;
                if (typeof(T) == typeof(GameObject)) return go as T;
                if (typeof(Component).IsAssignableFrom(typeof(T))) return go.GetComponent(typeof(T)) as T;
            }
            Debug.LogWarning($"UiRefs '{name}': kunci '{key}' tidak ada atau objeknya terhapus.", this);
            return null;
        }

        /// <summary>
        /// Komponen teks (kolom kalimat yang bisa diedit) di objek akar prefab ini. Bila prefab lama belum punya,
        /// komponen dibuat dengan teks bawaan.
        /// </summary>
        public T Texts<T>() where T : Component
        {
            var t = GetComponent<T>();
            return t != null ? t : gameObject.AddComponent<T>();
        }
    }
}
