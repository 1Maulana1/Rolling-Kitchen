using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Benda UI yang bisa diseret dengan mouse (klik-tahan-seret) lalu dilepas di atas DropZone.
    /// Selama diseret, bayangannya (ikon atau tiruan kotaknya) mengikuti kursor.
    /// Klik biasa tetap berfungsi; seretan tidak dihitung sebagai klik.
    /// </summary>
    public class DragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Isi yang dibawa (bahan, hidangan, alat, kain, ...).</summary>
        public object Payload;
        /// <summary>Boleh diseret sekarang? (null = selalu)</summary>
        public Func<bool> CanDrag;
        /// <summary>Gambar bayangan; null = pakai ikon kotak atau tiruan objek ini.</summary>
        public Sprite GhostSprite;
        /// <summary>Teks bayangan bila tidak ada gambar.</summary>
        public string GhostText;

        /// <summary>Benda yang sedang diseret (null bila tidak ada).</summary>
        public static DragSource Current { get; private set; }

        private RectTransform ghost;
        private Canvas rootCanvas;
        private bool dragging;

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || PauseMenu.IsPaused || (CanDrag != null && !CanDrag())) return;
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;

            dragging = true;
            Current = this;
            AudioManager.Play(Sfx.Angkat, 0.6f);
            e.eligibleForClick = false; // lepas di atas diri sendiri tidak jadi klik
            var c = GetComponentInParent<Canvas>();
            rootCanvas = c != null ? c.rootCanvas : null;
            if (rootCanvas == null) return;
            ghost = MakeGhost();
            Move(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging) Move(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            if (ghost) Destroy(ghost.gameObject);

            var hit = e.pointerCurrentRaycast.gameObject;
            var zone = hit != null ? hit.GetComponentInParent<DropZone>() : null;
            Current = null;
            if (zone != null && zone.gameObject != gameObject) zone.Receive(this);
        }

        private void OnDisable()
        {
            if (ghost) Destroy(ghost.gameObject);
            if (Current == this) Current = null;
            dragging = false;
        }

        private void Move(PointerEventData e)
        {
            if (ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rootCanvas.transform, e.position,
                rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera, out var p);
            ghost.localPosition = p;
        }

        private RectTransform MakeGhost()
        {
            GameObject go;
            var sprite = GhostSprite != null ? GhostSprite : ItemTile.IconOf(transform);
            if (sprite != null)
            {
                go = new GameObject("Seret", typeof(RectTransform), typeof(Image));
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                float scale = GameArt.Instance != null ? GameArt.Instance.uiPixelScale : 4f;
                ((RectTransform)go.transform).sizeDelta = sprite.rect.size * scale;
            }
            else if (!string.IsNullOrEmpty(GhostText))
            {
                go = new GameObject("Seret", typeof(RectTransform), typeof(Image));
                go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
                UiSkin.Apply(go.GetComponent<Image>(), UiRole.Tooltip);
                ((RectTransform)go.transform).sizeDelta = new Vector2(260, 56);
                var t = RuntimeUi.Text(go.transform, GhostText, 22);
                RuntimeUi.Stretch(t.rectTransform);
            }
            else
            {
                go = Instantiate(gameObject);
                foreach (var d in go.GetComponentsInChildren<DragSource>()) Destroy(d);
                var src = (RectTransform)transform;
                ((RectTransform)go.transform).sizeDelta = src.rect.size;
            }

            go.name = "Seret";
            go.transform.SetParent(rootCanvas.transform, false);
            go.transform.SetAsLastSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; // supaya raycast melihat apa yang ada di bawah kursor
            group.interactable = false;
            group.alpha = 0.85f;
            var le = go.GetComponent<LayoutElement>();
            if (le) le.ignoreLayout = true;
            return rt;
        }
    }

}
