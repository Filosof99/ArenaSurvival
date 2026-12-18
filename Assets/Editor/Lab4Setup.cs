using System;
using System.IO;
using ArenaSurvival.Gameplay.Motion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    /// <summary>
    /// Собирает кинематические объекты Laboratory_4 в проекте ArenaSurvival-Lab4:
    /// префабы PF_MovingPlatform и PF_RotatingBeacon, точки маршрута Point_A/Point_B,
    /// маршрутные маркеры и настройки Inspector в сцене Arena_01.
    /// </summary>
    public static class Lab4Setup
    {
        private const string Root = "Assets/_Project";
        private const string ScriptsMotionDir = Root + "/Scripts/Gameplay/Motion";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string PrefabsInteractiveDir = Root + "/Prefabs/Interactive";
        private const string ScenePath = Root + "/Scenes/Arena_01.unity";
        private const string MaterialRoot = MaterialsDir + "/";

        [MenuItem("ArenaSurvival/Lab 4/Build Kinematic Motion")]
        public static void BuildLab4()
        {
            try
            {
                Directory.CreateDirectory(ScriptsMotionDir);
                Directory.CreateDirectory(PrefabsInteractiveDir);
                AssetDatabase.Refresh();

                CreateMovingPlatformPrefab();
                CreateRotatingBeaconPrefab();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab4();
                Debug.Log("[Lab4Setup] LAB4_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab4Setup] LAB4_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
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

        private static void CreateMovingPlatformPrefab()
        {
            var bodyMat = LoadMaterial("M_DoorLeaf");
            var frameMat = LoadMaterial("M_DoorFrame");
            var accentMat = LoadMaterial("M_DoorAccent");

            var root = new GameObject("PF_MovingPlatform");
            root.AddComponent<MovingPlatform>();

            // Корень префаба находится на уровне верхней поверхности платформы.
            CreatePrimitive("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.17f, 0f), new Vector3(2.6f, 0.34f, 2.0f), Quaternion.identity, bodyMat, true);
            CreatePrimitive("TopDeck", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.01f, 0f), new Vector3(2.36f, 0.02f, 1.76f), Quaternion.identity, frameMat, false);
            CreatePrimitive("Accent_Front", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.025f, 0.83f), new Vector3(2.36f, 0.025f, 0.14f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Accent_Back", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.025f, -0.83f), new Vector3(2.36f, 0.025f, 0.14f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Side_Light_L", PrimitiveType.Cube, root.transform, new Vector3(-1.24f, -0.17f, 0f), new Vector3(0.08f, 0.12f, 1.2f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Side_Light_R", PrimitiveType.Cube, root.transform, new Vector3(1.24f, -0.17f, 0f), new Vector3(0.08f, 0.12f, 1.2f), Quaternion.identity, accentMat, false);

            SavePrefab(PrefabsInteractiveDir + "/PF_MovingPlatform.prefab", root);
        }

        private static void CreateRotatingBeaconPrefab()
        {
            var baseMat = LoadMaterial("M_BeaconBase");
            var frameMat = LoadMaterial("M_DoorFrame");
            var accentMat = LoadMaterial("M_DoorAccent");
            var activeMat = LoadMaterial("M_BeaconActive");

            var root = new GameObject("PF_RotatingBeacon");

            CreatePrimitive("Base", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.4f, 0.3f, 1.4f), Quaternion.identity, baseMat, true);
            CreatePrimitive("Column", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.34f, 0.7f, 0.34f), Quaternion.identity, frameMat, false);
            CreatePrimitive("WarningBand", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.44f, 0.10f, 0.44f), Quaternion.identity, accentMat, false);

            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root.transform, false);
            rotor.localPosition = new Vector3(0f, 1.95f, 0f);

            CreatePrimitive("Hub", PrimitiveType.Sphere, rotor, Vector3.zero, new Vector3(0.52f, 0.52f, 0.52f), Quaternion.identity, activeMat, false);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f;
                Quaternion bladeRot = Quaternion.Euler(0f, angle, 0f);
                Vector3 bladePos = bladeRot * new Vector3(0.95f, 0f, 0f);
                CreatePrimitive("Blade_" + (i + 1), PrimitiveType.Cube, rotor, bladePos, new Vector3(1.55f, 0.10f, 0.20f), bladeRot, frameMat, false);
                Vector3 capPos = bladeRot * new Vector3(1.72f, 0f, 0f);
                CreatePrimitive("BladeTip_" + (i + 1), PrimitiveType.Cube, rotor, capPos, new Vector3(0.16f, 0.16f, 0.28f), bladeRot, accentMat, false);
            }

            var beacon = root.AddComponent<RotatingBeacon>();
            var so = new SerializedObject(beacon);
            so.FindProperty("rotatingPart").objectReferenceValue = rotor;
            so.FindProperty("rotationAxis").vector3Value = Vector3.up;
            so.FindProperty("rotationSpeed").floatValue = 90f;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefab(PrefabsInteractiveDir + "/PF_RotatingBeacon.prefab", root);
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

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.name != "Arena_01") throw new Exception("Открыта не Arena_01");

            var gameplay = GameObject.Find("Gameplay");
            if (gameplay == null) throw new Exception("В сцене Arena_01 нет объекта Gameplay");

            foreach (string path in new[] { "Gameplay/KinematicObjects", "Gameplay/MovingPlatformRoute" })
            {
                var old = GameObject.Find(path);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            var platformPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_MovingPlatform.prefab");
            var beaconPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_RotatingBeacon.prefab");
            if (platformPrefab == null) throw new Exception("PF_MovingPlatform.prefab не найден");
            if (beaconPrefab == null) throw new Exception("PF_RotatingBeacon.prefab не найден");

            // Требование «Проверить работу с позиции Player»: объекты Lab 4 размещаются
            // в стартовой зоне, дальше от входа в арену, вне арены и вне тропы Player.
            // Платформа вынесена влево от тропы, маяк — дальше по диагонали вперёд-влево.
            float aX = -21.6f;
            float aZ = -4.7f;
            float bX = -18.4f;
            float bZ = -4.7f;
            float routeY = Mathf.Max(SampleTerrainHeight(aX, aZ), SampleTerrainHeight(bX, bZ)) + 0.42f;
            Vector3 pointAPos = new Vector3(aX, routeY, aZ);
            Vector3 pointBPos = new Vector3(bX, routeY, bZ);
            Vector3 routeDirection = (pointBPos - pointAPos).normalized;
            float routeYaw = -Mathf.Atan2(routeDirection.z, routeDirection.x) * Mathf.Rad2Deg;
            Quaternion routeRotation = Quaternion.Euler(0f, routeYaw, 0f);

            var route = EnsureChild(gameplay.transform, "MovingPlatformRoute");
            var pointA = new GameObject("Point_A").transform;
            pointA.SetParent(route, false);
            pointA.position = pointAPos;
            pointA.rotation = routeRotation;
            var pointB = new GameObject("Point_B").transform;
            pointB.SetParent(route, false);
            pointB.position = pointBPos;
            pointB.rotation = routeRotation;

            var markers = EnsureChild(route, "VisualMarkers");
            var guideMat = LoadMaterial("M_ZoneGuide");
            var activeMat = LoadMaterial("M_BeaconActive");
            CreatePrimitive("MarkerPad_A", PrimitiveType.Cylinder, markers, new Vector3(pointAPos.x, SampleTerrainHeight(pointAPos.x, pointAPos.z) + 0.03f, pointAPos.z), new Vector3(0.8f, 0.02f, 0.8f), Quaternion.identity, activeMat, false);
            CreatePrimitive("MarkerPad_B", PrimitiveType.Cylinder, markers, new Vector3(pointBPos.x, SampleTerrainHeight(pointBPos.x, pointBPos.z) + 0.03f, pointBPos.z), new Vector3(0.8f, 0.02f, 0.8f), Quaternion.identity, guideMat, false);
            for (int i = 0; i < 5; i++)
            {
                float t = (i + 0.5f) / 5f;
                float x = Mathf.Lerp(pointAPos.x, pointBPos.x, t);
                float z = Mathf.Lerp(pointAPos.z, pointBPos.z, t);
                CreatePrimitive("RouteStrip_" + (i + 1), PrimitiveType.Cube, markers, new Vector3(x, SampleTerrainHeight(x, z) + 0.03f, z), new Vector3(0.45f, 0.02f, 0.12f), routeRotation, guideMat, false);
            }

            var kinematicObjects = EnsureChild(gameplay.transform, "KinematicObjects");
            var platform = InstantiatePrefab(platformPrefab, kinematicObjects, pointAPos, routeRotation, "MovingPlatform_01");
            var platformScript = platform.GetComponent<MovingPlatform>();
            if (platformScript == null) throw new Exception("На PF_MovingPlatform нет MovingPlatform");
            var soPlatform = new SerializedObject(platformScript);
            soPlatform.FindProperty("pointA").objectReferenceValue = pointA;
            soPlatform.FindProperty("pointB").objectReferenceValue = pointB;
            soPlatform.FindProperty("speed").floatValue = 2f;
            soPlatform.FindProperty("waitTime").floatValue = 0.5f;
            soPlatform.FindProperty("startAtPointA").boolValue = true;
            soPlatform.ApplyModifiedPropertiesWithoutUndo();
            platformScript.ResetToStart();

            // Вращающийся маяк установлен в стартовой зоне впереди-слева от Player —
            // дальше от входа в арену, вне маршрута платформы и вне арены.
            float beaconX = -19.5f;
            float beaconZ = -0.8f;
            float beaconY = SampleTerrainHeight(beaconX, beaconZ) + 0.02f;
            var beacon = InstantiatePrefab(beaconPrefab, kinematicObjects, new Vector3(beaconX, beaconY, beaconZ), Quaternion.identity, "RotatingBeacon_01");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Lab4] platform={platform.name} at {platform.transform.position.ToString("F3")}, beacon={beacon.name} at {beacon.transform.position.ToString("F3")}");
        }

        private static void VerifyLab4()
        {
            var platformPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_MovingPlatform.prefab");
            var beaconPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractiveDir + "/PF_RotatingBeacon.prefab");
            var route = GameObject.Find("Gameplay/MovingPlatformRoute");
            var pointA = GameObject.Find("Gameplay/MovingPlatformRoute/Point_A");
            var pointB = GameObject.Find("Gameplay/MovingPlatformRoute/Point_B");
            var platform = GameObject.Find("Gameplay/KinematicObjects/MovingPlatform_01");
            var beacon = GameObject.Find("Gameplay/KinematicObjects/RotatingBeacon_01");
            var script = platform != null ? platform.GetComponent<MovingPlatform>() : null;
            var beaconScript = beacon != null ? beacon.GetComponent<RotatingBeacon>() : null;

            Debug.Log($"[Lab4] prefabs: platform={(platformPrefab != null)}, beacon={(beaconPrefab != null)}");
            Debug.Log($"[Lab4] route: route={(route != null)}, Point_A={(pointA != null)}, Point_B={(pointB != null)}");
            Debug.Log($"[Lab4] scene: platform={(platform != null)}, beacon={(beacon != null)}, script={(script != null)}, beaconScript={(beaconScript != null)}");
            if (script != null)
            {
                Debug.Log($"[Lab4] platform refs: A={(script.PointA != null)}, B={(script.PointB != null)}, speed={script.Speed}, wait={script.WaitTime}, currentTarget={(script.CurrentTarget != null ? script.CurrentTarget.name : "none")}");
                Debug.Log($"[Lab4] platform pos={platform.transform.position.ToString("F3")}, A={pointA.transform.position.ToString("F3")}, B={pointB.transform.position.ToString("F3")}");
            }
            if (beaconScript != null)
            {
                Debug.Log($"[Lab4] beacon refs: rotatingPart={(beaconScript.RotatingPart != null)}, axis={beaconScript.RotationAxis.ToString("F2")}, speed={beaconScript.RotationSpeed}");
            }

            // Детерминированная проверка движения при разной частоте кадров.
            if (script != null && pointA != null && pointB != null)
            {
                float[] dtValues = { 1f / 30f, 1f / 60f, 1f / 120f };
                float routeLength = Vector3.Distance(pointA.transform.position, pointB.transform.position);
                float travelTime = routeLength / Mathf.Max(0.001f, script.Speed);
                float testDuration = travelTime + script.WaitTime + 1.0f;
                float returnDuration = Mathf.Max(0f, testDuration - travelTime - script.WaitTime);
                float returnDistance = Mathf.Min(routeLength, returnDuration * script.Speed);
                Vector3 expectedPosition = Vector3.MoveTowards(pointB.transform.position, pointA.transform.position, returnDistance);
                bool fpsIndependent = true;
                foreach (float dt in dtValues)
                {
                    var tempGo = new GameObject("TempMovingPlatformCheck");
                    tempGo.transform.position = pointA.transform.position;
                    var temp = tempGo.AddComponent<MovingPlatform>();
                    var so = new SerializedObject(temp);
                    so.FindProperty("pointA").objectReferenceValue = pointA.transform;
                    so.FindProperty("pointB").objectReferenceValue = pointB.transform;
                    so.FindProperty("speed").floatValue = script.Speed;
                    so.FindProperty("waitTime").floatValue = script.WaitTime;
                    so.FindProperty("startAtPointA").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    temp.ResetToStart();
                    int steps = Mathf.RoundToInt(testDuration / dt);
                    for (int i = 0; i < steps; i++) temp.Tick(dt);
                    float err = Vector3.Distance(temp.transform.position, expectedPosition);
                    bool ok = err <= script.Speed * dt + 0.01f;
                    if (!ok) fpsIndependent = false;
                    Debug.Log($"[Lab4] FPS check dt={dt:F5} ({1f / dt:F0} FPS): pos={temp.transform.position.ToString("F2")} expected={expectedPosition.ToString("F2")} err={err:F4} ok={ok}");
                    UnityEngine.Object.DestroyImmediate(tempGo);
                }
                Debug.Log($"[Lab4] FPS independence: {(fpsIndependent ? "PASS" : "FAIL")}; routeLength={routeLength:F2}, travelTime={travelTime:F2}, testDuration={testDuration:F2}");
            }

            if (beaconScript != null && beaconScript.RotatingPart != null)
            {
                var rotor = beaconScript.RotatingPart;
                Quaternion start = rotor.localRotation;
                float[] dtValues = { 1f / 30f, 1f / 60f, 1f / 120f };
                bool rotationOk = true;
                foreach (float dt in dtValues)
                {
                    rotor.localRotation = Quaternion.identity;
                    int steps = Mathf.RoundToInt(1f / dt);
                    for (int i = 0; i < steps; i++) beaconScript.Tick(dt);
                    float angle = Quaternion.Angle(Quaternion.identity, rotor.localRotation);
                    bool ok = Mathf.Abs(angle - beaconScript.RotationSpeed) <= 2f;
                    if (!ok) rotationOk = false;
                    Debug.Log($"[Lab4] Rotation check dt={dt:F5}: angle={angle:F2} expected={beaconScript.RotationSpeed:F1} ok={ok}");
                }
                rotor.localRotation = start;
                Debug.Log($"[Lab4] Rotation independence: {(rotationOk ? "PASS" : "FAIL")}");
            }

            // Проверка пересечения маршрута с посторонними коллайдерами на высоте корпуса платформы.
            if (platform != null && pointA != null && pointB != null)
            {
                Physics.SyncTransforms();
                int blockers = 0;
                Quaternion platformRotation = platform.transform.rotation;
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f;
                    Vector3 c = Vector3.Lerp(pointA.transform.position, pointB.transform.position, t) + platformRotation * Vector3.down * 0.17f;
                    var hits = Physics.OverlapBox(c, new Vector3(1.25f, 0.16f, 0.95f), platformRotation);
                    foreach (var col in hits)
                    {
                        if (col == null || col.transform.IsChildOf(platform.transform)) continue;
                        Debug.Log($"[Lab4] ROUTE_HIT at t={t:F1}: {col.name} ({col.GetType().Name}) pos={col.transform.position.ToString("F2")}");
                        blockers++;
                    }
                }
                Debug.Log($"[Lab4] Route blockers: {blockers}");
            }

            if (beacon != null)
            {
                Physics.SyncTransforms();
                int beaconBlockers = 0;
                Vector3 bc = beacon.transform.position + Vector3.up * 1.0f;
                var hits = Physics.OverlapSphere(bc, 1.9f);
                foreach (var col in hits)
                {
                    if (col == null || col.transform.IsChildOf(beacon.transform) || col is TerrainCollider) continue;
                    Debug.Log($"[Lab4] BEACON_HIT: {col.name} ({col.GetType().Name}) pos={col.transform.position.ToString("F2")}");
                    beaconBlockers++;
                }
                Debug.Log($"[Lab4] Beacon blockers: {beaconBlockers}");
            }
        }
    }
}
