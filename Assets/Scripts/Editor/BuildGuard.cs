using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RollingKitchen.EditorTools
{
    /// <summary>
    /// Pengaman builder scene: UI di scene boleh diedit tangan (Canvas + TextMeshPro biasa),
    /// jadi membangun ulang scene yang sudah ada isinya harus dikonfirmasi dulu.
    /// Mode batch (baris perintah) hanya menimpa bila ada argumen -rkTimpa.
    /// </summary>
    internal static class BuildGuard
    {
        /// <summary>Sudah dikonfirmasi sekali untuk semua scene (menu Bangun Ulang Semua Scene).</summary>
        internal static bool ConfirmedForAll;

        internal static bool Allow(string sceneLabel, bool alreadyBuilt)
        {
            if (!alreadyBuilt || ConfirmedForAll) return true;
            if (Application.isBatchMode)
            {
                bool ok = Environment.GetCommandLineArgs().Contains("-rkTimpa");
                if (!ok) Debug.Log($"Rolling Kitchen: {sceneLabel} sudah ada, tidak dibangun ulang (tambahkan -rkTimpa untuk menimpa).");
                return ok;
            }
            return EditorUtility.DisplayDialog($"Bangun ulang {sceneLabel}?",
                "Scene ini sudah berisi. Membangun ulang akan MENGHAPUS semua perubahan UI yang dibuat manual " +
                "(posisi, ukuran, warna, teks, gambar) dan menggantinya dengan tata letak bawaan.",
                "Bangun ulang", "Batal");
        }

        internal static bool ConfirmAll()
        {
            if (Application.isBatchMode) return Environment.GetCommandLineArgs().Contains("-rkTimpa");
            return EditorUtility.DisplayDialog("Bangun ulang semua scene?",
                "Semua scene (Title, Pasar, Rumah, Food Truck, Rekap) dibangun ulang dari kode. " +
                "Perubahan UI yang dibuat manual di scene-scene itu akan HILANG.",
                "Bangun ulang semua", "Batal");
        }
    }
}
