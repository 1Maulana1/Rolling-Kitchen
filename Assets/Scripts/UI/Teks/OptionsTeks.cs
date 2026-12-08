using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Label Options yang berisi angka (diisi kode). Di prefab Resources/UI/OptionsMenu.
    /// Judul, penjelasan, dan daftar kontrol ada langsung di objek teks prefab.
    /// </summary>
    public class OptionsTeks : MonoBehaviour
    {
        [Tooltip("{0} = volume musik (persen).")] public string musik = "Musik: {0}%";
        [Tooltip("{0} = volume efek (persen).")] public string efek = "Efek: {0}%";
        [Tooltip("{0} = lebar, {1} = tinggi.")] public string resolusi = "Resolusi: {0} x {1}";
        public string layarPenuhYa = "Layar penuh: Ya";
        public string layarPenuhTidak = "Layar penuh: Tidak";
        [Tooltip("{0} = nama ukuran (kolom di bawah).")] public string ukuranTeks = "Ukuran teks: {0}";
        [Tooltip("Urutan: kecil, normal, besar.")] public string[] namaUkuran = { "Kecil", "Normal", "Besar" };
    }
}
