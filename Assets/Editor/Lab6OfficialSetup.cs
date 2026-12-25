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
        private const string OutpostPath = "Environment/ModularStructures/ModularOutpost_Variant";
        private const float OutpostScale = 1.4f;
        private const float DeviceOffset = 3.6f;
        private const float DeviceRowZ = 2.7f;
        private const float BallsXOffset = 3.1f;
        private const float BallsZOffset = -3.1f;
        private const float BallStep = 0.9f;

        [MenuItem("ArenaSurvival/Lab 6/Build Official Contacts and Checks")]
        public static void BuildOfficial()
        {
            try
            {
                EnsureLayers();
                ConfigureMatrix();
                Directory.CreateDirectory(PrefabsDir);
                AssetDatabase.Refresh();

                Material idle = EnsureMaterial("M_Lab6_Idle", new Color(0.28f, 0.34f, 0.42f, 1f), 0.25f);
                Material active = EnsureMaterial("M_Lab6_Active", new Color(0.20f, 0.85f, 0.35f, 1f), 0.25f);
                Material wood = EnsureMaterial("M_Lab6_BallWood", new Color(0.62f, 0.40f, 0.20f, 1f), 0.25f);
                Material rubber = EnsureMaterial("M_Lab6_BallRubber", new Color(0.18f, 0.20f, 0.24f, 1f), 0.25f);
                Material heavy = EnsureMaterial("M_Lab6_BallHeavy", new Color(0.48f, 0.52f, 0.58f, 1f), 0.25f);
                Material accent = EnsureMaterial("M_Lab6_ZoneAccent", new Color(0.08f, 0.72f, 0.90f, 1f), 0.45f);
                Material padMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/M_InteractionPlaza.mat");
                if (padMat == null) padMat = idle;

                GameObject ballWood = EnsureBallPrefab("PF_Ball_Wood", wood, 1f);
                GameObject ballRubber = EnsureBallPrefab("PF_Ball_Rubber", rubber, 1.2f);
                GameObject ballHeavy = EnsureBallPrefab("PF_Ball_Heavy", heavy, 2.5f);

                Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
                if (scene.name != "Arena_01") throw new Exception("Открыта не Arena_01");

                GameObject gameplay = GameObject.Find("Gameplay");
                if (gameplay == null) throw new Exception("Gameplay не найден");

                Transform old = gameplay.transform.Find(OfficialRootName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

                int envLayer = RequireLayer("Environment");
                int ballZoneLayer = RequireLayer("BallZone");
                int playerZoneLayer = RequireLayer("PlayerZone");

                GameObject outpostGo = GameObject.Find(OutpostPath);
                if (outpostGo == null) throw new Exception("Коричневая арена не найдена: " + OutpostPath);
                Transform outpost = outpostGo.transform;
                outpost.rotation = Quaternion.identity;
                outpost.localScale = Vector3.one * OutpostScale;
                EditorUtility.SetDirty(outpost);
                Physics.SyncTransforms();

                Vector3 outpostCenter = outpost.position;
                if (!Physics.Raycast(new Vector3(outpostCenter.x, outpostCenter.y + 5f, outpostCenter.z), Vector3.down, out RaycastHit floorHit, 15f, ~0, QueryTriggerInteraction.Ignore))
                    throw new Exception("Не найден пол внутри коричневой арены");
                float topY = floorHit.point.y;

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
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;

                Vector3 right = outpost.right;
                Vector3 forward = outpost.forward;
                Vector3 devicesCenter = outpostCenter + forward * DeviceRowZ;
                Vector3 platePos = devicesCenter - right * DeviceOffset;
                Vector3 collectorPos = devicesCenter;
                Vector3 playerZonePos = devicesCenter + right * DeviceOffset;
                Vector3 ballsCenter = outpostCenter + right * BallsXOffset + forward * BallsZOffset;

                GameObject plateRoot = CreateEmpty("BallImpactTarget_01", root.transform, new Vector3(platePos.x, topY, platePos.z), 0);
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

                GameObject collectorRoot = CreateEmpty("BallCollector_01", root.transform, new Vector3(collectorPos.x, topY, collectorPos.z), ballZoneLayer);
                var collectorBox = collectorRoot.AddComponent<BoxCollider>();
                collectorBox.center = new Vector3(0f, 1f, 0f);
                collectorBox.size = new Vector3(3f, 2f, 3f);
                collectorBox.isTrigger = true;
                var collectorBody = collectorRoot.AddComponent<Rigidbody>();
                collectorBody.useGravity = false;
                collectorBody.isKinematic = true;
                collectorBody.detectCollisions = true;
                GameObject collectorVisual = CreateCube("Visual", collectorRoot.transform, ballZoneLayer, new Vector3(0f, 0.025f, 0f), new Vector3(3f, 0.05f, 3f), idle, false);
                var collector = collectorRoot.AddComponent<BallCollector>();
                var collectorSo = new SerializedObject(collector);
                collectorSo.FindProperty("indicator").objectReferenceValue = collectorVisual.GetComponent<Renderer>();
                collectorSo.FindProperty("idleMaterial").objectReferenceValue = idle;
                collectorSo.FindProperty("completeMaterial").objectReferenceValue = active;
                collectorSo.FindProperty("requiredBalls").intValue = 3;
                collectorSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(collector);

                GameObject zoneRoot = CreateEmpty("PlayerZone_01", root.transform, new Vector3(playerZonePos.x, topY, playerZonePos.z), playerZoneLayer);
                var zoneBox = zoneRoot.AddComponent<BoxCollider>();
                zoneBox.center = new Vector3(0f, 1f, 0f);
                zoneBox.size = new Vector3(3f, 2f, 3f);
                zoneBox.isTrigger = true;
                var zoneBody = zoneRoot.AddComponent<Rigidbody>();
                zoneBody.useGravity = false;
                zoneBody.isKinematic = true;
                zoneBody.detectCollisions = true;
                GameObject zoneVisual = CreateCube("Visual", zoneRoot.transform, playerZoneLayer, new Vector3(0f, 0.025f, 0f), new Vector3(3f, 0.05f, 3f), idle, false);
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
                float[] offsets = { -BallStep, 0f, BallStep };
                int ballIndex = 0;
                for (int iz = 0; iz < offsets.Length; iz++)
                {
                    for (int ix = 0; ix < offsets.Length; ix++)
                    {
                        GameObject ball = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[ballIndex % prefabs.Length]);
                        ball.name = "Ball_" + (ballIndex + 1).ToString("00");
                        ball.transform.SetParent(ballsRoot.transform, false);
                        Vector3 pos = ballsCenter + right * offsets[ix] + forward * offsets[iz];
                        ball.transform.position = new Vector3(pos.x, topY + 0.4f, pos.z);
                        ball.transform.rotation = Quaternion.identity;
                        ballIndex++;
                    }
                }

                BuildZoneDecor(root.transform, topY, outpost, devicesCenter, ballsCenter, padMat, accent);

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

        private static Material EnsureMaterial(string name, Color color, float smoothness = 0.25f)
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
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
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
            body.linearDamping = 0.15f;
            body.angularDamping = 0.15f;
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

        private static void BuildZoneDecor(
            Transform root,
            float floorY,
            Transform outpost,
            Vector3 devicesCenter,
            Vector3 ballsCenter,
            Material floorMaterial,
            Material accentMaterial)
        {
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            decor.localPosition = Vector3.zero;
            decor.localRotation = Quaternion.identity;
            decor.localScale = Vector3.one;

            const float devicesWidth = 10.5f;
            const float devicesDepth = 3.6f;
            const float ballsWidth = 2.9f;
            const float ballsDepth = 2.9f;

            CreateCube(
                "ZoneFloor_Devices",
                decor,
                0,
                new Vector3(devicesCenter.x, floorY + 0.004f, devicesCenter.z),
                new Vector3(devicesWidth, 0.008f, devicesDepth),
                floorMaterial,
                false);
            CreateCube(
                "ZoneFloor_Balls",
                decor,
                0,
                new Vector3(ballsCenter.x, floorY + 0.004f, ballsCenter.z),
                new Vector3(ballsWidth, 0.008f, ballsDepth),
                floorMaterial,
                false);

            CreateFrame("Frame_Devices", decor, devicesCenter.x, devicesCenter.z, devicesWidth, devicesDepth, 0.08f, floorY + 0.009f, accentMaterial);
            CreateFrame("Frame_Balls", decor, ballsCenter.x, ballsCenter.z, ballsWidth, ballsDepth, 0.08f, floorY + 0.009f, accentMaterial);

            Vector3 right = outpost.right;
            Vector3 forward = outpost.forward;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 marker = devicesCenter + right * (i * DeviceOffset) - forward * 1.55f;
                CreateCube(
                    "BayMarker_" + (i + 2),
                    decor,
                    0,
                    new Vector3(marker.x, floorY + 0.012f, marker.z),
                    new Vector3(0.45f, 0.008f, 0.08f),
                    accentMaterial,
                    false);
            }

            CreateZoneLight(
                "ZoneLight_Devices",
                decor,
                new Vector3(devicesCenter.x, floorY + 3.2f, devicesCenter.z),
                new Color(0.42f, 0.82f, 1f, 1f),
                2.2f,
                8f);
            CreateZoneLight(
                "ZoneLight_Balls",
                decor,
                new Vector3(ballsCenter.x, floorY + 2.8f, ballsCenter.z),
                new Color(1f, 0.78f, 0.45f, 1f),
                2.0f,
                6f);
        }

        private static void CreateFrame(
            string prefix,
            Transform parent,
            float centerX,
            float centerZ,
            float width,
            float depth,
            float trim,
            float y,
            Material material)
        {
            float halfWidth = width * 0.5f;
            float halfDepth = depth * 0.5f;
            const float height = 0.012f;

            CreateCube(prefix + "_North", parent, 0, new Vector3(centerX, y, centerZ + halfDepth - trim * 0.5f), new Vector3(width, height, trim), material, false);
            CreateCube(prefix + "_South", parent, 0, new Vector3(centerX, y, centerZ - halfDepth + trim * 0.5f), new Vector3(width, height, trim), material, false);
            CreateCube(prefix + "_West", parent, 0, new Vector3(centerX - halfWidth + trim * 0.5f, y, centerZ), new Vector3(trim, height, depth - trim * 2f), material, false);
            CreateCube(prefix + "_East", parent, 0, new Vector3(centerX + halfWidth - trim * 0.5f, y, centerZ), new Vector3(trim, height, depth - trim * 2f), material, false);
        }

        private static void CreateZoneLight(string name, Transform parent, Vector3 localPosition, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
        }

        private static void VerifyOfficial(BallImpactTarget plate, BallCollector collector, PlayerPresenceZone zone)
        {
            if (plate == null || collector == null || zone == null) throw new Exception("Не все компоненты созданы");
            if (LayerMask.NameToLayer("PhysicsBall") < 0 || LayerMask.NameToLayer("BallZone") < 0 || LayerMask.NameToLayer("PlayerZone") < 0)
                throw new Exception("Не все слои созданы");

            Transform root = plate.transform.parent;
            if (root == null || root.name != OfficialRootName) throw new Exception("Lab6Official root не найден");
            if (root.Find("Lab6OfficialPad") != null || root.Find("Lab6OfficialWalkway") != null)
                throw new Exception("Отдельная площадка Lab6OfficialPad должна быть удалена");

            GameObject outpostGo = GameObject.Find(OutpostPath);
            if (outpostGo == null) throw new Exception("Коричневая арена не найдена при проверке");
            Transform outpost = outpostGo.transform;
            if (Quaternion.Angle(outpost.rotation, Quaternion.identity) > 0.5f)
                throw new Exception("Коричневая арена не развёрнута входом к основной арене");
            float scale = outpost.lossyScale.x;
            if (scale < 1.3f)
                throw new Exception("Коричневая арена не увеличена для размещения Lab 6: scale=" + scale);
            float halfInterior = (4f - 0.15f) * scale;

            foreach (Transform device in new[] { plate.transform, collector.transform, zone.transform })
            {
                Vector3 rel = device.position - outpost.position;
                if (Mathf.Abs(rel.x) + 1.5f > halfInterior + 0.01f || Mathf.Abs(rel.z) + 1.5f > halfInterior + 0.01f)
                    throw new Exception("Устройство Lab6 вышло за пределы коричневой арены: " + device.position);
            }

            if (Vector3.Distance(plate.transform.position, collector.transform.position) < 3.2f ||
                Vector3.Distance(collector.transform.position, zone.transform.position) < 3.2f)
                throw new Exception("Устройства Lab6 расположены слишком близко друг к другу");

            PhysicsBall[] balls = root.GetComponentsInChildren<PhysicsBall>(true);
            if (balls.Length != 9) throw new Exception("Ожидалось 9 шаров Lab 6, найдено: " + balls.Length);
            foreach (PhysicsBall ball in balls)
            {
                Vector3 rel = ball.transform.position - outpost.position;
                if (Mathf.Abs(rel.x) + 0.35f > halfInterior + 0.01f || Mathf.Abs(rel.z) + 0.35f > halfInterior + 0.01f)
                    throw new Exception("Шар Lab6 вышла за пределы коричневой арены: " + ball.name);
            }

            Debug.Log("[Lab6OfficialSetup] Official Lab 6 objects built inside brown ModularOutpost_Variant: plate, collector, player zone, 9 balls, decor");
        }
    }
}
