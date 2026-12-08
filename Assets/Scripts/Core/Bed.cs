using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Kasur di Rumah: simpan permainan ke slot aktif kapan saja.</summary>
    public class Bed : Interactable
    {
        [Header("Teks")]
        [Tooltip("Muncul sebentar setelah menyimpan.")]
        [SerializeField] private string teksTersimpan = "Tersimpan!";
        [Tooltip("Saat main dari scene langsung (tanpa slot simpan).")]
        [SerializeField] private string teksTanpaSlot = "Kasur (simpan hanya bila main dari Title)";
        [Tooltip("{0} = nomor slot.")]
        [SerializeField] private string teksSimpan = "E: Simpan permainan (Slot {0})";

        private float savedMessageUntil;

        public override string GetPrompt()
        {
            var gm = GameManager.Instance;
            if (Time.unscaledTime < savedMessageUntil) return teksTersimpan;
            if (gm == null || gm.CurrentSlot < 0) return teksTanpaSlot;
            return Teks.F(teksSimpan, gm.CurrentSlot + 1);
        }

        public override void Interact()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.SaveCurrent()) savedMessageUntil = Time.unscaledTime + 1.5f;
        }
    }
}
