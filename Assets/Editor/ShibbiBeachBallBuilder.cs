using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Petble.Interaction;
using Petble.Activities;

namespace Petble.EditorTools
{
    // Creates the new playable asset without touching the disabled historical prototype.
    public static class ShibbiBeachBallBuilder
    {
        private const string Root = "Assets/Interaction/Art/ShibbiBeachBall";
        private const string PrefabPath = "Assets/Interaction/ShibbiBeachBall.prefab";
        private const string ImportedModelPath = Root + "/beach_ball.glb";
        private const string RuntimeBallMaterialPath = Root + "/BeachBallRuntime.mat";
        private const string RuntimeBallTexturePath = Root + "/beach_ball_base_color.png";
        private const string ContactShadowMaterialPath = Root + "/BeachBallContactShadow.mat";
        private const string ContactShadowShaderName = "Shibbi/BeachBallContactShadow";
        private const string ContactShadowMeshPath = Root + "/BeachBallContactShadowGradientMesh.asset";
        private const string SceneBallModelPath = "Assets/Molder/Beach+Ball.glb";
        private const string ContactShadowTexturePath = "Assets/Activities/Art/Glow.png";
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
            var shadowMaterial = BuildContactShadowMaterial();
            var prefab = BuildPrefab(mesh, materials, shadowMaterial);
            WireSampleScene(prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            bool imported = AssetDatabase.LoadAssetAtPath<Object>(ImportedModelPath) != null && ImportedBallMesh() != null && ImportedBallMaterial() != null;
            Debug.Log(imported ? "Shibbi playable beach ball built from supplied GLB." : "Shibbi playable beach ball built from procedural fallback.");
        }

        [MenuItem("Shibbi/Add contact shadow to scene beach ball")]
        public static void AddContactShadowToSceneBeachBall()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var ball = GameObject.Find("Beach+Ball") ?? GameObject.Find("PlayableBeachBall");
            if (ball == null)
            {
                Debug.LogWarning("No visible beach ball was found in SampleScene.");
                return;
            }

            var renderers = ball.GetComponentsInChildren<Renderer>(true)
                .Where(candidate => candidate != null && candidate.gameObject.name != "ContactShadow" && candidate.gameObject.name != "ContactShadow_EditorPreview")
                .ToArray();
            if (renderers.Length == 0)
            {
                Debug.LogWarning("The scene beach ball has no renderer to anchor its contact shadow.");
                return;
            }

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            var shadowObject = ball.transform.Find("ContactShadow");
            if (shadowObject == null)
            {
                var gameObject = new GameObject("ContactShadow");
                shadowObject = gameObject.transform;
                shadowObject.SetParent(ball.transform, false);
            }

