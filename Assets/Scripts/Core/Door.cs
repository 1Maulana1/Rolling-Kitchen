using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Pintu ke scene lain. Hanya bisa dipakai pada fase yang dicentang.</summary>
    public class Door : Interactable
    {
        [SerializeField] private GameScene target;
        [SerializeField] private string label = "Pintu";
        [SerializeField] private bool openInPagi;
        [SerializeField] private bool openInSiangSore;
        [SerializeField] private bool openInMalam;

        [Header("Teks")]
        [Tooltip("{0} = Label di atas.")]
        [SerializeField] private string teksBuka = "E: {0}";
        [Tooltip("Saat fase sekarang tidak dicentang. {0} = Label di atas.")]
        [SerializeField] private string teksTutup = "{0} (belum bisa sekarang)";

        private bool IsOpen
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm == null) return true; // uji scene tanpa GameManager
                switch (gm.Phase)
                {
                    case GamePhase.Pagi: return openInPagi;
                    case GamePhase.SiangSore: return openInSiangSore;
                    default: return openInMalam;
                }
            }
        }

        public override string GetPrompt() => Teks.F(IsOpen ? teksBuka : teksTutup, label);

        public override void Interact()
        {
            if (IsOpen) SceneLoader.Load(target);
        }
    }
}
