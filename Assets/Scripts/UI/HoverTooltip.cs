using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Label kecil di sebelah kursor (mis. nama bahan/masakan saat kursor di atas ikonnya).
    /// Satu untuk seluruh game, dibuat saat pertama dipakai; dipanggil lewat HoverName.
    /// </summary>
    public class HoverTooltip : MonoBehaviour
    {
        private const float FontSize = 22f;
        private static readonly Vector2 Offset = new Vector2(22f, -22f); // kanan-bawah kursor
        private static readonly Color BoxColor = new Color(0.08f, 0.06f, 0.08f, 0.92f);

        private static HoverTooltip instance;

        private RectTransform canvasRt, box;
        private TMP_Text label;
        private object owner;

        /// <summary>Tampilkan teks untuk pemilik ini (pemilik lain yang sedang tampil digantikan).</summary>
        public static void Show(object who, string text)
        {
            if (string.IsNullOrEmpty(text)) { Hide(who); return; }
            var t = Ensure();
            t.owner = who;
            t.label.text = text;
            t.box.gameObject.SetActive(true);
            t.Follow();
        }

        /// <summary>Sembunyikan, hanya bila yang tampil memang milik pemilik ini.</summary>
        public static void Hide(object who)
        {
            if (instance == null || instance.owner != who) return;
            instance.owner = null;
            instance.box.gameObject.SetActive(false);
        }

        /// <summary>Ganti teks bila pemilik ini sedang ditampilkan (mis. kotak dipakai ulang untuk item lain).</summary>
        public static void UpdateText(object who, string text)
        {
            if (instance == null || instance.owner != who) return;
            if (string.IsNullOrEmpty(text)) Hide(who);
            else instance.label.text = text;
        }

        private static HoverTooltip Ensure()
        {
            if (instance != null) return instance;
            var canvas = RuntimeUi.Canvas("Tooltip", 1000);
            Destroy(canvas.GetComponent<GraphicRaycaster>()); // tidak pernah menangkap klik
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<HoverTooltip>();
            instance.Build((RectTransform)canvas.transform);
            return instance;
        }

        private void Build(RectTransform root)
        {
            canvasRt = root;
            var go = new GameObject("Kotak", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            go.transform.SetParent(root, false);
            go.GetComponent<Image>().color = BoxColor;
            UiSkin.Apply(go.GetComponent<Image>(), UiRole.Tooltip);
            go.GetComponent<Image>().raycastTarget = false;
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(12, 12, 10, 8);
            h.childControlWidth = h.childControlHeight = true;
            var fit = go.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            box = (RectTransform)go.transform;
            box.anchorMin = box.anchorMax = Vector2.zero;

            label = RuntimeUi.Text(box, "", FontSize, TextAlignmentOptions.Left);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            go.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!box.gameObject.activeSelf) return;
            // Pemilik hancur tanpa sempat memanggil Hide (mis. pindah scene).
            if (owner is Object o && o == null) { Hide(owner); return; }
            Follow();
        }

        // Tempel di sebelah kursor; pindah ke sisi lain bila mentok tepi layar.
        private void Follow()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            // Saat menyeret, bayangan item sudah cukup: tooltip disembunyikan sementara.
            bool dragging = DragSource.Current != null;
            label.enabled = !dragging;
            box.GetComponent<Image>().enabled = !dragging;
            if (dragging) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, mouse.position.ReadValue(), null, out var p);
            var size = canvasRt.rect.size;
            p += size * 0.5f; // dari tengah ke pojok kiri-bawah kanvas
            Vector2 boxSize = box.rect.size;
            bool right = p.x + Offset.x + boxSize.x <= size.x;
            bool below = p.y + Offset.y - boxSize.y >= 0f;
            box.pivot = new Vector2(right ? 0f : 1f, below ? 1f : 0f);
            box.anchoredPosition = p + new Vector2(right ? Offset.x : -8f, below ? Offset.y : -Offset.y);
        }
    }
}
