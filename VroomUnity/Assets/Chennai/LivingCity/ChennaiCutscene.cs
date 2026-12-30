using System;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    sealed class SceneBeat {
        public readonly string speaker,tamil,english;
        public readonly Vector3 focusOffset;
        public SceneBeat(string speaker,string tamil,string english,Vector3 focusOffset=default){
            this.speaker=speaker;this.tamil=tamil;this.english=english;this.focusOffset=focusOffset;
        }
    }

    SceneBeat[] activeScene;
    int sceneIndex;
    Action sceneOnComplete;
    Vector3 sceneFocus;
    bool sceneCameraActive;
    bool cutsceneSkippedLast;
    float sceneBeatAge;

    bool InCutscene=>activeScene!=null;

    // Short, skippable in-engine scene. Skipping executes the exact same onComplete transition
    // and returns camera/player control so a skipped scene can never strand a mission.
    void StartScene(Vector3 focusWorld,SceneBeat[] beats,Action onComplete){
        if(beats==null||beats.Length==0){onComplete?.Invoke();return;}
        if(story!=null&&!room)StageSpeaker(focusWorld,beats[0].speaker);
        activeScene=beats;
        sceneIndex=0;
        sceneOnComplete=onComplete;
        sceneFocus=focusWorld;
        sceneCameraActive=focusWorld!=default&&!room;
        cutsceneSkippedLast=false;
        sceneBeatAge=0;
        hidden=false;
        sheet=Sheet.None;
        SpeakBeat();
        if(sceneCameraActive)FrameSceneCamera();
    }

    void FrameSceneCamera(){
        if(!InCutscene||!sceneCameraActive||room)return;
        var beat=activeScene[Clamp(sceneIndex,0,activeScene.Length-1)];
        var focus=sceneFocus;
        if(Enum.TryParse<ResidentId>(beat.speaker,out var id)){
            var root=ResidentActor(id).root;
            if(root.gameObject.activeSelf&&(root.position-sceneFocus).sqrMagnitude<16)focus=root.position;
        }
        var targetPoint=focus+beat.focusOffset+U*1.38f;
        var dir=Flat(player-sceneFocus);
        if(dir.sqrMagnitude<.04f)dir=Forward(yaw);
        dir=dir.normalized;
        float angle=sceneIndex%2==0?24f:-24f;
        var side=Quaternion.Euler(0,angle,0)*dir;
        float push=SmoothStep(0,1,sceneBeatAge/6);
        var desired=targetPoint+side*(3.2f-.42f*push)+U*.27f;
        if(Physics.Linecast(targetPoint,desired,out var hit))
            desired=Vector3.MoveTowards(hit.point,targetPoint,.4f);
        cam.transform.SetPositionAndRotation(desired,Quaternion.LookRotation(targetPoint-desired));
    }

    void AdvanceSceneBeat(){
        if(!InCutscene)return;
        sceneIndex++;
        sceneBeatAge=0;
        if(sceneIndex>=activeScene.Length)FinishScene(false);
        else {SpeakBeat();if(sceneCameraActive)FrameSceneCamera();}
    }

    void SkipScene(){
        if(!InCutscene)return;
        FinishScene(true);
    }

    void FinishScene(bool skipped){
        StopLine();
        var callback=sceneOnComplete;
        activeScene=null;
        sceneOnComplete=null;
        sceneIndex=0;
        sceneCameraActive=false;
        cutsceneSkippedLast=skipped;
        if(room)IndoorView();else CameraPose();
        callback?.Invoke();
        SpeakChoice();
    }

    bool CutsceneInput(Keyboard kb,float dt){
        if(!InCutscene)return false;
        sceneBeatAge+=dt;
        if(sceneCameraActive)FrameSceneCamera();
        if(kb.uKey.wasPressedThisFrame){story.english=!story.english;SaveStory();}
        if(kb.spaceKey.wasPressedThisFrame||kb.escapeKey.wasPressedThisFrame){
            SkipScene();return true;
        }
        if(kb.enterKey.wasPressedThisFrame||kb.numpadEnterKey.wasPressedThisFrame||kb.eKey.wasPressedThisFrame){
            AdvanceSceneBeat();return true;
        }
        if(!Speaking&&sceneBeatAge>.35f)AdvanceSceneBeat();
        return true;
    }

    void DrawCutsceneHUD(float w,float h){
        if(!InCutscene)return;
        var beat=activeScene[Clamp(sceneIndex,0,activeScene.Length-1)];
        Panel(new Rect(0,0,w,37),dark);
        Text(24,6,420,15,beat.speaker,mint,true);
        Text(w-370,6,360,14,"Enter  Next     Space  Skip     U  Subtitles",paper);
        if(ShowCaption)
            CaptionBar(w,h,beat.speaker,story.english?beat.english:beat.tamil,106);
    }
}
