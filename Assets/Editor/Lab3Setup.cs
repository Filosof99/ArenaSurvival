using System;
using System.IO;
using ArenaSurvival.Gameplay.Beacon;
using ArenaSurvival.Gameplay.Debugging;
using ArenaSurvival.Gameplay.Door;
using ArenaSurvival.Gameplay.Views;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    /// <summary>
    /// Собирает интерактивные объекты Laboratory_3 в проекте ArenaSurvival-Lab3:
    /// материалы, префабы PF_StatefulDoor и PF_StatefulBeacon, размещает их
    /// в сцене Arena_01 и настраивает ссылки Inspector. Laboratory_2 не изменяется.
    /// </summary>
    public static class Lab3Setup
    {
        private const string Root = "Assets/_Project";
        private const string ScriptsGameplayDir = Root + "/Scripts/Gameplay";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string PrefabsInteractiveDir = Root + "/Prefabs/Interactive";
        private const string DocumentationDir = Root + "/Documentation";
        private const string ScenePath = Root + "/Scenes/Arena_01.unity";
        private const string MaterialRoot = MaterialsDir + "/";

        [MenuItem("ArenaSurvival/Lab 3/Build Object States")]
        public static void BuildLab3()
        {
            try
            {
                foreach (string dir in new[]
                {
                    ScriptsGameplayDir + "/Core",
                    ScriptsGameplayDir + "/Door",
                    ScriptsGameplayDir + "/Beacon",
                    ScriptsGameplayDir + "/Views",
                    ScriptsGameplayDir + "/Debug",
                    PrefabsInteractiveDir,
                    DocumentationDir
                })
                {
                    Directory.CreateDirectory(dir);
                }

                AssetDatabase.Refresh();

                CreateMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                CreateDoorPrefab();
                CreateBeaconPrefab();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab3();
                Debug.Log("[Lab3Setup] LAB3_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab3Setup] LAB3_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static Material CreateLitMaterial(
            string name,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null,
            float emissionIntensity = 0f)
        {
            string path = MaterialRoot + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value * emissionIntensity);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateMaterials()
        {
            CreateLitMaterial("M_DoorFrame", new Color(0.22f, 0.25f, 0.30f), 0.60f, 0.35f);
            CreateLitMaterial("M_DoorLeaf", new Color(0.18f, 0.35f, 0.55f), 0.45f, 0.45f);
            CreateLitMaterial("M_DoorAccent", new Color(0.85f, 0.60f, 0.18f), 0.50f, 0.40f);
            CreateLitMaterial("M_DoorLockedIndicator", new Color(0.65f, 0.06f, 0.05f), 0.10f, 0.40f, new Color(1f, 0.15f, 0.10f), 2.4f);
            CreateLitMaterial("M_BeaconBase", new Color(0.16f, 0.19f, 0.22f), 0.65f, 0.35f);
            CreateLitMaterial("M_BeaconActive", new Color(0.06f, 0.62f, 0.75f), 0.10f, 0.50f, new Color(0.12f, 0.90f, 1f), 2.8f);
            CreateLitMaterial("M_BeaconBroken", new Color(0.28f, 0.07f, 0.06f), 0.20f, 0.25f, new Color(0.80f, 0.10f, 0.05f), 0.35f);
            CreateLitMaterial("M_ZoneGuide", new Color(0.90f, 0.55f, 0.12f), 0.20f, 0.30f, new Color(1f, 0.55f, 0.12f), 1.6f);
        }

        private static Material LoadMaterial(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + name + ".mat");
            if (mat == null) throw new Exception("Material not found: " + name);
            return mat;
        }

        private static GameObject CreatePrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material material,
            bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        private static GameObject SavePrefab(string path, GameObject root)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null) throw new Exception("Failed to save prefab: " + path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateDoorPrefab()
        {
            var frameMat = LoadMaterial("M_DoorFrame");
            var leafMat = LoadMaterial("M_DoorLeaf");
            var accentMat = LoadMaterial("M_DoorAccent");
            var lockedMat = LoadMaterial("M_DoorLockedIndicator");

            var root = new GameObject("PF_StatefulDoor");
            var frame = new GameObject("Frame").transform;
            frame.SetParent(root.transform, false);

            CreatePrimitive("Pillar_Left", PrimitiveType.Cube, frame, new Vector3(-1.75f, 1.60f, 0f), new Vector3(0.50f, 3.20f, 0.60f), Quaternion.identity, frameMat, true);
            CreatePrimitive("Pillar_Right", PrimitiveType.Cube, frame, new Vector3(1.75f, 1.60f, 0f), new Vector3(0.50f, 3.20f, 0.60f), Quaternion.identity, frameMat, true);
            CreatePrimitive("TopBeam", PrimitiveType.Cube, frame, new Vector3(0f, 3.35f, 0f), new Vector3(4.00f, 0.30f, 0.60f), Quaternion.identity, frameMat, true);

            var closedVisual = CreatePrimitive("ClosedVisual", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.60f, 0f), new Vector3(3.00f, 3.20f, 0.24f), Quaternion.identity, leafMat, true);
            CreatePrimitive("Band_Top", PrimitiveType.Cube, closedVisual.transform, new Vector3(0f, 0.32f, 0f), new Vector3(1.03f, 0.055f, 1.10f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Band_Bottom", PrimitiveType.Cube, closedVisual.transform, new Vector3(0f, -0.32f, 0f), new Vector3(1.03f, 0.055f, 1.10f), Quaternion.identity, accentMat, false);

            var openVisual = CreatePrimitive("OpenVisual", PrimitiveType.Cube, root.transform, new Vector3(-1.75f, 1.60f, 1.50f), new Vector3(3.00f, 3.20f, 0.24f), Quaternion.Euler(0f, 90f, 0f), leafMat, false);
            CreatePrimitive("Band_Top_Open", PrimitiveType.Cube, openVisual.transform, new Vector3(0f, 0.32f, 0f), new Vector3(1.03f, 0.055f, 1.10f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Band_Bottom_Open", PrimitiveType.Cube, openVisual.transform, new Vector3(0f, -0.32f, 0f), new Vector3(1.03f, 0.055f, 1.10f), Quaternion.identity, accentMat, false);

            var lockedIndicator = CreatePrimitive("LockedIndicator", PrimitiveType.Sphere, root.transform, new Vector3(0f, 3.35f, -0.37f), new Vector3(0.32f, 0.32f, 0.32f), Quaternion.identity, lockedMat, false);

            closedVisual.SetActive(true);
            openVisual.SetActive(false);
            lockedIndicator.SetActive(true);

            var door = root.AddComponent<StatefulDoor>();
            var view = root.AddComponent<DoorStateConsoleView>();

            var soDoor = new SerializedObject(door);
            soDoor.FindProperty("closedVisual").objectReferenceValue = closedVisual;
            soDoor.FindProperty("openVisual").objectReferenceValue = openVisual;
            soDoor.FindProperty("lockedIndicator").objectReferenceValue = lockedIndicator;
            soDoor.FindProperty("initialState").enumValueIndex = (int)DoorState.Locked;
            soDoor.ApplyModifiedPropertiesWithoutUndo();

            var soView = new SerializedObject(view);
            soView.FindProperty("door").objectReferenceValue = door;
            soView.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(PrefabsInteractiveDir + "/PF_StatefulDoor.prefab", root);
        }

        private static void CreateBeaconPrefab()
        {
            var baseMat = LoadMaterial("M_BeaconBase");
            var activeMat = LoadMaterial("M_BeaconActive");
            var brokenMat = LoadMaterial("M_BeaconBroken");

            var root = new GameObject("PF_StatefulBeacon");

            CreatePrimitive("Base", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.90f, 0.50f, 0.90f), Quaternion.identity, baseMat, true);
            CreatePrimitive("Post", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.22f, 0.40f, 0.22f), Quaternion.identity, baseMat, false);

            var activeVisual = CreatePrimitive("ActiveVisual", PrimitiveType.Sphere, root.transform, new Vector3(0f, 2.15f, 0f), new Vector3(0.58f, 0.58f, 0.58f), Quaternion.identity, activeMat, false);

            var brokenVisual = new GameObject("BrokenVisual");
            brokenVisual.transform.SetParent(root.transform, false);
            brokenVisual.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            CreatePrimitive("BrokenCore", PrimitiveType.Sphere, brokenVisual.transform, Vector3.zero, new Vector3(0.56f, 0.36f, 0.56f), Quaternion.Euler(18f, 0f, 20f), brokenMat, false);
            CreatePrimitive("Debris_A", PrimitiveType.Cube, brokenVisual.transform, new Vector3(0.24f, -0.42f, 0.05f), new Vector3(0.16f, 0.10f, 0.14f), Quaternion.Euler(25f, 35f, 15f), brokenMat, false);
            CreatePrimitive("Debris_B", PrimitiveType.Cube, brokenVisual.transform, new Vector3(-0.26f, -0.55f, -0.08f), new Vector3(0.12f, 0.08f, 0.11f), Quaternion.Euler(40f, 10f, 30f), brokenMat, false);

            var lightGo = new GameObject("Point Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6f;
            light.intensity = 3f;
            light.color = new Color(0.25f, 0.90f, 1f);
            light.shadows = LightShadows.None;
            light.enabled = false;

            activeVisual.SetActive(false);
            brokenVisual.SetActive(false);

            var beacon = root.AddComponent<StatefulBeacon>();
            var view = root.AddComponent<BeaconStateConsoleView>();

            var soBeacon = new SerializedObject(beacon);
            soBeacon.FindProperty("beaconLight").objectReferenceValue = light;
            soBeacon.FindProperty("activeVisual").objectReferenceValue = activeVisual;
            soBeacon.FindProperty("brokenVisual").objectReferenceValue = brokenVisual;
            soBeacon.FindProperty("initialState").enumValueIndex = (int)BeaconState.Inactive;
            soBeacon.ApplyModifiedPropertiesWithoutUndo();

            var soView = new SerializedObject(view);
            soView.FindProperty("beacon").objectReferenceValue = beacon;
            soView.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(PrefabsInteractiveDir + "/PF_StatefulBeacon.prefab", root);
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) return t;
            var go = new GameObject(name);
            t = go.transform;
            t.SetParent(parent, false);
            return t;
        }

        private static float SampleTerrainHeight(float x, float z)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return 0f;
            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        private static GameObject InstantiatePrefab(GameObject prefab, Transform parent, Vector3 worldPos, Quaternion worldRot, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            if (!string.IsNullOrEmpty(name)) go.name = name;
            return go;
        }

        private static void CreatePointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.name != "Arena_01") throw new Exception("Открыта не Arena_01");

            var gameplay = GameObject.Find("Gameplay");
            if (gameplay == null) throw new Exception("В сцене Arena_01 нет объекта Gameplay");
            var env = GameObject.Find("Environment");
            if (env == null) throw new Exception("В сцене Arena_01 нет объекта Environment");

            foreach (string path in new[] { "Gameplay/InteractiveObjects", "Gameplay/StateDemoController", "Environment/InteractiveZone", "Environment/ModularStructures/Arch_RouteEntry" })
            {
                var old = GameObject.Find(path);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_StatefulDoor.prefab");
            var beaconPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_StatefulBeacon.prefab");
            if (doorPrefab == null) throw new Exception("PF_StatefulDoor.prefab не найден");
            if (beaconPrefab == null) throw new Exception("PF_StatefulBeacon.prefab не найден");

            var interactiveObjects = EnsureChild(gameplay.transform, "InteractiveObjects");

            // Дверь заменяет декоративную арку Arch_RouteEntry и устанавливается
            // непосредственно в западных воротах арены, полностью перекрывая проём.
            float doorX = -10.0f;
            float doorZ = -3.0f;
            float doorY = SampleTerrainHeight(doorX, doorZ);
            var door = InstantiatePrefab(doorPrefab, interactiveObjects, new Vector3(doorX, doorY, doorZ), Quaternion.Euler(0f, 90f, 0f), "StatefulDoor_01");

            // Сигнальный маяк стоит у подхода к воротам арены как навигационный ориентир.
            float beaconX = -11.8f;
            float beaconZ = -5.9f;
            float beaconY = SampleTerrainHeight(beaconX, beaconZ);
            var beacon = InstantiatePrefab(beaconPrefab, interactiveObjects, new Vector3(beaconX, beaconY, beaconZ), Quaternion.Euler(0f, 45f, 0f), "StatefulBeacon_01");

            var controllerGo = new GameObject("StateDemoController");
            controllerGo.transform.SetParent(gameplay.transform, false);
            var controller = controllerGo.AddComponent<StateDemoController>();
            var soDemo = new SerializedObject(controller);
            soDemo.FindProperty("targetDoor").objectReferenceValue = door.GetComponent<StatefulDoor>();
            soDemo.FindProperty("targetBeacon").objectReferenceValue = beacon.GetComponent<StatefulBeacon>();
            soDemo.ApplyModifiedPropertiesWithoutUndo();

            var zone = EnsureChild(env.transform, "InteractiveZone");
            var props = EnsureChild(zone, "Props");
            var lightSources = EnsureChild(zone, "LightSources");
            var guideMat = LoadMaterial("M_ZoneGuide");

            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                float x = Mathf.Lerp(-15.2f, -10.8f, t);
                float z = Mathf.Lerp(-5.6f, -3.4f, t);
                float y = SampleTerrainHeight(x, z) + 0.02f;
                CreatePrimitive(
                    "GuideStrip_" + (i + 1),
                    PrimitiveType.Cube,
                    props,
                    new Vector3(x, y, z),
                    new Vector3(0.16f, 0.025f, 0.85f),
                    Quaternion.Euler(0f, 63.435f, 0f),
                    guideMat,
                    false);
            }

            CreatePointLight("ZoneLight_Approach", lightSources, new Vector3(-12.8f, 2.6f, -4.4f), new Color(1f, 0.82f, 0.6f), 2.0f, 7f);
            CreatePointLight("ZoneLight_Gate", lightSources, new Vector3(-8.2f, 2.8f, -3.2f), new Color(0.6f, 0.82f, 1f), 1.8f, 7f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void VerifyLab3()
        {
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_StatefulDoor.prefab");
            var beaconPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_StatefulBeacon.prefab");
            var scene = SceneManager.GetActiveScene();
            var door = GameObject.Find("Gameplay/InteractiveObjects/StatefulDoor_01");
            var beacon = GameObject.Find("Gameplay/InteractiveObjects/StatefulBeacon_01");
            var controller = GameObject.Find("Gameplay/StateDemoController");
            var zone = GameObject.Find("Environment/InteractiveZone");
            var oldArch = GameObject.Find("Environment/ModularStructures/Arch_RouteEntry");
            Debug.Log($"[Lab3] Scene: {scene.path}");
            Debug.Log($"[Lab3] Door prefab: {(doorPrefab != null)}, StatefulDoor: {(doorPrefab != null && doorPrefab.GetComponent<StatefulDoor>() != null)}, View: {(doorPrefab != null && doorPrefab.GetComponent<DoorStateConsoleView>() != null)}");
            Debug.Log($"[Lab3] Beacon prefab: {(beaconPrefab != null)}, StatefulBeacon: {(beaconPrefab != null && beaconPrefab.GetComponent<StatefulBeacon>() != null)}, View: {(beaconPrefab != null && beaconPrefab.GetComponent<BeaconStateConsoleView>() != null)}");
            Debug.Log($"[Lab3] Scene objects: door={(door != null)}, beacon={(beacon != null)}, controller={(controller != null)}, zone={(zone != null)}");
            Debug.Log($"[Lab3] Door pos: {(door != null ? door.transform.position.ToString("F3") : "none")}");
            Debug.Log($"[Lab3] Beacon pos: {(beacon != null ? beacon.transform.position.ToString("F3") : "none")}");
            Debug.Log($"[Lab3] Arch_RouteEntry removed: {(oldArch == null)}");
        }
    }
}
