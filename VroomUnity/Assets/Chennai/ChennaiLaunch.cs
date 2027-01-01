using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.Video;

public sealed partial class Chennai {
    bool ready,skipFilm;
    string launchStatus="CHENNAI";
    VideoPlayer intro;
    static string dataPath;
    static string FileAt(string name)=>Path.Combine(dataPath,name);

    IEnumerator Start(){
        Application.runInBackground=true;
        var root=Application.streamingAssetsPath;
        dataPath=Path.Combine(root,"Chennai");
        bool diagnostic=Array.Exists(Environment.GetCommandLineArgs(),
            a=>a.StartsWith("-chennai",StringComparison.Ordinal)&&a!="-chennaiLite");
        if(!diagnostic){
            Cursor.lockState=CursorLockMode.None;
            intro=gameObject.AddComponent<VideoPlayer>();
            intro.playOnAwake=false;
            intro.renderMode=VideoRenderMode.APIOnly;
            intro.audioOutputMode=VideoAudioOutputMode.Direct;
            intro.source=VideoSource.Url;
            intro.url=root+"/Chennai.mp4";
            intro.errorReceived+=(v,message)=>{Debug.LogWarning(message);skipFilm=true;};
            intro.loopPointReached+=v=>skipFilm=true;
            intro.Play();
            float start=Time.realtimeSinceStartup;
            while(!skipFilm){
                // Avoid a stray tap cutting the opening. Keep an intentional skip for returning players.
                if(Time.realtimeSinceStartup-start>1.5f && (Keyboard.current?.escapeKey.wasPressedThisFrame==true||
                   Mouse.current?.leftButton.wasPressedThisFrame==true&&SkipHit(Mouse.current.position.ReadValue())||
                   Touchscreen.current?.primaryTouch.press.wasPressedThisFrame==true&&SkipHit(Touchscreen.current.primaryTouch.position.ReadValue())))break;
                float elapsed=Time.realtimeSinceStartup-start;
                if(elapsed>120||elapsed>9&&intro.frame<0)break;
                yield return null;
            }
            intro.Stop();Destroy(intro);intro=null;
        }
        launchStatus="LOADING CHENNAI";
        yield return null;
#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
        // APK assets and browser URLs are not seekable. Stage the indexed files
        // before the tile readers open their long-lived BinaryReaders.
        dataPath=Path.Combine(Application.temporaryCachePath,"Chennai");
        Directory.CreateDirectory(Path.Combine(dataPath,"Icons"));
        using(var index=UnityWebRequest.Get(root+"/CityFiles.txt")){
            yield return index.SendWebRequest();
            if(index.result!=UnityWebRequest.Result.Success){LaunchError(index.error);yield break;}
            var files=index.downloadHandler.text.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            int done=0;
            foreach(string line in files){
                var parts=line.Split('|');
                string name=parts[0],path=FileAt(name);
                long size=long.Parse(parts[1]);
                launchStatus="LOADING CHENNAI    "+(++done)+" / "+files.Length;
#if UNITY_ANDROID
                if(File.Exists(path)&&new FileInfo(path).Length==size&&
                    File.Exists(path+".version")&&File.ReadAllText(path+".version")==Application.buildGUID)continue;
#endif
                using var request=UnityWebRequest.Get(root+"/Chennai/"+name);
#if UNITY_ANDROID
                request.downloadHandler=new DownloadHandlerFile(path){removeFileOnAbort=true};
#endif
                yield return request.SendWebRequest();
                if(request.result!=UnityWebRequest.Result.Success){LaunchError(name+"  "+request.error);yield break;}
#if UNITY_WEBGL
                File.WriteAllBytes(path,request.downloadHandler.data);
#endif
                if(new FileInfo(path).Length!=size){LaunchError("Incomplete download  "+name);yield break;}
#if UNITY_ANDROID
                File.WriteAllText(path+".version",Application.buildGUID);
#endif
            }
        }
#endif
        launchStatus="STARTING ENGINE";
        yield return null;
        try{StartCity();ready=true;}
        catch(Exception e){LaunchError(e.Message);Debug.LogException(e);}
    }
    void LaunchError(string message){
        launchStatus="Unable to load Chennai  •  "+message;
        Debug.LogError(launchStatus);
    }
    bool SkipHit(Vector2 p)=>p.x>Screen.width-Screen.height*.26f&&p.y<Screen.height*.16f;
    void LaunchScreen(){
        var area=new Rect(0,0,Screen.width,Screen.height);
        GUI.color=new Color(.035f,.057f,.07f);GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
            fontSize=Mathf.Max(15,Screen.height/35),fontStyle=FontStyle.Bold,wordWrap=true};
        if(intro&&intro.texture){
            GUI.DrawTexture(area,intro.texture,ScaleMode.ScaleToFit);
            style.alignment=TextAnchor.LowerRight;
            area.width-=28;area.height-=24;
            GUI.Label(area,"SKIP  >",style);
        }else GUI.Label(area,launchStatus,style);
    }
}
