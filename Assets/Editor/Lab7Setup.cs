using System;
using System.IO;
using ArenaSurvival.Gameplay.Interaction;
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
            camera.backgroundColor = new Color(21f / 255f, 35f / 255f, 33f / 255f, 1f);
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

            TextMeshProUGUI title = CreateTmpText(
                "Title",
                canvasGo.transform,
                uiLayer,
                font,
                "ARENA SURVIVAL",
                42f,
                FontStyles.Bold,
                Color.white,
                new Vector2(0f, 105f),
                new Vector2(540f, 64f));

            var buttonGo = new GameObject(
                "StartButton",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            buttonGo.layer = uiLayer;
            buttonGo.transform.SetParent(canvasGo.transform, false);
            RectTransform buttonRt = buttonGo.GetComponent<RectTransform>();
            SetCenteredRect(buttonRt, new Vector2(0f, 0f), new Vector2(240f, 64f));

            Image buttonImage = buttonGo.GetComponent<Image>();
            buttonImage.color = new Color(0.95f, 0.55f, 0.12f, 1f);
            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = buttonImage;

            TextMeshProUGUI buttonText = CreateTmpText(
                "Text",
                buttonGo.transform,
                uiLayer,
                font,
                "START",
                24f,
                FontStyles.Bold,
                Color.white,
                Vector2.zero,
                new Vector2(240f, 64f));
            Stretch(buttonText.rectTransform);

            TextMeshProUGUI controls = CreateTmpText(
                "Controls",
                canvasGo.transform,
                uiLayer,
                font,
                "E: levers  /  F: signal panel\nM: main menu",
                20f,
                FontStyles.Normal,
                new Color(0.86f, 0.92f, 0.94f, 1f),
                new Vector2(0f, -87f),
                new Vector2(500f, 72f));

            var navigationGo = new GameObject("SceneNavigation");
            var navigation = navigationGo.AddComponent<SceneNavigation>();
            ConfigureSceneNavigation(navigation, "MainMenu", "Arena_01", false);

            UnityEventTools.AddPersistentListener(button.onClick, navigation.StartGame);
            EditorUtility.SetDirty(button);

            EditorSceneManager.MarkSceneDirty(scene);
            Directory.CreateDirectory(ScenesDir);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log("[Lab7Setup] MainMenu scene built: TMP UI, StartButton -> SceneNavigation.StartGame");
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
            BuildSignalPanel(scene, gameplay.transform);
            BuildArenaSceneNavigation(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArenaScenePath);
            Debug.Log("[Lab7Setup] Arena scene updated: legacy raycast zone + Lab7_Interactions + SceneNavigation");
        }

        private static void BuildLegacyRaycastZone(Transform gameplay, float topY, int interactableLayer)
        {
            var zoneGo = new GameObject("Lab7RaycastZone");
            zoneGo.transform.SetParent(gameplay, false);

            Material doorMat = LoadMaterial("M_Lab7_Door");
            Material frameMat = LoadMaterial("M_Lab7_Frame");
            Material terminalMat = LoadMaterial("M_Lab7_Terminal");
            Material accentMat = LoadMaterial("M_Lab7_TerminalAccent");

            Vector3 doorPos = new Vector3(-22.2f, topY, -12.7f);
            Vector3 center = new Vector3(-18f, topY, -15.15f);
            Vector3 doorDir = center - doorPos;
            doorDir.y = 0f;
            var doorGo = new GameObject("InteractiveDoor", typeof(BoxCollider), typeof(RaycastDoor));
            doorGo.layer = interactableLayer;
            doorGo.transform.SetParent(zoneGo.transform, false);
            doorGo.transform.position = doorPos;
            doorGo.transform.rotation = Quaternion.LookRotation(doorDir.normalized, Vector3.up);

            var doorCollider = doorGo.GetComponent<BoxCollider>();
            doorCollider.center = new Vector3(0f, 1.1f, 0f);
            doorCollider.size = new Vector3(1.9f, 2.25f, 0.4f);

            CreateCube("FrameLeft", doorGo.transform, interactableLayer, new Vector3(-0.86f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.32f), frameMat);
            CreateCube("FrameRight", doorGo.transform, interactableLayer, new Vector3(0.86f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.32f), frameMat);
            CreateCube("FrameTop", doorGo.transform, interactableLayer, new Vector3(0f, 2.26f, 0f), new Vector3(1.88f, 0.16f, 0.32f), frameMat);
            CreateCube("FrameBottom", doorGo.transform, interactableLayer, new Vector3(0f, 0.06f, 0f), new Vector3(1.88f, 0.12f, 0.42f), frameMat);

            var hingeGo = new GameObject("Hinge");
            hingeGo.layer = interactableLayer;
            hingeGo.transform.SetParent(doorGo.transform, false);
            hingeGo.transform.localPosition = new Vector3(-0.7f, 1.05f, 0.07f);
            hingeGo.transform.localRotation = Quaternion.identity;

            CreateCube("DoorPanel", hingeGo.transform, interactableLayer, new Vector3(0.7f, 0f, 0f), new Vector3(1.4f, 2.02f, 0.12f), doorMat);
            CreateCube("DoorHandle", hingeGo.transform, interactableLayer, new Vector3(1.25f, 0f, 0.11f), new Vector3(0.12f, 0.28f, 0.12f), frameMat);

            var door = doorGo.GetComponent<RaycastDoor>();
            door.SetDoorId("raycast_door_01");
            door.SetDoorPanel(hingeGo.transform);
            door.SetOpenAngleY(90f);
            EditorUtility.SetDirty(door);

            Vector3 terminalPos = new Vector3(-13.5f, topY, -16.0f);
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
        }

        private static void BuildSignalPanel(Scene scene, Transform gameplay)
        {
            var interactionsGo = new GameObject("Lab7_Interactions");
            interactionsGo.transform.SetParent(gameplay, false);
            interactionsGo.transform.localPosition = Vector3.zero;
            interactionsGo.transform.localRotation = Quaternion.identity;
            interactionsGo.transform.localScale = Vector3.one;

            GameObject spawnGo = GameObject.Find("Gameplay/PlayerSpawnPoint");
            if (spawnGo == null)
            {
                spawnGo = GameObject.Find("PlayerSpawnPoint");
            }

            if (spawnGo == null)
            {
                throw new Exception("В Arena_01 не найден PlayerSpawnPoint");
            }

            Transform spawn = spawnGo.transform;
            Vector3 candidate = spawn.position + spawn.forward * 4f;
            Physics.SyncTransforms();

            float floorY;
            if (Physics.Raycast(
                    candidate + Vector3.up * 3f,
                    Vector3.down,
                    out RaycastHit floorHit,
                    10f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
            {
                floorY = floorHit.point.y;
                Debug.Log($"[Lab7Setup] SignalPanel floor hit={floorHit.collider.name} y={floorY:F3}");
            }
            else
            {
                floorY = spawn.position.y - 0.11f;
                Debug.LogWarning($"[Lab7Setup] Пол не найден лучом, использую оценку y={floorY:F3}");
            }

            Vector3 panelPosition = new Vector3(candidate.x, floorY + 1.4f, candidate.z);

            GameObject panelGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panelGo.name = "SignalPanel_01";
            panelGo.layer = 0;
            panelGo.transform.SetParent(interactionsGo.transform, false);
            panelGo.transform.position = panelPosition;
            panelGo.transform.rotation = Quaternion.identity;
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

            Debug.Log(
                $"[Lab7Setup] SignalPanel_01 at {panelPosition} (spawn {spawn.position}, floor {floorY:F3})");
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
