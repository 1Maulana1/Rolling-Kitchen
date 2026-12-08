using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Teks bawaan panel info (papan target, buku resep, ringkasan akhir). Di prefab Resources/UI/InfoPanel.</summary>
    public class InfoTeks : MonoBehaviour
    {
        [Tooltip("Tulisan tombol bila pemanggil tidak memberi tulisan sendiri.")]
        public string tombolTutup = "Tutup (Esc)";
    }
}
