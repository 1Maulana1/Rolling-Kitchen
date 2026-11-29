using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Penanda pada Image tombol/panel/kotak item. Saat aktif, gambarnya diganti dengan sprite dari GameArt
    /// sesuai perannya; bila GameArt kosong, tampilan bawaan (warna polos) dipakai.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UiSkinTarget : MonoBehaviour
    {
        public UiRole role;
        private bool applied;

        private void Awake() => Apply();

        public void Apply()
        {
            if (applied) return;
            applied = true;
            var art = GameArt.Instance;
            if (art == null) return;
            var img = GetComponent<Image>();
            switch (role)
            {
                case UiRole.Button:
                    if (UiSkin.SetSprite(img, art.button, art.tintButtons) && art.buttonPressed != null
                        && TryGetComponent<Button>(out var b))
                    {
                        b.transition = Selectable.Transition.SpriteSwap;
                        var st = b.spriteState;
                        st.pressedSprite = art.buttonPressed;
                        b.spriteState = st;
                    }
                    break;
                case UiRole.Panel:
                    UiSkin.SetSprite(img, art.panel, art.tintPanels);
                    break;
                default:
                    UiSkin.SetSprite(img, art.slot, false);
                    break;
            }
        }
    }
}
