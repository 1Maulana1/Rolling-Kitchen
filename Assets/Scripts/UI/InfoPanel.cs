using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RollingKitchen
{
    /// <summary>
    /// Panel teks modal sederhana (judul + isi + tombol) untuk papan target, buku resep, dan ringkasan akhir.
    /// Esc atau tombol menutupnya. Hidup lintas scene; tampilannya dari prefab Resources/UI (bisa diedit di Editor).
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        public static bool IsOpen => instance != null && instance.root.activeSelf;

        private static InfoPanel instance;
        private GameObject root;
        private TMP_Text title, body, buttonLabel;
        private Action onClose;
        private bool escCloses;
        private InfoTeks texts;

        /// <summary>button null = tulisan bawaan (kolom Tombol Tutup di prefab InfoPanel).</summary>
        public static void Show(string heading, string text, string button = null, Action closed = null, bool escCloses = true)
        {
            if (instance == null)
            {
                var go = new GameObject("InfoPanel");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<InfoPanel>();
                instance.Build();
            }
            instance.title.text = heading;
            instance.body.text = text;
            instance.buttonLabel.text = button ?? instance.texts.tombolTutup;
            instance.onClose = closed;
            instance.escCloses = escCloses;
            instance.root.SetActive(true);
            AudioManager.Play(Sfx.BukaTutupMenu);
            GameInput.Locked = true;
        }

        private void Close()
        {
            AudioManager.Play(Sfx.BukaTutupMenu);
            root.SetActive(false);
            GameInput.Locked = false;
            var cb = onClose;
            onClose = null;
            cb?.Invoke();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (root.activeSelf && escCloses && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        // ---------- UI (prefab Resources/UI/InfoPanel, bisa diedit di Editor) ----------

        public const string PrefabName = "InfoPanel";

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            title = r.Get<TMP_Text>("judul");
            body = r.Get<TMP_Text>("isi");
            buttonLabel = r.Get<TMP_Text>("tombolLabel");
            r.Get<UnityEngine.UI.Button>("tombol").onClick.AddListener(Close);
            texts = r.Texts<InfoTeks>();
            root.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Info Canvas", 80, parent);
            var root = RuntimeUi.Backdrop(canvas.transform, "Info");
            var panel = RuntimeUi.Panel(root.transform, new Vector2(1100, 860), RuntimeUi.PanelColor, 36, 16f);
            var title = RuntimeUi.Text(panel, "Judul", 44, TextAlignmentOptions.Center, 64f);
            var body = RuntimeUi.Text(panel, "Isi panel", 28, TextAlignmentOptions.TopLeft);
            body.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;
            body.enableAutoSizing = true;
            body.fontSizeMin = 16;
            body.fontSizeMax = 28;
            var button = RuntimeUi.Button(panel, "Tutup", RuntimeUi.Blue, null, 64f);
            r.Set("root", root);
            r.Set("judul", title);
            r.Set("isi", body);
            r.Set("tombol", button);
            r.Set("tombolLabel", RuntimeUi.Label(button));
            r.Texts<InfoTeks>();
            root.SetActive(false);
        }
    }
}
