using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Tulisan menu jeda yang berubah (tombol keluar, catatan slot). Di prefab Resources/UI/PauseMenu.
    /// Judul dan tombol lain ada langsung di objek teks prefab.
    /// </summary>
    public class JedaTeks : MonoBehaviour
    {
        [Tooltip("Main dari slot simpan.")] public string simpanDanKeluar = "Simpan & Keluar ke Title";
        [Tooltip("Main dari scene langsung (tanpa slot).")] public string keluar = "Keluar ke Title";
        [Tooltip("{0} = nomor slot.")] public string slot = "Slot {0}";
        [Tooltip("Main dari scene langsung (tanpa slot).")] public string modeUji = "Mode uji: progres tidak disimpan.";
    }
}
