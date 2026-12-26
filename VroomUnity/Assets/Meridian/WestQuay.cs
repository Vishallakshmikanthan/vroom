using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    // A street dispute by the container yard. It only involves the player after
    // they intervene. The two crews ignore passers-by, taxis and sightseeing.
    readonly Walker[] crews=new Walker[2];
    readonly bool[] beaten=new bool[2];
    float quayTimer,quayTruce;
    bool intervened;
    Transform pulse;
    Text sights;
    LineRenderer tracer;
    AudioClip pulseSound;
    float flash,tapDelay;
    Walker locked;
    Patrol lockedUnit;
    bool Aiming=>player.aiming;
    bool AtQuay=>(LastPlayer-new Vector2(-235,14)).sqrMagnitude<33*33&&quayTruce<=0;
    void SetUpQuay(){
        for(int i=0;i<2;i++){
            var w=Person(91+i);
            w.path=new Vector3(-244+i*4,14.4f,13);
            w.root.name=i==0?"West Quay • Vermilion":"West Quay • Cobalt";
            var prop=new MaterialPropertyBlock();
            prop.SetColor("_Paint",i==0?new Color(.93f,.104f,.042f):new Color(.09f,.37f,.93f));
            foreach(var part in w.root.GetComponentsInChildren<MeshRenderer>(true))part.SetPropertyBlock(prop);
            crews[i]=w;people.Add(w);
        }
        pulse=LawMesh("Pulse");
        if(!pulse)return;
        pulse.gameObject.layer=2;
        sights=Instantiate(hint,hint.transform.parent);
        sights.name="Pulse sights";sights.text="+";sights.fontSize=29;
        var rt=sights.rectTransform;
        rt.pivot=rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
        rt.anchoredPosition=Vector2.zero;
        tracer=new GameObject("Pulse trail").AddComponent<LineRenderer>();
        tracer.sharedMaterial=road;tracer.positionCount=2;tracer.useWorldSpace=true;
        tracer.startWidth=.034f;tracer.endWidth=.009f;
        tracer.startColor=new Color32(255,218,135,4);tracer.endColor=new Color32(255,105,43,4);
        tracer.generateLightingData=true;
        tracer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var wave=new float[8400];var rng=new System.Random(538);
        for(int n=0;n<wave.Length;n++){
            float t=n/24000f;
            wave[n]=.65f*(float)(rng.NextDouble()*2-1)*Exp(-46*t)+.32f*Sin(2*PI*85*t)*Exp(-16*t);
        }
        pulseSound=AudioClip.Create("Quay impact",wave.Length,1,24000,false);
        pulseSound.SetData(wave,0);
    }
    void TickQuay(float dt){
        quayTruce=Max(0,quayTruce-dt);
        if(quayTruce>0)return;
        if(!AtQuay){
            intervened=false;beaten[0]=beaten[1]=false;quayTimer=0;
            return;
        }
        if(intervened)return;
        quayTimer-=dt;
        if(quayTimer<=0&&crews[0].root.gameObject.activeInHierarchy&&crews[1].root.gameObject.activeInHierarchy){
            quayTimer=9;
            heckler=crews[0];opponent=crews[1];
            for(int i=0;i<2;i++){
                var w=crews[i];w.streetPos=PedestrianPosition(w);
                w.reaction=8;w.reload=i*1.2f;
            }
        }
    }
    void QuayHit(Walker target,bool down){
        int index=target==crews[0]?0:target==crews[1]?1:-1;
        if(index<0||quayTruce>0)return;
        intervened=true;
        if(down)beaten[index]=true;
        var other=crews[1-index];
        if(!beaten[1-index]){
            other.streetPos=PedestrianPosition(other);other.angry=true;other.reaction=13;
        }
        if(beaten[0]&&beaten[1]){
            quayTruce=120;intervened=false;beaten[0]=beaten[1]=false;
            Settle(80,"WEST QUAY    /    CREWS DISPERSED");
        }else Say("WEST QUAY    /    "+(beaten[0]||beaten[1]?"1":"2")+" RIVALS LEFT",1.8f);
    }
    void Holster(){
        if(player!=null)player.aiming=false;
        if(pulse)pulse.gameObject.SetActive(false);
        if(sights)sights.enabled=false;
        if(tracer)tracer.enabled=false;
        locked=null;lockedUnit=null;
    }
    void LateUpdate(){
        if(!pulse||!Aiming)return;
        if(!walking||!free||inside>=0||riding){Holster();return;}
        if(paused){sights.enabled=false;tracer.enabled=false;return;}
        var hand=player.RightHand.TransformPoint(.008f,-.36f,.08f);
        Vector3 aim;
        if(locked!=null)aim=locked.root.position+Vector3.up*1.3f;
        else aim=cam.transform.position+cam.transform.forward*48;
        var look=Quaternion.LookRotation(aim-hand);
        pulse.SetPositionAndRotation(hand,look*Quaternion.Euler(-flash*135,0,0));
        pulse.gameObject.SetActive(rider.gameObject.activeSelf);
        sights.rectTransform.position=cam.WorldToScreenPoint(aim);
        sights.color=locked!=null?new Color(1,.35f,.2f):Color.white;
        if(flash>0)tracer.SetPosition(0,hand+look*new Vector3(0,.08f,.17f));
    }
    bool TickPulse(float dt,Keyboard k){
        if(!pulse)return false;
        flash=Max(0,flash-dt);tapDelay=Max(0,tapDelay-dt);
        tracer.enabled=flash>0;
        if(k!=null&&k.tKey.wasPressedThisFrame){
            if(Aiming)Holster();
            else player.aiming=true;
        }
        if(!Aiming)return false;
        facing=heading;sights.enabled=true;
        float best=.112f;
        locked=null;lockedUnit=null;
        void Consider(Walker person,Patrol officer=null){
            if(person.downTime>0||!person.root.gameObject.activeInHierarchy)return;
            var aim=person.root.position+Vector3.up*1.3f;
            var pt=cam.WorldToViewportPoint(aim);
            if(pt.z<.1f||pt.z>49)return;
            float score=Vector2.Distance(new Vector2((pt.x-.5f)*cam.aspect,pt.y-.5f),Vector2.zero);
            if(score>best||!ClearRay(cam.transform.position,aim)||!CanIdentify(LastPlayer,PedestrianPosition(person),47))return;
            best=score;locked=person;lockedUnit=officer;
        }
        foreach(var w in people)if(w.path.z>0)Consider(w);
        foreach(var u in patrols)if(u.active&&u.onFoot&&u.down<=0)Consider(u.officer,u);
        if(k==null||Mouse.current==null||!Mouse.current.leftButton.wasPressedThisFrame||tapDelay>0)return true;
        tapDelay=.35f;flash=.068f;
        effects.PlayOneShot(pulseSound,.48f);
        var origin=cam.transform.position;var ray=cam.transform.forward;
        Vector3 end=locked!=null?locked.root.position+Vector3.up*1.25f:
            Physics.Raycast(origin,ray,out var wall,48,1)?wall.point:origin+ray*48;
        tracer.SetPosition(1,end);tracer.enabled=true;
        ReportCrime(2,true);
        if(lockedUnit!=null){lockedUnit.down=4;pinTime=0;}
        else if(locked!=null){
            locked.streetPos=PedestrianPosition(locked);
            if(locked==heckler||locked==opponent)heckler=opponent=null;
            locked.windup=locked.punch=0;locked.angry=false;
            locked.downTime=3;locked.reaction=7;
            QuayHit(locked,true);
        }
        return true;
    }
}
