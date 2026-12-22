using System;
using System.IO;
using ArenaSurvival.Gameplay.Contacts;
using ArenaSurvival.Gameplay.Debugging;
using ArenaSurvival.Gameplay.PhysicsLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    public static class Lab6OfficialSetup
    {
        private const string Root = "Assets/_Project";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string PrefabsDir = Root + "/Prefabs/Lab6";
        private const string ArenaScenePath = Root + "/Scenes/Arena_01.unity";
        private const string OfficialRootName = "Lab6Official";

        [MenuItem("ArenaSurvival/Lab 6/Build Official Contacts and Checks")]
        public static void BuildOfficial()
        {
            try
            {
                EnsureLayers();
                ConfigureMatrix();
                Directory.CreateDirectory(PrefabsDir);
                AssetDatabase.Refresh();

                Material idle = EnsureMaterial("M_Lab6_Idle", new Color(0.28f, 0.34f, 0.42f, 1f));
                Material active = EnsureMaterial("M_Lab6_Active", new Color(0.20f, 0.85f, 0.35f, 1f));
                Material wood = EnsureMaterial("M_Lab6_BallWood", new Color(0.62f, 0.40f, 0.20f, 1f));
                Material rubber = EnsureMaterial("M_Lab6_BallRubber", new Color(0.18f, 0.20f, 0.24f, 1f));
                Material heavy = EnsureMaterial("M_Lab6_BallHeavy", new Color(0.48f, 0.52f, 0.58f, 1f));
                Material padMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_InteractionPlaza.mat");
                if (padMat == null) padMat = idle;

                GameObject ballWood = EnsureBallPrefab("PF_Ball_Wood", wood, 1f);
                GameObject ballRubber = EnsureBallPrefab("PF_Ball_Rubber", rubber, 1.2f);
                GameObject ballHeavy = EnsureBallPrefab("PF_Ball_Heavy", heavy, 2.5f);

                Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
                if (scene.name != "Arena_01") throw new Exception("Открыта не Arena_01");

                GameObject gameplay = GameObject.Find("Gameplay");
                if (gameplay == null) throw new Exception("Gameplay не найден");
                Transform plaza = gameplay.transform.Find("InteractionZone/InteractionPlaza");
                if (plaza == null) throw new Exception("InteractionPlaza не найдена");
                float topY = plaza.GetComponent<Collider>().bounds.max.y;

                Transform old = gameplay.transform.Find(OfficialRootName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

                int envLayer = RequireLayer("Environment");
                int ballZoneLayer = RequireLayer("BallZone");
                int playerZoneLayer = RequireLayer("PlayerZone");

                GameObject rollingBall = GameObject.Find("Gameplay/PhysicsZone/RollingBall");
                if (rollingBall != null)
                {
                    Rigidbody rollingBody = rollingBall.GetComponent<Rigidbody>();
                    if (rollingBody != null)
                    {
                        rollingBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                        EditorUtility.SetDirty(rollingBody);
                    }
                }

                var root = new GameObject(OfficialRootName);
                root.transform.SetParent(gameplay.transform, false);

                GameObject pad = CreateCube("Lab6OfficialPad", root.transform, envLayer, new Vector3(-18f, topY - 0.25f, -22.6f), new Vector3(14f, 0.5f, 8f), padMat, true);
                CreateCube("Lab6OfficialWalkway", root.transform, envLayer, new Vector3(-18f, topY - 0.05f, -18.55f), new Vector3(3f, 0.1f, 0.7f), padMat, true);

                GameObject plateRoot = CreateEmpty("BallImpactTarget_01", root.transform, new Vector3(-22.5f, topY, -21.5f), 0);
                var plateBox = plateRoot.AddComponent<BoxCollider>();
                plateBox.center = new Vector3(0f, 0.125f, 0f);
                plateBox.size = new Vector3(3f, 0.25f, 3f);
                plateBox.isTrigger = false;
                GameObject plateVisual = CreateCube("Visual", plateRoot.transform, 0, new Vector3(0f, 0.125f, 0f), new Vector3(3f, 0.25f, 3f), idle, false);
                var plate = plateRoot.AddComponent<BallImpactTarget>();
                var plateSo = new SerializedObject(plate);
                plateSo.FindProperty("indicator").objectReferenceValue = plateVisual.GetComponent<Renderer>();
                plateSo.FindProperty("idleMaterial").objectReferenceValue = idle;
                plateSo.FindProperty("hitMaterial").objectReferenceValue = active;
                plateSo.FindProperty("minimumSpeed").floatValue = 2f;
                plateSo.FindProperty("flashDuration").floatValue = 0.5f;
                plateSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(plate);

                GameObject collectorRoot = CreateEmpty("BallCollector_01", root.transform, new Vector3(-18f, topY, -21.5f), ballZoneLayer);
                var collectorBox = collectorRoot.AddComponent<BoxCollider>();
                collectorBox.center = new Vector3(0f, 1f, 0f);
                collectorBox.size = new Vector3(3f, 2f, 3f);
                collectorBox.isTrigger = true;
                var collectorBody = collectorRoot.AddComponent<Rigidbody>();
                collectorBody.useGravity = false;
                collectorBody.isKinematic = true;
                collectorBody.detectCollisions = true;
                GameObject collectorVisual = CreateCube("Visual", collectorRoot.transform, ballZoneLayer, new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 3f), idle, false);
                var collector = collectorRoot.AddComponent<BallCollector>();
                var collectorSo = new SerializedObject(collector);
                collectorSo.FindProperty("indicator").objectReferenceValue = collectorVisual.GetComponent<Renderer>();
                collectorSo.FindProperty("idleMaterial").objectReferenceValue = idle;
                collectorSo.FindProperty("completeMaterial").objectReferenceValue = active;
                collectorSo.FindProperty("requiredBalls").intValue = 3;
                collectorSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(collector);

                GameObject zoneRoot = CreateEmpty("PlayerZone_01", root.transform, new Vector3(-13.5f, topY, -21.5f), playerZoneLayer);
                var zoneBox = zoneRoot.AddComponent<BoxCollider>();
                zoneBox.center = new Vector3(0f, 1f, 0f);
                zoneBox.size = new Vector3(3f, 2f, 3f);
                zoneBox.isTrigger = true;
                var zoneBody = zoneRoot.AddComponent<Rigidbody>();
                zoneBody.useGravity = false;
                zoneBody.isKinematic = true;
                zoneBody.detectCollisions = true;
                GameObject zoneVisual = CreateCube("Visual", zoneRoot.transform, playerZoneLayer, new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 3f), idle, false);
                var zone = zoneRoot.AddComponent<PlayerPresenceZone>();
                var zoneSo = new SerializedObject(zone);
                zoneSo.FindProperty("indicator").objectReferenceValue = zoneVisual.GetComponent<Renderer>();
                zoneSo.FindProperty("emptyMaterial").objectReferenceValue = idle;
                zoneSo.FindProperty("occupiedMaterial").objectReferenceValue = active;
                zoneSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(zone);

                var ballsRoot = new GameObject("Balls");
                ballsRoot.transform.SetParent(root.transform, false);
                GameObject[] prefabs = { ballWood, ballRubber, ballHeavy };
                float[] xs = { -22.5f, -18f, -13.5f };
                float[] zs = { -24.7f, -25.35f, -26.0f };
                int ballIndex = 0;
                for (int iz = 0; iz < zs.Length; iz++)
                {
                    for (int ix = 0; ix < xs.Length; ix++)
                    {
                        GameObject ball = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[ballIndex % prefabs.Length]);
                        ball.name = "Ball_" + (ballIndex + 1).ToString("00");
                        ball.transform.SetParent(ballsRoot.transform, false);
                        ball.transform.position = new Vector3(xs[ix], topY + 0.45f, zs[iz]);
                        ball.transform.rotation = Quaternion.identity;
                        ballIndex++;
                    }
                }

                var checksGo = CreateEmpty("Checks", root.transform, Vector3.zero, 0);
                var checks = checksGo.AddComponent<CollisionLabChecks>();
                var checksSo = new SerializedObject(checks);
                checksSo.FindProperty("impactTarget").objectReferenceValue = plate;
                checksSo.FindProperty("collector").objectReferenceValue = collector;
                checksSo.FindProperty("presenceZone").objectReferenceValue = zone;
                checksSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(checks);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ArenaScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                VerifyOfficial(plate, collector, zone);
                Debug.Log("[Lab6OfficialSetup] LAB6_OFFICIAL_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab6OfficialSetup] LAB6_OFFICIAL_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void EnsureLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) throw new Exception("TagManager.asset не найден");
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            string[] names = { "PhysicsBall", "BallZone", "PlayerZone" };
            foreach (string name in names)
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++)
                {
                    if (layers.GetArrayElementAtIndex(i).stringValue == name) { exists = true; break; }
                }
                if (exists) continue;

                bool added = false;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    {
                        layers.GetArrayElementAtIndex(i).stringValue = name;
                        added = true;
                        break;
                    }
                }
                if (!added) throw new Exception("Нет свободного слота для " + name);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            foreach (string name in names)
            {
                if (LayerMask.NameToLayer(name) < 0) throw new Exception("Слой не создан: " + name);
            }
            Debug.Log($"[Lab6OfficialSetup] Layers: PhysicsBall={LayerMask.NameToLayer("PhysicsBall")}, BallZone={LayerMask.NameToLayer("BallZone")}, PlayerZone={LayerMask.NameToLayer("PlayerZone")}");
        }

        private static void ConfigureMatrix()
        {
            int def = 0;
            int player = RequireLayer("Player");
            int environment = RequireLayer("Environment");
            int pb = RequireLayer("PhysicsBall");
            int bz = RequireLayer("BallZone");
            int pz = RequireLayer("PlayerZone");

            SetIgnore(pb, def, false);
            SetIgnore(pb, player, false);
            SetIgnore(pb, pb, false);
            SetIgnore(pb, bz, false);
            SetIgnore(pb, pz, true);
            SetIgnore(pb, environment, false);

            SetIgnore(bz, def, true);
            SetIgnore(bz, player, true);
            SetIgnore(bz, bz, true);
            SetIgnore(bz, pz, true);

            SetIgnore(pz, def, true);
            SetIgnore(pz, player, false);
            SetIgnore(pz, pz, true);
        }

        private static void SetIgnore(int a, int b, bool ignore)
        {
            Physics.IgnoreLayerCollision(a, b, ignore);
        }

        private static int RequireLayer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new Exception("Слой не найден: " + name);
            return layer;
        }

        private static Material EnsureMaterial(string name, Color color)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject EnsureBallPrefab(string name, Material material, float mass)
        {
            string path = PrefabsDir + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = name;
            root.layer = RequireLayer("PhysicsBall");
            root.transform.localScale = Vector3.one * 0.7f;
            root.GetComponent<MeshRenderer>().sharedMaterial = material;
            var collider = root.GetComponent<SphereCollider>();
            collider.isTrigger = false;
            var body = root.AddComponent<Rigidbody>();
            body.useGravity = true;
            body.isKinematic = false;
            body.detectCollisions = true;
            body.mass = mass;
            body.drag = 0.15f;
            body.angularDrag = 0.15f;
            root.AddComponent<PhysicsBall>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateEmpty(string name, Transform parent, Vector3 worldPos, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            return go;
        }

        private static GameObject CreateCube(string name, Transform parent, int layer, Vector3 worldPos, Vector3 scale, Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = worldPos;
            go.transform.localScale = scale;
            go.transform.rotation = Quaternion.identity;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = material;
            return go;
        }

        private static void VerifyOfficial(BallImpactTarget plate, BallCollector collector, PlayerPresenceZone zone)
        {
            if (plate == null || collector == null || zone == null) throw new Exception("Не все компоненты созданы");
            if (LayerMask.NameToLayer("PhysicsBall") < 0 || LayerMask.NameToLayer("BallZone") < 0 || LayerMask.NameToLayer("PlayerZone") < 0)
                throw new Exception("Не все слои созданы");
            Debug.Log("[Lab6OfficialSetup] Official Lab 6 objects built: plate, collector, player zone, checks, 9 balls");
        }
    }
}
