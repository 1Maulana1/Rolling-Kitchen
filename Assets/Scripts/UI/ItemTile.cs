using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Tampilan kotak item (prefab ShelfItem: Image + Button + satu teks) untuk bahan atau hidangan.
    /// Bila ikon ada, ikon mengisi kotak dan teks hanya jumlahnya; bila tidak, nama + jumlah sebagai teks.
    /// </summary>
    public static class ItemTile
    {
        private const string IconName = "Ikon", StripName = "Pita";
        private static readonly Color StripColor = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color WarnColor = new Color(1f, 0.65f, 0.3f, 0.95f);

        /// <param name="tile">Kotak item yang baru dibuat dari prefab.</param>
        /// <param name="icon">Ikon bahan/resep (boleh null).</param>
        /// <param name="title">Nama, tampil bila tidak ada ikon.</param>
        /// <param name="count">Teks jumlah, mis. "x3" (boleh kosong).</param>
        /// <param name="dim">Redupkan dan nonaktifkan (stok habis).</param>
        /// <param name="warn">Tandai oranye (mis. bahan basi besok).</param>
        /// <param name="hoverName">Nama di sebelah kursor saat ikon disorot (null = pakai title). Hanya bila ada ikon.</param>
        public static void Set(Button tile, Sprite icon, string title, string count, bool dim = false, bool warn = false,
            string hoverName = null)
        {
            if (tile == null) return;
            // Ikon menyembunyikan nama, jadi nama muncul kecil di sebelah kursor. Tanpa ikon, nama sudah tertulis di kotak.
            HoverName.Set(tile.gameObject, icon != null ? hoverName ?? title : null);
            var bg = tile.GetComponent<Image>();
            // Ingat warna kotak semula agar bisa dikembalikan bila kotak yang sama dipakai ulang tanpa ikon.
            var memo = tile.GetComponent<TileMemo>();
            if (memo == null)
            {
                memo = tile.gameObject.AddComponent<TileMemo>();
                memo.color = bg ? bg.color : Color.white;
            }
            if (bg) bg.color = memo.color;
            var label = FindLabel(tile.transform);
            var iconImg = Child(tile.transform, IconName);
            var strip = Child(tile.transform, StripName);

            if (icon != null)
            {
                if (iconImg == null) iconImg = NewImage(tile.transform, IconName, 0);
                iconImg.sprite = icon;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                var irt = iconImg.rectTransform;
                irt.anchorMin = new Vector2(0f, 0.24f);
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(4, 0);
                irt.offsetMax = new Vector2(-4, -4);
                iconImg.gameObject.SetActive(true);

                // Kotak polos dibuat tembus agar ikon tampak berdiri di rak; gambar slot dari GameArt tetap dipakai.
                bool skinned = GameArt.Instance != null && GameArt.Instance.slot != null && tile.GetComponent<UiSkinTarget>() != null;
                if (bg && !skinned) bg.color = warn ? new Color(WarnColor.r, WarnColor.g, WarnColor.b, 0.35f) : new Color(1f, 1f, 1f, 0f);

                if (label)
                {
                    bool hasCount = !string.IsNullOrEmpty(count);
                    if (strip == null) strip = NewImage(tile.transform, StripName, label.transform.GetSiblingIndex());
                    if (strip.sprite == null && !UiSkin.Apply(strip, UiRole.LabelStrip)) strip.color = StripColor;
                    var srt = strip.rectTransform;
                    // Pita jumlah cukup lebar dan tinggi agar angka tidak dipaksa mengecil (mudah dibaca).
                    srt.anchorMin = new Vector2(0.06f, 0f);
                    srt.anchorMax = new Vector2(0.94f, 0f);
                    srt.pivot = new Vector2(0.5f, 0f);
                    srt.anchoredPosition = new Vector2(0, 2);
                    srt.sizeDelta = new Vector2(0, 32);
                    strip.gameObject.SetActive(hasCount);

                    label.text = count;
                    label.color = warn ? WarnColor : Color.white;
                    var lrt = label.rectTransform;
                    lrt.anchorMin = srt.anchorMin;
                    lrt.anchorMax = srt.anchorMax;
                    lrt.pivot = srt.pivot;
                    lrt.anchoredPosition = srt.anchoredPosition;
                    lrt.sizeDelta = srt.sizeDelta;
                }
            }
            else
            {
                if (iconImg) iconImg.gameObject.SetActive(false);
                if (strip) strip.gameObject.SetActive(false);
                if (bg && warn) bg.color = WarnColor;
                if (label)
                {
                    label.text = string.IsNullOrEmpty(count) ? title : $"{title}\n{count}";
                    var lrt = label.rectTransform;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                }
            }

            var group = tile.GetComponent<CanvasGroup>();
            if (dim && group == null) group = tile.gameObject.AddComponent<CanvasGroup>();
            if (group) group.alpha = dim ? 0.35f : 1f;
            tile.interactable = !dim;
        }

        /// <summary>Gambar ikon kotak ini (untuk bayangan saat diseret), atau null.</summary>
        public static Sprite IconOf(Transform tile)
        {
            var img = Child(tile, IconName);
            return img != null && img.gameObject.activeSelf ? img.sprite : null;
        }

        private static TMP_Text FindLabel(Transform t) => t.GetComponentInChildren<TMP_Text>(true);

        private static Image Child(Transform t, string name)
        {
            var c = t.Find(name);
            return c ? c.GetComponent<Image>() : null;
        }

        private static Image NewImage(Transform parent, string name, int siblingIndex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(siblingIndex);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }
    }
}
