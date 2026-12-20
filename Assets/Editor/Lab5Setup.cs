using System;
using System.Collections.Generic;
using System.IO;
using ArenaSurvival.Gameplay.PhysicsMechanics;
using ArenaSurvival.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    /// <summary>
    /// Собирает физическую зону Laboratory_5 в проекте ArenaSurvival-Lab5:
    /// префабы PF_PushableCrate, PF_HeavyCrate, PF_RollingBall, PF_Ramp,
    /// PF_LaunchPad, PF_ForceZone, Physic Material и сцену Arena_01.
    /// </summary>
    public static class Lab5Setup
    {
        private const string Root = "Assets/_Project";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string PhysicsMaterialsDir = Root + "/Art/PhysicsMaterials";
        private const string PrefabsPhysicsDir = Root + "/Prefabs/Physics";
        private const string ScenePath = Root + "/Scenes/Arena_01.unity";
        private const string MaterialRoot = MaterialsDir + "/";
        private const string PhysicsMaterialRoot = PhysicsMaterialsDir + "/";

        [MenuItem("ArenaSurvival/Lab 5/Build Physics Zone")]
        public static void BuildLab5()
        {
            try
            {
                Directory.CreateDirectory(PrefabsPhysicsDir);
                Directory.CreateDirectory(PhysicsMaterialsDir);
                AssetDatabase.Refresh();

                CreatePhysicsMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                CreatePushableCratePrefab();
                CreateHeavyCratePrefab();
                CreateRollingBallPrefab();
                CreateRampPrefab();
                CreateLaunchPadPrefab();
                CreateForceZonePrefab();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab5();
                Debug.Log("[Lab5Setup] LAB5_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab5Setup] LAB5_BUILD_FAILED: " + e);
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

        private static PhysicsMaterial LoadPhysicsMaterial(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsMaterialRoot + name + ".physicMaterial");
            if (mat == null) throw new Exception("PhysicsMaterial not found: " + name);
            return mat;
        }

        private static PhysicsMaterial CreatePhysicsMaterial(string name, float dynamicFriction, float staticFriction, float bounciness)
        {
            string path = PhysicsMaterialRoot + name + ".physicMaterial";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial(name);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.dynamicFriction = dynamicFriction;
            mat.staticFriction = staticFriction;
            mat.bounciness = bounciness;
            mat.frictionCombine = PhysicsMaterialCombine.Average;
            mat.bounceCombine = PhysicsMaterialCombine.Average;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePhysicsMaterials()
        {
            CreatePhysicsMaterial("PM_Crate", 0.60f, 0.65f, 0.0f);
            CreatePhysicsMaterial("PM_HeavyCrate", 0.85f, 0.90f, 0.0f);
            CreatePhysicsMaterial("PM_Ball", 0.05f, 0.05f, 0.15f);
            CreatePhysicsMaterial("PM_Ramp", 0.40f, 0.45f, 0.0f);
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

        private static void ConfigureBody(Rigidbody body, float mass, float linearDamping, float angularDamping, RigidbodyConstraints constraints, CollisionDetectionMode detection, RigidbodyInterpolation interpolation)
        {
            body.mass = mass;
            body.useGravity = true;
            body.isKinematic = false;
            body.linearDamping = linearDamping;
            body.angularDamping = angularDamping;
            body.constraints = constraints;
            body.collisionDetectionMode = detection;
            body.interpolation = interpolation;
        }

        private static void CreatePushableCratePrefab()
        {
            var root = new GameObject("PF_PushableCrate");
            var body = root.AddComponent<Rigidbody>();
            ConfigureBody(body, 4f, 0.40f, 0.50f,
                RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ,
                CollisionDetectionMode.Continuous, RigidbodyInterpolation.Interpolate);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = Vector3.one;
            col.sharedMaterial = LoadPhysicsMaterial("PM_Crate");

            CreatePrimitive("Visual", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.5f, 0f), Vector3.one, Quaternion.identity, LoadMaterial("M_Crate"), false);
            SavePrefab(PrefabsPhysicsDir + "/PF_PushableCrate.prefab", root);
        }

        private static void CreateHeavyCratePrefab()
        {
            var root = new GameObject("PF_HeavyCrate");
            var body = root.AddComponent<Rigidbody>();
            ConfigureBody(body, 50f, 0.80f, 0.80f,
                RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ,
                CollisionDetectionMode.Continuous, RigidbodyInterpolation.Interpolate);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(1.5f, 1.5f, 1.5f);
            col.sharedMaterial = LoadPhysicsMaterial("PM_HeavyCrate");

            CreatePrimitive("Visual", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.5f, 1.5f, 1.5f), Quaternion.identity, LoadMaterial("M_Obstacle"), false);
            SavePrefab(PrefabsPhysicsDir + "/PF_HeavyCrate.prefab", root);
        }

        private static void CreateRollingBallPrefab()
        {
            var root = new GameObject("PF_RollingBall");
            var body = root.AddComponent<Rigidbody>();
            ConfigureBody(body, 2f, 0.05f, 0.05f,
                RigidbodyConstraints.None,
                CollisionDetectionMode.ContinuousDynamic, RigidbodyInterpolation.Interpolate);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.5f;
            col.sharedMaterial = LoadPhysicsMaterial("PM_Ball");

            CreatePrimitive("Visual", PrimitiveType.Sphere, root.transform, Vector3.zero, Vector3.one, Quaternion.identity, LoadMaterial("M_DoorLeaf"), false);
            SavePrefab(PrefabsPhysicsDir + "/PF_RollingBall.prefab", root);
        }

        private static void CreateRampPrefab()
        {
            var root = new GameObject("PF_Ramp");
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 0.12f, 4.5f);
            col.sharedMaterial = LoadPhysicsMaterial("PM_Ramp");

            var frameMat = LoadMaterial("M_DoorFrame");
            var accentMat = LoadMaterial("M_DoorAccent");
            CreatePrimitive("RampSurface", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(2.2f, 0.12f, 4.5f), Quaternion.identity, frameMat, false);
            CreatePrimitive("Edge_Left", PrimitiveType.Cube, root.transform, new Vector3(-1.04f, 0.08f, 0f), new Vector3(0.08f, 0.04f, 4.4f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Edge_Right", PrimitiveType.Cube, root.transform, new Vector3(1.04f, 0.08f, 0f), new Vector3(0.08f, 0.04f, 4.4f), Quaternion.identity, accentMat, false);
            SavePrefab(PrefabsPhysicsDir + "/PF_Ramp.prefab", root);
        }

        private static void CreateLaunchPadPrefab()
        {
            var root = new GameObject("PF_LaunchPad");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.10f, 0f);
            col.size = new Vector3(1.8f, 0.20f, 1.8f);

            var pad = root.AddComponent<LaunchPad>();
            var so = new SerializedObject(pad);
            so.FindProperty("launchDirection").vector3Value = new Vector3(0.15f, 1f, 0.25f);
            so.FindProperty("impulseStrength").floatValue = 7.5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var activeMat = LoadMaterial("M_BeaconActive");
            var accentMat = LoadMaterial("M_DoorAccent");
            CreatePrimitive("PadVisual", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.8f, 0.08f, 1.8f), Quaternion.identity, activeMat, false);
            CreatePrimitive("Arrow_A", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.10f, -0.28f), new Vector3(0.90f, 0.04f, 0.14f), Quaternion.Euler(0f, -25f, 0f), accentMat, false);
            CreatePrimitive("Arrow_B", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.10f, 0.28f), new Vector3(0.90f, 0.04f, 0.14f), Quaternion.Euler(0f, 25f, 0f), accentMat, false);
            SavePrefab(PrefabsPhysicsDir + "/PF_LaunchPad.prefab", root);
        }

        private static void CreateForceZonePrefab()
        {
            var root = new GameObject("PF_ForceZone");
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.60f, 0f);
            col.size = new Vector3(2.4f, 1.2f, 2.0f);

            var zone = root.AddComponent<ForceZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("forceDirection").vector3Value = Vector3.right;
            so.FindProperty("forceStrength").floatValue = 24f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var guideMat = LoadMaterial("M_ZoneGuide");
            var accentMat = LoadMaterial("M_DoorAccent");
            CreatePrimitive("FloorMarker", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.2f, 0.03f, 1.8f), Quaternion.identity, guideMat, false);
            CreatePrimitive("Post_Left", PrimitiveType.Cube, root.transform, new Vector3(-1.12f, 0.50f, 0f), new Vector3(0.06f, 0.90f, 1.8f), Quaternion.identity, accentMat, false);
            CreatePrimitive("Post_Right", PrimitiveType.Cube, root.transform, new Vector3(1.12f, 0.50f, 0f), new Vector3(0.06f, 0.90f, 1.8f), Quaternion.identity, accentMat, false);
            SavePrefab(PrefabsPhysicsDir + "/PF_ForceZone.prefab", root);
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

            var oldZone = GameObject.Find("Gameplay/PhysicsZone");
            if (oldZone != null) UnityEngine.Object.DestroyImmediate(oldZone);

            var pushablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_PushableCrate.prefab");
            var heavyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_HeavyCrate.prefab");
            var ballPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_RollingBall.prefab");
            var rampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_Ramp.prefab");
            var padPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_LaunchPad.prefab");
            var forcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_ForceZone.prefab");

            if (pushablePrefab == null || heavyPrefab == null || ballPrefab == null || rampPrefab == null || padPrefab == null || forcePrefab == null)
            {
                throw new Exception("Не найдены префабы PhysicsZone");
            }

            var zone = new GameObject("PhysicsZone");
            zone.transform.SetParent(gameplay.transform, false);

            InstantiatePrefab(pushablePrefab, zone.transform, new Vector3(-7.2f, 0.02f, 3.0f), Quaternion.identity, "PushableCrate");
            InstantiatePrefab(heavyPrefab, zone.transform, new Vector3(-7.2f, 0.02f, 6.0f), Quaternion.identity, "HeavyCrate");
            InstantiatePrefab(rampPrefab, zone.transform, new Vector3(-4.0f, 0.63f, 5.6f), Quaternion.Euler(-15f, 0f, 0f), "Ramp");
            InstantiatePrefab(ballPrefab, zone.transform, new Vector3(-4.0f, 1.46f, 6.55f), Quaternion.identity, "RollingBall");
            InstantiatePrefab(padPrefab, zone.transform, new Vector3(-1.8f, 0.03f, 4.2f), Quaternion.identity, "LaunchPad");
            InstantiatePrefab(forcePrefab, zone.transform, new Vector3(-4.0f, 0.0f, 2.2f), Quaternion.identity, "ForceZone");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Lab5] PhysicsZone assembled with 6 children");
        }

        private static void VerifyLab5()
        {
            var pushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_PushableCrate.prefab");
            var heavyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_HeavyCrate.prefab");
            var ballPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_RollingBall.prefab");
            var rampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_Ramp.prefab");
            var padPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_LaunchPad.prefab");
            var forcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPhysicsDir + "/PF_ForceZone.prefab");

            var zone = GameObject.Find("Gameplay/PhysicsZone");
            var expected = new[] { "PushableCrate", "HeavyCrate", "RollingBall", "Ramp", "LaunchPad", "ForceZone" };
            var present = new List<string>();
            if (zone != null)
            {
                foreach (Transform child in zone.transform) present.Add(child.name);
            }
            bool hierarchyOk = zone != null && present.Count == expected.Length;
            foreach (string name in expected) if (!present.Contains(name)) hierarchyOk = false;

            Debug.Log($"[Lab5] prefabs: pushable={(pushPrefab != null)}, heavy={(heavyPrefab != null)}, ball={(ballPrefab != null)}, ramp={(rampPrefab != null)}, launchPad={(padPrefab != null)}, forceZone={(forcePrefab != null)}");
            Debug.Log($"[Lab5] PhysicsZone={(zone != null)}, hierarchyOk={hierarchyOk}, children=[{string.Join(", ", present)}]");

            if (pushPrefab != null)
            {
                var rb = pushPrefab.GetComponent<Rigidbody>();
                var col = pushPrefab.GetComponent<BoxCollider>();
                Debug.Log($"[Lab5] PushableCrate: mass={rb.mass}, damping={rb.linearDamping}/{rb.angularDamping}, constraints={rb.constraints}, detection={rb.collisionDetectionMode}, interpolation={rb.interpolation}, material={(col.sharedMaterial != null ? col.sharedMaterial.name : "null")}");
            }
            if (heavyPrefab != null)
            {
                var rb = heavyPrefab.GetComponent<Rigidbody>();
                var col = heavyPrefab.GetComponent<BoxCollider>();
                Debug.Log($"[Lab5] HeavyCrate: mass={rb.mass}, damping={rb.linearDamping}/{rb.angularDamping}, constraints={rb.constraints}, detection={rb.collisionDetectionMode}, interpolation={rb.interpolation}, material={(col.sharedMaterial != null ? col.sharedMaterial.name : "null")}");
            }
            if (ballPrefab != null)
            {
                var rb = ballPrefab.GetComponent<Rigidbody>();
                var col = ballPrefab.GetComponent<SphereCollider>();
                Debug.Log($"[Lab5] RollingBall: mass={rb.mass}, damping={rb.linearDamping}/{rb.angularDamping}, constraints={rb.constraints}, detection={rb.collisionDetectionMode}, interpolation={rb.interpolation}, material={(col.sharedMaterial != null ? col.sharedMaterial.name : "null")}");
            }
            if (rampPrefab != null)
            {
                var col = rampPrefab.GetComponent<BoxCollider>();
                Debug.Log($"[Lab5] Ramp: collider={(col != null)}, material={(col != null && col.sharedMaterial != null ? col.sharedMaterial.name : "null")}, kinematicStatic={(rampPrefab.GetComponent<Rigidbody>() == null)}");
            }
            if (padPrefab != null)
            {
                var script = padPrefab.GetComponent<LaunchPad>();
                Debug.Log($"[Lab5] LaunchPad: script={(script != null)}, impulse={script.ImpulseStrength}, direction={script.LaunchDirection.ToString("F2")}");
            }
            if (forcePrefab != null)
            {
                var script = forcePrefab.GetComponent<ForceZone>();
                Debug.Log($"[Lab5] ForceZone: script={(script != null)}, force={script.ForceStrength}, direction={script.ForceDirection.ToString("F2")}");
            }

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/PF_FirstPersonPlayer.prefab");
            var pusher = playerPrefab != null ? playerPrefab.GetComponent<ObstaclePusher>() : null;
            float maxPushMass = 0f;
            if (pusher != null)
            {
                var so = new SerializedObject(pusher);
                var prop = so.FindProperty("maximumPushableMass");
                if (prop != null) maxPushMass = prop.floatValue;
            }
            float pushMass = pushPrefab != null ? pushPrefab.GetComponent<Rigidbody>().mass : -1f;
            float heavyMass = heavyPrefab != null ? heavyPrefab.GetComponent<Rigidbody>().mass : -1f;
            Debug.Log($"[Lab5] Player ObstaclePusher: present={(pusher != null)}, maximumPushableMass={maxPushMass:F1}; pushableMass={pushMass:F1} <= limit={pushMass <= maxPushMass}; heavyMass={heavyMass:F1} > limit={heavyMass > maxPushMass}");
            Debug.Log($"[Lab5] Pushability check: pushable={(pushMass <= maxPushMass ? "PASS" : "FAIL")}, heavyNotPushable={(heavyMass > maxPushMass ? "PASS" : "FAIL")}");

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string launchSource = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/Scripts/Gameplay/Physics/LaunchPad.cs"));
            string forceSource = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/Scripts/Gameplay/Physics/ForceZone.cs"));
            bool impulseOk = launchSource.Contains("ForceMode.Impulse");
            bool forceOk = forceSource.Contains("ForceMode.Force");
            Debug.Log($"[Lab5] ForceMode check: LaunchPad Impulse={(impulseOk ? "PASS" : "FAIL")}, ForceZone Force={(forceOk ? "PASS" : "FAIL")}");

            bool configOk =
                pushPrefab != null && heavyPrefab != null && ballPrefab != null &&
                pushPrefab.GetComponent<Rigidbody>().constraints == (RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ) &&
                pushPrefab.GetComponent<Rigidbody>().collisionDetectionMode == CollisionDetectionMode.Continuous &&
                pushPrefab.GetComponent<Rigidbody>().interpolation == RigidbodyInterpolation.Interpolate &&
                heavyPrefab.GetComponent<Rigidbody>().collisionDetectionMode == CollisionDetectionMode.Continuous &&
                ballPrefab.GetComponent<Rigidbody>().collisionDetectionMode == CollisionDetectionMode.ContinuousDynamic &&
                ballPrefab.GetComponent<Rigidbody>().interpolation == RigidbodyInterpolation.Interpolate;
            Debug.Log($"[Lab5] Config check (Constraints/Collision Detection/Interpolation): {(configOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Lab5] Overall: {(hierarchyOk && impulseOk && forceOk && configOk && pushMass <= maxPushMass && heavyMass > maxPushMass ? "PASS" : "FAIL")}");
        }
    }
}
