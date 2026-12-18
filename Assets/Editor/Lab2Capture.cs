using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArenaSurvival.EditorTools
{
    public static class Lab2Capture
    {
        private const string OutDir = "C:\\Users\\deddy\\Documents\\MultiTool\\HomeChats\\Chat-33\\lab2\\screenshots";

        [MenuItem("ArenaSurvival/Lab 2/Capture Screenshots")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Arena_01.unity", OpenSceneMode.Single);
            if (scene.name != "Arena_01") throw new Exception("Arena_01 not opened");

            // Диагностика: состояние Terrain и включённость рендереров.
            var diagTerrain = GameObject.Find("Terrain_Main");
            if (diagTerrain != null)
            {
                var terrainComp = diagTerrain.GetComponent<Terrain>();
                Debug.Log("[Lab2Capture] terrain active=" + diagTerrain.activeInHierarchy + " enabled=" + terrainComp.enabled + " drawInstanced=" + terrainComp.drawInstanced);
            }

            // Постоянный свет для рендера без baked lighting.
            var oldLights = Light.GetLights(LightType.Directional, 0);
            foreach (var l in oldLights) Debug.Log("[Lab2Capture] directional light: " + l.name + " intensity=" + l.intensity + " enabled=" + l.enabled + " rot=" + l.transform.eulerAngles);

            var root = new GameObject("__Lab2CaptureCamera");
            var cam = root.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.82f, 1f);
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 500f;
            cam.allowHDR = true;

            Screenshot(cam, "lab2_overview.png", new Vector3(42f, 34f, -42f), new Vector3(0f, 0f, 0f), 55f);
            Screenshot(cam, "lab2_start_zone.png", new Vector3(-25f, 5f, -15f), new Vector3(-16f, 0f, -5f), 60f);
            Screenshot(cam, "lab2_path_to_arena.png", new Vector3(-17.5f, 2.4f, -7f), new Vector3(-2f, 0.7f, 0f), 64f);
            Screenshot(cam, "lab2_arena_outpost.png", new Vector3(10f, 7f, -25f), new Vector3(18f, 1f, -10f), 55f);
            Screenshot(cam, "lab2_modular_outpost.png", new Vector3(13f, 4.8f, -25f), new Vector3(22f, 1.4f, -14f), 50f);
            Screenshot(cam, "lab2_rocks_and_crates.png", new Vector3(10f, 5f, -2f), new Vector3(16f, 0.8f, 5f), 55f);

            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log("[Lab2Capture] LAB2_CAPTURE_OK");
        }

        private static void Screenshot(Camera cam, string fileName, Vector3 pos, Vector3 lookAt, float fov)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = fov;

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            rt.Create();
            var oldTarget = cam.targetTexture;
            var oldActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, fileName), tex.EncodeToPNG());
            Debug.Log("[Lab2Capture] wrote " + fileName);

            cam.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
