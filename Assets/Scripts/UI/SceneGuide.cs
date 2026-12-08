using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Pemandu lintas scene: cutscene pembuka saat pertama masuk Rumah, petunjuk tutorial teks di hari 1-2,
    /// dan peringatan bahan basi di Rumah pagi hari. Dibuat otomatis; tampilannya dari prefab Resources/UI/SceneGuide.
    /// </summary>
    public class SceneGuide : MonoBehaviour
    {
        public const int TutorialDays = 2;

        private GameObject box;
        private TMP_Text noticeText, tutorialText;
        private PanduanTeks texts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("SceneGuide");
            DontDestroyOnLoad(go);
            go.AddComponent<SceneGuide>().Build();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        private void Start() => Show(SceneManager.GetActiveScene().name); // scene pertama sudah termuat sebelum objek ini ada

        private void OnSceneLoaded(Scene s, LoadSceneMode _) => Show(s.name);

        private void Update()
        {
            // Petunjuk disembunyikan saat panel/cutscene/menu jeda terbuka (isinya diperbarui tiap scene dimuat).
            if (!box) return;
            bool hide = DialogueOverlay.IsOpen || InfoPanel.IsOpen || PauseMenu.IsPaused || OptionsMenu.IsOpen
                        || GameInput.Locked; // panel pedagang, Toko Alat, Eksperimen Dapur sedang terbuka
            var cg = box.GetComponent<CanvasGroup>();
            cg.alpha = hide ? 0f : 1f;
        }

        private void Show(string scene)
        {
            var gm = GameManager.Instance;
            bool playable = scene == nameof(GameScene.Rumah) || scene == nameof(GameScene.Pasar) || scene == nameof(GameScene.FoodTruck);
            if (gm == null || !playable) { box.SetActive(false); return; }

            string notice = scene == nameof(GameScene.Rumah) && gm.Phase == GamePhase.Pagi ? SpoilNotice(gm) : "";
            string tutorial = gm.Day <= TutorialDays ? Tutorial(scene, gm) : "";
            noticeText.text = notice;
            noticeText.gameObject.SetActive(notice.Length > 0);
            tutorialText.text = tutorial;
            tutorialText.gameObject.SetActive(tutorial.Length > 0);
            box.SetActive(notice.Length > 0 || tutorial.Length > 0);

            if (scene == nameof(GameScene.Rumah) && !gm.IntroSeen && gm.CurrentSlot >= 0)
                DialogueOverlay.Play(Story.Intro(gm), () => { gm.IntroSeen = true; gm.SaveCurrent(); });
            else if (scene == nameof(GameScene.Rumah))
                ActivityChoice.ShowIfNeeded(); // Siang-Sore: tawarkan dua kartu (Operasional / Eksperimen)
        }

        private string SpoilNotice(GameManager gm)
        {
            string s = "";
            if (gm.SpoiledToday.Count > 0)
                s += Teks.F(texts.basiPagiIni,
                    string.Join(", ", gm.SpoiledToday.Select(kv => Teks.F(texts.bahanDanJumlah, kv.Key.displayName, kv.Value))));
            var soon = gm.Inventory.Items
                .Select(kv => (item: kv.Key, n: gm.Inventory.CountExpiringAfter(kv.Key, gm.Day)))
                .Where(x => x.n > 0).ToList();
            if (soon.Count > 0)
                s += (s.Length > 0 ? "\n" : "") + Teks.F(texts.besokBasi,
                    string.Join(", ", soon.Select(x => Teks.F(texts.bahanDanJumlah, x.item.displayName, x.n))));
            return s;
        }

        private string Tutorial(string scene, GameManager gm)
        {
            if (scene == nameof(GameScene.Pasar)) return texts.pasar;
            if (scene == nameof(GameScene.FoodTruck)) return texts.foodTruck;
            switch (gm.Phase)
            {
                case GamePhase.Pagi: return texts.rumahPagi;
                case GamePhase.SiangSore: return texts.rumahSiangSore;
                default: return texts.rumahMalam;
            }
        }

        // ---------- UI (prefab Resources/UI/SceneGuide, bisa diedit di Editor) ----------

        public const string PrefabName = "SceneGuide";

        private void Build()
        {
            var r = UiPrefab.Spawn(PrefabName, transform, Layout);
            box = r.Get<GameObject>("kotak");
            noticeText = r.Get<TMP_Text>("peringatan");
            tutorialText = r.Get<TMP_Text>("tutorial");
            texts = r.Texts<PanduanTeks>();
            if (box && !box.GetComponent<CanvasGroup>()) box.AddComponent<CanvasGroup>().blocksRaycasts = false;
            if (box) box.SetActive(false);
        }

        /// <summary>Tata letak bawaan (dipakai untuk membuat prefab dan bila prefab belum ada).</summary>
        public static void Layout(Transform parent, UiRefs r)
        {
            var canvas = RuntimeUi.Canvas("Panduan Canvas", 40, parent);
            var box = new GameObject("Panduan", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter), typeof(CanvasGroup));
            box.transform.SetParent(canvas.transform, false);
            box.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.07f, 0.82f);
            box.GetComponent<Image>().raycastTarget = false;
            box.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var rt = (RectTransform)box.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -84);
            rt.sizeDelta = new Vector2(1040, 0);
            var v = box.GetComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(18, 18, 10, 10);
            v.spacing = 4f;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            box.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var noticeText = RuntimeUi.Text(box.transform, "Peringatan bahan basi", 24);
            noticeText.color = new Color(1f, 0.65f, 0.3f);
            var tutorialText = RuntimeUi.Text(box.transform, "Petunjuk tutorial", 22);
            r.Set("kotak", box);
            r.Set("peringatan", noticeText);
            r.Set("tutorial", tutorialText);
            r.Texts<PanduanTeks>(); // kolom kalimat petunjuk di objek akar prefab
            box.SetActive(false);
        }
    }
}
