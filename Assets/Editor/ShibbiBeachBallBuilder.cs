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
        private const int Segments = 32;
        private const int Rings = 59;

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
            Debug.Log("Shibbi playable beach ball built: one UV sphere, 32 segments, 59 rings, four face materials.");
        }

        private static Mesh BuildMesh()
        {
            const string path = Root + "/ShibbiBeachBallMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) AssetDatabase.DeleteAsset(path);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>[4];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();

            vertices.Add(Vector3.up * .5f); normals.Add(Vector3.up); uvs.Add(new Vector2(.5f, 1));
            for (int ring = 1; ring < Rings - 1; ring++)
            {
                float v = ring / (float)(Rings - 1);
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

            int MaterialForSector(int sector) => Mathf.Clamp(sector / 8, 0, 3);
            for (int segment = 0; segment < Segments; segment++)
            {
                int next = (segment + 1) % Segments;
                int material = MaterialForSector(segment);
                triangles[material].AddRange(new[] { 0, 1 + next, 1 + segment });
                int lastStart = 1 + (Rings - 3) * Segments;
                triangles[material].AddRange(new[] { bottom, lastStart + segment, lastStart + next });
            }
            for (int ring = 0; ring < Rings - 3; ring++)
            {
                int row = 1 + ring * Segments;
                int nextRow = row + Segments;
                for (int segment = 0; segment < Segments; segment++)
                {
                    int next = (segment + 1) % Segments;
                    int material = MaterialForSector(segment);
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
            var colors = new[]
            {
                new Color(.96f,.96f,.92f), new Color(.08f,.34f,.80f),
                new Color(1f,.72f,.05f), new Color(.84f,.08f,.07f)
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
                if (result[i].HasProperty("_Smoothness")) result[i].SetFloat("_Smoothness", .34f);
                if (result[i].HasProperty("_SpecColor")) result[i].SetColor("_SpecColor", new Color(.28f,.28f,.28f,1));
                if (result[i].HasProperty("_SpecularHighlights")) result[i].SetFloat("_SpecularHighlights", 1);
                EditorUtility.SetDirty(result[i]);
            }
            return result;
        }

        private static GameObject BuildPrefab(Mesh mesh, Material[] materials)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;
            var root = new GameObject("PlayableBeachBall");
            var target = root.AddComponent<BallInteractionTarget>();
            var collider = root.AddComponent<SphereCollider>(); collider.isTrigger = true; collider.radius = 3.68f;
            var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false); visual.transform.localScale = Vector3.one * 7;
            var filter = visual.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>(); renderer.sharedMaterials = materials; renderer.enabled = false;
            target.Configure(visual.transform, renderer); target.SetVisible(false);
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
    }
}
