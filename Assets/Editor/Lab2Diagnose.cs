using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArenaSurvival.EditorTools
{
    public static class Lab2Diagnose
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Arena_01.unity", OpenSceneMode.Single);
            var terrains = Terrain.activeTerrains;
            Debug.Log("[Diag] active terrains: " + terrains.Length);
            foreach (var t in terrains)
            {
                var td = t.terrainData;
                Debug.Log("[Diag] terrain=" + t.name + " pos=" + t.transform.position + " size=" + td.size + " hmRes=" + td.heightmapResolution + " amRes=" + td.alphamapResolution + " layers=" + td.terrainLayers.Length + " mat=" + (t.materialTemplate != null ? t.materialTemplate.name + "/" + t.materialTemplate.shader.name : "NULL"));
                if (td.terrainLayers.Length > 0)
                {
                    for (int i = 0; i < td.terrainLayers.Length; i++)
                    {
                        var l = td.terrainLayers[i];
                        Debug.Log("[Diag] layer " + i + " " + (l != null ? l.name + " diffuse=" + (l.diffuseTexture != null ? l.diffuseTexture.name : "NULL") + " tile=" + l.tileSize : "NULL"));
                    }
                }
                var am = td.GetAlphamaps(0, 0, td.alphamapResolution, td.alphamapResolution);
                double s0 = 0, s1 = 0, s2 = 0, s3 = 0;
                for (int y = 0; y < td.alphamapResolution; y++)
                    for (int x = 0; x < td.alphamapResolution; x++)
                    {
                        s0 += am[y, x, 0]; s1 += am[y, x, 1]; s2 += am[y, x, 2]; s3 += am[y, x, 3];
                    }
                int n = td.alphamapResolution * td.alphamapResolution;
                Debug.Log("[Diag] alpha avg grass=" + (s0 / n).ToString("F2") + " dirt=" + (s1 / n).ToString("F2") + " rock=" + (s2 / n).ToString("F2") + " path=" + (s3 / n).ToString("F2"));
                float[,] h = td.GetHeights(0, 0, td.heightmapResolution, td.heightmapResolution);
                float min = 999, max = -999;
                foreach (var v in h) { if (v < min) min = v; if (v > max) max = v; }
                Debug.Log("[Diag] height norm min=" + min + " max=" + max + " world max=" + (min * td.size.y + t.transform.position.y) + ".." + (max * td.size.y + t.transform.position.y));
                Debug.Log("[Diag] alpha at spawn(0.32,0.43)=" + am[Mathf.RoundToInt(0.43f * (td.alphamapResolution - 1)), Mathf.RoundToInt(0.32f * (td.alphamapResolution - 1)), 0] + "," + am[Mathf.RoundToInt(0.43f * (td.alphamapResolution - 1)), Mathf.RoundToInt(0.32f * (td.alphamapResolution - 1)), 1] + "," + am[Mathf.RoundToInt(0.43f * (td.alphamapResolution - 1)), Mathf.RoundToInt(0.32f * (td.alphamapResolution - 1)), 2] + "," + am[Mathf.RoundToInt(0.43f * (td.alphamapResolution - 1)), Mathf.RoundToInt(0.32f * (td.alphamapResolution - 1)), 3]);
            }

            var all = GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (var r in all.Where(r => r.bounds.size.x > 25f || r.bounds.size.z > 25f || r.bounds.size.y > 25f || r.name.Contains("Floor") || r.name.Contains("Terrain")))
            {
                Debug.Log("[Diag] BIG renderer " + r.name + " type=" + r.GetType().Name + " parent=" + (r.transform.parent ? r.transform.parent.name : "-") + " boundsCenter=" + r.bounds.center + " boundsSize=" + r.bounds.size + " active=" + r.enabled + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "NULL"));
            }
            Debug.Log("[Diag] total renderers=" + all.Length + " total terrains=" + terrains.Length);
            Debug.Log("[Diag] DONE");
        }
    }
}
