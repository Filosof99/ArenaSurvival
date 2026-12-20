using System;
using System.Collections.Generic;
using System.IO;
using ArenaSurvival.Gameplay.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    /// <summary>
    /// Собирает InteractionZone Laboratory_6 в проекте ArenaSurvival-Lab6:
    /// тег Player, слои Player/Environment/Interactable/Trigger, матрицу столкновений,
    /// префабы PF_Pickup, PF_DamageZone, PF_GoalZone, PF_Checkpoint, PF_ActivationTrigger
    /// и сцену Arena_01.
    /// </summary>
    public static class Lab6Setup
    {
        private const string Root = "Assets/_Project";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string PrefabsInteractionDir = Root + "/Prefabs/Interaction";
        private const string ScenePath = Root + "/Scenes/Arena_01.unity";
        private const string MaterialRoot = MaterialsDir + "/";
        private const string PrefabsInteractionRoot = PrefabsInteractionDir + "/";

        private static readonly string[] LayerNames =
        {
            "Player",
            "Environment",
            "Interactable",
            "Trigger"
        };

        [MenuItem("ArenaSurvival/Lab 6/Build Interaction Zone")]
        public static void BuildLab6()
        {
            try
            {
                Directory.CreateDirectory(PrefabsInteractionDir);
                AssetDatabase.Refresh();

                ConfigureTagsAndLayers();
                ConfigureCollisionMatrix();
                CreateMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                CreatePickupPrefab();
                CreateDamageZonePrefab();
                CreateGoalZonePrefab();
                CreateCheckpointPrefab();
                CreateActivationTriggerPrefab();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                ConfigurePlayerPrefab();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                BuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab6();
                Debug.Log("[Lab6Setup] LAB6_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab6Setup] LAB6_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void ConfigureTagsAndLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new Exception("TagManager.asset не найден");
            }

            var tagManager = new SerializedObject(assets[0]);
            var tags = tagManager.FindProperty("tags");
            if (tags == null)
            {
                throw new Exception("В TagManager нет свойства tags");
            }

            bool hasPlayerTag = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == "Player")
                {
                    hasPlayerTag = true;
                    break;
                }
            }

            if (!hasPlayerTag)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
            }

            var layers = tagManager.FindProperty("layers");
            if (layers == null || layers.arraySize < 12)
            {
                throw new Exception("В TagManager недостаточно слотов layers");
            }

            for (int i = 0; i < LayerNames.Length; i++)
            {
                var layerProperty = layers.GetArrayElementAtIndex(8 + i);
                layerProperty.stringValue = LayerNames[i];
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            foreach (string layerName in LayerNames)
            {
                int layer = LayerMask.NameToLayer(layerName);
                if (layer < 0)
                {
                    throw new Exception("Не удалось создать слой: " + layerName);
                }
            }

            Debug.Log($"[Lab6] Layers configured: Player={LayerMask.NameToLayer("Player")}, Environment={LayerMask.NameToLayer("Environment")}, Interactable={LayerMask.NameToLayer("Interactable")}, Trigger={LayerMask.NameToLayer("Trigger")}; tag Player added");
        }

        private static void ConfigureCollisionMatrix()
        {
            int player = RequireLayer("Player");
            int environment = RequireLayer("Environment");
            int interactable = RequireLayer("Interactable");
            int trigger = RequireLayer("Trigger");

            Physics.IgnoreLayerCollision(player, player, true);
            Physics.IgnoreLayerCollision(environment, interactable, true);
            Physics.IgnoreLayerCollision(environment, trigger, true);
            Physics.IgnoreLayerCollision(interactable, interactable, true);
            Physics.IgnoreLayerCollision(interactable, trigger, true);
            Physics.IgnoreLayerCollision(trigger, trigger, true);

            Physics.IgnoreLayerCollision(player, environment, false);
            Physics.IgnoreLayerCollision(player, interactable, false);
            Physics.IgnoreLayerCollision(player, trigger, false);
            Physics.IgnoreLayerCollision(environment, environment, false);

            Debug.Log("[Lab6] Layer Collision Matrix configured: Player-Environment/Interactable/Trigger enabled; Environment-Interactable/Trigger, Interactable-Trigger/Interactable, Trigger-Trigger disabled");
        }

        private static int RequireLayer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0)
            {
                throw new Exception("Слой не найден: " + name);
            }

            return layer;
        }

        private static void CreateMaterials()
        {
            CreateMaterial("M_Pickup", new Color(0.10f, 0.78f, 0.95f, 1f));
            CreateMaterial("M_DamageZone", new Color(0.92f, 0.16f, 0.12f, 1f));
            CreateMaterial("M_GoalZone", new Color(0.20f, 0.85f, 0.35f, 1f));
            CreateMaterial("M_Checkpoint", new Color(0.20f, 0.50f, 0.95f, 1f));
            CreateMaterial("M_ActivationTrigger", new Color(0.95f, 0.75f, 0.15f, 1f));
            CreateMaterial("M_InteractionPlaza", new Color(0.12f, 0.15f, 0.20f, 1f));
            CreateMaterial("M_InteractionPath", new Color(0.12f, 0.72f, 0.78f, 1f));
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
                    throw new Exception("Не найден шейдер для материала " + name);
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
                throw new Exception("Material not found: " + name);
            }

            return material;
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
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
            }

            return go;
        }

        private static GameObject CreateTriggerRoot(string name, string layerName, Vector3 center, Vector3 size)
        {
            var root = new GameObject(name);
            root.layer = RequireLayer(layerName);

            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.center = center;
            collider.size = size;

            var body = root.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;

            return root;
        }

        private static GameObject SavePrefab(string path, GameObject root)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null)
            {
                throw new Exception("Не удалось сохранить префаб: " + path);
            }

            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreatePickupPrefab()
        {
            var root = CreateTriggerRoot("PF_Pickup", "Interactable", new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.7f, 0.7f));
            root.AddComponent<Pickup>();
            CreatePrimitive("Visual", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.36f, 0.36f, 0.36f), Quaternion.Euler(0f, 45f, 0f), LoadMaterial("M_Pickup"), false);
            SavePrefab(PrefabsInteractionRoot + "PF_Pickup.prefab", root);
        }

        private static void CreateDamageZonePrefab()
        {
            var root = CreateTriggerRoot("PF_DamageZone", "Trigger", new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f));
            root.AddComponent<DamageZoneController>();
            CreatePrimitive("Pad", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.025f, 0f), new Vector3(2f, 0.05f, 2f), Quaternion.identity, LoadMaterial("M_DamageZone"), false);
            CreatePrimitive("Post_L", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 0.35f, 0.92f), new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity, LoadMaterial("M_DamageZone"), false);
            CreatePrimitive("Post_R", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 0.35f, 0.92f), new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity, LoadMaterial("M_DamageZone"), false);
            SavePrefab(PrefabsInteractionRoot + "PF_DamageZone.prefab", root);
        }

        private static void CreateGoalZonePrefab()
        {
            var root = CreateTriggerRoot("PF_GoalZone", "Trigger", new Vector3(0f, 0.75f, 0f), new Vector3(2f, 1.5f, 2f));
            root.AddComponent<GoalZone>();
            CreatePrimitive("Pad", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.025f, 0f), new Vector3(2f, 0.05f, 2f), Quaternion.identity, LoadMaterial("M_GoalZone"), false);
            CreatePrimitive("Arch_L", PrimitiveType.Cube, root.transform, new Vector3(-0.95f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), Quaternion.identity, LoadMaterial("M_GoalZone"), false);
            CreatePrimitive("Arch_R", PrimitiveType.Cube, root.transform, new Vector3(0.95f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), Quaternion.identity, LoadMaterial("M_GoalZone"), false);
            CreatePrimitive("Arch_Top", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.5f, 0f), new Vector3(2f, 0.1f, 0.1f), Quaternion.identity, LoadMaterial("M_GoalZone"), false);
            SavePrefab(PrefabsInteractionRoot + "PF_GoalZone.prefab", root);
        }

        private static void CreateCheckpointPrefab()
        {
            var root = CreateTriggerRoot("PF_Checkpoint", "Trigger", new Vector3(0f, 0.6f, 0f), new Vector3(1.5f, 1.2f, 1.5f));
            root.AddComponent<Checkpoint>();
            CreatePrimitive("Pad", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.05f, 1.2f), Quaternion.identity, LoadMaterial("M_Checkpoint"), false);
            SavePrefab(PrefabsInteractionRoot + "PF_Checkpoint.prefab", root);
        }

        private static void CreateActivationTriggerPrefab()
        {
            var root = CreateTriggerRoot("PF_ActivationTrigger", "Trigger", new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 1f, 1.5f));
            root.AddComponent<ActivationTrigger>();
            CreatePrimitive("Pad", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.025f, 0f), new Vector3(1.5f, 0.05f, 1.5f), Quaternion.identity, LoadMaterial("M_ActivationTrigger"), false);
            SavePrefab(PrefabsInteractionRoot + "PF_ActivationTrigger.prefab", root);
        }

        private static void ConfigurePlayerPrefab()
        {
            string playerPath = Root + "/Prefabs/Characters/PF_FirstPersonPlayer.prefab";
            var playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null)
            {
                throw new Exception("Не удалось загрузить префаб Player: " + playerPath);
            }

            playerRoot.tag = "Player";
            playerRoot.layer = RequireLayer("Player");

            if (playerRoot.GetComponent<PickupCollector>() == null)
            {
                playerRoot.AddComponent<PickupCollector>();
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
            Debug.Log("[Lab6] Player prefab configured: tag=Player, layer=Player, PickupCollector added");
        }

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.name != "Arena_01")
            {
                throw new Exception("Открыта не Arena_01");
            }

            var gameplay = GameObject.Find("Gameplay");
            if (gameplay == null)
            {
                throw new Exception("В сцене Arena_01 нет объекта Gameplay");
            }

            var environment = GameObject.Find("Environment");
            if (environment != null)
            {
                SetLayerRecursively(environment, RequireLayer("Environment"));
            }

            BuildArenaLimits(environment);

            var oldZone = GameObject.Find("Gameplay/InteractionZone");
            if (oldZone != null)
            {
                UnityEngine.Object.DestroyImmediate(oldZone);
            }

            var pickupPrefab = LoadPrefab("PF_Pickup");
            var damagePrefab = LoadPrefab("PF_DamageZone");
            var goalPrefab = LoadPrefab("PF_GoalZone");
            var checkpointPrefab = LoadPrefab("PF_Checkpoint");
            var activationPrefab = LoadPrefab("PF_ActivationTrigger");

            var zone = new GameObject("InteractionZone");
            zone.transform.SetParent(gameplay.transform, false);

            int environmentLayer = RequireLayer("Environment");
            Material plazaMaterial = LoadMaterial("M_InteractionPlaza");
            Material pathMaterial = LoadMaterial("M_InteractionPath");

            const float plazaX = -18.0f;
            const float plazaZ = -15.15f;
            const float plazaWidth = 10.8f;
            const float plazaDepth = 6.6f;
            float topY = ComputePlazaTopY(plazaX, plazaZ, plazaWidth, plazaDepth);
            float stationY = topY + 0.01f;

            var plaza = CreateWorldPrimitive(
                "InteractionPlaza",
                PrimitiveType.Cube,
                zone.transform,
                new Vector3(plazaX, topY - 0.25f, plazaZ),
                new Vector3(plazaWidth, 0.5f, plazaDepth),
                Quaternion.identity,
                plazaMaterial,
                true);
            plaza.layer = environmentLayer;

            CreatePlazaTrim(zone.transform, plazaX, plazaZ, plazaWidth, plazaDepth, topY, pathMaterial, environmentLayer);

            // Дорожка от точки спавна к площадке InteractionZone.
            for (int i = 0; i < 3; i++)
            {
                float z = -8.8f - i * 1.0f;
                float y = SampleGroundHeight(-18f, z) + 0.025f;
                var step = CreateWorldPrimitive(
                    "ApproachStep_" + (i + 1),
                    PrimitiveType.Cube,
                    zone.transform,
                    new Vector3(-18f, y, z),
                    new Vector3(1.1f, 0.05f, 0.55f),
                    Quaternion.identity,
                    pathMaterial,
                    false);
                step.layer = environmentLayer;
            }

            const float pickupX = -18.0f;
            const float pickupZ = -12.9f;
            const float checkpointX = -21.2f;
            const float checkpointZ = -15.2f;
            const float damageX = -18.0f;
            const float damageZ = -16.8f;
            const float activationX = -15.2f;
            const float activationZ = -16.4f;
            const float goalX = -14.2f;
            const float goalZ = -13.9f;
            const float bridgeX = -18.0f;
            const float bridgeZ = -14.9f;

            InstantiatePrefab(pickupPrefab, zone.transform, new Vector3(pickupX, stationY, pickupZ), Quaternion.identity, "Pickup_01");
            InstantiatePrefab(checkpointPrefab, zone.transform, new Vector3(checkpointX, stationY, checkpointZ), Quaternion.identity, "Checkpoint_01");
            InstantiatePrefab(damagePrefab, zone.transform, new Vector3(damageX, stationY, damageZ), Quaternion.identity, "DamageZone_01");
            var activationInstance = InstantiatePrefab(activationPrefab, zone.transform, new Vector3(activationX, stationY, activationZ), Quaternion.identity, "ActivationTrigger_01");
            InstantiatePrefab(goalPrefab, zone.transform, new Vector3(goalX, stationY, goalZ), Quaternion.identity, "GoalZone_01");

            var bridge = CreateWorldPrimitive(
                "ActivationBridge",
                PrimitiveType.Cube,
                zone.transform,
                new Vector3(bridgeX, topY + 0.10f, bridgeZ),
                new Vector3(1.8f, 0.2f, 1.0f),
                Quaternion.identity,
                LoadMaterial("M_ActivationTrigger"),
                true);
            bridge.layer = environmentLayer;
            bridge.SetActive(false);

            CreateGuideLine(zone.transform, "Guide_01_Pickup_Checkpoint", new Vector3(pickupX, 0f, pickupZ), new Vector3(checkpointX, 0f, checkpointZ), topY + 0.015f, pathMaterial, environmentLayer);
            CreateGuideLine(zone.transform, "Guide_02_Checkpoint_Damage", new Vector3(checkpointX, 0f, checkpointZ), new Vector3(damageX, 0f, damageZ), topY + 0.015f, pathMaterial, environmentLayer);
            CreateGuideLine(zone.transform, "Guide_03_Damage_Activation", new Vector3(damageX, 0f, damageZ), new Vector3(activationX, 0f, activationZ), topY + 0.015f, pathMaterial, environmentLayer);
            CreateGuideLine(zone.transform, "Guide_04_Activation_Goal", new Vector3(activationX, 0f, activationZ), new Vector3(goalX, 0f, goalZ), topY + 0.015f, pathMaterial, environmentLayer);

            var activationTrigger = activationInstance.GetComponent<ActivationTrigger>();
            if (activationTrigger == null)
            {
                throw new Exception("На ActivationTrigger_01 нет компонента ActivationTrigger");
            }

            activationTrigger.SetTarget(bridge);
            EditorUtility.SetDirty(activationTrigger);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Lab6] InteractionZone assembled outside arena: plaza=({plazaX:F1},{topY:F2},{plazaZ:F1}) size={plazaWidth:F1}x{plazaDepth:F1}, 5 stations, bridge target");
        }

        private static float SampleGroundHeight(float x, float z)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                return 0f;
            }

            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        private static float ComputePlazaTopY(float centerX, float centerZ, float width, float depth)
        {
            float maxHeight = float.NegativeInfinity;
            const int stepsX = 8;
            const int stepsZ = 5;
            for (int ix = 0; ix <= stepsX; ix++)
            {
                float x = centerX - width * 0.5f + width * ix / stepsX;
                for (int iz = 0; iz <= stepsZ; iz++)
                {
                    float z = centerZ - depth * 0.5f + depth * iz / stepsZ;
                    maxHeight = Mathf.Max(maxHeight, SampleGroundHeight(x, z));
                }
            }

            return maxHeight + 0.08f;
        }

        private static GameObject CreateWorldPrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 worldPos,
            Vector3 localScale,
            Quaternion worldRot,
            Material material,
            bool keepCollider)
        {
            var go = CreatePrimitive(name, type, parent, Vector3.zero, localScale, worldRot, material, keepCollider);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            return go;
        }

        private static void CreatePlazaTrim(
            Transform parent,
            float centerX,
            float centerZ,
            float width,
            float depth,
            float topY,
            Material material,
            int layer)
        {
            float trimY = topY + 0.025f;
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;

            AddTrim(parent, "PlazaTrim_North", new Vector3(centerX, trimY, centerZ + halfD - 0.06f), new Vector3(width - 0.12f, 0.05f, 0.12f), material, layer);
            AddTrim(parent, "PlazaTrim_South", new Vector3(centerX, trimY, centerZ - halfD + 0.06f), new Vector3(width - 0.12f, 0.05f, 0.12f), material, layer);
            AddTrim(parent, "PlazaTrim_West", new Vector3(centerX - halfW + 0.06f, trimY, centerZ), new Vector3(0.12f, 0.05f, depth - 0.12f), material, layer);
            AddTrim(parent, "PlazaTrim_East", new Vector3(centerX + halfW - 0.06f, trimY, centerZ), new Vector3(0.12f, 0.05f, depth - 0.12f), material, layer);

            AddTrim(parent, "PlazaCorner_NW", new Vector3(centerX - halfW + 0.18f, topY + 0.28f, centerZ + halfD - 0.18f), new Vector3(0.24f, 0.56f, 0.24f), material, layer);
            AddTrim(parent, "PlazaCorner_NE", new Vector3(centerX + halfW - 0.18f, topY + 0.28f, centerZ + halfD - 0.18f), new Vector3(0.24f, 0.56f, 0.24f), material, layer);
            AddTrim(parent, "PlazaCorner_SW", new Vector3(centerX - halfW + 0.18f, topY + 0.28f, centerZ - halfD + 0.18f), new Vector3(0.24f, 0.56f, 0.24f), material, layer);
            AddTrim(parent, "PlazaCorner_SE", new Vector3(centerX + halfW - 0.18f, topY + 0.28f, centerZ - halfD + 0.18f), new Vector3(0.24f, 0.56f, 0.24f), material, layer);
        }

        private static void AddTrim(
            Transform parent,
            string name,
            Vector3 worldPos,
            Vector3 scale,
            Material material,
            int layer)
        {
            var go = CreateWorldPrimitive(name, PrimitiveType.Cube, parent, worldPos, scale, Quaternion.identity, material, false);
            go.layer = layer;
        }

        private static void CreateGuideLine(
            Transform parent,
            string name,
            Vector3 a,
            Vector3 b,
            float y,
            Material material,
            int layer)
        {
            Vector3 dir = new Vector3(b.x - a.x, 0f, b.z - a.z);
            if (dir.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector3 mid = new Vector3((a.x + b.x) * 0.5f, y, (a.z + b.z) * 0.5f);
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var go = CreateWorldPrimitive(name, PrimitiveType.Cube, parent, mid, new Vector3(0.10f, 0.015f, dir.magnitude), rot, material, false);
            go.layer = layer;
        }

        private static void BuildArenaLimits(GameObject environment)
        {
            if (environment == null)
            {
                throw new Exception("Не найден объект Environment для ArenaLimits");
            }

            Transform arena = environment.transform.Find("Arena");
            Transform parent = arena != null ? arena : environment.transform;
            Transform oldLimits = parent.Find("ArenaLimits");
            if (oldLimits != null)
            {
                UnityEngine.Object.DestroyImmediate(oldLimits.gameObject);
            }

            var limits = new GameObject("ArenaLimits");
            limits.transform.SetParent(parent, false);
            limits.layer = RequireLayer("Environment");

            int environmentLayer = RequireLayer("Environment");
            AddBoundaryBox(limits.transform, "Boundary_North", new Vector3(0f, 4f, 10.25f), new Vector3(22f, 8f, 1f), environmentLayer);
            AddBoundaryBox(limits.transform, "Boundary_South", new Vector3(0f, 4f, -10.25f), new Vector3(22f, 8f, 1f), environmentLayer);
            AddBoundaryBox(limits.transform, "Boundary_East", new Vector3(10.25f, 4f, 0f), new Vector3(1f, 8f, 22f), environmentLayer);
            AddBoundaryBox(limits.transform, "Boundary_West_South", new Vector3(-10.25f, 4f, -8f), new Vector3(1f, 8f, 6f), environmentLayer);
            AddBoundaryBox(limits.transform, "Boundary_West_North", new Vector3(-10.25f, 4f, 5f), new Vector3(1f, 8f, 12f), environmentLayer);
            Debug.Log("[Lab6] ArenaLimits built: 5 invisible boundary colliders (height 8 m, west gate preserved)");
        }

        private static void AddBoundaryBox(
            Transform parent,
            string name,
            Vector3 worldCenter,
            Vector3 size,
            int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.layer = layer;

            var collider = go.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            collider.center = Vector3.zero;
            collider.size = size;
        }

        private static GameObject LoadPrefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsInteractionRoot + name + ".prefab");
            if (prefab == null)
            {
                throw new Exception("Не найден префаб: " + name);
            }

            return prefab;
        }

        private static GameObject InstantiatePrefab(
            GameObject prefab,
            Transform parent,
            Vector3 worldPos,
            Quaternion worldRot,
            string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.position = worldPos;
            instance.transform.rotation = worldRot;
            return instance;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null)
            {
                return;
            }

            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static void VerifyLab6()
        {
            int playerLayer = RequireLayer("Player");
            int environmentLayer = RequireLayer("Environment");
            int interactableLayer = RequireLayer("Interactable");
            int triggerLayer = RequireLayer("Trigger");

            var pickup = LoadPrefab("PF_Pickup");
            var damage = LoadPrefab("PF_DamageZone");
            var goal = LoadPrefab("PF_GoalZone");
            var checkpoint = LoadPrefab("PF_Checkpoint");
            var activation = LoadPrefab("PF_ActivationTrigger");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/PF_FirstPersonPlayer.prefab");

            bool prefabsOk = pickup != null && damage != null && goal != null && checkpoint != null && activation != null;
            bool pickupOk = pickup != null &&
                            pickup.layer == interactableLayer &&
                            pickup.GetComponent<Pickup>() != null &&
                            pickup.GetComponent<BoxCollider>() != null &&
                            pickup.GetComponent<BoxCollider>().isTrigger &&
                            pickup.GetComponent<Rigidbody>() != null &&
                            pickup.GetComponent<Rigidbody>().isKinematic;
            bool damageOk = damage != null &&
                            damage.layer == triggerLayer &&
                            damage.GetComponent<DamageZoneController>() != null &&
                            damage.GetComponent<BoxCollider>() != null &&
                            damage.GetComponent<BoxCollider>().isTrigger &&
                            damage.GetComponent<Rigidbody>() != null &&
                            damage.GetComponent<Rigidbody>().isKinematic;
            bool goalOk = goal != null &&
                          goal.layer == triggerLayer &&
                          goal.GetComponent<GoalZone>() != null &&
                          goal.GetComponent<BoxCollider>() != null &&
                          goal.GetComponent<BoxCollider>().isTrigger &&
                          goal.GetComponent<Rigidbody>() != null &&
                          goal.GetComponent<Rigidbody>().isKinematic;
            bool checkpointOk = checkpoint != null &&
                                checkpoint.layer == triggerLayer &&
                                checkpoint.GetComponent<Checkpoint>() != null &&
                                checkpoint.GetComponent<BoxCollider>() != null &&
                                checkpoint.GetComponent<BoxCollider>().isTrigger &&
                                checkpoint.GetComponent<Rigidbody>() != null &&
                                checkpoint.GetComponent<Rigidbody>().isKinematic;
            bool activationOk = activation != null &&
                                activation.layer == triggerLayer &&
                                activation.GetComponent<ActivationTrigger>() != null &&
                                activation.GetComponent<BoxCollider>() != null &&
                                activation.GetComponent<BoxCollider>().isTrigger &&
                                activation.GetComponent<Rigidbody>() != null &&
                                activation.GetComponent<Rigidbody>().isKinematic;
            bool playerOk = playerPrefab != null &&
                            playerPrefab.tag == "Player" &&
                            playerPrefab.layer == playerLayer &&
                            playerPrefab.GetComponent<PickupCollector>() != null;

            var zone = GameObject.Find("Gameplay/InteractionZone");
            var expected = new[] { "Pickup_01", "Checkpoint_01", "DamageZone_01", "ActivationTrigger_01", "GoalZone_01" };
            var present = new List<string>();
            if (zone != null)
            {
                foreach (string name in expected)
                {
                    if (zone.transform.Find(name) != null)
                    {
                        present.Add(name);
                    }
                }
            }

            bool hierarchyOk = zone != null && present.Count == expected.Length;
            var plaza = zone != null ? zone.transform.Find("InteractionPlaza") : null;
            bool plazaOk = plaza != null && plaza.gameObject.layer == environmentLayer && plaza.GetComponent<Collider>() != null;

            var activationInstance = zone != null ? zone.transform.Find("ActivationTrigger_01") : null;
            var activationTrigger = activationInstance != null ? activationInstance.GetComponent<ActivationTrigger>() : null;
            var bridge = zone != null ? zone.transform.Find("ActivationBridge") : null;
            bool activationTargetOk = activationTrigger != null && bridge != null &&
                                      activationTrigger.Target == bridge.gameObject && !bridge.gameObject.activeSelf;

            bool matrixOk =
                Physics.GetIgnoreLayerCollision(playerLayer, playerLayer) &&
                Physics.GetIgnoreLayerCollision(environmentLayer, interactableLayer) &&
                Physics.GetIgnoreLayerCollision(environmentLayer, triggerLayer) &&
                Physics.GetIgnoreLayerCollision(interactableLayer, interactableLayer) &&
                Physics.GetIgnoreLayerCollision(interactableLayer, triggerLayer) &&
                Physics.GetIgnoreLayerCollision(triggerLayer, triggerLayer) &&
                !Physics.GetIgnoreLayerCollision(playerLayer, environmentLayer) &&
                !Physics.GetIgnoreLayerCollision(playerLayer, interactableLayer) &&
                !Physics.GetIgnoreLayerCollision(playerLayer, triggerLayer) &&
                !Physics.GetIgnoreLayerCollision(environmentLayer, environmentLayer);

            Debug.Log($"[Lab6] Layers: Player={playerLayer}, Environment={environmentLayer}, Interactable={interactableLayer}, Trigger={triggerLayer}; CollisionMatrix={(matrixOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Lab6] Prefabs: pickup={(pickupOk ? "PASS" : "FAIL")}, damage={(damageOk ? "PASS" : "FAIL")}, goal={(goalOk ? "PASS" : "FAIL")}, checkpoint={(checkpointOk ? "PASS" : "FAIL")}, activation={(activationOk ? "PASS" : "FAIL")}, player={(playerOk ? "PASS" : "FAIL")}");
            var arena = GameObject.Find("Environment/Arena");
            var limits = arena != null ? arena.transform.Find("ArenaLimits") : null;
            bool limitsOk = limits != null && limits.GetComponentsInChildren<BoxCollider>().Length == 5;
            Debug.Log($"[Lab6] Scene: InteractionZone={(zone != null)}, hierarchy={(hierarchyOk ? "PASS" : "FAIL")}, stations=[{string.Join(", ", present)}], plaza={(plazaOk ? "PASS" : "FAIL")}, activationTarget={(activationTargetOk ? "PASS" : "FAIL")}, arenLimits={(limitsOk ? "PASS" : "FAIL")}");
            Debug.Log($"[Lab6] Overall: {(prefabsOk && pickupOk && damageOk && goalOk && checkpointOk && activationOk && playerOk && hierarchyOk && plazaOk && activationTargetOk && matrixOk && limitsOk ? "PASS" : "FAIL")}");
        }
    }
}
