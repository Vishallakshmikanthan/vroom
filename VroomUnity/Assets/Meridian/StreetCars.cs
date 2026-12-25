using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    struct Parked {
        public Transform body;
        public double east,north;
        public float yaw;
    }
    readonly List<Parked> parking=new();
    readonly double[] roadTime=new double[12];
    readonly float[] driverSpeed=new float[12];
    readonly float[] stopped=new float[12];
    Transform candidate;
    int candidateSlot=-1;
    float keyTimer;
    string status;
    void Say(string s,float seconds=3.25f){status=s;keyTimer=seconds;}
    static void CarLayer(Transform body,int layer){
        body.gameObject.layer=layer;
        foreach(Transform child in body)child.gameObject.layer=layer;
    }
    static void Paint(Transform body,Color tint)=>body.GetComponent<Renderer>().material.SetColor("_Paint",tint);
    Transform CopyCar(Transform model,Color tint){
        var t=Instantiate(model);t.name=model.name;t.gameObject.SetActive(true);Paint(t,tint);
        return t;
    }
    void StartParking(){
        // The three garage prototypes are kept separate from the actual cars on the street.
        foreach(var body in new[]{gt,sable,unit})body.gameObject.SetActive(false);
        car=CopyCar(gt,gt.GetComponent<Renderer>().sharedMaterial.GetColor("_Paint"));
        void Add(Transform model,double east,double north,float yaw,string color){
            ColorUtility.TryParseHtmlString("#"+color,out var tint);
            var t=CopyCar(model,tint);CarLayer(t,0);
            parking.Add(new Parked{body=t,east=east,north=north,yaw=yaw});
        }
        Add(sable,33,-14.1,90,"237390");
        Add(gt,52,-14.1,90,"DF9C28");
        Add(sable,98,-14.1,270,"9B313D");
        Add(unit,-42,-17,270,"24384A");
        for(int j=0;j<5;j++)for(int i=-2;i<3;i++){
            int id=i+2+j*5;
            Add(id%4==0?gt:sable,i*100+(id%2==0?8.96:-8.96),50+j*100+(id%3-1)*19,id%2==0?0:180,jackets[id%jackets.Length]);
        }
        for(int i=0;i<12;i++)driverSpeed[i]=1;
    }
    void GarageNext(){
        Transform choice=car.name=="ApexGT"?sable:car.name=="Sable"?unit:gt;
        Destroy(car.gameObject);
        car=CopyCar(choice,choice.GetComponent<Renderer>().sharedMaterial.GetColor("_Paint"));
        Say(choice==unit?"INTERCEPTOR":choice==gt?"APEX GT":"SABLE");
    }
    void ParkedCars(){
        foreach(var entry in parking){
            bool visible=free&&Math.Abs(entry.east-x)<480&&Math.Abs(entry.north-z)<480;
            entry.body.gameObject.SetActive(visible);
            if(visible)entry.body.SetPositionAndRotation(land.Local(entry.east,Ground(entry.east,entry.north)+.032f,entry.north),Quaternion.Euler(0,entry.yaw,0));
        }
    }
    bool TouchesCar(double a,double b){
        if(!free)return false;
        foreach(var entry in parking){
            if(Math.Abs(entry.east-a)>5||Math.Abs(entry.north-b)>5)continue;
            var diff=Quaternion.Euler(0,-entry.yaw,0)*new Vector3((float)(a-entry.east),0,(float)(b-entry.north));
            if(walking){
                if(Abs(diff.x)<1.24f&&Abs(diff.z)<2.51f)return true;
            }else{
                var axis=Quaternion.Euler(0,heading-entry.yaw,0)*Vector3.forward;
                for(int q=-1;q<=1;q++){
                    var d=diff+axis*(q*1.23f);
                    if(Abs(d.x)<1.88f&&Abs(d.z)<3.02f)return true;
                }
            }
        }
        if(walking)for(int i=0;i<pack.Length;i++){
            var t=pack[i];
            Vector3 d=t.InverseTransformPoint(land.Local(a,t.position.y,b));
            if(Abs(d.x)<1.21f&&Abs(d.z)<2.47f)return true;
        }
        return false;
    }
    void FindDoor(){
        candidate=null;candidateSlot=-1;
        if(!walking||riding)return;
        var pos=land.Local(x,Ground(x,z)+.9f,z);
        float best=3.22f;
        void Consider(Transform body,int slot){
            if(!body.gameObject.activeInHierarchy)return;
            Vector3 local=body.InverseTransformPoint(pos);
            if(Abs(local.y)>2.7f||Abs(local.z)>3.35f)return;
            float range=new Vector2(Abs(local.x)-1,local.z-.12f).magnitude;
            if(range>best||Physics.Linecast(pos,body.position+Vector3.up,1,QueryTriggerInteraction.Ignore))return;
            best=range;candidate=body;candidateSlot=slot;
        }
        Consider(car,-1);
        for(int i=0;i<parking.Count;i++)Consider(parking[i].body,-2-i);
        for(int i=0;i<pack.Length;i++)Consider(pack[i],i);
    }
    void TakeWheel(){
        FindDoor();
        if(candidate==null){Say("GET CLOSER TO A CAR");return;}
        bool traffic=candidateSlot>=0;
        if(candidate!=car){
            if(traffic){
                int i=candidateSlot;
                var t=CopyCar(i%3==0?gt:sable,candidate.GetComponent<Renderer>().sharedMaterial.GetColor("_Paint"));
                CarLayer(t,0);pack[i]=t;
                // Refill this lane well behind the encounter.
                roadTime[i]-=265/(14.5f+(i%4)*2.17f);driverSpeed[i]=1;stopped[i]=0;
                if(Math.Abs(x)<20000&&Math.Abs(z)<20000){
                    var w=Person(people.Count+leaving.Count);
                    var away=candidate.right*(Vector3.Dot(candidate.right,land.Local(x,0,z)-candidate.position)>0?-1:1);
                    var pos=candidate.position+away*1.86f;
                    w.path=pos+new Vector3((float)land.ox,0,(float)land.oz);
                    var dir=away*2.8f-candidate.forward*2.1f;
                    w.delta=new(dir.x,dir.z);leaving.Add(w);
                }
            }else parking.RemoveAt(-2-candidateSlot);
            CarLayer(car,0);
            parking.Add(new Parked{body=car,east=parkX,north=parkZ,yaw=parkYaw});
            car=candidate;CarLayer(car,2);
            parkX=land.ox+car.position.x;parkZ=land.oz+car.position.z;parkYaw=car.eulerAngles.y;
            Say("VEHICLE ACQUIRED");
        }else Say("BACK BEHIND THE WHEEL",1.4f);
        CameraChange();x=parkX;z=parkZ;heading=parkYaw;walking=false;orbit=speed=steer=slide=0;
        Cursor.lockState=CursorLockMode.None;notice=0;snap=true;candidate=null;
    }
    // Brake for a person on the road, and wait briefly alongside them.
    void YieldTraffic(int i,Transform t,float dt){
        if(!free||dt<=0)return;
        Vector3 p=t.InverseTransformPoint(land.Local(x,0,z));
        float pace=14.5f+(i%4)*2.17f;
        float brakeAt=pace*.245f+(Abs(p.x)<1.35f?3.05f:.85f);
        if(p.z>brakeAt+.6f||!walking||riding)stopped[i]=0;
        if(walking&&!riding&&Abs(p.x)<4.35f&&p.z> -2.8f&&p.z<brakeAt)stopped[i]=3;
        else stopped[i]=Max(0,stopped[i]-dt);
        float target=stopped[i]>0?0:1;
        driverSpeed[i]=MoveTowards(driverSpeed[i],target,(target==0?1.98f:.6f)*dt);
        double advance=dt*driverSpeed[i];
        if(stopped[i]>0&&p.z>=0){
            float gap=Abs(p.x)<1.35f?2.86f:.52f;
            advance=Math.Min(advance,Max(0,p.z-gap)/pace);
        }
        roadTime[i]+=advance;
    }
}
