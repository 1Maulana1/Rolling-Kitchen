using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>Jenis elemen UI yang gambarnya diambil dari GameArt.</summary>
    public enum UiRole { Button, Panel, Slot }

    public static class UiSkin
    {
        /// <summary>Tandai Image sebuah objek dengan peran UI dan terapkan gambarnya sekarang (di mode main).</summary>
        public static void Tag(GameObject go, UiRole role)
        {
            if (go == null || go.GetComponent<Image>() == null) return;
            var t = go.GetComponent<UiSkinTarget>();
            if (t == null) t = go.AddComponent<UiSkinTarget>();
            t.role = role;
            if (Application.isPlaying) t.Apply();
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
