using System;
using System.IO;
using ArenaSurvival.Gameplay.Interaction;
using ArenaSurvival.Gameplay.Menu;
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

        [MenuItem("ArenaSurvival/Lab 7/Build Raycast Scenes")]
        public static void BuildLab7()
        {
            try
            {
                EnsureInteractableLayer();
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

            var interactor = playerRoot.GetComponent<PlayerRaycastInteractor>();
            if (interactor == null)
            {
                interactor = playerRoot.AddComponent<PlayerRaycastInteractor>();
            }

            Camera camera = playerRoot.GetComponentInChildren<Camera>(true);
            if (camera == null)
            {
                throw new Exception("В префабе Player не найдена камера");
            }

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            interactor.SetCamera(camera);
            interactor.SetInteractionMask(1 << interactableLayer);
            interactor.SetInteractionDistance(6f);
            EditorUtility.SetDirty(interactor);

            PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
            Debug.Log("[Lab7Setup] Player prefab configured: PlayerRaycastInteractor + LayerMask Interactable");
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int uiLayer = LayerMask.NameToLayer("UI");

            var controllerGo = new GameObject("MainMenu");
            var controller = controllerGo.AddComponent<MainMenuController>();

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.06f, 0.11f, 1f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemGo.layer = uiLayer;
            var inputModule = eventSystemGo.GetComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();

            var canvasGo = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = uiLayer;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateUiImage(
                "Background",
                canvasGo.transform,
                uiLayer,
                new Color(0.04f, 0.075f, 0.13f, 1f));
            Stretch(background.rectTransform);

            Image accentTop = CreateUiImage(
                "AccentTop",
                canvasGo.transform,
                uiLayer,
                new Color(0.12f, 0.72f, 0.78f, 1f));
            RectTransform accentRt = accentTop.rectTransform;
            accentRt.anchorMin = new Vector2(0.5f, 1f);
            accentRt.anchorMax = new Vector2(0.5f, 1f);
            accentRt.pivot = new Vector2(0.5f, 1f);
            accentRt.anchoredPosition = new Vector2(0f, -40f);
            accentRt.sizeDelta = new Vector2(640f, 8f);

            Text title = CreateUiText(
                "Title",
                canvasGo.transform,
                uiLayer,
                "ARENA SURVIVAL",
                76,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter);
            RectTransform titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, 170f);
            titleRt.sizeDelta = new Vector2(1200f, 130f);

            Text subtitle = CreateUiText(
                "Subtitle",
                canvasGo.transform,
                uiLayer,
                "Лабораторная работа 7 — Raycast и SceneManager",
                30,
                FontStyle.Normal,
                new Color(0.75f, 0.86f, 0.95f, 1f),
                TextAnchor.MiddleCenter);
            RectTransform subtitleRt = subtitle.rectTransform;
            subtitleRt.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRt.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRt.pivot = new Vector2(0.5f, 0.5f);
            subtitleRt.anchoredPosition = new Vector2(0f, 70f);
            subtitleRt.sizeDelta = new Vector2(1200f, 60f);

            var buttonGo = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.layer = uiLayer;
            buttonGo.transform.SetParent(canvasGo.transform, false);
            RectTransform buttonRt = buttonGo.GetComponent<RectTransform>();
            buttonRt.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRt.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRt.pivot = new Vector2(0.5f, 0.5f);
            buttonRt.anchoredPosition = new Vector2(0f, -80f);
            buttonRt.sizeDelta = new Vector2(340f, 92f);

            Image buttonImage = buttonGo.GetComponent<Image>();
            buttonImage.color = new Color(0.95f, 0.55f, 0.12f, 1f);

            var button = buttonGo.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.1f;
            button.colors = colors;

            Text buttonText = CreateUiText(
                "Text",
                buttonGo.transform,
                uiLayer,
                "Start",
                40,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter);
            Stretch(buttonText.rectTransform);

            UnityEventTools.AddPersistentListener(button.onClick, controller.StartGame);
            EditorUtility.SetDirty(button);

            EditorSceneManager.MarkSceneDirty(scene);
            Directory.CreateDirectory(ScenesDir);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            Debug.Log("[Lab7Setup] MainMenu scene built: StartButton -> MainMenuController.StartGame");
        }

        private static Image CreateUiImage(string name, Transform parent, int uiLayer, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateUiText(
            string name,
            Transform parent,
            int uiLayer,
            string text,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            var uiText = go.GetComponent<Text>();
            uiText.text = text;
            uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiText.fontSize = fontSize;
            uiText.fontStyle = style;
            uiText.color = color;
            uiText.alignment = alignment;
            uiText.horizontalOverflow = HorizontalWrapMode.Overflow;
            uiText.verticalOverflow = VerticalWrapMode.Overflow;
            return uiText;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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

            Transform old = gameplay.transform.Find("Lab7RaycastZone");
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            Transform plaza = gameplay.transform.Find("InteractionZone/InteractionPlaza");
            if (plaza == null)
            {
                throw new Exception("В Arena_01 не найдена InteractionPlaza");
            }

            float topY = plaza.GetComponent<Collider>().bounds.max.y;
            int interactableLayer = LayerMask.NameToLayer("Interactable");

            var zoneGo = new GameObject("Lab7RaycastZone");
            zoneGo.transform.SetParent(gameplay.transform, false);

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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArenaScenePath);
            Debug.Log("[Lab7Setup] Arena scene updated: InteractiveDoor + ReturnToMenu on plaza");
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

            Debug.Log("[Lab7Setup] Build Profiles: MainMenu (0), Arena_01 (1)");
        }
    }
}
