using System;
using System.IO;
using ArenaSurvival.Gameplay.Interaction;
using ArenaSurvival.Gameplay.Menu;
using ArenaSurvival.Gameplay.Scenes;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArenaSurvival.EditorTools
{
    public static class Lab7Setup
    {
        private const string Root = "Assets/_Project";
        private const string ScenesDir = Root + "/Scenes";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string MainMenuScenePath = ScenesDir + "/MainMenu.unity";
        private const string ArenaScenePath = ScenesDir + "/Arena_01.unity";
        private const string PlayerPrefabPath = Root + "/Prefabs/Characters/PF_FirstPersonPlayer.prefab";
        private const string MaterialRoot = MaterialsDir + "/";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("ArenaSurvival/Lab 7/Build Raycast Scenes")]
        public static void BuildLab7()
        {
            try
            {
                EnsureTmpEssentials();
                EnsureInteractableLayer();
                Lab6OfficialSetup.BuildOfficial();
                CreateMaterials();
                ConfigurePlayerPrefab();
                BuildMainMenuScene();
                BuildArenaScene();

                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(MainMenuScenePath, true),
                    new EditorBuildSettingsScene(ArenaScenePath, true)
                };

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab7();
                Debug.Log("[Lab7Setup] LAB7_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab7Setup] LAB7_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(TmpSettingsPath) != null)
            {
                return;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            if (package == null || string.IsNullOrEmpty(package.resolvedPath))
            {
                throw new Exception("Не найден пакет com.unity.ugui");
            }

            string packagePath = Path.Combine(
                package.resolvedPath,
                "Package Resources",
                "TMP Essential Resources.unitypackage");

            if (!File.Exists(packagePath))
            {
                throw new Exception("Не найден файл TMP Essential Resources.unitypackage: " + packagePath);
            }

            Debug.Log("[Lab7Setup] Импортирую TMP Essential Resources...");
            AssetDatabase.ImportPackage(packagePath, false);
            AssetDatabase.Refresh();

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(TmpSettingsPath) == null)
            {
                throw new Exception("TMP Essential Resources ещё не импортированы. Запустите BuildLab7 повторно.");
            }

            Debug.Log("[Lab7Setup] TMP Essential Resources импортированы");
        }

        private static void EnsureInteractableLayer()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new Exception("TagManager.asset не найден");
            }

            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            if (layers == null || layers.arraySize < 11)
            {
                throw new Exception("В TagManager недостаточно слотов layers");
            }

            bool found = false;
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == "Interactable")
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                layers.GetArrayElementAtIndex(10).stringValue = "Interactable";
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }

            if (LayerMask.NameToLayer("Interactable") < 0)
            {
                throw new Exception("Слой Interactable не найден");
            }

            Debug.Log("[Lab7Setup] Layer Interactable=" + LayerMask.NameToLayer("Interactable"));
        }

        private static void CreateMaterials()
        {
            CreateMaterial("M_Lab7_Door", new Color(0.95f, 0.55f, 0.12f, 1f));
            CreateMaterial("M_Lab7_Frame", new Color(0.16f, 0.18f, 0.22f, 1f));
            CreateMaterial("M_Lab7_Terminal", new Color(0.10f, 0.68f, 0.78f, 1f));
            CreateMaterial("M_Lab7_TerminalAccent", new Color(0.95f, 0.25f, 0.20f, 1f));
            CreateMaterial("M_Lab6_Idle", new Color(0.28f, 0.34f, 0.42f, 1f));
            CreateMaterial("M_Lab6_Active", new Color(0.20f, 0.85f, 0.35f, 1f));
        }

        private static void CreateMaterial(string name, Color color)
        {
            string path = MaterialRoot + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader == null)
                {
                    throw new Exception("Не найден шейдер для " + name);
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            EditorUtility.SetDirty(material);
        }

        private static Material LoadMaterial(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + name + ".mat");
            if (material == null)
            {
                throw new Exception("Материал не найден: " + name);
            }

            return material;
        }

        private static void ConfigurePlayerPrefab()
        {
            var playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (playerRoot == null)
            {
                throw new Exception("Не удалось загрузить префаб Player");
            }

            try
            {
                var interactor = playerRoot.GetComponent<PlayerRaycastInteractor>();
                if (interactor == null)
                {
                    interactor = playerRoot.AddComponent<PlayerRaycastInteractor>();
                }

                Transform cameraTransform = playerRoot.transform.Find("PlayerCamera");
                Camera camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
                if (camera == null)
                {
                    camera = playerRoot.GetComponentInChildren<Camera>(true);
                }

                if (camera == null)
                {
                    throw new Exception("В префабе Player не найдена камера PlayerCamera");
                }

                int interactableLayer = LayerMask.NameToLayer("Interactable");
                interactor.SetCamera(camera);
                interactor.SetInteractionMask(1 << interactableLayer);
                interactor.SetInteractionDistance(6f);
                EditorUtility.SetDirty(interactor);

                var aim = playerRoot.GetComponent<AimSignalInteractor>();
                if (aim == null)
                {
                    aim = playerRoot.AddComponent<AimSignalInteractor>();
                }

                var aimSo = new SerializedObject(aim);
                aimSo.FindProperty("viewCamera").objectReferenceValue = camera;
                aimSo.FindProperty("maxDistance").floatValue = 8f;
                aimSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(aim);

                PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
                Debug.Log("[Lab7Setup] Player prefab configured: PlayerRaycastInteractor + AimSignalInteractor");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerRoot);
            }
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int uiLayer = LayerMask.NameToLayer("UI");

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(10f / 255f, 22f / 255f, 21f / 255f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemGo.layer = uiLayer;
            var inputModule = eventSystemGo.GetComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();

            var canvasGo = new GameObject(
                "Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.layer = uiLayer;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                throw new Exception("TMP_Settings.defaultFontAsset не найден после импорта TMP Essentials");
            }

            Color cream = new Color(0.96f, 0.94f, 0.88f, 1f);
            Color orange = new Color(0.95f, 0.55f, 0.12f, 1f);
            Color amber = new Color(1f, 0.72f, 0.30f, 1f);
            Color pressedOrange = new Color(0.78f, 0.42f, 0.07f, 1f);
            Color teal = new Color(0.45f, 0.86f, 0.82f, 1f);
            Color panelColor = new Color(0.045f, 0.085f, 0.09f, 0.9f);
            Color panelBorder = new Color(0.28f, 0.67f, 0.64f, 0.42f);
            Color panelCorner = new Color(0.95f, 0.55f, 0.12f, 0.85f);
            Color rowColor = new Color(0.07f, 0.13f, 0.14f, 0.92f);
            Color rowHighlight = new Color(1.35f, 1.35f, 1.35f, 1f);
            Color rowPressed = new Color(0.75f, 0.75f, 0.75f, 1f);
            Color rowText = new Color(0.84f, 0.92f, 0.94f, 1f);

            CreateFullScreenTint("BackdropShade", canvasGo.transform, uiLayer, new Color(0f, 0f, 0f, 0.22f));
            CreateUiImage(
                "BackdropBandLeft",
                canvasGo.transform,
                uiLayer,
                new Vector2(-540f, -20f),
                new Vector2(360f, 1000f),
                new Color(0.10f, 0.5f, 0.5f, 0.075f),
                18f);
            CreateUiImage(
                "BackdropBandRight",
                canvasGo.transform,
                uiLayer,
                new Vector2(540f, 30f),
                new Vector2(420f, 1000f),
                new Color(0.95f, 0.55f, 0.12f, 0.05f),
                18f);

            CreateUiImage(
                "MenuPanelBorder",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, -5f),
                new Vector2(664f, 334f),
                panelBorder);
            CreateUiImage(
                "MenuPanel",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, -5f),
                new Vector2(660f, 330f),
                panelColor);
            CreateUiImage(
                "PanelAccentTop",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, 160f),
                new Vector2(660f, 3f),
                orange);
            CreateUiImage(
                "PanelAccentLeft",
                canvasGo.transform,
                uiLayer,
                new Vector2(-330f, -5f),
                new Vector2(3f, 90f),
                orange);
            CreateUiImage(
                "PanelAccentRight",
                canvasGo.transform,
                uiLayer,
                new Vector2(330f, -5f),
                new Vector2(3f, 90f),
                new Color(teal.r, teal.g, teal.b, 0.65f));

            CreatePanelCorner(canvasGo.transform, uiLayer, "PanelCorner_TL", -330f, 160f, 1f, -1f, 44f, 3f, panelCorner);
            CreatePanelCorner(canvasGo.transform, uiLayer, "PanelCorner_TR", 330f, 160f, -1f, -1f, 44f, 3f, panelCorner);
            CreatePanelCorner(canvasGo.transform, uiLayer, "PanelCorner_BL", -330f, -170f, 1f, 1f, 44f, 3f, panelCorner);
            CreatePanelCorner(canvasGo.transform, uiLayer, "PanelCorner_BR", 330f, -170f, -1f, 1f, 44f, 3f, panelCorner);

            TextMeshProUGUI titleShadow = CreateTmpText(
                "TitleShadow",
                canvasGo.transform,
                uiLayer,
                font,
                "ARENA SURVIVAL",
                42f,
                FontStyles.Bold,
                new Color(0f, 0f, 0f, 0.5f),
                new Vector2(3f, 102f),
                new Vector2(540f, 64f));
            titleShadow.characterSpacing = 6f;

            TextMeshProUGUI title = CreateTmpText(
                "Title",
                canvasGo.transform,
                uiLayer,
                font,
                "ARENA SURVIVAL",
                42f,
                FontStyles.Bold,
                cream,
                new Vector2(0f, 105f),
                new Vector2(540f, 64f));
            title.characterSpacing = 6f;

            CreateUiImage(
                "TitleRule",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, 72f),
                new Vector2(160f, 2f),
                new Color(orange.r, orange.g, orange.b, 0.85f));
            CreateUiImage(
                "TitleRuleDiamond",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, 72f),
                new Vector2(9f, 9f),
                orange,
                45f);

            TextMeshProUGUI subtitle = CreateTmpText(
                "Subtitle",
                canvasGo.transform,
                uiLayer,
                font,
                "LAB 7",
                15f,
                FontStyles.Bold,
                new Color(teal.r, teal.g, teal.b, 0.9f),
                new Vector2(0f, 52f),
                new Vector2(560f, 20f));
            subtitle.characterSpacing = 4f;

            var mainContentGo = new GameObject("MainMenuContent", typeof(RectTransform));
            mainContentGo.layer = uiLayer;
            mainContentGo.transform.SetParent(canvasGo.transform, false);
            Stretch(mainContentGo.GetComponent<RectTransform>());

            CreateUiImage(
                "StartButtonGlow",
                mainContentGo.transform,
                uiLayer,
                new Vector2(0f, 0f),
                new Vector2(300f, 96f),
                new Color(0.95f, 0.55f, 0.12f, 0.075f));
            CreateUiImage(
                "StartButtonShadow",
                mainContentGo.transform,
                uiLayer,
                new Vector2(5f, -5f),
                new Vector2(240f, 64f),
                new Color(0f, 0f, 0f, 0.4f));
            CreateUiFrame(
                "StartButtonOutline",
                mainContentGo.transform,
                uiLayer,
                new Vector2(0f, 0f),
                new Vector2(260f, 76f),
                2f,
                new Color(orange.r, orange.g, orange.b, 0.7f));

            Button startButton = CreateMenuButton(
                "StartButton",
                mainContentGo.transform,
                uiLayer,
                font,
                "START",
                new Vector2(0f, 0f),
                new Vector2(240f, 64f),
                orange,
                amber,
                pressedOrange,
                cream,
                24f,
                2.5f,
                true);

            CreateUiImage(
                "ControlsPanelBorder",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, -103f),
                new Vector2(252f, 112f),
                panelBorder);
            CreateUiImage(
                "ControlsPanel",
                canvasGo.transform,
                uiLayer,
                new Vector2(0f, -103f),
                new Vector2(248f, 108f),
                new Color(0.035f, 0.065f, 0.07f, 0.85f));
            CreateUiImage(
                "ControlsAccent",
                canvasGo.transform,
                uiLayer,
                new Vector2(-122f, -103f),
                new Vector2(4f, 108f),
                orange);

            TextMeshProUGUI controls = CreateTmpText(
                "Controls",
                canvasGo.transform,
                uiLayer,
                font,
                "<color=#FFB84D><b>E</b></color>: levers\n<color=#FFB84D><b>F</b></color>: signal panel\n<color=#FFB84D><b>M</b></color>: main menu",
                17f,
                FontStyles.Normal,
                new Color(0.86f, 0.92f, 0.94f, 1f),
                new Vector2(6f, -103f),
                new Vector2(150f, 86f));
            controls.alignment = TextAlignmentOptions.Left;
            controls.lineSpacing = 5f;

            var navigationGo = new GameObject("SceneNavigation");
            var navigation = navigationGo.AddComponent<SceneNavigation>();
            ConfigureSceneNavigation(navigation, "MainMenu", "Arena_01", false);

            UnityEventTools.AddPersistentListener(startButton.onClick, navigation.StartGame);
            EditorUtility.SetDirty(startButton);

            EditorSceneManager.MarkSceneDirty(scene);
            Directory.CreateDirectory(ScenesDir);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log("[Lab7Setup] MainMenu scene built: ARENA SURVIVAL + LAB 7 + E/F/M controls");
        }

        private static Button CreateMenuButton(
            string name,
            Transform parent,
            int uiLayer,
            TMP_FontAsset font,
            string label,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color normalColor,
            Color highlightedColor,
            Color pressedColor,
            Color textColor,
            float fontSize,
            float characterSpacing,
            bool decorated)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetCenteredRect(rt, anchoredPosition, sizeDelta);

            Image image = go.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = highlightedColor;
            colors.pressedColor = pressedColor;
            colors.selectedColor = normalColor;
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (decorated)
            {
                CreateUiImage(
                    "ButtonHighlight",
                    go.transform,
                    uiLayer,
                    new Vector2(0f, sizeDelta.y * 0.5f - 3f),
                    new Vector2(sizeDelta.x - 8f, 2f),
                    new Color(1f, 1f, 1f, 0.22f));
                CreateUiImage(
                    "ButtonAccent",
                    go.transform,
                    uiLayer,
                    new Vector2(-(sizeDelta.x * 0.5f - 5f), 0f),
                    new Vector2(3f, sizeDelta.y - 10f),
                    new Color(1f, 0.95f, 0.8f, 0.28f));
                TextMeshProUGUI shadow = CreateTmpText(
                    "TextShadow",
                    go.transform,
                    uiLayer,
                    font,
                    label,
                    fontSize,
                    FontStyles.Bold,
                    new Color(0f, 0f, 0f, 0.45f),
                    new Vector2(1f, -2f),
                    sizeDelta);
                Stretch(shadow.rectTransform);
                shadow.characterSpacing = characterSpacing;
            }

            TextMeshProUGUI text = CreateTmpText(
                "Text",
                go.transform,
                uiLayer,
                font,
                label,
                fontSize,
                FontStyles.Bold,
                textColor,
                Vector2.zero,
                sizeDelta);
            Stretch(text.rectTransform);
            text.characterSpacing = characterSpacing;
            return button;
        }

        private static TextMeshProUGUI SetLeftAligned(Button button)
        {
            TextMeshProUGUI text = button.transform.Find("Text").GetComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Left;
            text.margin = new Vector4(16f, 0f, 0f, 0f);
            return text;
        }

        private static void CreateFullScreenTint(string name, Transform parent, int uiLayer, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Image CreateUiImage(
            string name,
            Transform parent,
            int uiLayer,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color color,
            float rotationDegrees = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetCenteredRect(rt, anchoredPosition, sizeDelta);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotationDegrees);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void CreateUiFrame(
            string name,
            Transform parent,
            int uiLayer,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            float thickness,
            Color color)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = uiLayer;
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            SetCenteredRect(rt, anchoredPosition, sizeDelta);

            float halfW = sizeDelta.x * 0.5f;
            float halfH = sizeDelta.y * 0.5f;
            float halfT = thickness * 0.5f;

            CreateUiImage("Top", root.transform, uiLayer, new Vector2(0f, halfH - halfT), new Vector2(sizeDelta.x, thickness), color);
            CreateUiImage("Bottom", root.transform, uiLayer, new Vector2(0f, -halfH + halfT), new Vector2(sizeDelta.x, thickness), color);
            CreateUiImage("Left", root.transform, uiLayer, new Vector2(-halfW + halfT, 0f), new Vector2(thickness, sizeDelta.y), color);
            CreateUiImage("Right", root.transform, uiLayer, new Vector2(halfW - halfT, 0f), new Vector2(thickness, sizeDelta.y), color);
        }

        private static void CreatePanelCorner(
            Transform parent,
            int uiLayer,
            string name,
            float x,
            float y,
            float dirX,
            float dirY,
            float length,
            float thickness,
            Color color)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = uiLayer;
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            SetCenteredRect(rt, new Vector2(x, y), Vector2.zero);

            CreateUiImage(
                name + "_Horizontal",
                root.transform,
                uiLayer,
                new Vector2(dirX * length * 0.5f, 0f),
                new Vector2(length, thickness),
                color);
            CreateUiImage(
                name + "_Vertical",
                root.transform,
                uiLayer,
                new Vector2(0f, dirY * length * 0.5f),
                new Vector2(thickness, length),
                color);
        }

        private static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            int uiLayer,
            TMP_FontAsset font,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetCenteredRect(rt, anchoredPosition, sizeDelta);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        private static void SetCenteredRect(RectTransform rt, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ConfigureSceneNavigation(
            SceneNavigation navigation,
            string menuScene,
            string arenaScene,
            bool listenForMenuKey)
        {
            var so = new SerializedObject(navigation);
            so.FindProperty("menuScene").stringValue = menuScene;
            so.FindProperty("arenaScene").stringValue = arenaScene;
            so.FindProperty("listenForMenuKey").boolValue = listenForMenuKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(navigation);
        }

        private static void BuildArenaScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            if (scene.name != "Arena_01")
            {
                throw new Exception("Открыта не сцена Arena_01");
            }

            GameObject environment = GameObject.Find("Environment");
            if (environment != null)
            {
                Transform paths = environment.transform.Find("Paths");
                if (paths != null)
                {
                    foreach (string pillarName in new[] { "RoutePillar_L_3", "RoutePillar_R_3", "RoutePillar_L_4", "RoutePillar_R_4" })
                    {
                        Transform pillar = paths.Find(pillarName);
                        if (pillar != null)
                        {
                            UnityEngine.Object.DestroyImmediate(pillar.gameObject);
                        }
                    }
                }
            }

            GameObject gameplay = GameObject.Find("Gameplay");
            if (gameplay == null)
            {
                throw new Exception("В Arena_01 нет объекта Gameplay");
            }

            Transform oldZone = gameplay.transform.Find("Lab7RaycastZone");
            if (oldZone != null)
            {
                UnityEngine.Object.DestroyImmediate(oldZone.gameObject);
            }

            Transform oldInteractions = gameplay.transform.Find("Lab7_Interactions");
            if (oldInteractions != null)
            {
                UnityEngine.Object.DestroyImmediate(oldInteractions.gameObject);
            }

            Transform plaza = gameplay.transform.Find("InteractionZone/InteractionPlaza");
            if (plaza == null)
            {
                throw new Exception("В Arena_01 не найдена InteractionPlaza");
            }

            float topY = plaza.GetComponent<Collider>().bounds.max.y;
            int interactableLayer = LayerMask.NameToLayer("Interactable");

            BuildLegacyRaycastZone(gameplay.transform, topY, interactableLayer);
            BuildSignalPanel(scene, gameplay.transform, topY);
            BuildArenaHud(scene);
            BuildArenaSceneNavigation(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArenaScenePath);
            Debug.Log("[Lab7Setup] Arena scene updated: legacy raycast zone + Lab7_Interactions + ArenaHUD + SceneNavigation");
        }

        private static void BuildArenaHud(Scene scene)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name == "ArenaHUD")
                {
                    UnityEngine.Object.DestroyImmediate(rootObject);
                }
            }

            int uiLayer = LayerMask.NameToLayer("UI");
            var canvasGo = new GameObject(
                "ArenaHUD",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            canvasGo.layer = uiLayer;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var crosshairGo = new GameObject("Crosshair", typeof(RectTransform));
            crosshairGo.layer = uiLayer;
            crosshairGo.transform.SetParent(canvasGo.transform, false);
            SetCenteredRect(crosshairGo.GetComponent<RectTransform>(), Vector2.zero, new Vector2(28f, 28f));

            CreateCrosshairBar(crosshairGo.transform, uiLayer, "Top", new Vector2(0f, 7f), new Vector2(2.5f, 8f));
            CreateCrosshairBar(crosshairGo.transform, uiLayer, "Bottom", new Vector2(0f, -7f), new Vector2(2.5f, 8f));
            CreateCrosshairBar(crosshairGo.transform, uiLayer, "Left", new Vector2(-7f, 0f), new Vector2(8f, 2.5f));
            CreateCrosshairBar(crosshairGo.transform, uiLayer, "Right", new Vector2(7f, 0f), new Vector2(8f, 2.5f));
            CreateCrosshairBar(crosshairGo.transform, uiLayer, "Center", Vector2.zero, new Vector2(2.5f, 2.5f));
        }

        private static void CreateCrosshairBar(
            Transform parent,
            int layer,
            string name,
            Vector2 anchoredPosition,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            SetCenteredRect(go.GetComponent<RectTransform>(), anchoredPosition, sizeDelta);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.95f, 1f, 0.98f, 0.95f);
            image.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0.05f, 0.06f, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void BuildLegacyRaycastZone(Transform gameplay, float topY, int interactableLayer)
        {
            var zoneGo = new GameObject("Lab7RaycastZone");
            zoneGo.transform.SetParent(gameplay, false);

            Material doorMat = LoadMaterial("M_Lab7_Door");
            Material frameMat = LoadMaterial("M_Lab7_Frame");
            Material panelMat = LoadMaterial("M_Crate");
            Material terminalMat = LoadMaterial("M_Lab7_Terminal");
            Material accentMat = LoadMaterial("M_Lab7_TerminalAccent");

            GameObject outpostGo = GameObject.Find("Environment/ModularStructures/ModularOutpost_Variant");
            if (outpostGo == null)
            {
                throw new Exception("Для двери Lab 7 не найдена коричневая арена ModularOutpost_Variant");
            }

            Transform outpost = outpostGo.transform;
            if (!Physics.Raycast(
                    new Vector3(outpost.position.x, outpost.position.y + 5f, outpost.position.z),
                    Vector3.down,
                    out RaycastHit outpostFloorHit,
                    15f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                throw new Exception("Не найден пол внутри коричневой арены для двери Lab 7");
            }

            float outpostScale = outpost.lossyScale.x;
            float doorScale = outpostScale * 1.25f;
            Vector3 doorPos = outpost.position + outpost.forward * (-4f * outpost.lossyScale.z);
            doorPos.y = outpostFloorHit.point.y;

            var doorGo = new GameObject("InteractiveDoor", typeof(BoxCollider), typeof(RaycastDoor));
            doorGo.layer = interactableLayer;
            doorGo.transform.SetParent(zoneGo.transform, false);
            doorGo.transform.position = doorPos;
            doorGo.transform.rotation = outpost.rotation;
            doorGo.transform.localScale = Vector3.one * doorScale;

            var doorCollider = doorGo.GetComponent<BoxCollider>();
            doorCollider.center = new Vector3(0f, 1.1f, 0f);
            doorCollider.size = new Vector3(1.9f, 2.25f, 0.4f);

            CreateCube("FrameLeft", doorGo.transform, interactableLayer, new Vector3(-0.86f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.34f), frameMat);
            CreateCube("FrameRight", doorGo.transform, interactableLayer, new Vector3(0.86f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.34f), frameMat);
            CreateCube("FrameTop", doorGo.transform, interactableLayer, new Vector3(0f, 2.26f, 0f), new Vector3(1.88f, 0.16f, 0.34f), frameMat);
            CreateCube("FrameBottom", doorGo.transform, interactableLayer, new Vector3(0f, 0.06f, 0f), new Vector3(1.88f, 0.12f, 0.44f), frameMat);
            CreateCube("FrameHead", doorGo.transform, interactableLayer, new Vector3(0f, 2.4f, 0f), new Vector3(1.88f, 0.12f, 0.4f), frameMat);
            CreateCube("SideJambLeft", doorGo.transform, interactableLayer, new Vector3(-0.96f, 1.23f, 0f), new Vector3(0.07f, 2.46f, 0.36f), panelMat);
            CreateCube("SideJambRight", doorGo.transform, interactableLayer, new Vector3(0.96f, 1.23f, 0f), new Vector3(0.07f, 2.46f, 0.36f), panelMat);

            var hingeGo = new GameObject("Hinge");
            hingeGo.layer = interactableLayer;
            hingeGo.transform.SetParent(doorGo.transform, false);
            hingeGo.transform.localPosition = new Vector3(-0.7f, 1.05f, 0.09f);
            hingeGo.transform.localRotation = Quaternion.identity;

            GameObject panelGo = CreateCube("DoorPanel", hingeGo.transform, interactableLayer, new Vector3(0.7f, 0.05f, 0f), new Vector3(1.55f, 2.17f, 0.14f), panelMat);
            panelGo.AddComponent<BoxCollider>();
            CreateCube("Band_Top", hingeGo.transform, interactableLayer, new Vector3(0.7f, 0.53f, 0f), new Vector3(1.43f, 0.12f, 0.18f), frameMat);
            CreateCube("Band_Bottom", hingeGo.transform, interactableLayer, new Vector3(0.7f, -0.55f, 0f), new Vector3(1.43f, 0.12f, 0.18f), frameMat);
            CreateCube("HandlePlate", hingeGo.transform, interactableLayer, new Vector3(1.25f, 0.05f, 0.09f), new Vector3(0.24f, 0.42f, 0.04f), frameMat);
            CreateCube("DoorHandle", hingeGo.transform, interactableLayer, new Vector3(1.25f, 0.05f, 0.14f), new Vector3(0.12f, 0.28f, 0.12f), doorMat);

            var door = doorGo.GetComponent<RaycastDoor>();
            door.SetDoorId("raycast_door_01");
            door.SetDoorPanel(hingeGo.transform);
            door.SetBlockingCollider(doorCollider);
            door.SetOpenAngleY(-90f);
            EditorUtility.SetDirty(door);
            Debug.Log($"[Lab7Setup] InteractiveDoor moved to brown outpost entrance at {doorPos}, scale={doorScale:F2}");

            Vector3 center = new Vector3(-18f, topY, -15.15f);
            const float terminalX = -24.8f;
            const float terminalZ = -14.0f;
            Vector3 terminalPos = new Vector3(terminalX, SampleGroundY(terminalX, terminalZ, topY) + 0.02f, terminalZ);
            Vector3 terminalDir = center - terminalPos;
            terminalDir.y = 0f;
            var terminalGo = new GameObject("ReturnToMenu", typeof(BoxCollider), typeof(ReturnToMenuInteractable));
            terminalGo.layer = interactableLayer;
            terminalGo.transform.SetParent(zoneGo.transform, false);
            terminalGo.transform.position = terminalPos;
            terminalGo.transform.rotation = Quaternion.LookRotation(terminalDir.normalized, Vector3.up);

            var terminalCollider = terminalGo.GetComponent<BoxCollider>();
            terminalCollider.center = new Vector3(0f, 0.9f, 0f);
            terminalCollider.size = new Vector3(1.0f, 1.8f, 0.6f);

            CreateCube("Pedestal", terminalGo.transform, interactableLayer, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1.0f, 0.4f), terminalMat);
            CreateCube("ConsoleScreen", terminalGo.transform, interactableLayer, new Vector3(0f, 1.32f, 0.22f), new Vector3(0.68f, 0.34f, 0.08f), frameMat);
            CreateCube("MenuButton", terminalGo.transform, interactableLayer, new Vector3(0f, 1.04f, 0.24f), new Vector3(0.26f, 0.18f, 0.08f), accentMat);
            Debug.Log($"[Lab7Setup] ReturnToMenu placed behind west plaza edge at {terminalPos}");
        }

        private static void BuildSignalPanel(Scene scene, Transform gameplay, float topY)
        {
            var interactionsGo = new GameObject("Lab7_Interactions");
            interactionsGo.transform.SetParent(gameplay, false);
            interactionsGo.transform.localPosition = Vector3.zero;
            interactionsGo.transform.localRotation = Quaternion.identity;
            interactionsGo.transform.localScale = Vector3.one;

            Vector3 center = new Vector3(-18f, topY, -15.15f);
            const float panelX = -24.8f;
            const float panelZ = -15.4f;
            Vector3 panelPosition = new Vector3(panelX, SampleGroundY(panelX, panelZ, topY) + 1.4f, panelZ);
            Vector3 panelDir = center - panelPosition;
            panelDir.y = 0f;

            GameObject panelGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panelGo.name = "SignalPanel_01";
            panelGo.layer = 0;
            panelGo.transform.SetParent(interactionsGo.transform, false);
            panelGo.transform.position = panelPosition;
            panelGo.transform.rotation = Quaternion.LookRotation(panelDir.normalized, Vector3.up);
            panelGo.transform.localScale = new Vector3(1f, 0.8f, 0.35f);

            BoxCollider box = panelGo.GetComponent<BoxCollider>();
            box.isTrigger = false;
            box.enabled = true;

            if (panelGo.GetComponent<Rigidbody>() != null)
            {
                UnityEngine.Object.DestroyImmediate(panelGo.GetComponent<Rigidbody>());
            }

            Material idleMaterial = LoadMaterial("M_Lab6_Idle");
            Material activeMaterial = LoadMaterial("M_Lab6_Active");
            MeshRenderer renderer = panelGo.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = idleMaterial;

            var lightGo = new GameObject("SignalLight");
            lightGo.transform.SetParent(panelGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            lightGo.transform.localRotation = Quaternion.identity;
            lightGo.transform.localScale = Vector3.one;

            var signalLight = lightGo.AddComponent<Light>();
            signalLight.type = LightType.Point;
            signalLight.color = new Color(0x98 / 255f, 1f, 0xC4 / 255f, 1f);
            signalLight.range = 3f;
            signalLight.intensity = 2f;
            signalLight.lightmapBakeType = LightmapBakeType.Realtime;
            signalLight.shadows = LightShadows.None;
            signalLight.enabled = true;

            var panel = panelGo.AddComponent<SignalPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("signalLight").objectReferenceValue = signalLight;
            so.FindProperty("idleMaterial").objectReferenceValue = idleMaterial;
            so.FindProperty("activeMaterial").objectReferenceValue = activeMaterial;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel);

            Debug.Log($"[Lab7Setup] SignalPanel_01 placed behind west plaza edge at {panelPosition}");
        }

        private static float SampleGroundY(float x, float z, float fallbackY)
        {
            if (Physics.Raycast(
                    new Vector3(x, 50f, z),
                    Vector3.down,
                    out RaycastHit hit,
                    100f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
            }

            return fallbackY;
        }

        private static void BuildArenaSceneNavigation(Scene scene)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name == "SceneNavigation")
                {
                    UnityEngine.Object.DestroyImmediate(rootObject);
                }
            }

            var navigationGo = new GameObject("SceneNavigation");
            var navigation = navigationGo.AddComponent<SceneNavigation>();
            ConfigureSceneNavigation(navigation, "MainMenu", "Arena_01", true);
        }

        private static GameObject CreateCube(
            string name,
            Transform parent,
            int layer,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.identity;

            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            return go;
        }

        private static void VerifyLab7()
        {
            if (EditorBuildSettings.scenes.Length < 2)
            {
                throw new Exception("В Build Profiles должно быть минимум 2 сцены");
            }

            if (EditorBuildSettings.scenes[0].path != MainMenuScenePath || !EditorBuildSettings.scenes[0].enabled)
            {
                throw new Exception("MainMenu не первая сцена Build Profiles");
            }

            if (EditorBuildSettings.scenes[1].path != ArenaScenePath || !EditorBuildSettings.scenes[1].enabled)
            {
                throw new Exception("Arena_01 не добавлена в Build Profiles");
            }

            if (!File.Exists(MainMenuScenePath))
            {
                throw new Exception("Файл MainMenu.unity не создан");
            }

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(TmpSettingsPath) == null)
            {
                throw new Exception("TMP Settings не найден");
            }

            Debug.Log("[Lab7Setup] Build Profiles: MainMenu (0), Arena_01 (1)");
        }
    }
}
