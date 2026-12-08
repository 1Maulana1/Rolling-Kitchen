using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>Satu baris dialog cutscene.</summary>
    public struct DialogueLine
    {
        public string speaker;
        public string text;
        public Color color; // warna potret cadangan bila GameArt belum punya potret untuk nama ini

        public DialogueLine(string speaker, string text, Color color)
        {
            this.speaker = speaker;
            this.text = text;
            this.color = color;
        }
    }

    /// <summary>
    /// Cutscene sederhana: potret + nama + kotak dialog di bawah layar. Lanjut dengan klik, E, Spasi, atau Enter;
    /// Esc melewati semuanya. Input permainan dikunci selama tampil.
    /// </summary>
    public class DialogueOverlay : MonoBehaviour
    {
        public static bool IsOpen => instance != null && instance.root.activeSelf;

        public static readonly Color MeColor = new Color(0.95f, 0.55f, 0.45f);
        public static readonly Color MomColor = new Color(0.55f, 0.7f, 0.9f);

        private static DialogueOverlay instance;
        private GameObject root;
        private Image portrait;
        private TMP_Text initial, nameText, bodyText, hintText;
        private readonly Queue<DialogueLine> lines = new Queue<DialogueLine>();
        private Action onDone;
        private int openedFrame;
        private DialogueTeks texts;

        /// <summary>Kalimat cerita dan petunjuk (komponen Dialogue Teks di prefab DialogueOverlay).</summary>
        public static DialogueTeks Texts => Ensure().texts;

        private static DialogueOverlay Ensure()
        {
            if (instance == null)
            {
                var go = new GameObject("DialogueOverlay");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<DialogueOverlay>();
                instance.Build();
            }
            return instance;
        }

        public static void Play(IEnumerable<DialogueLine> script, Action done = null)
        {
            Ensure();
            instance.lines.Clear();
            foreach (var l in script) instance.lines.Enqueue(l);
            instance.onDone = done;
            instance.openedFrame = Time.frameCount;
            instance.root.SetActive(true);
            GameInput.Locked = true;
            instance.Next();
        }

        private void Next()
        {
            if (lines.Count == 0) { Finish(); return; }
            var l = lines.Dequeue();
            ShowPortrait(l);
            nameText.text = l.speaker;
            bodyText.text = l.text;
            hintText.text = lines.Count > 0 ? texts.petunjukLanjut : texts.petunjukSelesai;
        }

        // Gambar potret dari GameArt bila ada; bila tidak, kotak warna dengan huruf awal nama.
        private void ShowPortrait(DialogueLine l)
        {
            var art = GameArt.Instance;
            var face = art != null ? art.PortraitFor(l.speaker) : null;
            if (defaultPortraitSize == Vector2.zero) defaultPortraitSize = portrait.rectTransform.sizeDelta;
            portrait.sprite = face;
            portrait.preserveAspect = face != null;
            portrait.color = face != null ? Color.white : l.color;
            // Ukuran piksel sama dengan latar (48 px x 4 = 192), tidak melar; tanpa gambar kembali ke ukuran prefab.
            portrait.rectTransform.sizeDelta = face != null ? face.rect.size * art.uiPixelScale : defaultPortraitSize;
            initial.text = face != null || string.IsNullOrEmpty(l.speaker) ? "" : l.speaker.Substring(0, 1);
        }

        private Vector2 defaultPortraitSize;

        private void Finish()
        {
            root.SetActive(false);
            GameInput.Locked = false;
            var cb = onDone;
            onDone = null;
            cb?.Invoke();
        }

        private void Update()
        {
            if (!root.activeSelf || Time.frameCount == openedFrame) return; // tombol yang membuka dialog tidak ikut melanjutkan
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { lines.Clear(); Finish(); return; }
            bool next = (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                        || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (next) Next();
        }

        // ---------- UI (prefab Resources/UI/DialogueOverlay, bisa diedit di Editor) ----------

        public const string PrefabName = "DialogueOverlay";

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            portrait = r.Get<Image>("potret");
            initial = r.Get<TMP_Text>("inisial");
            nameText = r.Get<TMP_Text>("nama");
            bodyText = r.Get<TMP_Text>("isi");
            hintText = r.Get<TMP_Text>("petunjuk");
            texts = r.Texts<DialogueTeks>();
            root.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Dialog Canvas", 90, parent);
            var root = new GameObject("Dialog", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            RuntimeUi.Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f); // menahan klik ke dunia di belakang

            var box = new GameObject("Kotak", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(root.transform, false);
            box.GetComponent<Image>().color = new Color(0.1f, 0.08f, 0.08f, 1f);
            UiSkin.Tag(box, UiRole.Panel);
            var brt = (RectTransform)box.transform;
            brt.anchorMin = new Vector2(0.08f, 0f);
            brt.anchorMax = new Vector2(0.92f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0, 40);
            brt.sizeDelta = new Vector2(0, 260);

            var p = new GameObject("Potret", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(box.transform, false);
            var prt = (RectTransform)p.transform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0, 0.5f);
            prt.anchoredPosition = new Vector2(24, 0);
            prt.sizeDelta = new Vector2(210, 210);
            var initial = RuntimeUi.Text(p.transform, "A", 110);
            RuntimeUi.Stretch(initial.rectTransform);
            initial.color = new Color(0f, 0f, 0f, 0.45f);

            var nameText = RuntimeUi.Text(box.transform, "Nama", 34, TextAlignmentOptions.TopLeft);
            Place(nameText.rectTransform, 260, -20, 50);
            nameText.color = new Color(1f, 0.85f, 0.4f);
            var bodyText = RuntimeUi.Text(box.transform, "Isi dialog", 30, TextAlignmentOptions.TopLeft);
            Place(bodyText.rectTransform, 260, -74, 140);
            var hintText = RuntimeUi.Text(box.transform, "Klik / E / Spasi: lanjut", 20, TextAlignmentOptions.BottomRight);
            Place(hintText.rectTransform, 260, -224, 30);
            hintText.color = new Color(1f, 1f, 1f, 0.5f);

            r.Set("root", root);
            r.Set("potret", p.GetComponent<Image>());
            r.Set("inisial", initial);
            r.Set("nama", nameText);
            r.Set("isi", bodyText);
            r.Set("petunjuk", hintText);
            r.Texts<DialogueTeks>(); // kolom kalimat cerita di objek akar prefab
            root.SetActive(false);
        }

        private static void Place(RectTransform rt, float left, float top, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0, 1);
            rt.offsetMin = new Vector2(left, top - height);
            rt.offsetMax = new Vector2(-24, top);
        }
    }
}
