using System.IO;
using HexRoll.Game;
using HexRoll.UI;
using HexRoll.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HexRoll.EditorTools
{
    /// <summary>
    /// Menü: HexRoll > Sahneyi Kur. Oyun sahnesini (kamera, ışık, masa, tahta, zarlar, arayüz, kontrolcü)
    /// sıfırdan oluşturur, bağlantıları yapar ve Assets/_HexRoll/Scenes/Game.unity olarak kaydeder.
    /// </summary>
    public static class HexRollSceneBuilder
    {
        private const string Root = "Assets/_HexRoll";
        private const string ScenePath = Root + "/Scenes/Game.unity";
        private const string MaterialFolder = Root + "/Materials";

        private static readonly Color HudColor = new Color(0.08f, 0.09f, 0.13f, 0.85f);
        private static readonly Color Accent = new Color(0.16f, 0.6f, 0.95f);
        private static readonly Color ButtonDark = new Color(0.18f, 0.21f, 0.3f);
        private static readonly Color TextColor = new Color(0.93f, 0.95f, 1f);

        [MenuItem("HexRoll/Sahneyi Kur", priority = 0)]
        public static void BuildScene()
        {
            if (!TmpReady())
            {
                EditorUtility.DisplayDialog("HexRoll",
                    "Önce TextMeshPro dosyalarını içe aktarman gerekiyor:\n\n" +
                    "Window > TextMeshPro > Import TMP Essential Resources\n\n" +
                    "Açılan pencerede Import'a bas, sonra bu menüyü tekrar çalıştır.", "Tamam");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("HexRoll",
                    "Game sahnesi zaten var. Silinip baştan kurulsun mu?", "Baştan kur", "Vazgeç"))
            {
                return;
            }

            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MaterialFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material table = Mat("Table", new Color(0.11f, 0.13f, 0.18f), 0.15f);
            Material bar = Mat("Bar", new Color(0.22f, 0.25f, 0.33f), 0.35f);
            Material playerStone = Mat("StonePlayer", new Color(0.98f, 0.62f, 0.25f), 0.6f);
            Material opponentStone = Mat("StoneOpponent", new Color(0.3f, 0.82f, 0.78f), 0.6f);
            Material die = Mat("Die", new Color(0.96f, 0.95f, 0.92f), 0.55f);
            Material pip = Mat("DiePip", new Color(0.08f, 0.08f, 0.1f), 0.3f);
            AssetDatabase.SaveAssets();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.53f);

            // Kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PhysicsRaycaster>();
            var fit = camGo.AddComponent<CameraFit>();

            // Işık
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(60f, -25f, 0f);

            // Masa ve orta çizgi
            CreateBlock("Table", new Vector3(0f, -0.15f, 0f), new Vector3(7.4f, 0.3f, 15f), table);
            CreateBlock("CenterLine", new Vector3(0f, 0.003f, 0f), new Vector3(6.2f, 0.006f, 0.04f), bar);

            // Tahta
            var board = new GameObject("Board").AddComponent<BoardView>();
            Set(board, "style.barMaterial", bar);
            Set(board, "style.playerStoneMaterial", playerStone);
            Set(board, "style.opponentStoneMaterial", opponentStone);
            board.Rebuild();

            // Zarlar
            var dice = new GameObject("Dice").AddComponent<DiceView>();
            Set(dice, "dieMaterial", die);
            Set(dice, "pipMaterial", pip);
            dice.Rebuild();

            Set(fit, "board", board);
            SetFloat(fit, "topReserved", 0.1f);
            SetFloat(fit, "bottomReserved", 0.26f);

            // Arayüz
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UIManager ui = BuildUI();

            // Kontrolcü
            var controller = new GameObject("GameController").AddComponent<GameController>();
            Set(controller, "board", board);
            Set(controller, "dice", dice);
            Set(controller, "ui", ui);

            fit.Fit();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            Selection.activeGameObject = controller.gameObject;

            EditorUtility.DisplayDialog("HexRoll",
                "Sahne hazır!\n\nGame sekmesinde çözünürlüğü dikey bir telefon oranına (ör. 1080x1920) al ve Play'e bas.",
                "Süper");
        }

        // ---------------- Arayüz ----------------

        private static UIManager BuildUI()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasGo.transform;
            var ui = canvasGo.AddComponent<UIManager>();

            // Üst (rakip) ve alt (oyuncu) şeritleri
            BuildHud(ui, "opponentHud", root, true, "Rakip");
            BuildHud(ui, "playerHud", root, false, "Sen");

            // İpucu yazısı
            TextMeshProUGUI hint = Text("Hint", root, "", 38f, TextAlignmentOptions.Center);
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 335f), new Vector2(-60f, 160f));
            Set(ui, "hintText", hint);

            // Zar at butonu
            Button roll = CreateButton("RollButton", root, "ZAR AT", Accent, 56f, out TextMeshProUGUI rollLabel);
            Place((RectTransform)roll.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(520f, 130f));
            Set(ui, "rollButton", roll);
            Set(ui, "rollButtonLabel", rollLabel);

            // Ana menü
            Image menu = Panel("MenuPanel", root, new Color(0.04f, 0.05f, 0.08f, 0.95f));
            Stretch(menu.rectTransform);
            CenterText(menu.transform, "Title", "HexRoll", 150f, FontStyles.Bold, new Vector2(0f, 560f), new Vector2(1000f, 220f));
            CenterText(menu.transform, "Subtitle", "Rakibini seç", 48f, FontStyles.Normal, new Vector2(0f, 390f), new Vector2(1000f, 90f));
            Set(ui, "easyButton", MenuButton(menu.transform, "EasyButton", "Kolay", 220f));
            Set(ui, "mediumButton", MenuButton(menu.transform, "MediumButton", "Orta", 60f));
            Set(ui, "hardButton", MenuButton(menu.transform, "HardButton", "Zor", -100f));
            Set(ui, "twoPlayerButton", MenuButton(menu.transform, "TwoPlayerButton", "2 Kişilik (aynı cihaz)", -260f));
            CenterText(menu.transform, "Rules",
                "16 taşını 6 sütuna dağıt.\nHer taş +1 puan, boş kalan her sütun -3 puan.\nÇift atarsan rakibin bir taşını yakarsın!",
                34f, FontStyles.Normal, new Vector2(0f, -560f), new Vector2(960f, 240f));
            Set(ui, "menuPanel", menu.gameObject);

            // Oyun sonu
            Image over = Panel("GameOverPanel", root, new Color(0.04f, 0.05f, 0.08f, 0.92f));
            Stretch(over.rectTransform);
            Set(ui, "resultTitle", CenterText(over.transform, "ResultTitle", "Kazandın!", 110f, FontStyles.Bold, new Vector2(0f, 330f), new Vector2(1000f, 180f)));
            Set(ui, "resultDetail", CenterText(over.transform, "ResultDetail", "", 40f, FontStyles.Normal, new Vector2(0f, 110f), new Vector2(1000f, 240f)));
            Set(ui, "replayButton", MenuButton(over.transform, "ReplayButton", "Tekrar Oyna", -140f));
            Set(ui, "menuButton", MenuButton(over.transform, "MenuButton", "Ana Menü", -300f));
            Set(ui, "gameOverPanel", over.gameObject);
            over.gameObject.SetActive(false);

            return ui;
        }

        private static void BuildHud(UIManager ui, string field, Transform root, bool top, string defaultName)
        {
            Image bg = Panel(top ? "OpponentHud" : "PlayerHud", root, HudColor);
            float y = top ? 1f : 0f;
            Place(bg.rectTransform, new Vector2(0f, y), new Vector2(1f, y), new Vector2(0.5f, y), Vector2.zero, new Vector2(0f, 170f));

            TextMeshProUGUI nameText = Text("Name", bg.transform, defaultName, 44f, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Band(nameText.rectTransform, 0f, 0.45f, 40f, 0f);
            TextMeshProUGUI hand = Text("Hand", bg.transform, "Elde: 16", 40f, TextAlignmentOptions.Center);
            Band(hand.rectTransform, 0.45f, 0.72f, 0f, 0f);
            TextMeshProUGUI score = Text("Score", bg.transform, "Puan: -18", 40f, TextAlignmentOptions.MidlineRight);
            Band(score.rectTransform, 0.72f, 1f, 0f, 40f);

            Set(ui, field + ".background", bg);
            Set(ui, field + ".nameText", nameText);
            Set(ui, field + ".handText", hand);
            Set(ui, field + ".scoreText", score);
        }

        private static Button MenuButton(Transform parent, string name, string label, float y)
        {
            Button b = CreateButton(name, parent, label, ButtonDark, 48f, out _);
            Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(680f, 130f));
            return b;
        }

        private static TextMeshProUGUI CenterText(Transform parent, string name, string text, float size, FontStyles style, Vector2 pos, Vector2 box)
        {
            TextMeshProUGUI t = Text(name, parent, text, size, TextAlignmentOptions.Center, style);
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            return t;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color color, float fontSize, out TextMeshProUGUI labelText)
        {
            Image img = Panel(name, parent, color);
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            var button = img.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;

            labelText = Text("Label", img.transform, label, fontSize, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(labelText.rectTransform);
            return button;
        }

        private static Image Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string text, float size, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = TextColor;
            tmp.raycastTarget = false;
            tmp.richText = true;
            return tmp;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Band(RectTransform rt, float xMin, float xMax, float padLeft, float padRight)
        {
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = new Vector2(padLeft, 0f);
            rt.offsetMax = new Vector2(-padRight, 0f);
        }

        // ---------------- Yardımcılar ----------------

        private static void CreateBlock(string name, Vector3 pos, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Malzemeyi oluşturur; zaten varsa (sen renklerini değiştirmiş olabilirsin) olduğu gibi kullanır.</summary>
        private static Material Mat(string name, Color color, float smoothness)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null) throw new System.InvalidOperationException($"{target.GetType().Name} içinde '{property}' alanı bulunamadı.");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null) throw new System.InvalidOperationException($"{target.GetType().Name} içinde '{property}' alanı bulunamadı.");
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool TmpReady()
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            return settings != null && TMP_Settings.defaultFontAsset != null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
