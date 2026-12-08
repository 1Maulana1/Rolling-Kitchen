using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Penanda pada Image (tombol, panel, kotak item, bar, papan, label, ...). Saat aktif, gambarnya diganti
    /// dengan sprite dari GameArt sesuai perannya; bila slot GameArt kosong, tampilan bawaan (warna polos) dipakai.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UiSkinTarget : MonoBehaviour
    {
        public UiRole role;
        private bool applied;

        // Saat ditambahkan lewat UiSkin.Tag, perannya baru diisi sesudah AddComponent: Awake jangan menerapkan dulu.
        internal static bool skipAwake;

        private void Awake()
        {
            if (!skipAwake) Apply();
        }

        public void Apply()
        {
            if (applied) return;
            applied = true;
            UiSkin.Apply(GetComponent<Image>(), role);
        }
    }
}
