using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class ChennaiBuilder {
    const string Scene="Assets/Scenes/Chennai.unity";

    [MenuItem("Vroom/Create Chennai scene")]
    public static void Create() {
        if(EditorSceneManager.GetActiveScene().isDirty) throw new Exception("Save your open scene first");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/PortMeridian.unity");
        var drive=UnityEngine.Object.FindAnyObjectByType<Drive>();
        var game=drive.gameObject.AddComponent<Chennai>();
        game.cam=drive.cam;
        game.cityMaterial=drive.road;
        game.car=drive.gt;
        game.sedan=drive.sable;
        game.walker=drive.rider;
        game.sun=RenderSettings.sun;
        game.signs=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Chennai/Signs.png");
        foreach(var go in scene.GetRootGameObjects()){
            if(go!=game.gameObject && go!=game.car.gameObject && go!=game.sedan.gameObject && go!=game.walker.gameObject &&
                go!=game.sun.gameObject && go!=game.cam.gameObject) UnityEngine.Object.DestroyImmediate(go);
        }
        UnityEngine.Object.DestroyImmediate(drive);
        game.car.gameObject.SetActive(true);
        game.sedan.gameObject.SetActive(false);
        game.sun.transform.rotation=Quaternion.Euler(32,-32,0);
        game.cam.nearClipPlane=.32f;
        game.cam.farClipPlane=820;
        EditorSceneManager.SaveScene(scene,Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true),
            new EditorBuildSettingsScene("Assets/Scenes/PortMeridian.unity",true)};
    }

    [MenuItem("Vroom/Build Chennai for Windows")]
    public static void Build(){
        ApplyBrand();
        if(!System.IO.File.Exists(Scene))Create();
        var output=Environment.GetEnvironmentVariable("CHENNAI_BUILD_PATH")??"Builds/ChennaiMetro/Chennai.exe";
        var report=BuildPipeline.BuildPlayer(new[]{Scene},output,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("CHENNAI BUILD OK");
    }
    public static void Web(){
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.initialMemorySize=512;
        PlayerSettings.WebGL.maximumMemorySize=3072;
        Package(BuildTarget.WebGL,"Builds/Web");
    }
    public static void Android(){
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.vroom.chennai");
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle=false;
        Package(BuildTarget.Android,"Builds/Vroom-Chennai.apk");
    }
    static void ApplyBrand(){
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Vroom.png");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
        PlayerSettings.bundleVersion="0.9.0";
    }
    static void Package(BuildTarget target,string output){
        ApplyBrand();
        const string root="Assets/StreamingAssets/Chennai/";
        const string index="Assets/StreamingAssets/CityFiles.txt";
        var entries=new System.Collections.Generic.List<string>();
        foreach(var path in System.IO.Directory.GetFiles(root,"*",System.IO.SearchOption.AllDirectories)){
            if(path.EndsWith(".meta"))continue;
            entries.Add(path.Substring(root.Length).Replace('\\','/')+"|"+new System.IO.FileInfo(path).Length);
        }
        entries.Sort(StringComparer.Ordinal);
        System.IO.File.WriteAllLines(index,entries);
        AssetDatabase.ImportAsset(index);
        var report=BuildPipeline.BuildPlayer(new[]{Scene},output,target,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("CHENNAI BUILD OK "+target);
    }
    public static void RegenerateAndBuild(){Create();Build();}
}
