using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    Drive.Walker avatar;
    readonly HashSet<Transform> owned=new();
    readonly List<Transform> parked=new();
    Transform candidate;
    float hold,walkYaw,pace,noticeUntil;
    string notice="",hint="";
    void Notify(string value){notice=value;noticeUntil=Time.time+4;}
    void PrepareDriver(){
        owned.Add(car);avatar=new Drive.Walker(Instantiate(walker),"277982");
        avatar.root.gameObject.SetActive(false);
    }
    void PopulateParking(){
        // Keep the player's vehicles in the world, replace local parked NPCs on travel.
        for(int i=parked.Count-1;i>=0;i--){
            var t=parked[i];if(owned.Contains(t))continue;
            parked.RemoveAt(i);Destroy(t.gameObject);
        }
        Vector3 along=Forward(yaw),right=Vector3.Cross(U,along);
        for(int j=0;j<12;j++){
            float spacing=7.8f+.58f*(LotSeed(player)%8);
            float offset=(j/2+1)*(j%2==0?spacing:-spacing);
            var p=player+along*offset+right*(j%2==0?3.92f:-3.92f);
            if(p.y>1||OnPromenade(p)||Physics.CheckBox(p+U, V(1.1f,2.56f,.95f),Quaternion.Euler(0,yaw,0))||AtSea(p))continue;
            if(Vector3.Distance(p,spots[0].Pin)<32&&j%2!=0)continue;
            if(parked.Exists(t=>(t.position-p).sqrMagnitude<35))continue;
            var body=Instantiate(sedan);body.SetPositionAndRotation(p+U*.035f,Quaternion.Euler(0,yaw,0));
            body.gameObject.SetActive(true);
            var paint=new MaterialPropertyBlock();
            paint.SetColor("_Paint",C(carColours[LotSeed(p)%carColours.Length]));
            paint.SetVector("_CarState",new Vector4(0,0,0,2));
            body.GetComponent<Renderer>().SetPropertyBlock(paint);
            parked.Add(body);
            if(parked.FindAll(t=>!owned.Contains(t)).Count>=2)break;
        }
    }
    static bool Touches(Transform body,Vector3 p,float margin){
        var local=body.InverseTransformPoint(p);
        return Abs(local.x)<.94f+margin && Abs(local.z)<2.08f+margin;
    }
    bool ExitCar(){
        if(PlayerMotion.sqrMagnitude>1.21f){Notify("Stop before getting out");return false;}
        foreach(float s in new[]{1.68f,-1.68f,2.14f,-2.14f}){
            Vector3 next=car.position+car.right*s;next.y=player.y;
            if(Physics.CheckCapsule(next+U*.38f,next+U*1.48f,.35f)||
                Physics.Linecast(car.position+U,next+U)||AtSea(next)||Depth(next)>.54f||parked.Exists(t=>Touches(t,next,.35f)))continue;
            ResetDynamics();player=next;mode=Mode.Walk;walkYaw=yaw=car.eulerAngles.y;pitch=12;pace=velocity=0;
            hint="";hold=0;candidate=null;SetCursor();CameraPose();return true;
        }
        Notify("Both doors blocked");return false;
    }
    Transform ClosestDoor(){
        Transform best=null;float range=2.23f;
        void Consider(Transform t){
            Vector3 d=t.InverseTransformPoint(player);
            float gap=Abs(Abs(d.x)-1f)+Abs(d.z-.18f)*.72f;
            if(Abs(d.z)>1.78f||Abs(d.x)>2.75f||gap>range||Physics.Linecast(player+U,t.position+U))return;
            range=gap;best=t;
        }
        Consider(car);
        foreach(var t in parked)Consider(t);
        foreach(var npc in traffic)if(npc.body.gameObject.activeSelf && npc.running<1.3f && npc.body.childCount>=4)Consider(npc.body);
        return best;
    }
    void Interact(Transform t,bool pressed,bool held,float dt){
        if(t!=candidate||!held)hold=0;
        candidate=t;hint="";
        if(!t)return;
        bool familiar=owned.Contains(t);
        if(!familiar){
            hint="Hold F   /   Steal sedan"+(held?"    "+RoundToInt(hold*100/1.4f)+"%":"");
            if(held)hold+=dt;
            if(hold<1.4f)return;
        }else{
            hint="F   /   Enter vehicle";
            if(!pressed)return;
        }
        if(t!=car){
            var vehicle=traffic.Find(v=>v.body==t);
            if(vehicle!=null){
                vehicle.body=NewVehicle("Sedan");vehicle.active=false;
            }
            parked.Remove(t);parked.Add(car);
            foreach(var child in car.GetComponentsInChildren<Transform>())child.gameObject.layer=0;
            LeaveLights(car);car=t;owned.Add(t);
            submersion=0;
            player=t.position-U*.035f;
            ResetWater();
            foreach(var child in car.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
        }
        candidate=null;hold=0;hint="";
        if(!familiar)Notify("Stolen vehicle   /   Previous car left behind");
        ReturnCar();CameraPose();
        if(!familiar)TheftReport();
    }
    void VehicleInput(Keyboard kb,float dt){
        bool pressed=Tap(Door)||kb?.fKey.wasPressedThisFrame==true;
        if(mode==Mode.Walk)Interact(ClosestDoor(),pressed,Down(Door)||kb?.fKey.isPressed==true,dt);
        else if(pressed){
            if(mode==Mode.Fly)ReturnCar();else ExitCar();
        }
    }
    void WalkingView(){
        if(walkFirst){
            avatar.root.gameObject.SetActive(false);
            cam.transform.SetPositionAndRotation(player+U*1.61f,Quaternion.Euler(pitch,yaw,0));
            return;
        }
        avatar.Pose(player-U*.015f,walkYaw,pace,Time.deltaTime);
        var pivot=player+U*1.43f;
        var orbitRotation=Quaternion.Euler(Clamp(pitch,-21,57),yaw,0);
        Vector3 offset=orbitRotation*V(.48f,-4.15f,.18f);
        if(Physics.SphereCast(pivot,.22f,offset.normalized,out var hit,offset.magnitude))
            offset=offset.normalized*Max(.46f,hit.distance-.13f);
        var eye=pivot+offset;eye.y=Max(.48f,eye.y);
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(pivot+orbitRotation*N*3-eye));
    }
    void DriverHUD(float w,float h){
        string message=hint.Length>0 && mode==Mode.Walk?hint:Time.time<noticeUntil?notice:"";
        if(mode==Mode.Walk && NearbyEntrance(out var entry))message="E   /   Enter "+entry.title;
        if(story!=null && mode==Mode.Walk && FocusPrompt() is string prompt)message=prompt;
        if(message.Length==0)return;
        var rect=new Rect(w*.5f-187,h-141,374,42);
        Panel(rect,dark);Text(rect.x+14,rect.y+6,348,18,message,paper);
        if(hold>0)Panel(new Rect(rect.x,rect.yMax-4,rect.width*Clamp01(hold/1.4f),4),mint);
    }
}
