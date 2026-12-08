using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Panel Options (dari Title dan menu jeda): volume musik/efek, resolusi + layar penuh,
    /// ukuran teks, dan daftar kontrol. Hidup lintas scene; tampilannya dari prefab Resources/UI (bisa diedit di Editor).
    /// </summary>
    public class OptionsMenu : MonoBehaviour
    {
        public static bool IsOpen => instance != null && instance.root.activeSelf;
        /// <summary>True bila Esc di frame ini milik Options (terbuka, atau baru saja ditutup oleh Esc).</summary>
        public static bool OwnsEscape => IsOpen || closedFrame == Time.frameCount;
        private static int closedFrame = -1;

        private static OptionsMenu instance;
        private GameObject root;
        private TMP_Text bgmLabel, sfxLabel, resLabel, fullLabel, textLabel;
        private OptionsTeks texts;

        private string ScaleName(int i) =>
            texts.namaUkuran != null && i >= 0 && i < texts.namaUkuran.Length ? texts.namaUkuran[i] : GameSettings.TextScaleNames[i];
        private Action onClose;
        private int resIndex;

        public static void Open(Action closed = null)
        {
            if (instance == null)
            {
                var go = new GameObject("OptionsMenu");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<OptionsMenu>();
                instance.Build();
            }
            instance.onClose = closed;
            instance.SyncResolution();
            instance.Refresh();
            instance.root.SetActive(true);
            AudioManager.Play(Sfx.BukaTutupMenu);
        }

        public void Close()
        {
            AudioManager.Play(Sfx.BukaTutupMenu);
            root.SetActive(false);
            closedFrame = Time.frameCount;
            var cb = onClose;
            onClose = null;
            cb?.Invoke();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (root.activeSelf && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private void SyncResolution()
        {
            var list = GameSettings.Resolutions();
            resIndex = list.IndexOf(new Vector2Int(Screen.width, Screen.height));
            if (resIndex < 0) resIndex = list.Count - 1;
        }

        private void Refresh()
        {
            bgmLabel.text = Teks.F(texts.musik, Mathf.RoundToInt(GameSettings.BgmVolume * 100));
            sfxLabel.text = Teks.F(texts.efek, Mathf.RoundToInt(GameSettings.SfxVolume * 100));
            var r = GameSettings.Resolutions()[Mathf.Clamp(resIndex, 0, GameSettings.Resolutions().Count - 1)];
            resLabel.text = Teks.F(texts.resolusi, r.x, r.y);
            fullLabel.text = Screen.fullScreen ? texts.layarPenuhYa : texts.layarPenuhTidak;
            textLabel.text = Teks.F(texts.ukuranTeks, ScaleName(GameSettings.TextScaleIndex));
        }

        private void StepVolume(bool music, float delta)
        {
            if (music) GameSettings.BgmVolume = Mathf.Round((GameSettings.BgmVolume + delta) * 10f) / 10f;
            else GameSettings.SfxVolume = Mathf.Round((GameSettings.SfxVolume + delta) * 10f) / 10f;
            Refresh();
        }

        private void StepResolution(int delta)
        {
            var list = GameSettings.Resolutions();
            resIndex = (resIndex + delta + list.Count) % list.Count;
            GameSettings.SetResolution(list[resIndex], Screen.fullScreen);
            Refresh();
        }

        private void ToggleFullscreen()
        {
            var list = GameSettings.Resolutions();
            bool full = !Screen.fullScreen;
            GameSettings.SetResolution(list[Mathf.Clamp(resIndex, 0, list.Count - 1)], full);
            fullLabel.text = full ? texts.layarPenuhYa : texts.layarPenuhTidak; // Screen.fullScreen baru berubah frame berikutnya
        }

        private void StepTextScale(int delta)
        {
            GameSettings.TextScaleIndex = GameSettings.TextScaleIndex + delta;
            Refresh();
        }

        // ---------- UI (prefab Resources/UI/OptionsMenu, bisa diedit di Editor) ----------

        public const string PrefabName = "OptionsMenu";

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            bgmLabel = r.Get<TMP_Text>("musik");
            sfxLabel = r.Get<TMP_Text>("efek");
            resLabel = r.Get<TMP_Text>("resolusi");
            textLabel = r.Get<TMP_Text>("ukuranTeks");
            fullLabel = r.Get<TMP_Text>("layarPenuhLabel");
            texts = r.Texts<OptionsTeks>();
            Bind(r, "musik-", () => StepVolume(true, -0.1f));
            Bind(r, "musik+", () => StepVolume(true, 0.1f));
            Bind(r, "efek-", () => StepVolume(false, -0.1f));
            Bind(r, "efek+", () => StepVolume(false, 0.1f));
            Bind(r, "resolusi-", () => StepResolution(-1));
            Bind(r, "resolusi+", () => StepResolution(1));
            Bind(r, "ukuranTeks-", () => StepTextScale(-1));
            Bind(r, "ukuranTeks+", () => StepTextScale(1));
            Bind(r, "layarPenuh", ToggleFullscreen);
            Bind(r, "kembali", Close);
            root.SetActive(false);
        }

        private static void Bind(UiRefs r, string key, UnityEngine.Events.UnityAction action)
        {
            var b = r.Get<Button>(key);
            if (b) b.onClick.AddListener(action);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Options Canvas", 110, parent);
            var root = RuntimeUi.Backdrop(canvas.transform, "Options");
            var panel = RuntimeUi.Panel(root.transform, new Vector2(980, 900), RuntimeUi.PanelColor, 32, 12f);

            RuntimeUi.Text(panel, "Options", 44, TextAlignmentOptions.Center, 64f);
            Stepper(panel, r, "musik");
            Stepper(panel, r, "efek");
            RuntimeUi.Text(panel, "Musik = lagu latar. Efek = suara masak, tombol, dan suasana.", 20, TextAlignmentOptions.Center, 28f)
                .color = new Color(1f, 1f, 1f, 0.55f);
            Stepper(panel, r, "resolusi");
            var full = RuntimeUi.Button(panel, "Layar penuh", RuntimeUi.Gray, null, 56f, 26f);
            r.Set("layarPenuh", full);
            r.Set("layarPenuhLabel", RuntimeUi.Label(full));
            Stepper(panel, r, "ukuranTeks");

            RuntimeUi.Text(panel, "Kontrol", 30, TextAlignmentOptions.Left, 44f);
            var controls = RuntimeUi.Text(panel,
                "WASD / Panah: jalan    E: bicara / pakai    Esc: tutup / jeda\n" +
                "Food Truck: seret atau klik bahan, alat, hidangan, pelanggan.\n" +
                "Q W E R: QTE",
                22, TextAlignmentOptions.Left, 110f);
            controls.color = new Color(1f, 1f, 1f, 0.8f);
            controls.lineSpacing = 30f; // font piksel rapat: beri jarak antarbaris

            r.Set("kembali", RuntimeUi.Button(panel, "Kembali (Esc)", RuntimeUi.Blue, null, 60f));
            r.Texts<OptionsTeks>(); // kolom label berangka di objek akar prefab
            r.Set("root", root);
            root.SetActive(false);
        }

        // Baris "[<]  label  [>]"; kunci: key (label), key- dan key+ (tombol).
        private static void Stepper(Transform parent, UiRefs r, string key)
        {
            var row = RuntimeUi.Row(parent, 56f);
            row.name = key;
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.childForceExpandWidth = false;
            var m = RuntimeUi.Button(row, "<", RuntimeUi.Gray, null, 56f);
            m.GetComponent<LayoutElement>().preferredWidth = 80f;
            var label = RuntimeUi.Text(row, "", 28);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var p = RuntimeUi.Button(row, ">", RuntimeUi.Gray, null, 56f);
            p.GetComponent<LayoutElement>().preferredWidth = 80f;
            r.Set(key, label);
            r.Set(key + "-", m);
            r.Set(key + "+", p);
        }
    }
}
