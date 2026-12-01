using UnityEngine;
using UnityEngine.EventSystems;

namespace RollingKitchen
{
    /// <summary>
    /// Tampilkan nama kecil di sebelah kursor selama kursor di atas objek UI ini (lihat HoverTooltip).
    /// Objeknya (atau anaknya) harus punya Graphic dengan Raycast Target menyala.
    /// </summary>
    public class HoverName : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Teks yang muncul; kosong = tidak muncul.")]
        public string Text;

        /// <summary>Pasang atau perbarui nama hover pada objek (kosong/null = matikan).</summary>
        public static void Set(GameObject go, string text)
        {
            if (go == null) return;
            var h = go.GetComponent<HoverName>();
            if (h == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                h = go.AddComponent<HoverName>();
            }
            h.Text = text;
            HoverTooltip.UpdateText(h, text);
        }

        public void OnPointerEnter(PointerEventData e) => HoverTooltip.Show(this, Text);
        public void OnPointerExit(PointerEventData e) => HoverTooltip.Hide(this);
        private void OnDisable() => HoverTooltip.Hide(this);
    }
}
