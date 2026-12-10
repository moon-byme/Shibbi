using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace Petble.Editor
{
    public sealed class Trilha2AchievementAssetBuilder : AssetPostprocessor
    {
        private const string SheetPath = "Assets/Resources/Trilha2/progression-achievement.png";
        private const string ClipPath = "Assets/Resources/Trilha2/ProgressionAchievement.anim";
        private const string ControllerPath = "Assets/Resources/Trilha2/ProgressionAchievement.controller";

        private void OnPreprocessTexture()
        {
            if (assetPath != SheetPath)
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 100;
            var metadata = new SpriteMetaData[36];
            int index = 0;
            for (int row = 5; row >= 0; row--)
                for (int column = 0; column < 6; column++)
                    metadata[index++] = new SpriteMetaData
                    {
                        name = $"ProgressionAchievement_{index:00}",
                        rect = new Rect(column * 268f, row * 78f, 268f, 78f),
                        pivot = new Vector2(.5f, .5f),
                        alignment = 9
                    };
            importer.spritesheet = metadata;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
                if (path == SheetPath)
                {
                    EditorApplication.delayCall += CreateAssets;
                    return;
                }
        }

        [MenuItem("Tools/Trilha 2/Rebuild progression achievement assets")]
        public static void CreateAssets()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath);
            var frames = new System.Collections.Generic.List<Sprite>();
            foreach (var sprite in sprites)
                if (sprite is Sprite frame) frames.Add(frame);
            if (frames.Count != 36)
                return;
            frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "ProgressionAchievement", frameRate = 24f, wrapMode = WrapMode.Once };
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            var binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / 24f, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            EditorUtility.SetDirty(clip);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                var machine = controller.layers[0].stateMachine;
                var idle = machine.AddState("Idle");
                var achievement = machine.AddState("ProgressionAchievement");
                machine.defaultState = idle;
                achievement.motion = clip;
            }
            else
            {
                var state = controller.layers[0].stateMachine.states;
                for (int i = 0; i < state.Length; i++)
                    if (state[i].state.name == "ProgressionAchievement") state[i].state.motion = clip;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
