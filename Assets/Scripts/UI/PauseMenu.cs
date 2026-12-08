using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Menu jeda (Esc) di Rumah, Pasar, dan Food Truck: Lanjut, Options, Keluar ke Title.
    /// Esc hanya membuka menu bila tidak ada panel lain yang terbuka (panel itu memakai Esc untuk menutup diri).
    /// Dibuat otomatis sekali dan hidup lintas scene; tampilannya dari prefab Resources/UI/PauseMenu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        private GameObject root;
        private bool lockedLastFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            IsPaused = false;
            var go = new GameObject("PauseMenu");
            DontDestroyOnLoad(go);
            go.AddComponent<PauseMenu>().Build();
        }

        private static bool SceneAllowsPause()
        {
            string s = SceneManager.GetActiveScene().name;
            return s == nameof(GameScene.Rumah) || s == nameof(GameScene.Pasar) || s == nameof(GameScene.FoodTruck);
        }

        private void OnEnable() => SceneManager.activeSceneChanged += OnSceneChanged;
        private void OnDisable() => SceneManager.activeSceneChanged -= OnSceneChanged;
        private void OnSceneChanged(Scene _, Scene __) { if (IsPaused) Resume(); }

        // Menu jeda dibuat sekali, sebelum skala teks dari Options sempat diterapkan.
        private void Start() => GameSettings.ApplyTextScaleAll();

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (OptionsMenu.OwnsEscape || DialogueOverlay.IsOpen) return;

            if (IsPaused) Resume();
            // Bila frame lalu ada panel terbuka, Esc kali ini milik panel itu (menutupnya), bukan menu jeda.
            else if (!lockedLastFrame && !GameInput.Locked && SceneAllowsPause()) Pause();
        }

        private void LateUpdate() => lockedLastFrame = GameInput.Locked && !IsPaused;

        public void Pause()
        {
            AudioManager.Play(Sfx.BukaTutupMenu);
            IsPaused = true;
            Time.timeScale = 0f;
            GameInput.Locked = true;
            RefreshLabels();
            root.SetActive(true);
        }

        public void Resume()
        {
            if (IsPaused) AudioManager.Play(Sfx.BukaTutupMenu);
            IsPaused = false;
            Time.timeScale = 1f;
            GameInput.Locked = false;
            root.SetActive(false);
        }

        private void QuitToTitle()
        {
            Resume();
            var gm = GameManager.Instance;
            if (gm != null) gm.SaveCurrent(); // tanpa slot (uji scene langsung) tidak ada yang disimpan
            SceneLoader.Load(GameScene.TitleScreen);
        }

        // Label tombol keluar mengikuti ada/tidaknya slot aktif (diperbarui tiap menu dibuka).
        private TextMeshProUGUI quitLabel, noteLabel;
        private JedaTeks texts;

        private void RefreshLabels()
        {
            bool hasSlot = GameManager.Instance != null && GameManager.Instance.CurrentSlot >= 0;
            if (quitLabel) quitLabel.text = hasSlot ? texts.simpanDanKeluar : texts.keluar;
            if (noteLabel) noteLabel.text = hasSlot
                ? Teks.F(texts.slot, GameManager.Instance.CurrentSlot + 1)
                : texts.modeUji;
        }

        // ---------- UI (prefab Resources/UI/PauseMenu, bisa diedit di Editor) ----------

        public const string PrefabName = "PauseMenu";

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            root = r.Get<GameObject>("root");
            r.Get<Button>("lanjut").onClick.AddListener(Resume);
            r.Get<Button>("options").onClick.AddListener(() => OptionsMenu.Open());
            r.Get<Button>("keluar").onClick.AddListener(QuitToTitle);
            quitLabel = r.Get<TextMeshProUGUI>("keluarLabel");
            noteLabel = r.Get<TextMeshProUGUI>("catatan");
            texts = r.Texts<JedaTeks>();
            root.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Pause Canvas", 100, parent);
            var root = RuntimeUi.Backdrop(canvas.transform, "Jeda");
            var panel = RuntimeUi.Panel(root.transform, new Vector2(520, 440), new Color(0.1f, 0.08f, 0.08f, 1f), 32, 16f);
            RuntimeUi.Text(panel, "Jeda", 44, TextAlignmentOptions.Center, 70f);
            var lanjut = RuntimeUi.Button(panel, "Lanjut", new Color(0.2f, 0.6f, 0.3f), null, 64f, 28f);
            var options = RuntimeUi.Button(panel, "Options", new Color(0.35f, 0.35f, 0.4f), null, 64f, 28f);
            var keluar = RuntimeUi.Button(panel, "Keluar ke Title", new Color(0.75f, 0.25f, 0.2f), null, 64f, 28f);
            var note = RuntimeUi.Text(panel, "", 22, TextAlignmentOptions.Center, 34f);
            note.color = new Color(1f, 1f, 1f, 0.6f);

            r.Set("root", root);
            r.Set("lanjut", lanjut);
            r.Set("options", options);
            r.Set("keluar", keluar);
            r.Set("keluarLabel", RuntimeUi.Label(keluar));
            r.Set("catatan", note);
            r.Texts<JedaTeks>(); // kolom tulisan yang berubah di objek akar prefab
            root.SetActive(false);
        }
    }
}
