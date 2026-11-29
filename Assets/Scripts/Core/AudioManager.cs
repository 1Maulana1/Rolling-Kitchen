using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Pemutar suara lintas scene (dibuat otomatis). Musik dipilih dari scene + fase + hasil akhir, berganti
    /// dengan crossfade; suasana (pasar, mesin truk, jangkrik) diputar berulang di bawahnya. Servis Malam memakai
    /// 3 lapisan musik yang masuk bertahap saat makin ramai. Volume mengikuti Options (musik / efek).
    /// Klik pada tombol atau kotak item mana pun otomatis berbunyi.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const float FadeSeconds = 0.8f;
        private const float AmbientLevel = 0.45f;
        private const float LoopLevel = 0.55f;

        private static AudioManager instance;

        private AudioSource musicA, musicB, ambient;
        private readonly AudioSource[] layers = new AudioSource[3];
        private readonly List<AudioSource> sfxPool = new List<AudioSource>();
        private readonly Dictionary<object, AudioSource> loops = new Dictionary<object, AudioSource>();
        private int nextSfx;

        private AudioSource current;            // sumber musik yang sedang naik
        private AudioClip[] currentList;        // daftar musik yang sedang dipakai (agar tidak diulang saat fase sama)
        private AudioClip[] overrideList;       // musik sementara (mis. layar Eksperimen)
        private bool nightLayers;
        private int nightLevel;
        private float[] layerVol = new float[3];
        private AudioClip[] ambientList;

        private GameManager gm;
        private int lastMoney;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            AudioListener.volume = 1f; // volume diatur per sumber (musik / efek), bukan lewat listener
            musicA = NewSource("Musik A", true);
            musicB = NewSource("Musik B", true);
            ambient = NewSource("Suasana", true);
            for (int i = 0; i < layers.Length; i++) layers[i] = NewSource($"Malam {i + 1}", true);
            for (int i = 0; i < 8; i++) sfxPool.Add(NewSource("Efek", false));
        }

        private AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.ignoreListenerPause = true;
            s.volume = 0f;
            return s;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unhook();
        }

        private void Start() => Refresh();
        private void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            StopAllLoops();
            overrideList = null;
            Refresh();
        }

        // ---------- Pengait GameManager ----------

        private void Hook()
        {
            var now = GameManager.Instance;
            if (now == gm) return;
            Unhook();
            gm = now;
            if (gm == null) return;
            lastMoney = gm.Money;
            gm.MoneyChanged += OnMoney;
            gm.PhaseChanged += OnPhase;
            gm.GameEnded += OnEnded;
        }

        private void Unhook()
        {
            if (gm == null) return;
            gm.MoneyChanged -= OnMoney;
            gm.PhaseChanged -= OnPhase;
            gm.GameEnded -= OnEnded;
            gm = null;
        }

        private void OnMoney(int money)
        {
            int delta = money - lastMoney;
            lastMoney = money;
            if (delta > 0) Play(Sfx.UangMasuk);
            else if (delta < 0) Play(Sfx.UangKeluar);
        }

        private void OnPhase(GamePhase _) => Refresh();
        private void OnEnded(GameOutcome _) => Refresh();

        // ---------- Pemilihan musik ----------

        private void Refresh()
        {
            Hook();
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            string scene = SceneManager.GetActiveScene().name;
            var phase = gm != null ? gm.Phase : GamePhase.Pagi;

            AudioClip[] music = null, amb = null;
            bool night = false;
            if (scene == nameof(GameScene.TitleScreen)) music = lib.titleScreen;
            else if (scene == nameof(GameScene.Pasar)) { music = lib.pagi; amb = lib.suaraPasar; }
            else if (scene == nameof(GameScene.Rumah))
            {
                music = phase == GamePhase.Pagi ? lib.pagi : lib.siangSore;
                if (phase == GamePhase.Malam) amb = lib.jangkrikMalam;
            }
            else if (scene == nameof(GameScene.FoodTruck))
            {
                amb = lib.mesinFoodTruck;
                if (phase == GamePhase.Malam) night = true;
                else music = lib.servisSiang;
            }
            else if (scene == nameof(GameScene.Rekap))
            {
                var outcome = gm != null ? gm.Outcome : GameOutcome.Berjalan;
                music = outcome == GameOutcome.Menang ? lib.menang
                      : outcome == GameOutcome.Berjalan ? lib.rekapHarian : lib.kalah;
                amb = lib.jangkrikMalam;
            }

            SetNight(night, lib);
            if (overrideList != null) music = overrideList;
            if (!night || overrideList != null) SetMusic(music);
            SetAmbient(amb);
        }

        private void SetMusic(AudioClip[] list)
        {
            if (list == currentList && (list == null || (current != null && current.isPlaying))) return;
            currentList = list;
            var clip = AudioLibrary.Pick(list);
            var next = current == musicA ? musicB : musicA;
            if (clip == null) { current = null; return; } // semua sumber musik turun pelan ke 0
            next.clip = clip;
            next.time = 0f;
            next.volume = 0f;
            next.Play();
            current = next;
        }

        private void SetAmbient(AudioClip[] list)
        {
            if (list == ambientList && (list == null || ambient.isPlaying)) return;
            ambientList = list;
            var clip = AudioLibrary.Pick(list);
            if (clip == null) { ambient.Stop(); return; }
            ambient.clip = clip;
            ambient.Play();
        }

        private void SetNight(bool on, AudioLibrary lib)
        {
            if (on == nightLayers) return;
            nightLayers = on;
            nightLevel = 0;
            var clips = new[] { lib.malamLayer1, lib.malamLayer2, lib.malamLayer3 };
            for (int i = 0; i < layers.Length; i++)
            {
                if (!on || clips[i] == null) { layers[i].Stop(); continue; }
                layers[i].clip = clips[i];
                layers[i].volume = 0f;
            }
            if (on)
            {
                // Mulai bersamaan supaya ketukannya sejajar.
                double t = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) if (l.clip != null) l.PlayScheduled(t);
                currentList = null;
                current = null;
            }
        }

        private void Update()
        {
            Hook();
            float bgm = GameSettings.BgmVolume, step = Time.unscaledDeltaTime / FadeSeconds;
            foreach (var m in new[] { musicA, musicB })
            {
                float target = m == current && (!nightLayers || overrideList != null) ? bgm : 0f;
                m.volume = Mathf.MoveTowards(m.volume, target, step * Mathf.Max(bgm, 0.01f));
                if (m != current && m.volume <= 0f && m.isPlaying) m.Stop();
            }
            for (int i = 0; i < layers.Length; i++)
            {
                float want = nightLayers && overrideList == null && i <= nightLevel ? 1f : 0f;
                layerVol[i] = Mathf.MoveTowards(layerVol[i], want, step);
                layers[i].volume = layerVol[i] * bgm;
            }
            ambient.volume = GameSettings.SfxVolume * AmbientLevel;
            foreach (var l in loops.Values) if (l) l.volume = GameSettings.SfxVolume * LoopLevel;

            PointerSounds();
        }

        // Bunyi hover dan klik untuk tombol/kotak item yang bisa ditekan, di mana pun (termasuk yang dibuat kode).
        private static readonly List<RaycastResult> hits = new List<RaycastResult>();
        private Selectable hovered;
        private Vector2 lastPointer = new Vector2(-1f, -1f);

        private void PointerSounds()
        {
            var mouse = Mouse.current;
            var es = EventSystem.current;
            if (mouse == null || es == null) { hovered = null; return; }
            var pos = mouse.position.ReadValue();
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            if (!pressed && pos == lastPointer) return; // kursor diam: tidak perlu raycast ulang
            lastPointer = pos;

            var data = new PointerEventData(es) { position = pos };
            hits.Clear();
            es.RaycastAll(data, hits);
            var sel = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Selectable>() : null;
            if (sel != null && !sel.IsInteractable()) sel = null;

            // Hover: saat kursor masuk ke tombol baru (tidak saat sedang menyeret).
            if (sel != hovered)
            {
                hovered = sel;
                if (sel != null && DragSource.Current == null && !pressed) Play(Sfx.Hover, 0.35f);
            }
            if (pressed && sel != null) Play(Sfx.Klik, 0.7f);
        }

        // ---------- API ----------

        /// <summary>Putar satu efek suara (variasi acak) dengan volume efek dari Options.</summary>
        public static void Play(Sfx s, float volume = 1f)
        {
            if (instance == null) return;
            var lib = AudioLibrary.Instance;
            var clip = lib != null ? AudioLibrary.Pick(lib.Clips(s)) : null;
            if (clip == null) return;
            var src = instance.sfxPool[instance.nextSfx];
            instance.nextSfx = (instance.nextSfx + 1) % instance.sfxPool.Count;
            src.PlayOneShot(clip, volume * GameSettings.SfxVolume);
        }

        /// <summary>Ganti musik sementara (mis. layar Eksperimen Dapur); ClearMusicOverride mengembalikannya.</summary>
        public static void SetMusicOverride(AudioClip[] list)
        {
            if (instance == null || list == null) return;
            instance.overrideList = list;
            instance.Refresh();
        }

        public static void ClearMusicOverride()
        {
            if (instance == null || instance.overrideList == null) return;
            instance.overrideList = null;
            instance.currentList = null;
            instance.Refresh();
        }

        /// <summary>Servis Malam: 0 = lapisan 1 saja, 1 = + lapisan 2, 2 = semua lapisan.</summary>
        public static void SetNightIntensity(int level)
        {
            if (instance != null) instance.nightLevel = Mathf.Clamp(level, 0, 2);
        }

        /// <summary>Mulai suara berulang dengan kunci tertentu (mis. alat yang sedang memasak).</summary>
        public static void StartLoop(object key, AudioClip[] list)
        {
            if (instance == null || key == null) return;
            StopLoop(key);
            var clip = AudioLibrary.Pick(list);
            if (clip == null) return;
            var src = instance.NewSource("Berulang", true);
            src.clip = clip;
            src.volume = GameSettings.SfxVolume * LoopLevel;
            src.Play();
            instance.loops[key] = src;
        }

        public static void StopLoop(object key)
        {
            if (instance == null || key == null || !instance.loops.TryGetValue(key, out var src)) return;
            instance.loops.Remove(key);
            if (src) Destroy(src.gameObject);
        }

        public static void StopAllLoops()
        {
            if (instance == null) return;
            foreach (var s in instance.loops.Values) if (s) Destroy(s.gameObject);
            instance.loops.Clear();
        }
    }
}
