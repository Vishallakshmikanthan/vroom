using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [System.Serializable] sealed class SignalMap {public SignalArm[] arms;}
    [System.Serializable] sealed class SignalArm {
        public float x,z,yaw,width,cross,phase,walk;
        public bool one,two,secondary;
        public string source;
        [System.NonSerialized] public Vector3 d,r,centre,pole,head;
        [System.NonSerialized] public int visual=-1;
        [System.NonSerialized] public bool crossing;
        public float Line=>cross+2.38f;
        public Vector3 Stop=>centre+d*2.38f;
        public float Cycle=>VehicleTime+walk+1.6f;
        public float VehicleTime=>two?46:24;
        public float TimeInCycle(float now)=>Repeat(now+phase,Cycle);
        public float WalkLeft(float now){
            float time=TimeInCycle(now)-VehicleTime;
            return time<0?0:Max(0,walk-time);
        }
        public Aspect Light(float now){
            float t=TimeInCycle(now)-(secondary?22:0);
            return t<0||t>=20?Aspect.Red:t>=17?Aspect.Amber:Aspect.Green;
        }
    }
    enum Aspect {Red,Amber,Green}
    readonly Dictionary<Vector2Int,List<SignalArm>> signalTiles=new(),signalNodes=new();
    readonly List<SignalArm> nearbySignals=new(),crossings=new();
    float signalClock;
    bool signalsChanged;
    Vector3 signalOrigin=Vector3.positiveInfinity;
    Mesh signalMesh;
    AudioSource trafficHorn;

    void ReadSignals(){
        var data=JsonUtility.FromJson<SignalMap>(File.ReadAllText(FileAt("Signals.json")));
        foreach(var s in data.arms){
            s.d=Forward(s.yaw);s.r=Vector3.Cross(U,s.d);
            var p=V(s.x,s.z);s.centre=p+s.d*s.cross;
            var key=Key(p);var node=NodeKey(p);
            if(!signalTiles.TryGetValue(key,out var batch))signalTiles[key]=batch=new();
            if(!signalNodes.TryGetValue(node,out var list))signalNodes[node]=list=new();
            s.crossing=true;
            // Both directions share the zebra at a mid-block pedestrian signal.
            if(s.cross==0)foreach(var other in list)if(other.cross==0)s.crossing=false;
            batch.Add(s);list.Add(s);
        }
        var go=new GameObject("Chennai signal lamps");
        go.transform.SetParent(transform,false);
        signalMesh=new Mesh{name="Traffic and pedestrian lights",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        signalMesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh=signalMesh;
        var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=cityMaterial;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        trafficHorn=new GameObject("Traffic horn").AddComponent<AudioSource>();
        trafficHorn.transform.SetParent(transform,false);
        trafficHorn.spatialBlend=1;trafficHorn.minDistance=5;trafficHorn.maxDistance=48;
        trafficHorn.dopplerLevel=0;trafficHorn.playOnAwake=false;
    }
    bool SignalApproach(Vector3 p,Vector3 dir,out float line){
        line=0;
        if(!signalNodes.TryGetValue(NodeKey(p),out var arms))return false;
        foreach(var s in arms)if(Vector3.Dot(dir,s.d)>.995f){
            line=s.Line+.35f;return true;
        }
        return false;
    }
    // Static equipment goes into the existing streamed tile mesh. Only the
    // active lenses are redrawn when a phase changes or the observer moves.
    void DrawSignals(Vector2Int key){
        if(!signalTiles.TryGetValue(key,out var arms))return;
        signalsChanged=true;
        foreach(var s in arms){
            var d=s.d;var r=s.r;
            float half=s.width*.5f;
            if(s.crossing){
                int count=Max(3,FloorToInt((s.width-.4f)/.78f));
                for(int j=0;j<count;j++){
                    var c=s.centre+r*((j-(count-1)*.5f)*.78f)+U*.034f;
                    Strip(c-d*1.34f,c+d*1.34f,r*.208f,roadPaint);
                }
            }
            var line=s.Stop+U*.036f;
            Strip(line+r*(s.one?-half+.22f:.06f),line+r*(half-.22f),d*.16f,roadPaint);
            // First try the left kerb of incoming traffic, then the opposite
            // side. Always test the adjacent road cells at divided junctions.
            s.pole=default;
            for(int k=0;k<10;k++){
                var site=s.centre+r*((k%2==0?1:-1)*(half+.49f))+d*(1.58f+k/2*.88f);
                if(BlockedWalk(site,site,.24f)||Physics.CheckSphere(site+U,.27f))continue;
                s.pole=site;break;
            }
            if(s.pole==default)continue;
            s.head=s.pole+r*(half*(s.one?.21f:.55f)-Vector3.Dot(s.pole-s.centre,r))+U*5.64f;
            var frame=C(0x24292a);var enamel=C(0xeab543);
            Box(s.pole-U*.13f,r*.18f,d*.18f,.34f,cement);
            Box(s.pole,r*.084f,d*.082f,6.37f,enamel);
            for(int k=0;k<4;k++)Box(s.pole+U*(.24f+.35f*k),r*.087f,d*.086f,.176f,frame);
            var arm=s.head-s.pole-U*5.64f;
            Box(s.pole+arm*.5f+U*6.27f,arm*.5f,d*.067f,.119f,enamel);
            Box(s.head+U*.45f,r*.054f,d*.064f,.42f,frame);
            var back=s.head-U*.676f;
            Box(back,r*.268f,d*.108f,1.352f,frame);
            for(int side=-1;side<=1;side+=2)
                Box(back+r*(side*.244f)+d*.111f,r*.014f,d*.01f,1.352f,cement);
            for(int j=-1;j<=1;j++){
                var centre=s.head+U*(j*.412f);
                Lens(centre+d*.115f,r,U,.171f,C(0x0a1215));
                // Half-round sun hood above each recessed lamp.
                for(int k=0;k<8;k++){
                    Vector3 Rim(int i)=>centre+(r*Cos(i*PI/8)+U*Sin(i*PI/8))*.182f;
                    var a=Rim(k);var b=Rim(k+1);
                    Quad(a+d*.109f,b+d*.109f,b+d*.306f,a+d*.306f,frame);
                }
            }
            Box(s.pole+U*1.81f,d*.235f,r*.139f,.67f,frame);
        }
    }
    void Lens(Vector3 centre,Vector3 axis,Vector3 vertical,float radius,Color32 tint){
        int start=pos.Count;
        Vertex(centre,tint);
        for(int k=0;k<=16;k++){
            Vertex(centre+(axis*Cos(k*PI/8)+vertical*Sin(k*PI/8))*radius,tint);
            if(k>0)Tri(start,start+k,start+k+1);
        }
    }
    void PaintLights(SignalArm s){
        if(s.pole==default)return;
        int lamp=s.visual%3;
        var tint=C(lamp==0?0xf32c18:lamp==1?0xffab12:0x13eb74,4);
        var spot=s.head+U*((1-lamp)*.412f)+s.d*.123f;
        Lens(spot,s.r,U,.153f,tint);
        Lens(spot+s.d*.006f,s.r,U,.097f,C(lamp==0?0xff5031:lamp==1?0xffcc42:0x46fa9c,4));
        bool walk=s.visual>=3;
        var bulb=C(walk?0x29fa8a:0xf63e23,4);
        var normal=Vector3.Dot(s.pole-s.centre,s.r)>0?-s.r:s.r;
        var axis=Vector3.Cross(U,normal);
        var c=s.pole+normal*.148f+U*2.14f;
        Lens(c+U*.189f,axis,U,.052f,bulb);
        void Stroke(float x,float y,float u,float v){
            var a=c+axis*x+U*y;var b=c+axis*u+U*v;
            Strip(a,b,Vector3.Cross(normal,(b-a).normalized)*.024f,bulb);
        }
        Stroke(0,.114f,0,-.04f);
        for(int sign=-1;sign<=1;sign+=2){
            Stroke(0,.091f,sign*(walk?.13f:.08f),walk?sign*.038f:-.046f);
            Stroke(0,-.033f,sign*(walk?.115f:.04f),-.208f);
        }
    }

    void StepSignals(float dt){
        signalClock+=dt;trafficHornCooldown-=dt;
        bool dirty=signalsChanged||(signalOrigin-player).sqrMagnitude>24*24;
        if(dirty){
            signalOrigin=player;signalsChanged=false;
            nearbySignals.Clear();crossings.Clear();
            var centre=Key(player);
            for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
                if(!signalTiles.TryGetValue(centre+new Vector2Int(x,z),out var arms))continue;
                foreach(var s in arms){
                    if((s.centre-player).sqrMagnitude>319*319)continue;
                    nearbySignals.Add(s);
                    if(s.crossing&&(s.centre-player).sqrMagnitude<134*134)crossings.Add(s);
                }
            }
            crossings.Sort((a,b)=>(a.centre-player).sqrMagnitude.CompareTo((b.centre-player).sqrMagnitude));
        }
        foreach(var s in nearbySignals){
            float left=s.WalkLeft(signalClock);
            int code=(int)s.Light(signalClock)+(left>3||left>0&&Repeat(left,.7f)>.35f?3:0);
            if(code==s.visual)continue;
            s.visual=code;dirty=true;
        }
        if(!dirty)return;
        BeginBatch();
        foreach(var s in nearbySignals)PaintLights(s);
        signalMesh.Clear();
        if(pos.Count==0)return;
        signalMesh.SetVertices(pos);signalMesh.SetColors(colors);signalMesh.SetTriangles(tris,0);
        signalMesh.RecalculateNormals();
    }

    // Keep the front bumper behind the painted stop bar. Only stop on amber
    // if the vehicle can still decelerate without an emergency stop.
    float SignalGap(Vector3 p,Vector3 direction,float nose,float speed){
        float best=float.PositiveInfinity;
        foreach(var s in nearbySignals){
            var delta=p-s.Stop;
            if(s.pole==default||delta.sqrMagnitude>56*56||Abs(delta.y)>1.3f||Vector3.Dot(direction,s.d)>-.83f)continue;
            float gap=Vector3.Dot(delta,s.d)-nose;
            if(gap<-.35f||gap>=best||Abs(Vector3.Dot(delta,s.r))>s.width*.5f+.12f)continue;
            var lamp=s.Light(signalClock);
            if(lamp==Aspect.Green||lamp==Aspect.Amber&&gap<speed*speed/9+.25f)continue;
            best=Max(0,gap-.52f);
        }
        return best;
    }
    static float ApproachSpeed(float gap,float decel,float dt){
        if(float.IsPositiveInfinity(gap))return float.PositiveInfinity;
        return Min(gap/Max(.001f,dt),Sqrt(2*decel*gap));
    }
    void ApplyBusSignal(Fleet b,ref float goal,float dt){
        if((b.body.position-player).sqrMagnitude>200*200)return;
        var dir=b.body.forward;
        float distance=SignalGap(b.body.position,dir,Dimensions(b).y,b.running);
        goal=Min(goal,ApproachSpeed(distance,3.3f,dt));
        if(dt>0)b.running=Min(b.running,distance/dt);
        for(int i=0;i<crowd.Count;i++){
            var person=crowd[i];
            if(!person.root.gameObject.activeSelf||WaitingToCross(i))continue;
            var rel=person.root.position-b.body.position;
            float gap=Vector3.Dot(rel,dir);
            if(gap<=0||gap>26||rel.sqrMagnitude-gap*gap>3.85f)continue;
            goal=Min(goal,ApproachSpeed(Max(0,gap-6.6f),4,dt));
        }
    }

    sealed class CrossingTrip {public SignalArm arm;public bool walking;public float after;}
    readonly CrossingTrip[] commuters=new CrossingTrip[12];
    bool WaitingToCross(int i)=>i<commuters.Length&&commuters[i]?.arm!=null&&!commuters[i].walking;
    bool CrossAtSignal(int i,float dt){
        if(i>=commuters.Length)return false;
        var st=people[i];var person=crowd[i];
        var trip=commuters[i]??=new CrossingTrip();
        var arm=trip.arm;
        if(arm!=null&&(!st.ready||(arm.centre-player).sqrMagnitude>164*164)){
            trip.arm=arm=null;st.ready=false;
        }
        if(arm==null){
            // Keep each pedestrian on one crossing while nearby arms reorder.
            foreach(var candidate in crossings){
                if(candidate.pole==default)continue;
                bool occupied=false;
                for(int other=i%2;other<commuters.Length;other+=2)
                    if(other!=i&&commuters[other]?.arm==candidate){occupied=true;break;}
                if(!occupied){arm=candidate;break;}
            }
            if(arm==null)return false;
            int sign=i%2==0?1:-1;
            var centre=arm.centre+arm.d*(sign*.48f);
            var edge=arm.r*(sign*(arm.width*.5f+.39f));
            if(Physics.CheckCapsule(centre+edge+U,centre-edge+U,.24f))return false;
            st.a=st.pos=centre+edge;st.b=centre-edge;
            if(AtSea(st.a)||AtSea(st.b)){st.ready=false;return false;}
            st.ready=true;st.kick=default;st.fear=person.downTime=0;
            trip.arm=arm;trip.walking=false;trip.after=signalClock;
        }
        float speed=1.43f+.074f*(i%5);
        var across=st.b-st.pos;
        if(!trip.walking&&signalClock>=trip.after&&arm.WalkLeft(signalClock)>across.magnitude/speed+.3f){
            // Allow any committed vehicle to finish before stepping out.
            bool clear=true;
            bool Occupied(Vector3 p,float nose){
                var q=p-arm.centre;
                float distance=Vector3.Dot(q,arm.d);
                return Abs(q.y)<1.7f&&Abs(distance)<nose+1.65f&&Abs(Vector3.Dot(q,arm.r))<arm.width*.5f+.4f;
            }
            if(Occupied(car.position,driveBox.y))clear=false;
            foreach(var v in traffic)if(v.active&&Occupied(v.body.position,Dimensions(v).y)){clear=false;break;}
            foreach(var v in closeBuses)if(Occupied(v.body.position,Dimensions(v).y)){clear=false;break;}
            trip.walking=clear;
        }
        person.downTime=Max(0,person.downTime-dt);
        if(!trip.walking||person.downTime>0)speed=0;
        if(speed>0){
            st.pos=Vector3.MoveTowards(st.pos,st.b,speed*dt);
            if((st.pos-st.b).sqrMagnitude<.0025f){
                (st.a,st.b)=(st.b,st.a);
                trip.walking=false;trip.after=signalClock+arm.WalkLeft(signalClock)+2;
            }
        }
        person.Pose(st.pos-U*.05f,Atan2(across.x,across.z)*Rad2Deg,speed,dt);
        return true;
    }
}