            var material = BuildContactShadowMaterial();
            RefreshSceneBallMaterialAssets();
            var filter = shadowObject.GetComponent<MeshFilter>();
            if (filter == null) filter = shadowObject.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildContactShadowMesh();
            var renderer = shadowObject.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = shadowObject.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Keep the contact plane just above the support surface to avoid z-fighting without floating inside the ball.
            shadowObject.localPosition = ball.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y + .66f, bounds.center.z));
            shadowObject.localRotation = Quaternion.identity;
            var parentScale = ball.transform.lossyScale;
            shadowObject.localScale = new Vector3(
                bounds.size.x * 1.12f / Mathf.Max(.001f, parentScale.x),
                bounds.size.z * .58f / Mathf.Max(.001f, parentScale.z),
                1f);

            foreach (var disconnectedPreview in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (disconnectedPreview != null && disconnectedPreview.name == "BeachBallContactShadow_EditorPreview")
                    disconnectedPreview.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Added an edit-mode contact shadow to " + ball.name + ".");
        }

        [MenuItem("Shibbi/Refresh beach ball material")]
        public static void RefreshSceneBeachBallMaterial()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var ball = GameObject.Find("Beach+Ball");
            if (ball == null) { Debug.LogWarning("Scene beach ball was not found."); return; }
            RefreshSceneBallMaterialAssets();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Refreshed the imported beach ball materials while preserving the original color bands.");
        }

        [MenuItem("Shibbi/Reload SampleScene from disk")]
        public static void ReloadSampleSceneFromDisk()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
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
            if (imported != null)
            {
                return new[] { BuildRuntimeBallMaterial() };
            }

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

        private static Material BuildRuntimeBallMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(RuntimeBallMaterialPath);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = "BeachBallRuntime" };
                AssetDatabase.CreateAsset(material, RuntimeBallMaterialPath);
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(RuntimeBallTexturePath);
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .32f);
            if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 1f);
            if (material.HasProperty("_EnvironmentReflections")) material.SetFloat("_EnvironmentReflections", 1f);
            material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigureImportedBallMaterial(Material material)
        {
            if (material == null) return;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .24f);
            if (material.HasProperty("metallicFactor")) material.SetFloat("metallicFactor", 0f);
            if (material.HasProperty("roughnessFactor")) material.SetFloat("roughnessFactor", .42f);
            if (material.HasProperty("transmissionFactor")) material.SetFloat("transmissionFactor", 0f);
            if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
            if (material.HasProperty("_EnvironmentReflections")) material.SetFloat("_EnvironmentReflections", 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = -1;
            if (material.HasProperty("_BaseColor"))
            {
                var color = material.GetColor("_BaseColor");
                color.a = 1f;
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", new Color(.12f, .12f, .12f, 1f));
                material.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(material);
        }

        private static void RefreshSceneBallMaterialAssets()
        {
            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(SceneBallModelPath))
            {
                if (candidate is Material material) ConfigureImportedBallMaterial(material);
            }
        }

        private static Mesh BuildContactShadowMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ContactShadowMeshPath);
            if (mesh != null)
            {
                ConfigureContactShadowMesh(mesh);
                return mesh;
            }

            mesh = new Mesh { name = "BeachBallContactShadowVolume" };
            ConfigureContactShadowMesh(mesh);
            AssetDatabase.CreateAsset(mesh, ContactShadowMeshPath);
            return mesh;
        }

        private static void ConfigureContactShadowMesh(Mesh mesh)
        {
            mesh.Clear();
            mesh.name = "BeachBallContactShadowVolume";
            mesh.SetVertices(new[]
            {
                new Vector3(-.5f, .01f, -.5f), new Vector3(.5f, .01f, -.5f),
                new Vector3(.5f, .01f, .5f), new Vector3(-.5f, .01f, .5f),
                new Vector3(-.5f, -.01f, -.5f), new Vector3(.5f, -.01f, -.5f),
                new Vector3(.5f, -.01f, .5f), new Vector3(-.5f, -.01f, .5f)
            });
            mesh.SetNormals(new[]
            {
                Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                Vector3.down, Vector3.down, Vector3.down, Vector3.down
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetTriangles(new[]
            {
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7
            }, 0, true);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        private static Material BuildContactShadowMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ContactShadowMaterialPath);
            var shader = Shader.Find(ContactShadowShaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (material == null)
            {
                material = new Material(shader) { name = "BeachBallContactShadow" };
                AssetDatabase.CreateAsset(material, ContactShadowMaterialPath);
            }
            else if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }

            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", null);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", 1);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", 0);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(.02f, .015f, .012f, 1f));
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(.02f, .015f, .012f, 1f));
            if (material.HasProperty("_Opacity")) material.SetFloat("_Opacity", .48f);
            if (material.HasProperty("_Edge")) material.SetFloat("_Edge", .68f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static MeshRenderer EnsureContactShadow(Transform root, Material material)
        {
            var shadowObject = root.Find("ContactShadow");
            if (shadowObject == null)
            {
                var gameObject = new GameObject("ContactShadow");
                shadowObject = gameObject.transform;
                shadowObject.SetParent(root, false);
            }

            // Keep the contact plane just above the floor to avoid z-fighting/occlusion.
            shadowObject.localPosition = new Vector3(0, -VisualDiameter * .5f + .6f, 0);
            shadowObject.localRotation = Quaternion.identity;
            shadowObject.localScale = new Vector3(VisualDiameter * 1.12f, VisualDiameter * .58f, 1f);
            var filter = shadowObject.GetComponent<MeshFilter>();
            if (filter == null) filter = shadowObject.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildContactShadowMesh();
            var renderer = shadowObject.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = shadowObject.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static GameObject BuildPrefab(Mesh mesh, Material[] materials, Material shadowMaterial)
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
                    var shadowRenderer = EnsureContactShadow(contents.transform, shadowMaterial);
                    existingTarget.SetContactShadowRenderer(shadowRenderer);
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
            var renderer = visual.AddComponent<MeshRenderer>(); renderer.sharedMaterials = materials; renderer.enabled = true;
            target.Configure(visual.transform, renderer); target.SetVisualSourceDiameter(SourceDiameter(mesh)); target.SetVisualDiameter(VisualDiameter);
            var newShadowRenderer = EnsureContactShadow(root.transform, shadowMaterial);
            target.SetContactShadowRenderer(newShadowRenderer);
            target.SetVisible(true);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void WireSampleScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            GameObject old = null;
            foreach (var candidate in Object.FindObjectsByType<BallInteractionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate != null && (candidate.gameObject.name == "Ball" || candidate.gameObject.name == "Beach+Ball")) { old = candidate.gameObject; break; }
            if (old == null) old = GameObject.Find("Beach+Ball");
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

                // The imported Beach+Ball is the historical placeholder. Keep its prefab asset,
                // but disable only the duplicate scene instance after the playable replacement is ready.
                if (old.name == "Beach+Ball")
                {
                    old.SetActive(false);
                    var previewShadow = GameObject.Find("BeachBallContactShadow_EditorPreview");
                    if (previewShadow != null) previewShadow.SetActive(false);
                }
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
            return selected;
        }

        private static Material ImportedBallMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(ImportedModelPath) == null) return null;
            Material fallback = null;
            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(ImportedModelPath))
            {
                if (!(candidate is Material material)) continue;
                if (fallback == null) fallback = material;
                string name = material.name.ToLowerInvariant();
                if (name.Contains("beachball") || name.Contains("beach ball") || name.Contains("baked")) return material;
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
