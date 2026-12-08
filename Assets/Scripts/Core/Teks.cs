using System;
using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Pembantu teks yang bisa diedit di Inspector. Kolom teks boleh berisi {0}, {1}, ... untuk angka/nama
    /// yang berubah saat main. Bila formatnya rusak (mis. kurung kurawal tidak berpasangan), teks ditampilkan
    /// apa adanya dan Console memberi peringatan, jadi game tidak error.
    /// </summary>
    public static class Teks
    {
        /// <summary>Isi kolom dengan nilai {0}, {1}, ... Aman bila formatnya rusak.</summary>
        public static string F(string template, params object[] args)
        {
            if (string.IsNullOrEmpty(template)) return "";
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch (FormatException)
            {
                Debug.LogWarning($"[Teks] Format rusak (cek kurung kurawal {{ }}): \"{template}\"");
                return template;
            }
        }
    }
}
