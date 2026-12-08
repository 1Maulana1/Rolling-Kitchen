using UnityEngine;

namespace RollingKitchen
{
    /// <summary>Pedagang yang bisa diajak bicara (tekan E). Menjual dagangan zona tempatnya berada.</summary>
    public class Vendor : Interactable
    {
        [SerializeField] private PasarZone zone;
        [Header("Teks")]
        [Tooltip("{0} = nama pedagang (dari Pasar Zone).")]
        [SerializeField] private string teksPrompt = "E: Beli dari {0}";

        private MarketView view;

        public PasarZone Zone => zone;

        public override string GetPrompt() => Teks.F(teksPrompt, zone.Title);

        public override void Interact()
        {
            if (view == null) view = FindAnyObjectByType<MarketView>();
            if (view != null) view.Open(zone);
        }
    }
}
