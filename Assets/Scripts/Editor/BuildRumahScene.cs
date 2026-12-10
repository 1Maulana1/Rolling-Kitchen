using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen.EditorTools
{
    /// <summary>
    /// Membangun scene Rumah placeholder (top-down): pintu ke Pasar dan Food Truck, dapur untuk
    /// Eksperimen Dapur, dan resep spesial contoh. Aset yang ada tidak ditimpa; objek scene lama dibangun ulang.
    /// </summary>
    public static class BuildRumahScene
    {
        private const string ScenePath = "Assets/Scenes/Rumah.unity";
        private const string RecipeDir = "Assets/Data/Recipes";
        private const string ItemPrefabPath = "Assets/Prefabs/ShelfItem.prefab"; // kotak item yang sama dengan rak Food Truck
        private const string WorldName = "Rumah World";
        private const string TargetBoardPath = "Assets/Art/Props/papan-target.png";

        // Latar pixel art 480x270; 25 px = 1 unit -> dunia 19.2 x 10.8 (pas satu layar, kamera diam).
        private const string BackgroundPath = "Assets/Art/Backgrounds/bg-rumah-v2.png";
        private static readonly ArtLayout Art = new ArtLayout(480, 270, 25);

        // Rintangan dari gambar (x1,y1,x2,y2 piksel, asal kiri-atas).
        private static readonly (string name, Vector4 r)[] Solids =
        {
            // Dinding luar
            ("Dinding atas", new Vector4(0, 0, 480, 5)), ("Dinding bawah", new Vector4(0, 255, 480, 270)),
            ("Dinding kiri", new Vector4(0, 0, 14, 270)), ("Dinding kanan", new Vector4(466, 0, 480, 270)),
            // Sekat kamar atas dan dinding tengah (celah = pintu dapur x92-117, kamar mandi x236-259, kamar x362-387)
            ("Sekat dapur|kamar mandi", new Vector4(200, 0, 206, 124)), ("Sekat kamar mandi|kamar", new Vector4(290, 0, 296, 124)),
            ("Dinding tengah 1", new Vector4(14, 112, 92, 124)), ("Dinding tengah 2", new Vector4(117, 112, 236, 124)),
            ("Dinding tengah 3", new Vector4(259, 112, 362, 124)), ("Dinding tengah 4", new Vector4(387, 112, 466, 124)),
            // Dapur
            ("Kulkas", new Vector4(14, 5, 38, 45)), ("Meja dapur", new Vector4(38, 5, 200, 43)),
            ("Meja makan dapur", new Vector4(60, 62, 151, 92)), ("Tempat sampah", new Vector4(183, 90, 198, 110)),
            // Kamar mandi
            ("Wastafel", new Vector4(206, 5, 234, 38)), ("Bak mandi", new Vector4(238, 5, 290, 53)),
            ("Kloset", new Vector4(206, 84, 229, 101)), ("Sekat kloset", new Vector4(235, 90, 239, 112)),
            ("Pot kamar mandi", new Vector4(275, 88, 290, 110)),
            // Kamar tidur
            ("Lemari", new Vector4(296, 5, 341, 46)), ("Meja lampu", new Vector4(379, 22, 398, 41)),
            ("Kasur", new Vector4(397, 5, 466, 98)), ("Meja belajar", new Vector4(299, 73, 326, 97)),
            // Ruang tamu
            ("Rak buku", new Vector4(17, 124, 82, 138)), ("Rak TV", new Vector4(282, 124, 353, 137)),
            ("Buku resep", new Vector4(184, 128, 208, 152)), ("Lampu", new Vector4(424, 128, 446, 153)),
            ("Meja makan", new Vector4(90, 156, 181, 214)), ("Meja kopi", new Vector4(341, 171, 390, 197)),
            ("Sofa", new Vector4(313, 213, 418, 246)),
            ("Pot kiri", new Vector4(17, 228, 39, 251)), ("Pot tengah", new Vector4(209, 230, 231, 253)),
            ("Pot kanan", new Vector4(443, 228, 465, 251)),
        };

        // nama resep, harga jual, bahan (nama aset di Assets/Data/Ingredients).
        // Bahan resep spesial harus berbeda dari resep dasar dengan alat yang sama (kalau sama, resep spesial
        // menggantikan resep dasar di Food Truck), maksimal 3 bahan (slot Eksperimen Dapur), dan harganya lebih tinggi.
        private static readonly (string name, int price, ToolType tool, float secs, string[] items)[] SpecialRecipes =
        {
            ("Nasi Goreng Spesial", 85, ToolType.Penggorengan, 5f, new[] { "Beras", "Telur", "Sosis" }),
            ("Ayam Goreng Spesial", 110, ToolType.Penggorengan, 5f, new[] { "Ayam", "Bumbu", "Minyak" }),
            ("Capcay Laut Spesial", 70, ToolType.Panci, 5f, new[] { "Sayur", "Wortel", "Udang" }),
            ("Sop Daging Spesial", 120, ToolType.Panci, 7f, new[] { "Sapi", "Wortel", "Bumbu" }),
            ("Cumi Goreng Spesial", 110, ToolType.Penggorengan, 6f, new[] { "Cumi", "Telur", "Minyak" }),
            ("Rendang", 140, ToolType.Panci, 8f, new[] { "Sapi", "Santan", "Cabai" }),
            ("Opor Ayam", 115, ToolType.Panci, 7f, new[] { "Ayam", "Santan", "Bumbu" }),
        };

        [MenuItem("Rolling Kitchen/Build Rumah")]
        public static void Run()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Rumah.unity belum ada. Jalankan Rolling Kitchen > Setup Scenes dulu.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildPasarScene.CreateIngredients();
            BuildPasarScene.CreateSquareSprite();
            BuildFoodTruckScene.CreateItemPrefab();
            CreateRecipes();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!BuildGuard.Allow("Rumah", Object.FindAnyObjectByType<ExperimentView>() != null)) return;

            // Muat ulang aset dari disk setelah scene terbuka (aset baru di-unload saat pindah scene).
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(BuildPasarScene.SquarePath);
            var itemPrefab = AssetDatabase.LoadAssetAtPath<Button>(ItemPrefabPath);
            var recipes = CreateRecipes();
            var background = ArtLayout.ImportSprite(BackgroundPath, Art.Ppu);
            if (square == null || itemPrefab == null || background == null || System.Array.Exists(recipes, r => r == null))
            {
                Debug.LogError("Gagal memuat sprite, prefab ShelfItem, latar Rumah, atau resep contoh.");
                return;
            }

            // Buang hasil build sebelumnya.
            foreach (var v in Object.FindObjectsByType<ExperimentView>())
            {
                if (v == null) continue;
                var c = v.GetComponentInParent<Canvas>();
                if (c != null) Object.DestroyImmediate(c.gameObject);
            }
            var old = GameObject.Find(WorldName);
            if (old != null) Object.DestroyImmediate(old);

            if (Object.FindAnyObjectByType<GameManager>() == null)
                new GameObject("GameManager (uji)").AddComponent<GameManager>();

            BuildPasarScene.SetupCamera();
            Camera.main.backgroundColor = new Color(0.44f, 0.35f, 0.3f);
            var oldFollow = Camera.main.GetComponent<CameraFollow2D>();
            if (oldFollow != null) Object.DestroyImmediate(oldFollow);
            BuildPasarScene.BuildEventSystem();

            var player = BuildWorld(square, background, out var station);
            BuildCanvas(player, station, itemPrefab, recipes, square);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Rolling Kitchen: Rumah dibangun. Pintu kiri = Pasar, kanan = Food Truck, oranye = Dapur.");
        }

        // ---------- Aset ----------

        private static RecipeData[] CreateRecipes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder(RecipeDir)) AssetDatabase.CreateFolder("Assets/Data", "Recipes");

            var list = new RecipeData[SpecialRecipes.Length];
            for (int i = 0; i < SpecialRecipes.Length; i++)
            {
                string path = $"{RecipeDir}/{SpecialRecipes[i].name}.asset";
                var r = AssetDatabase.LoadAssetAtPath<RecipeData>(path);
                if (r == null)
                {
                    r = ScriptableObject.CreateInstance<RecipeData>();
                    r.displayName = SpecialRecipes[i].name;
                    r.sellPrice = SpecialRecipes[i].price;
                    r.isSpecial = true;
                    r.tool = SpecialRecipes[i].tool;
                    r.cookSeconds = SpecialRecipes[i].secs;
                    var entries = new RecipeData.Entry[SpecialRecipes[i].items.Length];
                    for (int k = 0; k < entries.Length; k++)
                    {
                        entries[k].ingredient = AssetDatabase.LoadAssetAtPath<IngredientData>($"{BuildPasarScene.DataDir}/{SpecialRecipes[i].items[k]}.asset");
                        entries[k].amount = 1;
                    }
                    r.ingredients = entries;
                    AssetDatabase.CreateAsset(r, path);
                }
                list[i] = r;
            }
            AssetDatabase.SaveAssets();
            return list;
        }

        // ---------- Dunia ----------

        private static PlayerController2D BuildWorld(Sprite square, Sprite background, out KitchenStation station)
        {
            var world = new GameObject(WorldName);
            Art.Picture(world.transform, "Latar Rumah", background, Vector2.zero, -10);

            var solids = new GameObject("Rintangan");
            solids.transform.SetParent(world.transform, false);
            foreach (var (name, r) in Solids) Art.Solid(solids.transform, name, r.x, r.y, r.z, r.w);

            // Pintu ke Pasar (kiri): hanya Pagi. Pintu ke Food Truck (kanan): Siang-Sore dan Malam.
            // Titik interaksinya di ambang pintu (bagian dalam dinding), gambar pintunya sudah ada di latar.
            MakeDoor(world.transform, "Pintu Pasar", Art.ToWorld(16, 178), GameScene.Pasar, "Pergi ke Pasar", true, false, false);
            MakeDoor(world.transform, "Pintu Food Truck", Art.ToWorld(464, 178), GameScene.FoodTruck, "Ke Food Truck", false, true, true);

            // Dapur (area eksperimen) = kompor di meja dapur.
            var kitchen = new GameObject("Dapur (Kompor)");
            kitchen.transform.SetParent(world.transform, false);
            kitchen.transform.position = Art.ToWorld(115, 40);
            station = kitchen.AddComponent<KitchenStation>();

            // Kasur = simpan permainan (didekati dari kaki kasur).
            var bed = new GameObject("Kasur (Simpan)");
            bed.transform.SetParent(world.transform, false);
            bed.transform.position = Art.ToWorld(431, 104);
            bed.AddComponent<Bed>();

            // Papan target: papan gabus di dinding ruang tamu (di atas meja makan), dibaca dari bawahnya.
            // Bergambar bila ada (Assets/Art/Props); bila tidak, kotak cokelat + teks.
            if (File.Exists(TargetBoardPath))
                Art.Picture(world.transform, "Papan Target (gambar)", ArtLayout.ImportSprite(TargetBoardPath, Art.Ppu), Art.ToWorld(150, 117), 1);
            else
                BuildTargetBlock(world.transform, square);
            var boardSpot = new GameObject("Papan Target");
            boardSpot.transform.SetParent(world.transform, false);
            boardSpot.transform.position = Art.ToWorld(150, 136);
            boardSpot.AddComponent<TargetBoard>();

            // Buku resep: dudukan buku di ruang tamu (didekati dari bawahnya).
            var book = new GameObject("Buku Resep");
            book.transform.SetParent(world.transform, false);
            book.transform.position = Art.ToWorld(196, 160);
            book.AddComponent<RecipeBookStand>();

            // Pemain mulai di ruang tamu, dekat pintu Pasar.
            return BuildPasarScene.MakePlayer(world.transform, square, Art.ToWorld(60, 190), PlayerSprites.Ppu / Art.Ppu);
        }

        private static void BuildTargetBlock(Transform parent, Sprite square)
        {
            var board = BuildPasarScene.MakeBlock(parent, square, "Papan Target (gambar)", Art.ToWorld(150, 117),
                new Vector2(1.6f, 0.5f), new Color(0.62f, 0.42f, 0.24f), 0f, 1, false);
            var boardText = new GameObject("Teks");
            boardText.transform.SetParent(board.transform, false);
            boardText.transform.localScale = new Vector3(1f / 1.6f, 1f / 0.5f, 1f);
            var bt = boardText.AddComponent<TextMeshPro>();
            bt.text = "TARGET";
            bt.fontSize = 2.6f;
            bt.fontStyle = FontStyles.Bold;
            bt.alignment = TextAlignmentOptions.Center;
            bt.color = new Color(1f, 0.95f, 0.8f);
            bt.sortingOrder = 2;
            ((RectTransform)boardText.transform).sizeDelta = new Vector2(1.6f, 0.5f);
        }

        private static void MakeDoor(Transform parent, string name, Vector2 pos, GameScene target, string label,
            bool pagi, bool siangSore, bool malam)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var door = go.AddComponent<Door>();
            var so = new SerializedObject(door);
            so.FindProperty("target").enumValueIndex = (int)target;
            so.FindProperty("label").stringValue = label;
            so.FindProperty("openInPagi").boolValue = pagi;
            so.FindProperty("openInSiangSore").boolValue = siangSore;
            so.FindProperty("openInMalam").boolValue = malam;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- UI ----------

        private static void BuildCanvas(PlayerController2D player, KitchenStation station, Button itemPrefab, RecipeData[] recipes, Sprite square)
        {
            var canvasGo = BuildPasarScene.CreateCanvasWithHud("WASD / Panah: gerak   E: interaksi   Esc: tutup", out var prompt);

            var uiGo = new GameObject("Eksperimen UI", typeof(RectTransform), typeof(ExperimentView));
            uiGo.transform.SetParent(canvasGo.transform, false);
            BuildPasarScene.Stretch((RectTransform)uiGo.transform);

            // Layar dapur selayar penuh. Latar dari GameArt > Experiment Background (kosong = warna dapur).
            var screen = new GameObject("Layar Eksperimen", typeof(RectTransform), typeof(Image));
            screen.transform.SetParent(uiGo.transform, false);
            BuildPasarScene.Stretch((RectTransform)screen.transform);
            var bg = screen.GetComponent<Image>();
            bg.color = new Color(0.17f, 0.12f, 0.1f, 1f);

            var title = BuildPasarScene.MakeText(screen.transform, "Judul", 44, TextAlignmentOptions.Center, 0f);
            title.text = "Eksperimen Dapur";
            BuildPasarScene.Anchor(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(1000, 70));

            // Kiri: rak bahan (kotak bisa diklik atau diseret ke wajan).
            var shelf = new GameObject("Rak Bahan", typeof(RectTransform), typeof(Image));
            shelf.transform.SetParent(screen.transform, false);
            shelf.GetComponent<Image>().color = new Color(0.1f, 0.08f, 0.08f, 0.92f);
            UiSkin.Tag(shelf, UiRole.Panel);
            BuildPasarScene.Anchor((RectTransform)shelf.transform, new Vector2(0, 0.5f), new Vector2(60, -10), new Vector2(640, 800));
            var shelfTitle = BuildPasarScene.MakeText(shelf.transform, "Judul", 30, TextAlignmentOptions.Center, 0f);
            shelfTitle.text = "Bahan";
            BuildPasarScene.Anchor(shelfTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(560, 50));
            var list = new GameObject("Daftar Bahan", typeof(RectTransform), typeof(GridLayoutGroup));
            list.transform.SetParent(shelf.transform, false);
            var lrt = (RectTransform)list.transform;
            BuildPasarScene.Stretch(lrt);
            lrt.offsetMin = new Vector2(20, 20);
            lrt.offsetMax = new Vector2(-20, -80);
            var grid = list.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(138, 150);
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            // Tengah-kanan: wajan (tempat melepas bahan) dengan 3 slot bahan di atasnya.
            var center = new Vector2(0.64f, 0.5f);
            var slotButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject($"Slot {i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
                s.transform.SetParent(screen.transform, false);
                s.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);
                UiSkin.Tag(s, UiRole.Slot);
                BuildPasarScene.Anchor((RectTransform)s.transform, center, new Vector2((i - 1) * 180, 270), new Vector2(150, 150));
                ((RectTransform)s.transform).pivot = new Vector2(0.5f, 0.5f);
                var sl = BuildPasarScene.MakeText(s.transform, "Label", 22, TextAlignmentOptions.Center, 0f);
                sl.enableAutoSizing = true;
                sl.fontSizeMin = 12;
                sl.fontSizeMax = 22;
                BuildPasarScene.Stretch(sl.rectTransform);
                slotButtons[i] = s.GetComponent<Button>();
            }

            var pot = new GameObject("Wajan", typeof(RectTransform), typeof(Image));
            pot.transform.SetParent(screen.transform, false);
            pot.GetComponent<Image>().color = new Color(0.22f, 0.22f, 0.25f, 1f);
            BuildPasarScene.Anchor((RectTransform)pot.transform, center, new Vector2(0, 40), new Vector2(520, 300));
            ((RectTransform)pot.transform).pivot = new Vector2(0.5f, 0.5f);
            var potLabel = BuildPasarScene.MakeText(pot.transform, "Label", 26, TextAlignmentOptions.Center, 0f);
            potLabel.text = "Wajan\n<size=70%>seret bahan ke sini</size>";
            potLabel.color = new Color(1f, 1f, 1f, 0.6f);
            BuildPasarScene.Stretch(potLabel.rectTransform);

            // Ikon resep yang berhasil dibuka (muncul di atas wajan).
            var resultIcon = new GameObject("Ikon Hasil", typeof(RectTransform), typeof(Image));
            resultIcon.transform.SetParent(screen.transform, false);
            resultIcon.GetComponent<Image>().raycastTarget = false;
            BuildPasarScene.Anchor((RectTransform)resultIcon.transform, center, new Vector2(0, 40), new Vector2(192, 192));
            ((RectTransform)resultIcon.transform).pivot = new Vector2(0.5f, 0.5f);
            resultIcon.SetActive(false);

            // Kompor di bawah wajan, di atas lemari oven latar.
            CookwareArt.PlaceInKitchen((RectTransform)pot.transform, (RectTransform)resultIcon.transform);

            // Bar mengaduk.
            var barBg = new GameObject("Bar Aduk", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(screen.transform, false);
            barBg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            BuildPasarScene.Anchor((RectTransform)barBg.transform, center, new Vector2(0, -140), new Vector2(520, 26));
            ((RectTransform)barBg.transform).pivot = new Vector2(0.5f, 0.5f);
            var fill = new GameObject("Isi", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(barBg.transform, false);
            BuildPasarScene.Stretch((RectTransform)fill.transform);
            ((RectTransform)fill.transform).offsetMin = new Vector2(3, 3);
            ((RectTransform)fill.transform).offsetMax = new Vector2(-3, -3);
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = square;
            fillImg.color = new Color(1f, 0.75f, 0.25f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;

            var result = BuildPasarScene.MakeText(screen.transform, "Hasil", 26, TextAlignmentOptions.Center, 0f);
            BuildPasarScene.Anchor(result.rectTransform, center, new Vector2(0, -230), new Vector2(1000, 130));
            result.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            result.enableAutoSizing = true;
            result.fontSizeMin = 16;
            result.fontSizeMax = 26;

            var cook = MakeButton(screen.transform, "Masak", new Color(0.85f, 0.35f, 0.2f), out _);
            BuildPasarScene.Anchor((RectTransform)cook.transform, new Vector2(center.x, 0), new Vector2(-170, 60), new Vector2(300, 84));
            ((RectTransform)cook.transform).pivot = new Vector2(0.5f, 0f);
            var close = MakeButton(screen.transform, "Tutup", new Color(0.4f, 0.4f, 0.45f), out var closeLabel);
            BuildPasarScene.Anchor((RectTransform)close.transform, new Vector2(center.x, 0), new Vector2(170, 60), new Vector2(300, 84));
            ((RectTransform)close.transform).pivot = new Vector2(0.5f, 0f);

            var view = uiGo.GetComponent<ExperimentView>();
            var vso = new SerializedObject(view);
            vso.FindProperty("panelRoot").objectReferenceValue = screen;
            vso.FindProperty("background").objectReferenceValue = bg;
            vso.FindProperty("itemParent").objectReferenceValue = list.transform;
            vso.FindProperty("itemButtonPrefab").objectReferenceValue = itemPrefab;
            var sp = vso.FindProperty("slots");
            sp.arraySize = slotButtons.Length;
            for (int i = 0; i < slotButtons.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = slotButtons[i];
            vso.FindProperty("pot").objectReferenceValue = pot.GetComponent<Image>();
            vso.FindProperty("potLabel").objectReferenceValue = potLabel;
            vso.FindProperty("progressFill").objectReferenceValue = fillImg;
            vso.FindProperty("resultText").objectReferenceValue = result;
            vso.FindProperty("resultIcon").objectReferenceValue = resultIcon.GetComponent<Image>();
            vso.FindProperty("cookButton").objectReferenceValue = cook;
            vso.FindProperty("closeLabel").objectReferenceValue = closeLabel;
            var rp = vso.FindProperty("specialRecipes");
            rp.arraySize = recipes.Length;
            for (int i = 0; i < recipes.Length; i++) rp.GetArrayElementAtIndex(i).objectReferenceValue = recipes[i];
            vso.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(cook.onClick, view.Cook);
            UnityEventTools.AddPersistentListener(close.onClick, view.Close);

            var sso = new SerializedObject(station);
            sso.FindProperty("view").objectReferenceValue = view;
            sso.ApplyModifiedPropertiesWithoutUndo();

            var pso = new SerializedObject(player);
            pso.FindProperty("promptText").objectReferenceValue = prompt;
            pso.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button MakeButton(Transform parent, string text, Color color, out TextMeshProUGUI label)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            UiSkin.Tag(go, UiRole.Button);
            label = BuildPasarScene.MakeText(go.transform, "Label", 26, TextAlignmentOptions.Center, 0f);
            label.text = text;
            BuildPasarScene.Stretch(label.rectTransform);
            return go.GetComponent<Button>();
        }
    }
}
