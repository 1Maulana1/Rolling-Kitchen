using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>Jenis elemen UI yang gambarnya diambil dari GameArt.</summary>
    public enum UiRole
    {
        Button, Panel, Slot,
        QteKey, QteTrack, QteZone, QteMarker,
        BarFrame, BarFill, Highlight, Ticket, Nameplate, LabelStrip, Tooltip,
        HudPlate, StockChip,
    }

    public static class UiSkin
    {
        /// <summary>Tandai Image sebuah objek dengan peran UI dan terapkan gambarnya sekarang (di mode main).</summary>
        public static void Tag(GameObject go, UiRole role)
        {
            if (go == null || go.GetComponent<Image>() == null) return;
            var t = go.GetComponent<UiSkinTarget>();
            if (t == null)
            {
                UiSkinTarget.skipAwake = true;
                try { t = go.AddComponent<UiSkinTarget>(); }
                finally { UiSkinTarget.skipAwake = false; }
            }
            t.role = role;
            if (Application.isPlaying) t.Apply();
        }

        /// <summary>Sprite GameArt untuk peran ini (null bila kosong).</summary>
        public static Sprite SpriteFor(UiRole role)
        {
            var art = GameArt.Instance;
            if (art == null) return null;
            switch (role)
            {
                case UiRole.Button: return art.button;
                case UiRole.Panel: return art.panel;
                case UiRole.Slot: return art.slot;
                case UiRole.QteKey: return art.qteKey;
                case UiRole.QteTrack: return art.qteTrack;
                case UiRole.QteZone: return art.qteZone;
                case UiRole.QteMarker: return art.qteMarker;
                case UiRole.BarFrame: return art.barFrame;
                case UiRole.BarFill: return art.barFill;
                case UiRole.Highlight: return art.toolHighlight;
                case UiRole.Ticket: return art.ticket;
                case UiRole.Nameplate: return art.nameplate;
                case UiRole.LabelStrip: return art.labelStrip;
                case UiRole.Tooltip: return art.tooltip;
                case UiRole.HudPlate: return art.hudPlate;
                case UiRole.StockChip: return art.stockChip;
                default: return null;
            }
        }

        /// <summary>
        /// Pasang gambar GameArt untuk peran ini ke Image (dipakai juga untuk Image yang dibuat kode saat main).
        /// Mengembalikan false bila slotnya kosong: Image tetap memakai warna polos bawaan.
        /// </summary>
        public static bool Apply(Image img, UiRole role)
        {
            var art = GameArt.Instance;
            var sprite = SpriteFor(role);
            if (img == null || art == null || sprite == null) return false;
            switch (role)
            {
                case UiRole.Button:
                    SetSprite(img, sprite, art.tintButtons);
                    if (art.buttonPressed != null && img.TryGetComponent<Button>(out var b))
                    {
                        b.transition = Selectable.Transition.SpriteSwap;
                        var st = b.spriteState;
                        st.pressedSprite = art.buttonPressed;
                        b.spriteState = st;
                    }
                    return true;
                case UiRole.Panel:
                    return SetSprite(img, sprite, art.tintPanels);
                case UiRole.BarFill:
                    // Isi bar tetap Filled (fillAmount dipakai kode) dan tetap diwarnai.
                    img.sprite = sprite;
                    img.type = Image.Type.Filled;
                    img.color = new Color(img.color.r, img.color.g, img.color.b, 1f);
                    return true;
                case UiRole.StockChip:
                    return SetSprite(img, sprite, true); // warna diatur HudView (oranye bila basi besok)
                default:
                    return SetSprite(img, sprite, false);
            }
        }

        /// <summary>
        /// Pasang sprite ke Image dengan ukuran piksel yang sama seperti latar (tepi 9-slice ikut diperbesar).
        /// tint = false membuat warnanya putih (gambar tampil apa adanya, alpha dipertahankan).
        /// Mengembalikan false bila sprite null (Image tidak diubah).
        /// </summary>
        public static bool SetSprite(Image img, Sprite sprite, bool tint)
        {
            if (img == null || sprite == null) return false;
            img.sprite = sprite;
            img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            if (img.type == Image.Type.Sliced)
            {
                // Tepi 9-slice digambar seukuran piksel latar: 1 px gambar = uiPixelScale satuan UI.
                var canvas = img.canvas;
                float refPpu = canvas != null ? canvas.referencePixelsPerUnit : 100f;
                float scale = GameArt.Instance != null ? GameArt.Instance.uiPixelScale : 4f;
                img.pixelsPerUnitMultiplier = refPpu / (sprite.pixelsPerUnit * scale);
            }
            if (!tint) img.color = Color.white;
            else img.color = new Color(img.color.r, img.color.g, img.color.b, 1f);
            return true;
        }
    }
}
