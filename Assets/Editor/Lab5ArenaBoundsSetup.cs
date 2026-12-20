using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    public static class Lab5ArenaBoundsSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Arena_01.unity";

        [MenuItem("ArenaSurvival/Lab 5/Fix Arena Limits")]
        public static void BuildArenaLimits()
        {
            try
            {
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                if (scene.name != "Arena_01")
                {
                    throw new Exception("Открыта не Arena_01");
                }

                var environment = GameObject.Find("Environment");
                if (environment == null)
                {
                    throw new Exception("Не найден объект Environment");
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

                AddBoundaryBox(limits.transform, "Boundary_North", new Vector3(0f, 4f, 10.25f), new Vector3(22f, 8f, 1f));
                AddBoundaryBox(limits.transform, "Boundary_South", new Vector3(0f, 4f, -10.25f), new Vector3(22f, 8f, 1f));
                AddBoundaryBox(limits.transform, "Boundary_East", new Vector3(10.25f, 4f, 0f), new Vector3(1f, 8f, 22f));
                AddBoundaryBox(limits.transform, "Boundary_West_South", new Vector3(-10.25f, 4f, -8f), new Vector3(1f, 8f, 6f));
                AddBoundaryBox(limits.transform, "Boundary_West_North", new Vector3(-10.25f, 4f, 5f), new Vector3(1f, 8f, 12f));

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[Lab5ArenaBounds] ARENALIMITS_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab5ArenaBounds] ARENALIMITS_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void AddBoundaryBox(Transform parent, string name, Vector3 worldCenter, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.layer = 0;

            var collider = go.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            collider.center = Vector3.zero;
            collider.size = size;
        }
    }
}
