using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Petble.Communication;
using Newtonsoft.Json;

public static class BuildShibiCommunication
{
    public const string FeatureRoot = "Assets/UI/Shibi";
    public const string PrefabPath = FeatureRoot + "/ThoughtBubble.prefab";
    const string ReportRoot = "Artifacts/ThoughtBubbles";

    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Build outside Play Mode.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") throw new InvalidOperationException("Expected SampleScene.");
        if (scene.GetRootGameObjects().Any(g=>g.name=="ShibiCommunication"))
            throw new InvalidOperationException("UI already exists. Edit it in place instead of recreating references.");
        var before = TransformSnapshot();
        var dog = scene.GetRootGameObjects().Single(g=>g.name=="baby");
        var camera = Camera.main;
        var head = dog.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head_jnt.40");
        if (camera==null) throw new InvalidOperationException("Projection camera missing.");
        Directory.CreateDirectory(ReportRoot);
        File.WriteAllText(ReportRoot+"/transforms-before.json",JsonConvert.SerializeObject(before,Formatting.Indented));
        GenerateArt();

        var canvasObject = new GameObject("ShibiCommunication", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(canvasObject,"Create Shibi communication");
        var canvas=canvasObject.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scaler=canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;

        var temporary=EditorSceneManager.NewPreviewScene();
        GameObject prefab;
        try
        {
            var ui=new GameObject("ThoughtBubble",typeof(RectTransform),typeof(CanvasGroup),typeof(ThoughtBubbleController));
            SceneManager.MoveGameObjectToScene(ui,temporary);
            var root=(RectTransform)ui.transform;
            root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            var dots=new RectTransform[3];
            var dotSprite=AssetDatabase.LoadAssetAtPath<Sprite>(FeatureRoot+"/Art/ThoughtDot.png");
            for(int i=0;i<3;i++) dots[i]=Image("ThoughtDot"+(i+1),root,dotSprite,new Vector2(12+i*10,12+i*10)).rectTransform;
            var cloud=Image("Cloud",root,AssetDatabase.LoadAssetAtPath<Sprite>(FeatureRoot+"/Art/ThoughtCloud.png"),new Vector2(340,230));
            var shadow=cloud.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(.09f,.12f,.14f,.18f);shadow.effectDistance=new Vector2(0,-5);
            var picture=Image("Pictogram",cloud.rectTransform,AssetDatabase.LoadAssetAtPath<Sprite>(FeatureRoot+"/Art/Ball.png"),new Vector2(156,156));
            var controller=ui.GetComponent<ThoughtBubbleController>();
            var serialized=new SerializedObject(controller);
            serialized.FindProperty("bubbleRect").objectReferenceValue=cloud.rectTransform;
            serialized.FindProperty("pictogram").objectReferenceValue=picture;
            serialized.FindProperty("defaultImage").objectReferenceValue=picture.sprite;
            serialized.FindProperty("compactPictogram").objectReferenceValue=picture.sprite;
            serialized.FindProperty("compactPictogramScale").floatValue=.5f;
            var array=serialized.FindProperty("thoughtDots");array.arraySize=3;
            for(int i=0;i<3;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=dots[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ui.GetComponent<CanvasGroup>().alpha=0;
            prefab=PrefabUtility.SaveAsPrefabAsset(ui,PrefabPath);
        }
        finally {EditorSceneManager.ClosePreviewScene(temporary);}
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        instance.transform.SetParent(canvasObject.transform,false);
        var stretch=(RectTransform)instance.transform;
        stretch.anchorMin=Vector2.zero;stretch.anchorMax=Vector2.one;stretch.offsetMin=stretch.offsetMax=Vector2.zero;
        var bubble=instance.GetComponent<ThoughtBubbleController>();
        bubble.Configure(canvas,camera,head);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bubble);
        var needs=canvasObject.AddComponent<PetNeedsController>();
        needs.Configure(bubble,dog.GetComponent<Animator>(),AssetDatabase.LoadAssetAtPath<Sprite>(FeatureRoot+"/Art/Ball.png"));
        var after=TransformSnapshot();
        foreach(var entry in before)
            if(!after.TryGetValue(entry.Key,out string state)||state!=entry.Value) throw new Exception("Existing transform changed: "+entry.Key);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed.");
        var report=new {
            root=canvasObject.name,prefab=PrefabPath,head=head.name,canvas=canvas.renderMode.ToString(),
            referenceResolution="1920x1080",initialNeed="Play",existingTransformsPreserved=before.Count,
            cameraPosition=camera.transform.position.ToString("R"),headViewport=camera.WorldToViewportPoint(head.position).ToString("R"),
            noInputInterception=canvasObject.GetComponent<GraphicRaycaster>()==null
        };
        var json=JsonConvert.SerializeObject(report,Formatting.Indented);
        File.WriteAllText(ReportRoot+"/build.json",json);return json;
    }

    public static Dictionary<string,string> TransformSnapshot()
    {
        var result=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            string path="/"+root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform);
            result[path]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        }
        return result;
    }

    static UnityEngine.UI.Image Image(string name,RectTransform parent,Sprite sprite,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        rect.sizeDelta=size;rect.anchoredPosition=Vector2.zero;
        var image=go.GetComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        return image;
    }


    public static string RefineReadability()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode.");
        var prefab=PrefabUtility.LoadPrefabContents(PrefabPath);
        try {
            var controller=prefab.GetComponent<ThoughtBubbleController>();
            var so=new SerializedObject(controller);
            so.FindProperty("pictogramScale").floatValue=.72f;
            so.FindProperty("compactPictogram").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(FeatureRoot+"/Art/Ball.png");
            so.FindProperty("compactPictogramScale").floatValue=.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath);
        } finally {PrefabUtility.UnloadPrefabContents(prefab);}
        AssetDatabase.SaveAssets();
        return "Readability pass: larger pictogram and thought circles; existing prefab GUID retained.";
    }
    public static void GenerateArt()
    {
        string folder=FeatureRoot+"/Art";Directory.CreateDirectory(folder);
        var ink=new Color32(60,86,99,255);
        var paper=new Color32(255,253,245,255);
        Vector4[] lobes={new Vector4(125,225,105,105),new Vector4(220,155,120,105),
            new Vector4(335,130,125,100),new Vector4(470,190,125,110),
            new Vector4(535,250,90,95),new Vector4(355,270,190,105),new Vector4(200,280,130,85)};
        Write("ThoughtCloud",640,420,(x,y)=>{
            float distance=float.MaxValue;
            foreach(var e in lobes)
                distance=Mathf.Min(distance,(new Vector2((x-e.x)/e.z,(y-e.y)/e.w).magnitude-1)*Mathf.Min(e.z,e.w));
            var c=distance> -6?ink:paper;c.a=(byte)(255*Mathf.Clamp01(.5f-distance));return c;
        });
        Write("ThoughtDot",64,64,(x,y)=>{
            float d=Vector2.Distance(new Vector2(x,y),new Vector2(32,32))-28;
            var c=d> -3?ink:paper;c.a=(byte)(255*Mathf.Clamp01(.5f-d));return c;
        });
        void Ball(string name,Color32 left,Color32 center,Color32 right)
        {
            Write(name,256,256,(x,y)=>{
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(128,128))-112;
                float arc=Mathf.Sin(Mathf.Clamp01((y-16)/224)*Mathf.PI);
                float a=128-54*arc,b=128+65*arc;
                Color32 c=x<a?left:x>b?right:center;
                if(Mathf.Abs(x-a)<2||Mathf.Abs(x-b)<2||d> -5)c=ink;
                float highlight=1-Mathf.Clamp01(new Vector2((x-99)/26,(y-67)/13).magnitude);
                var lit=Color.Lerp(c,new Color(1,1,1,1),highlight*.65f);c=lit;
                c.a=(byte)(255*Mathf.Clamp01(.5f-d));return c;
            });
        }
        Ball("Ball",new Color32(242,121,99,255),new Color32(250,190,77,255),new Color32(68,166,181,255));
        Ball("BallAlternate",new Color32(94,163,225,255),new Color32(246,205,89,255),new Color32(234,128,119,255));
        AssetDatabase.Refresh();
        foreach(var file in Directory.GetFiles(folder,"*.png"))
        {
            string path=file.Replace('\\','/');
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        void Write(string name,int width,int height,Func<float,float,Color32> pixel)
        {
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[(height-1-y)*width+x]=pixel(x+.5f,y+.5f);
            texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(folder+"/"+name+".png",texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
