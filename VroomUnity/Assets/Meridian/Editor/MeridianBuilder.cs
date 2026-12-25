using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.Build;

public static class MeridianBuilder {
    [Serializable] class Blocks {public Footprint[] boxes=Array.Empty<Footprint>();}
    [Serializable] class Footprint {public float x=0,z=0,w=0,d=0,h=0;}
    static void Bind(Material m){
        foreach(var name in new[]{"Asphalt","AsphaltSurface","Stone","StoneSurface","Meadow","Paving","PavingSurface","Ridge","Fir","Broadleaf","Daylight"}){
            if(!m.HasProperty("_"+name))continue;
            var path="Assets/Meridian/Surfaces/"+name+((name=="Fir"||name=="Broadleaf")?".png":name=="Daylight"?".hdr":".jpg");
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            bool linear=name.EndsWith("Surface")||name=="Daylight";
            if(importer.sRGBTexture==linear||importer.anisoLevel<4||(name=="Fir"||name=="Broadleaf")&&!importer.alphaIsTransparency){
                importer.sRGBTexture=!linear;importer.anisoLevel=6;
                if((name=="Fir"||name=="Broadleaf")){importer.alphaIsTransparency=true;importer.mipMapsPreserveCoverage=true;importer.alphaTestReferenceValue=.38f;}
                importer.SaveAndReimport();
            }
            m.SetTexture("_"+name,AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        EditorUtility.SetDirty(m);
    }
    const string Scene="Assets/Scenes/PortMeridian.unity";
    const string Folder="Assets/Meridian/Baked/";
    static T Save<T>(T value,string name) where T:UnityEngine.Object {
        string path=Folder+name;
        var original=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!original){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,original);EditorUtility.SetDirty(original);
        UnityEngine.Object.DestroyImmediate(value);
        return original;
    }
    [MenuItem("Vroom/Import Port Meridian")]
    public static void Create(){
        if(EditorSceneManager.GetActiveScene().isDirty)throw new Exception("Save the open scene before importing");
        if(!AssetDatabase.IsValidFolder("Assets/Meridian/Baked"))AssetDatabase.CreateFolder("Assets/Meridian","Baked");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var city=new GameObject("Port Meridian").transform;
        var joints=new Dictionary<string,Transform>();
        var map=new Dictionary<string,Transform>();
        var cars=new Dictionary<string,Transform>();
        var mat=Save(new Material(Shader.Find("Vroom/Harbour")){name="Meridian"},"City.mat");
        Bind(mat);
        var paint=new Material(mat);paint.SetColor("_Paint",new Color(.84f,.037f,.028f));paint.name="Rosso";
        paint=Save(paint,"Rosso.mat");
        using var r=new BinaryReader(new GZipStream(File.OpenRead("SourceArt/Meridian.bin.gz"),CompressionMode.Decompress));
        string Str()=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        Vector3 Vec()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        int count=r.ReadInt32();
        AssetDatabase.StartAssetEditing();
        try{
            for(int a=0;a<count;a++){
                string group=Str(),name=Str();
                var pos=Vec();
                int n=r.ReadInt32();
                var p=new Vector3[n];var normal=new Vector3[n];var colours=new Color32[n];
                for(int i=0;i<n;i++)p[i]=Vec();
                for(int i=0;i<n;i++)normal[i]=Vec();
                for(int i=0;i<n;i++)colours[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                var indices=new int[r.ReadInt32()];
                Buffer.BlockCopy(r.ReadBytes(indices.Length*4),0,indices,0,indices.Length*4);
                if(name=="Sierra")continue;
                var mesh=new Mesh{name=name,indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=p;mesh.normals=normal;mesh.colors32=colours;mesh.triangles=indices;
                var t=new GameObject(name).transform;t.position=pos;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=Save(mesh,a.ToString("D3")+".asset");
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=name=="ApexGT"?paint:mat;
                if(name.StartsWith("Actor_")){joints.Add(name.Substring(6),t);continue;}
                if(name.StartsWith("Sable")||name=="ApexGT"||name=="Interceptor"||name.StartsWith("Unit")||name.StartsWith("Front")||name.StartsWith("Rear")){
                    cars.Add(name,t);continue;
                }
                if(!map.TryGetValue(group,out var layer)){
                    layer=new GameObject(group).transform;layer.parent=city;map[group]=layer;
                }
                t.parent=layer;
            }
        }finally{AssetDatabase.StopAssetEditing();}
        foreach(var s in new[]{"FrontL","FrontR","RearL","RearR"}){
            cars["Sable"+s].parent=cars["Sable"];cars[s].parent=cars["ApexGT"];cars["Unit"+s].parent=cars["Interceptor"];
        }
        var rig=new GameObject("Rider").transform;
        rig.position=new Vector3(28,-.04f,-15.4f);
        void Attach(string n,string parent)=>joints[n].parent=parent==null?rig:joints[parent];
        Attach("Hips",null);Attach("Jacket","Hips");Attach("Head","Jacket");
        foreach(var side in new[]{"L","R"}){
            Attach("Arm"+side,"Jacket");Attach("Elbow"+side,"Arm"+side);
            Attach("Thigh"+side,"Hips");Attach("Shin"+side,"Thigh"+side);Attach("Shoe"+side,"Shin"+side);
        }
        rig.gameObject.SetActive(false);
        var solid=new GameObject("Buildings and obstructions");solid.transform.parent=city;
        foreach(var district in new[]{"Obstacles","Sunpier"}){
        var footprints=JsonUtility.FromJson<Blocks>(File.ReadAllText("SourceArt/"+district+".json"));
        foreach(var box in footprints.boxes){
            var c=solid.AddComponent<BoxCollider>();
            c.size=new Vector3(box.w,box.h,box.d);
            c.center=new Vector3(box.x,box.h*.5f,box.z);
        }
        }
        var go=new GameObject("Vroom");
        var drive=go.AddComponent<Drive>();
        drive.rider=rig;drive.city=city;drive.gt=cars["ApexGT"];drive.unit=cars["Interceptor"];drive.road=mat;
        drive.sable=cars["Sable"];
        drive.sable.gameObject.SetActive(false);
        drive.unit.gameObject.SetActive(false);
        var cam=new GameObject("Chase").AddComponent<Camera>();cam.tag="MainCamera";drive.cam=cam;
        cam.transform.position=new Vector3(2.44f,2.62f,-197.4f);cam.transform.rotation=Quaternion.Euler(9,0,0);
        cam.gameObject.AddComponent<AudioListener>();cam.fieldOfView=57;cam.nearClipPlane=.12f;cam.farClipPlane=1100;
        var settings=cam.GetUniversalAdditionalCameraData();settings.renderPostProcessing=true;settings.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        var sun=new GameObject("Afternoon").AddComponent<Light>();sun.type=LightType.Directional;
        sun.color=new Color(1,.857f,.715f);sun.intensity=2.48f;
        sun.transform.rotation=Quaternion.Euler(24,128,0);sun.shadows=LightShadows.Soft;sun.shadowBias=.29f;sun.shadowNormalBias=.29f;
        RenderSettings.sun=sun;
        var sky=new Material(Shader.Find("Vroom/Coastal Sky"));
        Bind(sky);
        RenderSettings.skybox=Save(sky,"Afternoon.mat");
        var vol=go.AddComponent<Volume>();vol.isGlobal=true;
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Folder+"Look.asset");
        if(!profile){
            profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,Folder+"Look.asset");
            var bloom=profile.Add<Bloom>();bloom.intensity.Override(.28f);bloom.threshold.Override(1.08f);bloom.scatter.Override(.58f);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var grade=profile.Add<ColorAdjustments>();grade.contrast.Override(6);grade.saturation.Override(4);
            profile.Add<Vignette>().intensity.Override(.21f);
            foreach(var item in profile.components)AssetDatabase.AddObjectToAsset(item,profile);
            EditorUtility.SetDirty(profile);
        }
        profile.TryGet<ColorAdjustments>(out var finalGrade);
        finalGrade.contrast.Override(13);finalGrade.saturation.Override(-3);finalGrade.postExposure.Override(.14f);
        EditorUtility.SetDirty(finalGrade);
        vol.sharedProfile=profile;
        PlayerSettings.productName="Vroom";PlayerSettings.companyName="Vroom";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        EditorSceneManager.SaveScene(scene,Scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
        if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,35,150),Quaternion.Euler(27,-31,0),500);
        Debug.Log("VROOM IMPORT OK "+count+" source meshes");
    }
    [MenuItem("Vroom/Build Windows")]
    public static void Build(){
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Windows/Vroom.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("VROOM BUILD "+report.summary.result+" "+report.summary.totalErrors+" errors");
    }
}
