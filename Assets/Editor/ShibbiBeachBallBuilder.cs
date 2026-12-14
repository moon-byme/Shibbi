using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Petble.Interaction;
using Petble.Activities;

namespace Petble.EditorTools
{
    // Creates the new playable asset without touching the disabled historical prototype.
    public static class ShibbiBeachBallBuilder
    {
        private const string Root = "Assets/Interaction/Art/ShibbiBeachBall";
        private const string PrefabPath = "Assets/Interaction/ShibbiBeachBall.prefab";
        private const string ImportedModelPath = Root + "/Beach+Ball.glb";
        private const int Segments = 32;
        private const int Rings = 59;
        private const float VisualDiameter = 9f;
        private const float ColliderRadius = 4.74f;
        private const float PatternCurveRadians = .24f;

        [MenuItem("Shibbi/Build playable beach ball")]
        public static void BuildPlayableBeachBall()
        {
            EnsureFolder(Root);
            var mesh = BuildMesh();
            var materials = BuildMaterials();
            var prefab = BuildPrefab(mesh, materials);
            WireSampleScene(prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            bool imported = AssetDatabase.LoadAssetAtPath<Object>(ImportedModelPath) != null && ImportedBallMesh() != null && ImportedBallMaterial() != null;
            Debug.Log(imported ? "Shibbi playable beach ball built from supplied Blender asset export." : "Shibbi playable beach ball built from procedural fallback.");
        }

        private static Mesh BuildMesh()
        {
            var imported = ImportedBallMesh();
            if (imported != null) return imported;

            const string path = Root + "/ShibbiBeachBallMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) AssetDatabase.DeleteAsset(path);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>[4];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();

            vertices.Add(Vector3.up * .5f); normals.Add(Vector3.up); uvs.Add(new Vector2(.5f, 1));
            for (int ring = 1; ring < Rings; ring++)
            {
                float v = ring / (float)Rings;
                float latitude = Mathf.PI * v;
                float y = Mathf.Cos(latitude) * .5f;
                float radius = Mathf.Sin(latitude) * .5f;
                for (int segment = 0; segment < Segments; segment++)
                {
                    float u = segment / (float)Segments;
                    float longitude = u * Mathf.PI * 2;
                    var normal = new Vector3(Mathf.Cos(longitude) * Mathf.Sin(latitude), Mathf.Cos(latitude), Mathf.Sin(longitude) * Mathf.Sin(latitude));
                    vertices.Add(normal * .5f); normals.Add(normal); uvs.Add(new Vector2(u, 1 - v));
                }
            }
            int bottom = vertices.Count;
            vertices.Add(Vector3.down * .5f); normals.Add(Vector3.down); uvs.Add(new Vector2(.5f, 0));

            int MaterialForFace(int segment, float latitude)
            {
                float longitude = (segment + .5f) / Segments * Mathf.PI * 2f;
                float curvedLongitude = Mathf.Repeat(longitude + PatternCurveRadians * Mathf.Sin(latitude * 2f), Mathf.PI * 2f);
                return Mathf.Min(3, Mathf.FloorToInt(curvedLongitude / (Mathf.PI * .5f)));
            }
            for (int segment = 0; segment < Segments; segment++)
            {
                int next = (segment + 1) % Segments;
                int material = MaterialForFace(segment, Mathf.PI / Rings * .5f);
                triangles[material].AddRange(new[] { 0, 1 + next, 1 + segment });
                int lastStart = 1 + (Rings - 2) * Segments;
                int bottomMaterial = MaterialForFace(segment, Mathf.PI - Mathf.PI / Rings * .5f);
                triangles[bottomMaterial].AddRange(new[] { bottom, lastStart + segment, lastStart + next });
            }
            for (int ring = 0; ring < Rings - 2; ring++)
            {
                int row = 1 + ring * Segments;
                int nextRow = row + Segments;
                float latitude = Mathf.PI * (ring + 1.5f) / Rings;
                for (int segment = 0; segment < Segments; segment++)
                {
                    int next = (segment + 1) % Segments;
                    int material = MaterialForFace(segment, latitude);
                    triangles[material].AddRange(new[] { row + segment, nextRow + segment, nextRow + next });
                    triangles[material].AddRange(new[] { row + segment, nextRow + next, row + next });
                }
            }

            mesh = new Mesh { name = "ShibbiBeachBallMesh" };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.subMeshCount = 4;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, true);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material[] BuildMaterials()
        {
            var imported = ImportedBallMaterial();
            if (imported != null) return new[] { imported };

            var colors = new[]
            {
                new Color(.98f,.98f,.95f), new Color(.025f,.25f,.82f),
                new Color(1f,.68f,.02f), new Color(.90f,.045f,.035f)
            };
            var names = new[] { "White", "Blue", "Yellow", "Red" };
            var result = new Material[4];
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            for (int i = 0; i < result.Length; i++)
            {
                string path = Root + "/BeachBall" + names[i] + ".mat";
                result[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (result[i] == null)
                {
                    result[i] = new Material(shader) { name = "BeachBall" + names[i] };
                    AssetDatabase.CreateAsset(result[i], path);
                }
                if (result[i].HasProperty("_BaseColor")) result[i].SetColor("_BaseColor", colors[i]);
                if (result[i].HasProperty("_Color")) result[i].SetColor("_Color", colors[i]);
                if (result[i].HasProperty("_Metallic")) result[i].SetFloat("_Metallic", 0);
                if (result[i].HasProperty("_Smoothness")) result[i].SetFloat("_Smoothness", .46f);
                if (result[i].HasProperty("_SpecColor")) result[i].SetColor("_SpecColor", new Color(.32f,.32f,.32f,1));
                if (result[i].HasProperty("_SpecularHighlights")) result[i].SetFloat("_SpecularHighlights", 1);
                EditorUtility.SetDirty(result[i]);
            }
            return result;
        }

        private static GameObject BuildPrefab(Mesh mesh, Material[] materials)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    var existingTarget = contents.GetComponent<BallInteractionTarget>();
                    var existingCollider = contents.GetComponent<SphereCollider>();
                    var existingVisual = contents.transform.Find("Visual");
                    var existingFilter = existingVisual != null ? existingVisual.GetComponent<MeshFilter>() : null;
                    var existingRenderer = existingVisual != null ? existingVisual.GetComponent<MeshRenderer>() : null;
                    if (existingTarget == null || existingCollider == null || existingVisual == null || existingFilter == null || existingRenderer == null)
                        throw new System.InvalidOperationException("Playable beach ball prefab is missing its expected components.");
                    existingFilter.sharedMesh = mesh;
                    existingRenderer.sharedMaterials = materials;
                    existingTarget.SetVisualSourceDiameter(SourceDiameter(mesh));
                    existingTarget.SetVisualDiameter(VisualDiameter);
                    existingCollider.isTrigger = true;
                    existingCollider.radius = ColliderRadius;
                    EditorUtility.SetDirty(contents);
                    PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            var root = new GameObject("PlayableBeachBall");
            var target = root.AddComponent<BallInteractionTarget>();
            var collider = root.AddComponent<SphereCollider>(); collider.isTrigger = true; collider.radius = ColliderRadius;
            var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false); visual.transform.localScale = Vector3.one * VisualDiameter;
            var filter = visual.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>(); renderer.sharedMaterials = materials; renderer.enabled = false;
            target.Configure(visual.transform, renderer); target.SetVisualSourceDiameter(SourceDiameter(mesh)); target.SetVisualDiameter(VisualDiameter); target.SetVisible(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void WireSampleScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            GameObject old = null;
            foreach (var candidate in Object.FindObjectsByType<BallInteractionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate != null && candidate.gameObject.name == "Ball") { old = candidate.gameObject; break; }
            if (GameObject.Find("PlayableBeachBall") == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = "PlayableBeachBall";
                if (old != null) { instance.transform.position = old.transform.position; instance.transform.rotation = Quaternion.identity; }
                instance.SetActive(true);
            }
            var playable = GameObject.Find("PlayableBeachBall");
            if (playable == null)
                foreach (var candidate in Object.FindObjectsByType<BallInteractionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (candidate != null && candidate.gameObject.name == "PlayableBeachBall") { playable = candidate.gameObject; break; }
            if (playable != null && old != null)
            {
                playable.transform.position = old.transform.position;
                playable.transform.position += Vector3.up * ((VisualDiameter - 7f) * .5f);
                playable.transform.rotation = Quaternion.identity;
            }
            var target = playable != null ? playable.GetComponent<BallInteractionTarget>() : null;
            var activity = GameObject.Find("RestActivity");
            if (target != null && activity != null)
            {
                var serialized = new SerializedObject(activity.GetComponent<RestActivityController>());
                serialized.FindProperty("ballTarget").objectReferenceValue = target;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/'); string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Mesh ImportedBallMesh()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(ImportedModelPath) == null) return null;
            Mesh selected = null;
            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(ImportedModelPath))
            {
                var mesh = candidate as Mesh;
                if (mesh == null) continue;
                if (selected == null || mesh.vertexCount > selected.vertexCount) selected = mesh;
            }
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ImportedModelPath);
            if (root != null)
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (mesh != null && (selected == null || mesh.vertexCount > selected.vertexCount)) selected = mesh;
                }
                foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh = renderer.sharedMesh;
                    if (mesh != null && (selected == null || mesh.vertexCount > selected.vertexCount)) selected = mesh;
                }
            }
            return selected;
        }

        private static Material ImportedBallMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(ImportedModelPath) == null) return null;
            Material fallback = null;
            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(ImportedModelPath))
            {
                var material = candidate as Material;
                if (material == null) continue;
                if (material.name.ToLowerInvariant().Contains("beach ball")) return material;
                fallback = fallback ?? material;
            }
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ImportedModelPath);
            if (root != null)
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null) continue;
                        if (material.name.ToLowerInvariant().Contains("beach ball")) return material;
                        fallback = fallback ?? material;
                    }
                }
            }
            return fallback;
        }

        private static float SourceDiameter(Mesh mesh)
        {
            var size = mesh != null ? mesh.bounds.size : Vector3.one;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        }
    }
}
