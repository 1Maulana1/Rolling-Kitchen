using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen.EditorTools
{
    /// <summary>Membangun layar Food Truck (first-person, UI statis) sesuai sketsa, dan layar Rekap.</summary>
    public static class BuildFoodTruckScene
    {
        private const string ScenePath = "Assets/Scenes/FoodTruck.unity";
        private const string RekapPath = "Assets/Scenes/Rekap.unity";
        private const string RecipeDir = "Assets/Data/Recipes";
        private const string ItemPrefabPath = "Assets/Prefabs/ShelfItem.prefab";

        // Koordinat tata letak = piksel gambar latar 480 x 270 (asal kiri-atas), dikali 4 ke kanvas 1920 x 1080.
        private const string BackgroundPath = "Assets/Art/Backgrounds/bg-food-truck.png";
        private const float Sx = 4f;
        private const float Sy = 4f;

        // nama, harga jual, alat, detik masak, bahan
        private static readonly (string name, int price, ToolType tool, float secs, string[] items)[] BaseRecipes =
        {
            ("Nasi Goreng", 55, ToolType.Penggorengan, 6f, new[] { "Beras", "Telur", "Bumbu" }),
            ("Ayam Goreng", 80, ToolType.Penggorengan, 7f, new[] { "Ayam", "Minyak" }),
            ("Ikan Goreng", 60, ToolType.Penggorengan, 6f, new[] { "Ikan", "Bumbu" }),
            ("Sup Sayur", 35, ToolType.Panci, 5f, new[] { "Sayur", "Wortel" }),
            ("Salad Segar", 45, ToolType.Talenan, 4f, new[] { "Sayur", "Tomat", "Wortel" }),
            ("Urap Bayam", 40, ToolType.Talenan, 4f, new[] { "Bayam", "Wortel", "Bumbu" }),
            ("Orek Tempe", 45, ToolType.Penggorengan, 5f, new[] { "Tempe", "Kecap Manis", "Cabai" }),
            ("Tahu Goreng", 35, ToolType.Penggorengan, 4f, new[] { "Tahu", "Minyak" }),
        };

        [MenuItem("Rolling Kitchen/Build Food Truck")]
        public static void Run()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("FoodTruck.unity belum ada. Jalankan Rolling Kitchen > Setup Scenes dulu.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildPasarScene.CreateIngredients();
            BuildPasarScene.CreateSquareSprite();
            CreateBaseRecipes();
            CreateItemPrefab();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!BuildGuard.Allow("Food Truck", Object.FindAnyObjectByType<FoodTruckController>() != null)) return;

            var square = AssetDatabase.LoadAssetAtPath<Sprite>(BuildPasarScene.SquarePath);
            var itemPrefab = AssetDatabase.LoadAssetAtPath<Button>(ItemPrefabPath);
            var recipes = LoadRecipes();
            var background = ArtLayout.ImportSprite(BackgroundPath, 25);
            if (square == null || itemPrefab == null || recipes.Length == 0 || background == null)
            {
                Debug.LogError("Gagal memuat sprite, prefab ShelfItem, resep, atau latar Food Truck.");
                return;
            }

            foreach (var c in Object.FindObjectsByType<FoodTruckController>())
                if (c != null) Object.DestroyImmediate(c.gameObject);
            var oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

            if (Object.FindAnyObjectByType<GameManager>() == null)
                new GameObject("GameManager (uji)").AddComponent<GameManager>();

            BuildPasarScene.SetupCamera();
            BuildPasarScene.BuildEventSystem();
            BuildUi(square, background, itemPrefab, recipes);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Rolling Kitchen: Food Truck dibangun. Play di scene ini memberi stok uji otomatis.");
        }

        [MenuItem("Rolling Kitchen/Build Rekap")]
        public static void RunRekap()
        {
            if (!File.Exists(RekapPath))
            {
                Debug.LogError("Rekap.unity belum ada. Jalankan Rolling Kitchen > Setup Scenes dulu.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(RekapPath, OpenSceneMode.Single);
            if (!BuildGuard.Allow("Rekap", Object.FindAnyObjectByType<RekapView>() != null)) return;
            foreach (var v in Object.FindObjectsByType<RekapView>())
                if (v != null) Object.DestroyImmediate(v.GetComponentInParent<Canvas>().gameObject);

            if (Object.FindAnyObjectByType<GameManager>() == null)
                new GameObject("GameManager (uji)").AddComponent<GameManager>();
            BuildPasarScene.SetupCamera();
            BuildPasarScene.BuildEventSystem();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var root = new GameObject("Rekap", typeof(RectTransform), typeof(RekapView));
            root.transform.SetParent(canvasGo.transform, false);
            BuildPasarScene.Stretch((RectTransform)root.transform);

            // Latar selayar (gambar dari GameArt > Rekap Background; kosong = warna malam).
            var bg = new GameObject("Latar", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(root.transform, false);
            BuildPasarScene.Stretch((RectTransform)bg.transform);
            bg.GetComponent<Image>().color = new Color(0.09f, 0.07f, 0.13f);

            // Kartu rekap di tengah.
            var card = new GameObject("Kartu", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            card.GetComponent<Image>().color = new Color(0.1f, 0.08f, 0.08f, 1f); // opak: di ruang warna linear alpha < 1 tampak tembus
            UiSkin.Tag(card, UiRole.Panel);
            BuildPasarScene.Anchor((RectTransform)card.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1160, 860));

            var title = BuildPasarScene.MakeText(card.transform, "Judul", 56, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Anchor(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1000, 80));

            // Tiga bintang di bawah judul.
            var starImgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject($"Bintang {i + 1}", typeof(RectTransform), typeof(Image));
                s.transform.SetParent(card.transform, false);
                starImgs[i] = s.GetComponent<Image>();
                starImgs[i].raycastTarget = false;
                BuildPasarScene.Anchor((RectTransform)s.transform, new Vector2(0.5f, 1), new Vector2((i - 1) * 150, -175), new Vector2(96, 96));
                ((RectTransform)s.transform).pivot = new Vector2(0.5f, 0.5f);
            }

            var body = BuildPasarScene.MakeText(card.transform, "Isi", 34, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Anchor(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1080, 440));
            body.enableAutoSizing = true;
            body.fontSizeMin = 20;
            body.fontSizeMax = 34;
            body.lineSpacing = 60f; // font piksel rapat: beri jarak antarbaris

            var btn = new GameObject("Lanjut", typeof(RectTransform), typeof(Image), typeof(Button));
            btn.transform.SetParent(card.transform, false);
            btn.GetComponent<Image>().color = new Color(0.2f, 0.6f, 0.9f);
            UiSkin.Tag(btn, UiRole.Button);
            BuildPasarScene.Anchor((RectTransform)btn.transform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(560, 84));
            var label = BuildPasarScene.MakeText(btn.transform, "Label", 30, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Stretch(label.rectTransform);

            var view = root.GetComponent<RekapView>();
            var so = new SerializedObject(view);
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("continueLabel").objectReferenceValue = label;
            so.FindProperty("background").objectReferenceValue = bg.GetComponent<Image>();
            var sp = so.FindProperty("stars");
            sp.arraySize = 3;
            for (int i = 0; i < 3; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(btn.GetComponent<Button>().onClick, view.Continue);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Rolling Kitchen: Rekap dibangun.");
        }

        // ---------- Aset ----------

        private static void CreateBaseRecipes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder(RecipeDir)) AssetDatabase.CreateFolder("Assets/Data", "Recipes");

            foreach (var def in BaseRecipes)
            {
                string path = $"{RecipeDir}/{def.name}.asset";
                if (AssetDatabase.LoadAssetAtPath<RecipeData>(path) != null) continue;

                var r = ScriptableObject.CreateInstance<RecipeData>();
                r.displayName = def.name;
                r.sellPrice = def.price;
                r.tool = def.tool;
                r.cookSeconds = def.secs;
                r.isSpecial = false;
                var entries = new RecipeData.Entry[def.items.Length];
                for (int i = 0; i < entries.Length; i++)
                {
                    entries[i].ingredient = AssetDatabase.LoadAssetAtPath<IngredientData>($"{BuildPasarScene.DataDir}/{def.items[i]}.asset");
                    entries[i].amount = 1;
                }
                r.ingredients = entries;
                AssetDatabase.CreateAsset(r, path);
            }

            // Resep Spesial contoh: pastikan alat masaknya masuk akal (aset lama dibuat sebelum ada field tool).
            SetTool("Capcay Laut Spesial", ToolType.Panci);
            AssetDatabase.SaveAssets();
        }

        private static void SetTool(string name, ToolType tool)
        {
            var r = AssetDatabase.LoadAssetAtPath<RecipeData>($"{RecipeDir}/{name}.asset");
            if (r == null || r.tool == tool) return;
            r.tool = tool;
            EditorUtility.SetDirty(r);
        }

        private static RecipeData[] LoadRecipes()
        {
            var list = new List<RecipeData>();
            foreach (var guid in AssetDatabase.FindAssets("t:RecipeData", new[] { RecipeDir }))
            {
                var r = AssetDatabase.LoadAssetAtPath<RecipeData>(AssetDatabase.GUIDToAssetPath(guid));
                if (r != null) list.Add(r);
            }
            return list.ToArray();
        }

        internal static Button CreateItemPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Button>(ItemPrefabPath);
            if (existing != null)
            {
                UiSkinEditor.EnsurePrefabTag(ItemPrefabPath, UiRole.Slot);
                return AssetDatabase.LoadAssetAtPath<Button>(ItemPrefabPath);
            }

            var root = new GameObject("ShelfItem", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            root.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);
            var le = root.GetComponent<LayoutElement>();
            le.minWidth = 70f;
            le.preferredWidth = 110f;
            le.preferredHeight = 70f;
            var label = BuildPasarScene.MakeText(root.transform, "Label", 20, TextAlignmentOptions.Center, 0f);
            label.color = Color.black;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 22;
            BuildPasarScene.Stretch(label.rectTransform);
            UiSkin.Tag(root, UiRole.Slot);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ItemPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Button>();
        }

        // ---------- UI ----------

        private static void BuildUi(Sprite square, Sprite background, Button itemPrefab, RecipeData[] recipes)
        {
            var canvasGo = BuildPasarScene.CreateCanvasWithHud("Q/W/E/R: QTE   Esc: jeda", out _);
            var root = canvasGo.transform;

            // Food Truck sudah punya rak sendiri: bar stok HUD tidak perlu.
            var hud = canvasGo.GetComponentInChildren<HudView>();
            var hso = new SerializedObject(hud);
            hso.FindProperty("showStock").boolValue = false;
            var oldStock = hso.FindProperty("stockBar").objectReferenceValue as RectTransform;
            if (oldStock != null) Object.DestroyImmediate(oldStock.gameObject);
            hso.FindProperty("stockBar").objectReferenceValue = null;
            hso.ApplyModifiedPropertiesWithoutUndo();

            // Latar belakang truk (pixel art 480x270, direntangkan tepat 4x).
            var bg = Panel(root, square, "Latar", 0, 0, 480, 270, Color.white, false);
            bg.GetComponent<Image>().sprite = background;
            bg.transform.SetAsFirstSibling();

            // Rak bahan: 3 bukaan lemari kiri (Sayur / Daging+Ikan / Lainnya).
            var shelves = new Transform[3];
            var shelfRects = new[] { new Vector4(17, 36, 155, 71), new Vector4(17, 78, 155, 109), new Vector4(17, 116, 155, 147) };
            for (int i = 0; i < 3; i++)
            {
                var s = Panel(root, square, $"Rak {i + 1}", shelfRects[i].x, shelfRects[i].y, shelfRects[i].z, shelfRects[i].w, new Color(0f, 0f, 0f, 0f), false);
                var h = s.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 4f;
                h.padding = new RectOffset(4, 4, 4, 4);
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = true;
                shelves[i] = s.transform;
            }

            // Pelanggan di jendela (kaca x172-402, y30-190).
            var slots = new[]
            {
                MakeCustomer(root, square, 180, 54, "Pelanggan 1"),
                MakeCustomer(root, square, 257, 46, "Pelanggan 2"),
                MakeCustomer(root, square, 334, 54, "Pelanggan 3"),
            };

            // Tiket pesanan di kertas kanan atas; celemek = Kain pembersih.
            var tickets = Panel(root, square, "Tiket", 407, 18, 478, 100, new Color(1f, 0.97f, 0.82f, 0.93f), false);
            var ticketText = BuildPasarScene.MakeText(tickets.transform, "Teks", 18, TextAlignmentOptions.TopLeft, 0f);
            ticketText.color = Color.black;
            ticketText.enableAutoSizing = true;
            ticketText.fontSizeMin = 12;
            ticketText.fontSizeMax = 18;
            BuildPasarScene.Stretch(ticketText.rectTransform);
            ticketText.rectTransform.offsetMin = new Vector2(8, 8);
            ticketText.rectTransform.offsetMax = new Vector2(-8, -8);
            var cloth = Panel(root, square, "Kain", 412, 104, 454, 153, new Color(1f, 1f, 1f, 0f), true);
            Caption(cloth.transform, "Kain (bersihkan)");

            // Alat masak di meja: dua kompor + talenan di atas laci.
            var toolSlots = new[]
            {
                MakeTool(root, square, ToolType.Penggorengan, 158, 205, 236, 256),
                MakeTool(root, square, ToolType.Panci, 242, 205, 313, 256),
                MakeTool(root, square, ToolType.Talenan, 316, 203, 367, 256),
            };
            // Gambar kompor + alat (Assets/Art/Alat) di belakang tombol alat.
            CookwareArt.PlaceInFoodTruck(root);

            // Wadah hidangan: meja baja kanan bawah (juga tempat melepas hidangan yang diseret dari alat).
            var wr = CookwareArt.WadahRect; // sekat kanan untuk tumpukan kemasan
            var wadah = Panel(root, square, "Wadah", wr.xMin, wr.yMin, wr.xMax, wr.yMax, new Color(0f, 0f, 0f, 0.25f), true);
            Object.DestroyImmediate(wadah.GetComponent<Button>());
            var wh = wadah.AddComponent<HorizontalLayoutGroup>();
            wh.spacing = 4f;
            wh.padding = new RectOffset(6, 6, 6, 6);
            wh.childControlWidth = wh.childControlHeight = true;
            wh.childForceExpandWidth = false;
            wh.childForceExpandHeight = true;
            var wadahLabel = BuildPasarScene.MakeText(root, "Label Wadah", 18, TextAlignmentOptions.BottomLeft, 0f);
            Place(wadahLabel.rectTransform, 370, 196, 478, 205);
            wadahLabel.text = "Wadah: klik hidangan, lalu pelanggan";

            // Teks status.
            var timer = BuildPasarScene.MakeText(root, "Waktu", 30, TextAlignmentOptions.Center, 0f);
            // Di pita gelap atas, sebelah papan hari: tidak tertutup kotak petunjuk tutorial.
            Place(timer.rectTransform, 82, 3, 165, 15);
            timer.alignment = TextAlignmentOptions.Left;
            var combo = BuildPasarScene.MakeText(root, "Combo", 30, TextAlignmentOptions.Center, 0f);
            combo.color = new Color(1f, 0.9f, 0.3f);
            Place(combo.rectTransform, 172, 170, 402, 180);
            // Pita pesan di pita bawah (di bawah alat masak, kanan petunjuk kontrol): tidak menimpa slider QTE.
            var message = BuildPasarScene.MakeText(root, "Pesan", 26, TextAlignmentOptions.Center, 0f);
            Place(message.rectTransform, MessageRect.x, MessageRect.y, MessageRect.xMax, MessageRect.yMax);
            var mbg = Panel(root, square, "Pesan BG", MessageRect.x, MessageRect.y, MessageRect.xMax, MessageRect.yMax,
                            new Color(0f, 0f, 0f, 0.45f), false);
            mbg.transform.SetSiblingIndex(message.transform.GetSiblingIndex());

            // Ringkasan akhir servis.
            var summary = Panel(root, square, "Ringkasan", 130, 50, 350, 200, new Color(0.05f, 0.05f, 0.08f, 0.97f), false);
            summary.GetComponent<Image>().raycastTarget = true; // menahan klik ke meja di belakang
            UiSkin.Tag(summary, UiRole.Panel);
            var sText = BuildPasarScene.MakeText(summary.transform, "Teks", 34, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Stretch(sText.rectTransform);
            sText.rectTransform.offsetMax = new Vector2(0, -20);
            sText.rectTransform.offsetMin = new Vector2(0, 120);
            var cont = Panel(summary.transform, square, "Lanjut", 0, 0, 10, 10, new Color(0.2f, 0.6f, 0.9f), true);
            UiSkin.Tag(cont, UiRole.Button);
            BuildPasarScene.Anchor((RectTransform)cont.transform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(340, 70));
            var cLabel = BuildPasarScene.MakeText(cont.transform, "Label", 30, TextAlignmentOptions.Center, 0f);
            cLabel.text = "Lanjut";
            BuildPasarScene.Stretch(cLabel.rectTransform);

            // Controller.
            var ctrlGo = new GameObject("FoodTruckController", typeof(FoodTruckController));
            var so = new SerializedObject(ctrlGo.GetComponent<FoodTruckController>());

            var ts = so.FindProperty("tools");
            ts.arraySize = toolSlots.Length;
            for (int i = 0; i < toolSlots.Length; i++)
            {
                var p = ts.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("tool").enumValueIndex = (int)toolSlots[i].tool;
                p.FindPropertyRelative("button").objectReferenceValue = toolSlots[i].button;
                p.FindPropertyRelative("status").objectReferenceValue = toolSlots[i].status;
                p.FindPropertyRelative("progress").objectReferenceValue = toolSlots[i].progress;
                p.FindPropertyRelative("highlight").objectReferenceValue = toolSlots[i].highlight;
                p.FindPropertyRelative("qtePrompt").objectReferenceValue = toolSlots[i].qtePrompt;
                p.FindPropertyRelative("qteText").objectReferenceValue = toolSlots[i].qteText;
                p.FindPropertyRelative("qteButton").objectReferenceValue = toolSlots[i].qteButton;
                p.FindPropertyRelative("dishIcon").objectReferenceValue = toolSlots[i].dishIcon;
            }
            var cs = so.FindProperty("customers");
            cs.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                var p = cs.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("root").objectReferenceValue = slots[i].root;
                p.FindPropertyRelative("button").objectReferenceValue = slots[i].button;
                p.FindPropertyRelative("figure").objectReferenceValue = slots[i].figure;
                p.FindPropertyRelative("fallback").objectReferenceValue = slots[i].fallback;
                p.FindPropertyRelative("fallbackBody").objectReferenceValue = slots[i].fallbackBody;
                p.FindPropertyRelative("nameText").objectReferenceValue = slots[i].nameText;
                p.FindPropertyRelative("orderText").objectReferenceValue = slots[i].orderText;
                p.FindPropertyRelative("orderIcon").objectReferenceValue = slots[i].orderIcon;
                p.FindPropertyRelative("patienceFill").objectReferenceValue = slots[i].patienceFill;
            }
            var sh = so.FindProperty("shelfParents");
            sh.arraySize = 3;
            for (int i = 0; i < 3; i++) sh.GetArrayElementAtIndex(i).objectReferenceValue = shelves[i];

            so.FindProperty("dishParent").objectReferenceValue = wadah.transform;
            so.FindProperty("listItemPrefab").objectReferenceValue = itemPrefab;
            so.FindProperty("clothButton").objectReferenceValue = cloth.GetComponent<Button>();
            so.FindProperty("ticketText").objectReferenceValue = ticketText;
            so.FindProperty("timerText").objectReferenceValue = timer;
            so.FindProperty("messageText").objectReferenceValue = message;
            so.FindProperty("comboText").objectReferenceValue = combo;
            so.FindProperty("summaryPanel").objectReferenceValue = summary;
            so.FindProperty("summaryText").objectReferenceValue = sText;
            so.FindProperty("continueButton").objectReferenceValue = cont.GetComponent<Button>();
            var rp = so.FindProperty("allRecipes");
            rp.arraySize = recipes.Length;
            for (int i = 0; i < recipes.Length; i++) rp.GetArrayElementAtIndex(i).objectReferenceValue = recipes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            // Slider QTE, bingkai bar, dan penanda gambar GameArt: dibuat sekarang agar tersimpan dan bisa diedit.
            ctrlGo.GetComponent<FoodTruckController>().BuildMissingParts();
            AssignWindowViews(Object.FindAnyObjectByType<LatarWaktu>());
        }

        /// <summary>Isi gambar pagi/siang/sore/malam jendela dari Assets/Art/Backgrounds/jendela-*.png (yang ada saja).</summary>
        internal static void AssignWindowViews(LatarWaktu view)
        {
            if (view == null || view.daftar == null) return;
            foreach (var w in view.daftar)
            {
                if (w == null || string.IsNullOrEmpty(w.nama)) continue;
                string path = $"Assets/Art/Backgrounds/jendela-{w.nama.ToLowerInvariant()}.png";
                if (System.IO.File.Exists(path)) w.gambar = ArtLayout.ImportSprite(path, 25);
            }
            EditorUtility.SetDirty(view);
            view.Terapkan();
        }

        private static FoodTruckController.CustomerSlot MakeCustomer(Transform root, Sprite square, float x, float y, string name)
        {
            var slot = new FoodTruckController.CustomerSlot();
            // Satuan = piksel latar (x4 di layar); slot 64 x 134.
            var go = Panel(root, square, name, x, y, x + 64, y + 134, new Color(0, 0, 0, 0), false);
            slot.root = go;

            // Papan info di atas kepala: bar kesabaran + nama/tipe + pesanan.
            var info = Panel(go.transform, square, "Info", 0, 0, 64, 34, new Color(0.05f, 0.05f, 0.08f, 0.75f), false);
            var barBg = Panel(info.transform, square, "Kesabaran BG", 2, 2, 62, 5, new Color(0.15f, 0.15f, 0.15f, 0.9f), false);
            var fill = Panel(barBg.transform, square, "Kesabaran", 0, 0, 60, 3, new Color(0.3f, 0.85f, 0.4f), false);
            BuildPasarScene.Stretch((RectTransform)fill.transform);
            var img = fill.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            slot.patienceFill = img;

            slot.nameText = BuildPasarScene.MakeText(info.transform, "Nama", 20, TextAlignmentOptions.Center, 0f);
            slot.nameText.enableAutoSizing = true;
            slot.nameText.fontSizeMin = 12;
            slot.nameText.fontSizeMax = 20;
            Place(slot.nameText.rectTransform, 1, 7, 63, 21);
            slot.orderText = BuildPasarScene.MakeText(info.transform, "Pesanan", 20, TextAlignmentOptions.Center, 0f);
            slot.orderText.color = new Color(1f, 0.95f, 0.5f);
            slot.orderText.enableAutoSizing = true;
            slot.orderText.fontSizeMin = 12;
            slot.orderText.fontSizeMax = 20;
            Place(slot.orderText.rectTransform, 1, 22, 63, 33);
            // Ikon pesanan (tampil bila resep punya ikon).
            var orderIcon = Panel(info.transform, square, "Ikon Pesanan", 2, 22, 13, 33, Color.white, false);
            slot.orderIcon = orderIcon.GetComponent<Image>();
            slot.orderIcon.preserveAspect = true;
            orderIcon.SetActive(false);

            // Sosok pelanggan (klik atau lepas hidangan di sini). Gambarnya dari GameArt > Customers.
            var fig = Panel(go.transform, square, "Sosok", 4, 38, 60, 134, new Color(1f, 1f, 1f, 0f), true);
            slot.button = fig.GetComponent<Button>();
            slot.figure = fig.GetComponent<Image>();

            // Cadangan bila belum ada gambar: kepala + badan kotak; warna badan = tipe pelanggan.
            var fallback = new GameObject("Cadangan", typeof(RectTransform));
            fallback.transform.SetParent(fig.transform, false);
            BuildPasarScene.Stretch((RectTransform)fallback.transform);
            Panel(fallback.transform, square, "Kepala", 18, 2, 38, 22, new Color(0.9f, 0.75f, 0.6f), false);
            var body = Panel(fallback.transform, square, "Badan", 12, 23, 44, 96, new Color(0.35f, 0.5f, 0.8f), false);
            slot.fallback = fallback;
            slot.fallbackBody = body.GetComponent<Image>();
            return slot;
        }

        private static FoodTruckController.ToolSlot MakeTool(Transform root, Sprite square, ToolType tool, float x1, float y1, float x2, float y2)
        {
            var slot = new FoodTruckController.ToolSlot { tool = tool };
            // Tombol transparan di atas gambar alat (Image alpha 0 tetap menerima klik).
            var go = Panel(root, square, tool.ToString(), x1, y1, x2, y2, new Color(1f, 1f, 1f, 0f), true);
            slot.button = go.GetComponent<Button>();

            var hl = Panel(go.transform, square, "Sorotan", 0, 0, 10, 10, new Color(1f, 0.9f, 0.2f, 0.3f), false);
            BuildPasarScene.Stretch((RectTransform)hl.transform);
            hl.GetComponent<Image>().raycastTarget = false;
            slot.highlight = hl.GetComponent<Image>();

            // Ikon hidangan yang sedang dimasak / siap diangkat (tampil bila resep punya ikon).
            var dish = Panel(go.transform, square, "Ikon Hidangan", 0, 0, 10, 10, Color.white, false);
            BuildPasarScene.Anchor((RectTransform)dish.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(96, 96));
            slot.dishIcon = dish.GetComponent<Image>();
            slot.dishIcon.preserveAspect = true;
            dish.SetActive(false);

            var prog = Panel(go.transform, square, "Progres", 0, 0, 10, 10, new Color(0.3f, 0.85f, 0.4f, 0.8f), false);
            var pr = (RectTransform)prog.transform;
            pr.anchorMin = new Vector2(0, 0);
            pr.anchorMax = new Vector2(1, 0);
            pr.pivot = new Vector2(0.5f, 0);
            pr.offsetMin = new Vector2(0, 0);
            pr.offsetMax = new Vector2(0, 14);
            var pi = prog.GetComponent<Image>();
            pi.type = Image.Type.Filled;
            pi.fillMethod = Image.FillMethod.Horizontal;
            pi.fillAmount = 0f;
            pi.raycastTarget = false;
            slot.progress = pi;

            // Status di pita gelap bawah alat agar terbaca di atas gambar.
            var strip = Panel(go.transform, square, "Pita Status", 0, 0, 10, 10, new Color(0f, 0f, 0f, 0.6f), false);
            var srt = (RectTransform)strip.transform;
            srt.anchorMin = new Vector2(0, 0);
            srt.anchorMax = new Vector2(1, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.offsetMin = new Vector2(0, 14);
            srt.offsetMax = new Vector2(0, 70);
            slot.status = BuildPasarScene.MakeText(strip.transform, "Status", 18, TextAlignmentOptions.Center, 0f);
            slot.status.enableAutoSizing = true;
            slot.status.fontSizeMin = 12;
            slot.status.fontSizeMax = 18;
            BuildPasarScene.Stretch(slot.status.rectTransform);

            // Prompt QTE di atas alat (tombol, bisa diklik sebagai pengganti keyboard).
            var qte = Panel(go.transform, square, "QTE", 0, 0, 10, 10, new Color(0.95f, 0.3f, 0.2f), true);
            BuildPasarScene.Anchor((RectTransform)qte.transform, new Vector2(0.5f, 1), new Vector2(0, 20), new Vector2(200, 54));
            ((RectTransform)qte.transform).pivot = new Vector2(0.5f, 0);
            var qt = BuildPasarScene.MakeText(qte.transform, "Teks", 24, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Stretch(qt.rectTransform);
            slot.qtePrompt = qte;
            slot.qteText = qt;
            slot.qteButton = qte.GetComponent<Button>();
            return slot;
        }

        // ---------- Util ----------

        // Label kecil di pita gelap bagian bawah sebuah tombol transparan.
        private static void Caption(Transform parent, string text)
        {
            var go = new GameObject("Keterangan", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            go.GetComponent<Image>().raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(0, 30);
            var t = BuildPasarScene.MakeText(go.transform, "Teks", 18, TextAlignmentOptions.Center, 0f);
            t.text = text;
            BuildPasarScene.Stretch(t.rectTransform);
        }

        // Panel berwarna di posisi sketsa (px kiri-atas ke kanan-bawah); opsional dijadikan tombol.
        private static GameObject Panel(Transform parent, Sprite square, string name, float x1, float y1, float x2, float y2, Color color, bool button)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = square;
            img.color = color;
            img.raycastTarget = button;
            if (button) go.AddComponent<Button>();
            Place((RectTransform)go.transform, x1, y1, x2, y2);
            return go;
        }

        // Pita pesan (piksel latar 480 x 270): x 140-440, y 258-269.
        internal static readonly Rect MessageRect = Rect.MinMaxRect(140, 258, 440, 269);

        /// <summary>Pindahkan pita pesan di scene FoodTruck yang sudah ada ke posisi MessageRect.</summary>
        internal static void PlaceMessage(RectTransform message, RectTransform background)
        {
            if (message) Place(message, MessageRect.x, MessageRect.y, MessageRect.xMax, MessageRect.yMax);
            if (background) Place(background, MessageRect.x, MessageRect.y, MessageRect.xMax, MessageRect.yMax);
        }

        private static void Place(RectTransform rt, float x1, float y1, float x2, float y2)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x1 * Sx, -y1 * Sy);
            rt.sizeDelta = new Vector2((x2 - x1) * Sx, (y2 - y1) * Sy);
        }
    }
}
