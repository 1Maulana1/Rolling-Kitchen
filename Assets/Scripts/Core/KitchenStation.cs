using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Dapur di Rumah: membuka layar Eksperimen Dapur, hanya pada fase Siang-Sore.</summary>
    public class KitchenStation : Interactable
    {
        [SerializeField] private ExperimentView view;

        [Header("Teks")]
        [SerializeField] private string teksBisa = "E: Eksperimen Dapur";
        [Tooltip("Saat level/hari ini belum membuka eksperimen.")]
        [SerializeField] private string teksBelumTersedia = "Dapur (eksperimen belum tersedia hari ini)";
        [Tooltip("Saat bukan fase Siang-Sore.")]
        [SerializeField] private string teksSalahFase = "Dapur (hanya Siang-Sore)";

        private bool PhaseOk => GameManager.Instance == null || GameManager.Instance.Phase == GamePhase.SiangSore;
        private bool LevelOk => GameManager.Instance == null || GameManager.Instance.Config.allowExperiment;
        private bool Available => PhaseOk && LevelOk;

        public override string GetPrompt()
        {
            if (!LevelOk) return teksBelumTersedia;
            return PhaseOk ? teksBisa : teksSalahFase;
        }

        public override void Interact()
        {
            if (Available && view != null) view.Open();
        }
    }
}
