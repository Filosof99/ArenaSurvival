using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.EditorTools
{
    /// <summary>
    /// Собирает окружение Laboratory_2 в копии проекта ArenaSurvival-Lab2:
    /// Terrain, Terrain Layers, текстуры, материалы, модульные префабы,
    /// Prefab Variant, коллайдеры и раскладку уровня. Laboratory_1 не изменяется.
    /// </summary>
    public static class Lab2Setup
    {
        private const string Root = "Assets/_Project";
        private const string MaterialsDir = Root + "/Art/Materials";
        private const string ModelsDir = Root + "/Art/Models";
        private const string ModelsEnvDir = ModelsDir + "/Environment";
        private const string ModelsPropsDir = ModelsDir + "/Props";
        private const string TexturesDir = Root + "/Art/Textures";
        private const string TexturesTerrainDir = TexturesDir + "/Terrain";
        private const string TexturesEnvDir = TexturesDir + "/Environment";
        private const string PrefabsEnvDir = Root + "/Prefabs/Environment";
        private const string PrefabsModularDir = PrefabsEnvDir + "/Modular";
        private const string PrefabsPropsDir = PrefabsEnvDir + "/Props";
        private const string PrefabsDecoDir = PrefabsEnvDir + "/Decorations";
        private const string ScenesDir = Root + "/Scenes";
        private const string SettingsTerrainDir = Root + "/Settings/Terrain";
        private const string DocumentationDir = Root + "/Documentation";
        private const string ScenePath = ScenesDir + "/Arena_01.unity";
        private const string TerrainDataPath = SettingsTerrainDir + "/TD_Arena_Main.asset";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/";

        [MenuItem("ArenaSurvival/Lab 2/Build Environment")]
        public static void BuildLab2()
        {
            try
            {
                Directory.CreateDirectory(ModelsEnvDir);
                Directory.CreateDirectory(ModelsPropsDir);
                Directory.CreateDirectory(PrefabsModularDir);
                Directory.CreateDirectory(PrefabsPropsDir);
                Directory.CreateDirectory(PrefabsDecoDir);
                Directory.CreateDirectory(TexturesTerrainDir);
                Directory.CreateDirectory(TexturesEnvDir);
                Directory.CreateDirectory(SettingsTerrainDir);
                Directory.CreateDirectory(DocumentationDir);

                AssetDatabase.Refresh();

                CreateGeneratedTextures();
                ConfigureTextureImporters();
                AssetDatabase.Refresh();

                CreateUrpMaterials();
                AssetDatabase.Refresh();

                CreateTerrainLayers();
                AssetDatabase.Refresh();

                CreateImportedStyleModels();
                AssetDatabase.Refresh();

                CreateModularPrefabs();
                AssetDatabase.Refresh();

                CreateEnvironmentProps();
                AssetDatabase.Refresh();

                CreatePrefabVariants();
                AssetDatabase.Refresh();

                BuildScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                VerifyLab2();
                Debug.Log("[Lab2Setup] LAB2_BUILD_OK");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lab2Setup] LAB2_BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void CreateGeneratedTextures()
        {
            // Собственные процедурные текстуры: травяная основа, земля, камень, дорожная тропа.
            // Они создаются кодом, поэтому лицензионных ограничений сторонних resource нет.
            MakeColorNoise(TexturesTerrainDir + "/T_Grass_BaseColor.png", 256, new Color(0.22f, 0.38f, 0.16f), 0.10f, 11);
            MakeColorNoise(TexturesTerrainDir + "/T_Dirt_BaseColor.png", 256, new Color(0.39f, 0.28f, 0.17f), 0.09f, 23);
            MakeColorNoise(TexturesTerrainDir + "/T_Rock_BaseColor.png", 256, new Color(0.40f, 0.41f, 0.42f), 0.08f, 37);
            MakeColorNoise(TexturesTerrainDir + "/T_Path_BaseColor.png", 256, new Color(0.56f, 0.45f, 0.27f), 0.07f, 51);

            MakeNormalMap(TexturesTerrainDir + "/T_Grass_Normal.png", 256, 11, 0.35f);
            MakeNormalMap(TexturesTerrainDir + "/T_Dirt_Normal.png", 256, 23, 0.45f);
            MakeNormalMap(TexturesTerrainDir + "/T_Rock_Normal.png", 256, 37, 0.65f);
            MakeNormalMap(TexturesTerrainDir + "/T_Path_Normal.png", 256, 51, 0.25f);

            MakeColorNoise(TexturesEnvDir + "/T_Rock_BaseColor.png", 256, new Color(0.36f, 0.37f, 0.38f), 0.08f, 61);
            MakeNormalMap(TexturesEnvDir + "/T_Rock_Normal.png", 256, 61, 0.6f);
            MakeColorNoise(TexturesEnvDir + "/T_Crate_BaseColor.png", 256, new Color(0.48f, 0.30f, 0.14f), 0.07f, 71);
            MakeNormalMap(TexturesEnvDir + "/T_Crate_Normal.png", 256, 71, 0.35f);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                n ^= n >> 16;
                return (n & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float SmoothNoise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float tx = x - xi;
            float ty = y - yi;
            float u = tx * tx * (3f - 2f * tx);
            float v = ty * ty * (3f - 2f * ty);
            float a = Hash(xi, yi, seed);
            float b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed);
            float d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Fbm(float x, float y, int seed)
        {
            float sum = 0f;
            float amp = 0.55f;
            float freq = 1f;
            for (int o = 0; o < 4; o++)
            {
                sum += SmoothNoise(x * freq, y * freq, seed + o * 17) * amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return Mathf.Clamp01(sum / 1.03f);
        }

        private static float HashWrapped(int x, int y, int period, int seed)
        {
            int px = ((x % period) + period) % period;
            int py = ((y % period) + period) % period;
            return Hash(px, py, seed);
        }

        private static float PeriodicNoise(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float tx = x - xi;
            float ty = y - yi;
            float u = tx * tx * (3f - 2f * tx);
            float v = ty * ty * (3f - 2f * ty);
            float a = HashWrapped(xi, yi, period, seed);
            float b = HashWrapped(xi + 1, yi, period, seed);
            float c = HashWrapped(xi, yi + 1, period, seed);
            float d = HashWrapped(xi + 1, yi + 1, period, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float PeriodicFbm(float u, float v, int seed, int baseFreq, int octaves)
        {
            float sum = 0f;
            float amp = 0.55f;
            float norm = 0f;
            int freq = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += PeriodicNoise(u * freq, v * freq, freq, seed + o * 17) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2;
            }
            return Mathf.Clamp01(sum / norm);
        }

        private static void MakeColorNoise(string assetPath, int size, Color baseColor, float variation, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float n = PeriodicFbm(u, v, seed, 12, 4);
                    float n2 = PeriodicFbm(u, v, seed + 9, 48, 2);
                    float k = 1f + (n - 0.5f) * 2f * variation * 3f + (n2 - 0.5f) * variation;
                    Color c = baseColor * Mathf.Max(0.05f, k);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void MakeNormalMap(string assetPath, int size, int seed, float strength)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false, false);
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    heights[y * size + x] = PeriodicFbm(u, v, seed, 16, 4) * 0.7f + PeriodicFbm(u, v, seed + 5, 48, 2) * 0.3f;
                }

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float l = heights[y * size + ((x - 1 + size) % size)];
                    float r = heights[y * size + ((x + 1) % size)];
                    float d = heights[((y - 1 + size) % size) * size + x];
                    float u = heights[((y + 1) % size) * size + x];
                    float nx = (l - r) * strength * 8f;
                    float ny = (d - u) * strength * 8f;
                    Vector3 n = new Vector3(nx, ny, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextureImporters()
        {
            foreach (string file in Directory.GetFiles(TexturesTerrainDir, "*.png"))
                ConfigureTexture(file.Replace("\\", "/"), file.Replace("\\", "/").Contains("_Normal"));

            foreach (string file in Directory.GetFiles(TexturesEnvDir, "*.png"))
                ConfigureTexture(file.Replace("\\", "/"), file.Replace("\\", "/").Contains("_Normal"));
        }

        private static void ConfigureTexture(string assetPath, bool normalMap)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        private static Texture2D LoadTexture(string path)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) throw new Exception("Texture not found: " + path);
            return tex;
        }

        private static Material CreateLitMaterial(string name, Color color, string baseColorPath, string normalPath, float tiling, float smoothness = 0.25f, float metallic = 0f)
        {
            string path = MaterialRoot + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (baseColorPath != null)
            {
                mat.SetTexture("_BaseMap", LoadTexture(baseColorPath));
                mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            }
            if (normalPath != null)
            {
                mat.SetTexture("_BumpMap", LoadTexture(normalPath));
                mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", 1f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateUrpMaterials()
        {
            CreateLitMaterial("M_Rock", new Color(0.52f, 0.53f, 0.55f), TexturesEnvDir + "/T_Rock_BaseColor.png", TexturesEnvDir + "/T_Rock_Normal.png", 2f, 0.18f);
            CreateLitMaterial("M_Crate", new Color(0.58f, 0.42f, 0.25f), TexturesEnvDir + "/T_Crate_BaseColor.png", TexturesEnvDir + "/T_Crate_Normal.png", 1.5f, 0.22f);
            CreateLitMaterial("M_ModularWall", new Color(0.45f, 0.47f, 0.50f), TexturesEnvDir + "/T_Rock_BaseColor.png", TexturesEnvDir + "/T_Rock_Normal.png", 2.5f, 0.20f);
            CreateLitMaterial("M_Pillar", new Color(0.72f, 0.69f, 0.62f), TexturesEnvDir + "/T_Rock_BaseColor.png", TexturesEnvDir + "/T_Rock_Normal.png", 2f, 0.25f);
            CreateLitMaterial("M_Rock_Mossy", new Color(0.30f, 0.46f, 0.28f), TexturesEnvDir + "/T_Rock_BaseColor.png", TexturesEnvDir + "/T_Rock_Normal.png", 2f, 0.20f);
            CreateLitMaterial("M_GroundBackdrop", new Color(0.24f, 0.38f, 0.18f), TexturesTerrainDir + "/T_Grass_BaseColor.png", TexturesTerrainDir + "/T_Grass_Normal.png", 32f, 0.08f);
            var matLit = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_GroundBackdrop.mat");
            if (matLit != null)
            {
                matLit.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(matLit);
            }
            CreateLitMaterial("M_DecorLeaf", new Color(0.22f, 0.47f, 0.18f), null, null, 1f, 0.10f);
            CreateLitMaterial("M_DecorGrass", new Color(0.28f, 0.52f, 0.20f), null, null, 1f, 0.08f);
            string terrainMatPath = MaterialRoot + "M_Terrain.mat";
            var terrainMat = AssetDatabase.LoadAssetAtPath<Material>(terrainMatPath);
            if (terrainMat == null)
            {
                var terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                if (terrainShader == null) terrainShader = Shader.Find("Universal Render Pipeline/Lit");
                terrainMat = new Material(terrainShader);
                AssetDatabase.CreateAsset(terrainMat, terrainMatPath);
            }
            EditorUtility.SetDirty(terrainMat);
        }

        private static TerrainLayer CreateTerrainLayer(string name, string baseColor, string normal, float tileSize)
        {
            string path = SettingsTerrainDir + "/" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = LoadTexture(baseColor);
            layer.normalMapTexture = LoadTexture(normal);
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.normalScale = 1f;
            layer.metallic = 0f;
            layer.smoothness = 0.15f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static void CreateTerrainLayers()
        {
            CreateTerrainLayer("TL_Grass", TexturesTerrainDir + "/T_Grass_BaseColor.png", TexturesTerrainDir + "/T_Grass_Normal.png", 8f);
            CreateTerrainLayer("TL_Dirt", TexturesTerrainDir + "/T_Dirt_BaseColor.png", TexturesTerrainDir + "/T_Dirt_Normal.png", 8f);
            CreateTerrainLayer("TL_Rock", TexturesTerrainDir + "/T_Rock_BaseColor.png", TexturesTerrainDir + "/T_Rock_Normal.png", 10f);
            CreateTerrainLayer("TL_Path", TexturesTerrainDir + "/T_Path_BaseColor.png", TexturesTerrainDir + "/T_Path_Normal.png", 6f);
        }

        private static Mesh CreateRockMesh(int seed, float size)
        {
            var mesh = new Mesh();
            mesh.name = "SM_Rock_" + seed;
            int rings = 9, segments = 14;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    float jitter = 0.82f + 0.30f * Fbm(Mathf.Cos(theta) * 2.2f + 7f, Mathf.Sin(theta) * 2.2f + phi * 2f, seed);
                    if (r == 0 || r == rings) jitter *= 0.18f;
                    float x = Mathf.Sin(phi) * Mathf.Cos(theta);
                    float y = Mathf.Cos(phi);
                    float z = Mathf.Sin(phi) * Mathf.Sin(theta);
                    // Скала плоская снизу, поэтому нижний полюс приподнят.
                    y = y * 0.78f + 0.22f;
                    float scale = size * 0.5f;
                    verts.Add(new Vector3(x * scale * jitter, y * size * 0.72f * jitter, z * scale * jitter));
                }
            }
            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * stride + s;
                    int b = a + stride;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateCrateMesh(float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = UnityEngine.Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(go);
            return mesh;
        }

        private static void CreateImportedStyleModels()
        {
            // В учебном наборе преподавателя FBX-моделей нет, поэтому создаём
            // собственные mesh-ассеты с именами и структурой учебных моделей.
            CreateMeshAsset(ModelsEnvDir + "/SM_Rock_01.asset", CreateRockMesh(31, 1.6f));
            CreateMeshAsset(ModelsEnvDir + "/SM_Rock_02.asset", CreateRockMesh(47, 2.2f));
            CreateMeshAsset(ModelsEnvDir + "/SM_Rock_03.asset", CreateRockMesh(59, 1.2f));
            CreateMeshAsset(ModelsPropsDir + "/SM_Crate_01.asset", CreateCrateMesh(1f));
            CreateMeshAsset(ModelsPropsDir + "/SM_Pillar_01.asset", CreateCylinderMesh(0.38f, 2.8f));
            CreateMeshAsset(ModelsPropsDir + "/SM_Wall_Module_01.asset", CreateCrateMesh(1f));
            CreateMeshAsset(ModelsPropsDir + "/SM_Wall_Module_02.asset", CreateCrateMesh(1f));
            CreateMeshAsset(ModelsEnvDir + "/SM_TreeTrunk_01.asset", CreateCylinderMesh(0.22f, 2.2f));
        }

        private static void CreateMeshAsset(string path, Mesh mesh)
        {
            mesh.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static Mesh CreateCylinderMesh(float radius, float height)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            // Без сохранения трансформа мы просто создаём новый меш-цилиндр вручную.
            UnityEngine.Object.DestroyImmediate(go);

            const int segments = 14;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float half = height * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, -half, Mathf.Sin(a) * radius));
                verts.Add(new Vector3(Mathf.Cos(a) * radius, half, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(c); tris.Add(b); tris.Add(d);
            }
            int bottomCenter = verts.Count;
            verts.Add(new Vector3(0f, -half, 0f));
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, half, 0f));
            for (int i = 0; i < segments; i++)
            {
                int c0 = i * 2;
                int c1 = (i + 1) * 2;
                tris.Add(bottomCenter); tris.Add(c0); tris.Add(c1);
                tris.Add(topCenter); tris.Add(c1 + 1); tris.Add(c0 + 1);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject CreateVisual(string name, Mesh mesh, Material material, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        private static GameObject SavePrefab(string path, GameObject instance)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        private static void AddBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        private static void CreateModularPrefabs()
        {
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_ModularWall.mat");
            var pillarMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Pillar.mat");
            var crateMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsPropsDir + "/SM_Crate_01.asset");
            var pillarMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsPropsDir + "/SM_Pillar_01.asset");
            var archMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsPropsDir + "/SM_Wall_Module_02.asset");

            // 1. PF_ModularWall_Straight: длина 4, высота 3, толщина 0.3 (низ в Pivot).
            var wall = new GameObject("PF_ModularWall_Straight");
            AddBoxCollider(wall, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f));
            CreateVisual("Visual", crateMesh, wallMat, wall.transform, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f), Quaternion.identity);
            SavePrefab(PrefabsModularDir + "/PF_ModularWall_Straight.prefab", wall);

            // 2. PF_ModularWall_Corner: угловая стойка, перекрывающая стык стен.
            var corner = new GameObject("PF_ModularWall_Corner");
            AddBoxCollider(corner, new Vector3(0f, 1.5f, 0f), new Vector3(0.5f, 3f, 0.5f));
            CreateVisual("Visual", crateMesh, wallMat, corner.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.5f, 3f, 0.5f), Quaternion.identity);
            SavePrefab(PrefabsModularDir + "/PF_ModularWall_Corner.prefab", corner);

            // 3. PF_ModularPillar: колонна 0.6 × 2.8.
            var pillar = new GameObject("PF_ModularPillar");
            var capsule = pillar.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.4f, 0f);
            capsule.radius = 0.42f;
            capsule.height = 2.8f;
            CreateVisual("Visual", pillarMesh, pillarMat, pillar.transform, new Vector3(0f, 1.4f, 0f), Vector3.one, Quaternion.identity);
            SavePrefab(PrefabsModularDir + "/PF_ModularPillar.prefab", pillar);

            // 4. PF_ModularArch: перемычка над проходом высотой 2.5.
            var arch = new GameObject("PF_ModularArch");
            AddBoxCollider(arch, new Vector3(-1.65f, 1.55f, 0f), new Vector3(0.7f, 3.1f, 0.7f));
            AddBoxCollider(arch, new Vector3(1.65f, 1.55f, 0f), new Vector3(0.7f, 3.1f, 0.7f));
            AddBoxCollider(arch, new Vector3(0f, 3.55f, 0f), new Vector3(4f, 0.9f, 0.7f));
            CreateVisual("Visual_Left", pillarMesh, wallMat, arch.transform, new Vector3(-1.65f, 1.55f, 0f), new Vector3(1.1f, 1.1f, 1.1f), Quaternion.identity);
            CreateVisual("Visual_Right", pillarMesh, wallMat, arch.transform, new Vector3(1.65f, 1.55f, 0f), new Vector3(1.1f, 1.1f, 1.1f), Quaternion.identity);
            CreateVisual("Visual_Top", archMesh, wallMat, arch.transform, new Vector3(0f, 3.55f, 0f), new Vector3(4f, 0.9f, 0.7f), Quaternion.identity);
            SavePrefab(PrefabsModularDir + "/PF_ModularArch.prefab", arch);

            // 5. PF_ModularOutpost: готовая модульная конструкция из вложенных префабов.
            BuildModularOutpost();
        }

        private static GameObject LoadPrefab(string path)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p == null) throw new Exception("Prefab not found: " + path);
            return p;
        }

        private static GameObject InstantiatePrefab(string prefabPath, Transform parent, Vector3 localPos, Quaternion localRot, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(prefabPath), parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            if (!string.IsNullOrEmpty(name)) go.name = name;
            return go;
        }

        private static void BuildModularOutpost()
        {
            var root = new GameObject("PF_ModularOutpost");
            string wallPath = PrefabsModularDir + "/PF_ModularWall_Straight.prefab";
            string cornerPath = PrefabsModularDir + "/PF_ModularWall_Corner.prefab";
            string pillarPath = PrefabsModularDir + "/PF_ModularPillar.prefab";
            string archPath = PrefabsModularDir + "/PF_ModularArch.prefab";

            // Квадратная площадка 8 × 8 из стен с входом с стороны Z = -4.
            InstantiatePrefab(wallPath, root.transform, new Vector3(-2f, 0f, 4f), Quaternion.identity, "Wall_North_01");
            InstantiatePrefab(wallPath, root.transform, new Vector3(2f, 0f, 4f), Quaternion.identity, "Wall_North_02");
            InstantiatePrefab(wallPath, root.transform, new Vector3(4f, 0f, 2f), Quaternion.Euler(0, 90, 0), "Wall_East_01");
            InstantiatePrefab(wallPath, root.transform, new Vector3(4f, 0f, -2f), Quaternion.Euler(0, 90, 0), "Wall_East_02");
            InstantiatePrefab(wallPath, root.transform, new Vector3(-4f, 0f, 2f), Quaternion.Euler(0, 90, 0), "Wall_West_01");
            InstantiatePrefab(wallPath, root.transform, new Vector3(-4f, 0f, -2f), Quaternion.Euler(0, 90, 0), "Wall_West_02");
            var southLeft = InstantiatePrefab(wallPath, root.transform, new Vector3(-3.42f, 0f, -4f), Quaternion.identity, "Wall_South_Left");
            southLeft.transform.localScale = new Vector3(0.38f, 1f, 1f);
            var southRight = InstantiatePrefab(wallPath, root.transform, new Vector3(3.42f, 0f, -4f), Quaternion.identity, "Wall_South_Right");
            southRight.transform.localScale = new Vector3(0.38f, 1f, 1f);
            InstantiatePrefab(cornerPath, root.transform, new Vector3(4f, 0f, 4f), Quaternion.identity, "Corner_NE");
            InstantiatePrefab(cornerPath, root.transform, new Vector3(-4f, 0f, 4f), Quaternion.identity, "Corner_NW");
            InstantiatePrefab(cornerPath, root.transform, new Vector3(4f, 0f, -4f), Quaternion.identity, "Corner_SE");
            InstantiatePrefab(cornerPath, root.transform, new Vector3(-4f, 0f, -4f), Quaternion.identity, "Corner_SW");
            InstantiatePrefab(pillarPath, root.transform, new Vector3(-2.4f, 0f, -4f), Quaternion.identity, "Pillar_Entrance_L");
            InstantiatePrefab(pillarPath, root.transform, new Vector3(2.4f, 0f, -4f), Quaternion.identity, "Pillar_Entrance_R");
            InstantiatePrefab(archPath, root.transform, new Vector3(0f, 0f, -4f), Quaternion.identity, "Arch_Entrance");

            SavePrefab(PrefabsModularDir + "/PF_ModularOutpost.prefab", root);
        }

        private static void CreateEnvironmentProps()
        {
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Rock.mat");
            var crateMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Crate.mat");
            var rock01 = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsEnvDir + "/SM_Rock_01.asset");
            var rock02 = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsEnvDir + "/SM_Rock_02.asset");
            var rock03 = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsEnvDir + "/SM_Rock_03.asset");
            var crateMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsPropsDir + "/SM_Crate_01.asset");

            // PF_Rock_Base — базовый камень с обёрткой Visual и коллайдером на корне.
            var rock = new GameObject("PF_Rock_Base");
            var sphere = rock.AddComponent<SphereCollider>();
            Bounds baseRockBounds = rock01.bounds;
            sphere.center = baseRockBounds.center;
            sphere.radius = Mathf.Max(baseRockBounds.extents.x, baseRockBounds.extents.z) * 0.95f;
            CreateVisual("Visual", rock01, rockMat, rock.transform, Vector3.zero, Vector3.one, Quaternion.identity);
            SavePrefab(PrefabsPropsDir + "/PF_Rock_Base.prefab", rock);

            // PF_Rock_Large — второй крупный камень.
            var large = new GameObject("PF_Rock_Large");
            var largeCol = large.AddComponent<CapsuleCollider>();
            Bounds largeRockBounds = rock02.bounds;
            Vector3 largeScale = new Vector3(0.9f, 1f, 0.9f);
            largeCol.center = new Vector3(largeRockBounds.center.x * largeScale.x, largeRockBounds.center.y * largeScale.y, largeRockBounds.center.z * largeScale.z);
            largeCol.radius = Mathf.Min(largeRockBounds.extents.x * largeScale.x, largeRockBounds.extents.z * largeScale.z) * 0.9f;
            largeCol.height = Mathf.Max(largeCol.radius * 2f, largeRockBounds.size.y * largeScale.y);
            CreateVisual("Visual", rock02, rockMat, large.transform, Vector3.zero, largeScale, Quaternion.identity);
            SavePrefab(PrefabsPropsDir + "/PF_Rock_Large.prefab", large);

            // PF_Crate_Base — ящик 1 × 1 × 1.
            var crate = new GameObject("PF_Crate_Base");
            AddBoxCollider(crate, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f));
            CreateVisual("Visual", crateMesh, crateMat, crate.transform, new Vector3(0f, 0.5f, 0f), Vector3.one, Quaternion.identity);
            SavePrefab(PrefabsPropsDir + "/PF_Crate_Base.prefab", crate);

            // Декоративные мелкие объекты без коллайдеров.
            float decorMeshMinY = rock03.bounds.min.y;
            float grassScaleY = 0.22f;
            var bush = new GameObject("PF_GrassSmall");
            CreateVisual("Visual", rock03, AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_DecorGrass.mat"), bush.transform, new Vector3(0f, -decorMeshMinY * grassScaleY - 0.03f, 0f), new Vector3(0.35f, grassScaleY, 0.35f), Quaternion.identity);
            SavePrefab(PrefabsDecoDir + "/PF_GrassSmall.prefab", bush);

            float smallRockScale = 0.45f;
            var smallRock = new GameObject("PF_SmallRock_Decor");
            CreateVisual("Visual", rock03, rockMat, smallRock.transform, new Vector3(0f, -decorMeshMinY * smallRockScale - 0.03f, 0f), new Vector3(smallRockScale, smallRockScale, smallRockScale), Quaternion.identity);
            SavePrefab(PrefabsDecoDir + "/PF_SmallRock_Decor.prefab", smallRock);
        }

        private static void CreatePrefabVariants()
        {
            // PF_Rock_Mossy — Prefab Variant базы PF_Rock_Base: другой материал и моховая деталь.
            var basePrefab = LoadPrefab(PrefabsPropsDir + "/PF_Rock_Base.prefab");
            var variant = new GameObject("PF_Rock_Mossy");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.transform.SetParent(variant.transform, false);
            var mossMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Rock_Mossy.mat");
            var visual = instance.transform.Find("Visual");
            if (visual != null)
            {
                var renderer = visual.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sharedMaterial = mossMat;
            }
            var rock03 = AssetDatabase.LoadAssetAtPath<Mesh>(ModelsEnvDir + "/SM_Rock_03.asset");
            float baseRockTop = 1.1f;
            if (visual != null)
            {
                var baseFilter = visual.GetComponent<MeshFilter>();
                if (baseFilter != null && baseFilter.sharedMesh != null) baseRockTop = baseFilter.sharedMesh.bounds.max.y;
            }
            CreateVisual("MossDecoration", rock03, AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_DecorLeaf.mat"), variant.transform, new Vector3(0.2f, baseRockTop * 0.84f, 0.1f), new Vector3(0.5f, 0.5f, 0.5f), Quaternion.identity);
            PrefabUtility.SaveAsPrefabAsset(variant, PrefabsPropsDir + "/PF_Rock_Mossy.prefab");
            UnityEngine.Object.DestroyImmediate(variant);

            // PF_ModularOutpost_Variant — вариант конструкции с другим материалом стен.
            var outpostBase = LoadPrefab(PrefabsModularDir + "/PF_ModularOutpost.prefab");
            var outpostVariantRoot = new GameObject("PF_ModularOutpost_Variant");
            var outpostInst = (GameObject)PrefabUtility.InstantiatePrefab(outpostBase);
            outpostInst.transform.SetParent(outpostVariantRoot.transform, false);
            var cratemat = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Crate.mat");
            foreach (var r in outpostInst.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("ModularWall"))
                    r.sharedMaterial = cratemat;
            }
            PrefabUtility.SaveAsPrefabAsset(outpostVariantRoot, PrefabsModularDir + "/PF_ModularOutpost_Variant.prefab");
            UnityEngine.Object.DestroyImmediate(outpostVariantRoot);
        }

        private const float TerrainBaseY = -0.04f;

        private static Vector3 SpawnPoint => new Vector3(-18f, 0.25f, -7f);

        private static float TerrainHeightAt(float wx, float wz)
        {
            // Terrain расположен в точке (-50, TerrainBaseY, -50), размер 100×100, высота 20.
            float u = (wx + 50f) / 100f;
            float v = (wz + 50f) / 100f;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return 0f;
            float h = 0f;
            // Стартовая зона: ровная площадка около точки (-18, 0, -7).
            float startDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-18f, -7f));
            float startMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 12f, startDist));
            // Маршрут к арене: плавная тропа от старта к (-4, 0).
            float pathT = Mathf.InverseLerp(-18f, -4f, wx);
            float pathZ = Mathf.Lerp(-7f, 0f, pathT);
            float pathDist = Mathf.Abs(wz - pathZ);
            float pathMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 9f, pathDist));
            // Площадка арены: плоский квадрат под полом и стенами, включая углы.
            float arenaEdge = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
            float arenaMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 20f, arenaEdge));
            // Холмы по краям: юго-восток и северо-восток.
            float hill1 = 3.2f * Mathf.Exp(-((wx - 26f) * (wx - 26f) + (wz + 20f) * (wz + 20f)) / 180f);
            float hill2 = 2.4f * Mathf.Exp(-((wx - 22f) * (wx - 22f) + (wz - 22f) * (wz - 22f)) / 220f);
            // Волна рельефа по краям, поднятая выше.
            float edge = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(32f, 48f, edge)) * 2.0f;
            float baseNoise = (Fbm((wx + 50f) / 22f, (wz + 50f) / 22f, 101) - 0.45f) * 3.2f;
            h = (hill1 + hill2 + rim + baseNoise) * startMask * pathMask * arenaMask;
            h = FlattenPlatform(h, wx, wz, 22f, -14f, 7f, 11f, 2.4f - TerrainBaseY);
            h = FlattenPlatform(h, wx, wz, -26f, 16f, 7f, 11f, 0.15f - TerrainBaseY);
            // Финальная маска: тропа, старт и арена — ровные (0), все остальные участки неровные.
            return Mathf.Max(0f, h) + TerrainBaseY;
        }

        private static float FlattenPlatform(float h, float wx, float wz, float cx, float cz, float inner, float outer, float targetAboveBase)
        {
            float d = Mathf.Max(Mathf.Abs(wx - cx), Mathf.Abs(wz - cz));
            float mask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, d));
            return Mathf.Lerp(h, targetAboveBase, mask);
        }

        private static float TerrainNormalized(float wx, float wz)
        {
            return Mathf.Clamp01((TerrainHeightAt(wx, wz) - TerrainBaseY) / 20f);
        }

        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.name != "Arena_01") throw new Exception("Открыта не Arena_01");

            // Удаляем старые объекты, созданные повторным запуском мастера.
            foreach (string old in new[] { "Terrain_Main" })
            {
                var found = GameObject.Find(old);
                if (found != null) UnityEngine.Object.DestroyImmediate(found);
            }
            var oldEnv = GameObject.Find("Environment/Terrain_Main");
            if (oldEnv != null) UnityEngine.Object.DestroyImmediate(oldEnv);

            var env = GameObject.Find("Environment");
            if (env == null) throw new Exception("В сцене Arena_01 нет объекта Environment");

            var terrainData = BuildTerrainData();
            var terrainGo = Terrain.CreateTerrainGameObject(terrainData);
            terrainGo.name = "Terrain_Main";
            terrainGo.transform.SetParent(env.transform, false);
            terrainGo.transform.position = new Vector3(-50f, TerrainBaseY, -50f);
            terrainGo.transform.rotation = Quaternion.identity;
            terrainGo.transform.localScale = Vector3.one;

            // Покраска Terrain: слои Grass, Dirt, Rock, Path.
            var terrain = terrainGo.GetComponent<Terrain>();
            terrain.materialTemplate = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_Terrain.mat");
            var td = terrain.terrainData;
            int res = td.alphamapResolution;
            var layers = td.terrainLayers;
            var map = new float[res, res, layers.Length];
            // Алгоритм InverseLerp используется для маски нанесения слоя.
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = (x / (float)(res - 1)) * 100f - 50f;
                    float wz = (y / (float)(res - 1)) * 100f - 50f;
                    float grass = 1f;
                    float dirt = 0f;
                    float rock = 0f;
                    float path = 0f;

                    float startDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-18f, -7f));
                    dirt = Mathf.Max(dirt, Mathf.Clamp01(1f - startDist / 5.5f) * 0.9f);

                    float pathT = Mathf.InverseLerp(-18f, -4f, wx);
                    float pathZ = Mathf.Lerp(-7f, 0f, pathT);
                    float pathDist = Mathf.Abs(wz - pathZ);
                    if (wx > -20f && wx < -2f)
                    {
                        path = Mathf.Clamp01(1f - pathDist / 2.2f) * 0.95f;
                    }

                    float arenaDist = Vector2.Distance(new Vector2(wx, wz), Vector2.zero);
                    dirt = Mathf.Max(dirt, Mathf.Clamp01(1f - arenaDist / 9f) * 0.45f);

                    float slope = td.GetSteepness(x / (float)(res - 1), y / (float)(res - 1));
                    rock = Mathf.Clamp01((slope - 22f) / 20f);

                    grass = Mathf.Clamp01(1f - dirt - path - rock);
                    float total = grass + dirt + rock + path;
                    if (total <= 0.0001f) { grass = 1f; total = 1f; }
                    map[y, x, 0] = grass / total;
                    map[y, x, 1] = dirt / total;
                    map[y, x, 2] = rock / total;
                    map[y, x, 3] = path / total;
                }
            }
            td.SetAlphamaps(0, 0, map);
            EditorUtility.SetDirty(td);
            EditorUtility.SetDirty(terrainGo);

            // Убеждаемся, что на Terrain есть Terrain Collider.
            if (terrainGo.GetComponent<TerrainCollider>() == null)
                terrainGo.AddComponent<TerrainCollider>().terrainData = td;

            // Точка появления: поднимаем на высоту рельефа.
            var spawnPoint = GameObject.Find("Gameplay/PlayerSpawnPoint");
            if (spawnPoint != null)
            {
                Vector3 p = SpawnPoint;
                p.y = TerrainHeightAt(p.x, p.z) + 0.15f;
                spawnPoint.transform.position = p;
            }
            var spawner = GameObject.Find("Gameplay/PlayerSpawner");
            if (spawner != null)
            {
                // PlayerSpawner уже ссылается на PlayerSpawnPoint; позиция берётся из точки.
            }

            BuildEnvironmentGroups(env.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static TerrainData BuildTerrainData()
        {
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (td != null) AssetDatabase.DeleteAsset(TerrainDataPath);
            td = new TerrainData();
            td.heightmapResolution = 65;
            td.alphamapResolution = 64;
            td.baseMapResolution = 1024;
            td.size = new Vector3(100f, 20f, 100f);
            td.terrainLayers = new[]
            {
                AssetDatabase.LoadAssetAtPath<TerrainLayer>(SettingsTerrainDir + "/TL_Grass.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>(SettingsTerrainDir + "/TL_Dirt.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>(SettingsTerrainDir + "/TL_Rock.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>(SettingsTerrainDir + "/TL_Path.terrainlayer"),
            };
            var heights = new float[65, 65];
            for (int y = 0; y < 65; y++)
                for (int x = 0; x < 65; x++)
                {
                    float wx = x / 64f * 100f - 50f;
                    float wz = y / 64f * 100f - 50f;
                    heights[y, x] = TerrainNormalized(wx, wz);
                }
            td.SetHeights(0, 0, heights);
            AssetDatabase.CreateAsset(td, TerrainDataPath);
            return td;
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

        private static GameObject Place(string prefabPath, Transform parent, Vector3 pos, Quaternion rot, string name, Vector3? scale = null)
        {
            var go = InstantiatePrefab(prefabPath, parent, pos, rot, name);
            if (scale.HasValue) go.transform.localScale = scale.Value;
            return go;
        }

        private static void BuildEnvironmentGroups(Transform env)
        {
            // Группы окружения из требований Laboratory_2.
            var arena = EnsureChild(env, "Arena");
            foreach (string name in new[] { "Floor", "Walls", "Obstacles" })
            {
                var t = env.Find(name);
                if (t != null) t.SetParent(arena, true);
            }
            var paths = EnsureChild(env, "Paths");
            var modular = EnsureChild(env, "ModularStructures");
            var props = EnsureChild(env, "Props");
            var decorations = EnsureChild(env, "Decorations");

            // Удаляем только ранее созданные Lab2-объекты, чтобы мастер был повторно запускаемым.
            foreach (string group in new[] { "Paths", "ModularStructures", "Props", "Decorations" })
            {
                var g = env.Find(group);
                if (g == null) continue;
                var toRemove = new List<GameObject>();
                foreach (Transform c in g) toRemove.Add(c.gameObject);
                foreach (var go in toRemove) UnityEngine.Object.DestroyImmediate(go);
            }

            string pillarPath = PrefabsModularDir + "/PF_ModularPillar.prefab";
            string archPath = PrefabsModularDir + "/PF_ModularArch.prefab";
            string outpostPath = PrefabsModularDir + "/PF_ModularOutpost.prefab";
            string outpostVariantPath = PrefabsModularDir + "/PF_ModularOutpost_Variant.prefab";
            string rockLargePath = PrefabsPropsDir + "/PF_Rock_Large.prefab";
            string rockMossyPath = PrefabsPropsDir + "/PF_Rock_Mossy.prefab";
            string cratePath = PrefabsPropsDir + "/PF_Crate_Base.prefab";
            string grassPath = PrefabsDecoDir + "/PF_GrassSmall.prefab";
            string smallRockPath = PrefabsDecoDir + "/PF_SmallRock_Decor.prefab";

            // Делаем проход в западной стене арены на маршруте от стартовой зоны.
            // Исходная стена имела длину 20 м; заменяем её двумя сегментами с проёмом 4 м.
            var walls = arena.Find("Walls");
            if (walls != null)
            {
                var oldWest = walls.Find("Wall_West");
                if (oldWest != null) UnityEngine.Object.DestroyImmediate(oldWest.gameObject);
                string wallPrefab = PrefabsEnvDir + "/PF_Wall.prefab";
                var southPiece = Place(wallPrefab, walls, new Vector3(-10f, 1.46f, -7.5f), Quaternion.Euler(0f, 90f, 0f), "Wall_West_South");
                southPiece.transform.localScale = new Vector3(5f, 3f, 0.5f);
                var northPiece = Place(wallPrefab, walls, new Vector3(-10f, 1.46f, 4.5f), Quaternion.Euler(0f, 90f, 0f), "Wall_West_North");
                northPiece.transform.localScale = new Vector3(11f, 3f, 0.5f);
                foreach (Transform wall in walls)
                {
                    if (!wall.name.StartsWith("Wall_")) continue;
                    Vector3 lp = wall.localPosition;
                    lp.y = 1.46f;
                    wall.localPosition = lp;
                }
            }

            var oldBackdrop = env.Find("Ground_Backdrop");
            if (oldBackdrop != null) UnityEngine.Object.DestroyImmediate(oldBackdrop.gameObject);
            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Plane);
            backdrop.name = "Ground_Backdrop";
            var terrainParent = env.Find("Terrain_Main");
            backdrop.transform.SetParent(terrainParent != null ? terrainParent : env, false);
            backdrop.transform.position = new Vector3(0f, TerrainBaseY - 0.25f, 0f);
            backdrop.transform.rotation = Quaternion.identity;
            backdrop.transform.localScale = new Vector3(120f, 1f, 120f);
            backdrop.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "M_GroundBackdrop.mat");
            UnityEngine.Object.DestroyImmediate(backdrop.GetComponent<Collider>());

            // Маршрутные маркеры и ориентиры вдоль тропы.
            for (int i = 0; i < 2; i++)
            {
                float t = i / 3f;
                float x = Mathf.Lerp(-16f, -6f, t);
                float z = Mathf.Lerp(-6f, -1f, t);
                float y = TerrainHeightAt(x, z) - 0.02f;
                Place(pillarPath, paths, new Vector3(x, y, z - 2.6f), Quaternion.identity, "RoutePillar_L_" + (i + 1));
                Place(pillarPath, paths, new Vector3(x, y, z + 2.6f), Quaternion.identity, "RoutePillar_R_" + (i + 1));
            }

            // Архитектурный ориентир: колонна у входа на арену.
            float archY = TerrainHeightAt(-10f, -3f) - 0.02f;
            Place(archPath, modular, new Vector3(-10f, archY, -3f), Quaternion.Euler(0f, 90f, 0f), "Arch_RouteEntry");

            // Модульная конструкция-аутпост в основной зоне.
            Place(outpostPath, modular, new Vector3(22f, TerrainHeightAt(22f, -14f) - 0.03f, -14f), Quaternion.Euler(0, 20f, 0), "ModularOutpost");
            // Коричневый аутпост развёрнут входом к арене и немного увеличен для размещения Lab 6.
            Place(outpostVariantPath, modular, new Vector3(-26f, TerrainHeightAt(-26f, 16f) - 0.03f, 16f), Quaternion.identity, "ModularOutpost_Variant", new Vector3(1.4f, 1.4f, 1.4f));

            // Крупные каменные препятствия у арены.
            Place(rockLargePath, props, new Vector3(13f, TerrainHeightAt(13f, -4f), -4f), Quaternion.Euler(0, 35f, 0), "Rock_Large_01", new Vector3(1f, 1f, 1f));
            Place(rockMossyPath, props, new Vector3(-13f, TerrainHeightAt(-13f, 6f), 6f), Quaternion.Euler(0, 120f, 0), "Rock_Mossy_01");
            Place(rockMossyPath, props, new Vector3(17f, TerrainHeightAt(17f, 4f), 4f), Quaternion.Euler(0, 250f, 0), "Rock_Mossy_02", new Vector3(1.2f, 1.1f, 1.2f));

            // Ящики: физические препятствия, которые Player может толкать.
            foreach (var pos in new[] { new Vector3(6f, 0f, -9f), new Vector3(7.4f, 0f, -9f), new Vector3(6.7f, 0f, -7.8f), new Vector3(-7f, 0f, 9f) })
            {
                float crateY = (Mathf.Abs(pos.x) <= 9.7f && Mathf.Abs(pos.z) <= 9.7f) ? 0.005f : TerrainHeightAt(pos.x, pos.z) + 0.005f;
                var crate = Place(cratePath, props, new Vector3(pos.x, crateY, pos.z), Quaternion.Euler(0, pos.x * 13f, 0), "Crate_" + pos.x.ToString("0") + "_" + pos.z.ToString("0"));
                var rb = crate.GetComponent<Rigidbody>();
                if (rb == null) rb = crate.AddComponent<Rigidbody>();
                rb.mass = 4f;
                rb.linearDamping = 1.2f;
                rb.angularDamping = 1.2f;
            }

            // Декоративные объекты: мелкие камни и кусты без коллайдеров.
            System.Random rnd = new System.Random(4242);
            for (int i = 0; i < 26; i++)
            {
                float x = 0f;
                float z = 0f;
                for (int attempt = 0; attempt < 200; attempt++)
                {
                    x = Mathf.Lerp(-44f, 44f, (float)rnd.NextDouble());
                    z = Mathf.Lerp(-44f, 44f, (float)rnd.NextDouble());
                    if (IsDecorationPositionAllowed(x, z)) break;
                }
                float y = SampleTerrainHeight(x, z);
                bool grass = i % 2 == 0;
                Place(grass ? grassPath : smallRockPath, decorations, new Vector3(x, y, z),
                    Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0),
                    (grass ? "Grass" : "SmallRock") + "_" + (i + 1),
                    Vector3.one * (0.7f + (float)rnd.NextDouble() * 0.6f));
            }
        }

        private static bool IsDecorationPositionAllowed(float x, float z)
        {
            if (Mathf.Abs(x) < 11.5f && Mathf.Abs(z) < 11.5f) return false;
            if ((new Vector2(x - 22f, z + 14f)).sqrMagnitude < 8.5f * 8.5f) return false;
            if ((new Vector2(x + 26f, z - 16f)).sqrMagnitude < 8.5f * 8.5f) return false;
            Vector2 p = new Vector2(x, z);
            Vector2 a = new Vector2(-18f, -7f);
            Vector2 b = new Vector2(-10f, -3f);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            if ((p - Vector2.Lerp(a, b, t)).sqrMagnitude < 3.2f * 3.2f) return false;
            return true;
        }

        private static float SampleTerrainHeight(float x, float z)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return TerrainHeightAt(x, z);
            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        private static bool IsPrefab(string path, out GameObject prefab)
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null;
        }

        public static void PrintLab2Summary()
        {
            Debug.Log("[Lab2Setup] LAB2_SUMMARY");
        }

        private static void VerifyLab2()
        {
            var scene = SceneManager.GetActiveScene();
            var terrain = GameObject.Find("Terrain_Main");
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            Debug.Log("[Lab2] Scene: " + scene.path);
            Debug.Log("[Lab2] Terrain: " + (terrain != null) + ", layers: " + (td != null ? td.terrainLayers.Length : 0) + ", terrainData: " + (td != null));
            Debug.Log("[Lab2] PlayerFallRespawner on prefab: " + (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Characters/PF_FirstPersonPlayer.prefab").GetComponent<ArenaSurvival.Player.PlayerFallRespawner>() != null));
            Debug.Log("[Lab2] Modular prefabs: " + Directory.GetFiles(PrefabsModularDir, "*.prefab").Length);
            Debug.Log("[Lab2] Props prefabs: " + Directory.GetFiles(PrefabsPropsDir, "*.prefab").Length);
            Debug.Log("[Lab2] Decorations prefabs: " + Directory.GetFiles(PrefabsDecoDir, "*.prefab").Length);
        }
    }
}
