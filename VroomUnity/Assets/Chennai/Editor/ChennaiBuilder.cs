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

    [MenuItem("Vroom/Validate Living City")]
    public static void ValidateLivingCity(){
        if(!LivingCity.MissionCatalog.Validate(out var errors))
            throw new Exception(string.Join("\n",errors));
        var area=Resources.Load<LivingCity.DistrictContent>("Mylapore");
        var guide=JsonUtility.FromJson<Chennai.Guide>(System.IO.File.ReadAllText("Assets/StreamingAssets/Chennai/Places.json"));
        if(!area||!area.Valid||!Array.Exists(guide.places,p=>p.name==area.pickup)||
            !Array.Exists(guide.places,p=>p.name==area.destination))throw new Exception("Invalid district or missing pickup / destination");
        foreach(string id in LivingCity.ResidentLines.VoiceIds)
            if(!Resources.Load<AudioClip>("Meter/"+id))throw new Exception("Missing resident line "+id);
        for(int i=0;i<4;i++){
            var clip=Resources.Load<AudioClip>("Meter/Drive"+i);
            if(!clip||Mathf.Abs(clip.length-150)>.1f||clip.loadType!=AudioClipLoadType.Streaming)
                throw new Exception("Missing or invalid radio track "+i);
        }
        Debug.Log("Living City validation passed");
    }

    [MenuItem("Vroom/Build Chennai for Windows")]
    public static void Build(){
        if(!System.IO.File.Exists(Scene))Create();
        ValidateLivingCity();
        var output=Environment.GetEnvironmentVariable("CHENNAI_BUILD_PATH")??"Builds/ChennaiMetro/Chennai.exe";
        var report=BuildPipeline.BuildPlayer(new[]{Scene},output,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("CHENNAI BUILD OK");
    }
    public static void RegenerateAndBuild(){Create();Build();}
}
