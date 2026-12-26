using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    // All police positions are absolute XZ, never floating-origin render positions.
    sealed class Patrol {
        public Transform body;
        public Walker officer;
        public Vector2 pos,foot;
        public float yaw,pace,roll,down;
        public bool active,onFoot;
        public int waypoint;
    }
    readonly Patrol[] patrols={new(),new(),new()};
    readonly Vector2[] beat={new(200,0),new(200,200),new(-200,200),new(-200,0)};
    Vector2 LastPlayer=>new((float)x,(float)z);
    Vector2 reportPoint,blockPoint,airPos;
    Transform describedCar,scout,rotor;
    AudioSource siren;
    int wantedLevel;
    bool seesSuspect,faceKnown;
    float searchLeft,callTime,pinTime,visibleTime,pursuitAge,airYaw,patrolReturn,doorWatch;
    bool Wanted=>wantedLevel>0;
    const float HoldTime=3.4f;
    string LawStatus {
        get {
            if(!Wanted)return "";
            string state=pinTime>.2f?"ARREST IN "+CeilToInt(HoldTime-pinTime)+" s":
                callTime>0?"REPORTED":seesSuspect?"PURSUIT":
                doorWatch>0?"WATCHING EXIT":"SEARCH  "+CeilToInt(searchLeft)+" s";
            return "WANTED "+wantedLevel+"    /    "+state+"    /    B  SURRENDER";
        }
    }
    void InitLaw(){
        for(int i=0;i<patrols.Length;i++){
            var u=patrols[i];
            u.body=CopyCar(unit,new Color(.024f,.047f,.084f));
            u.body.name="Meridian patrol "+(i+1);
            u.officer=Person(75+i);
            u.officer.root.name="Officer "+(i+1);
            MeshVariant(u.officer.root,"Actor_HeadPatrol");
            var colors=new MaterialPropertyBlock();
            colors.SetColor("_Paint",new Color(.025f,.066f,.145f));
            foreach(var part in u.officer.root.GetComponentsInChildren<MeshRenderer>(true))part.SetPropertyBlock(colors);
        }
        scout=LawMesh("Scout");rotor=LawMesh("Rotor");
        if(rotor&&scout){rotor.SetParent(scout,false);rotor.localPosition=Vector3.up*2.65f;}
        if(rotor&&!scout)rotor.gameObject.SetActive(false);
        // A continuous mechanical emergency wail. The nearest unit controls pan and attenuation.
        siren=new GameObject("Dispatch").AddComponent<AudioSource>();
        siren.spatialBlend=.92f;siren.dopplerLevel=.24f;siren.loop=true;siren.playOnAwake=false;
        siren.rolloffMode=AudioRolloffMode.Linear;siren.minDistance=9;siren.maxDistance=165;
        int rate=22050;var wave=new float[rate*2];
        for(int i=0;i<wave.Length;i++){
            float t=(float)i/rate,phase=2*PI*760*t-440*Cos(PI*t);
            wave[i]=.63f*Sin(phase)+.23f*Sin(2*phase)+.095f*Sin(3*phase);
        }
        siren.clip=AudioClip.Create("Patrol wail",wave.Length,1,rate,false);
        siren.clip.SetData(wave,0);
        SetUpQuay();
        ResetLaw();
    }
    void HideLaw(){
        if(siren)siren.Stop();
        Holster();
        if(scout)scout.gameObject.SetActive(false);
        foreach(var u in patrols)if(u.body){
            u.body.gameObject.SetActive(false);u.officer.root.gameObject.SetActive(false);
        }
    }
    void ResetLaw(){
        wantedLevel=0;seesSuspect=faceKnown=false;describedCar=null;
        pinTime=visibleTime=pursuitAge=doorWatch=callTime=searchLeft=0;
        HideLaw();
        for(int i=0;i<patrols.Length;i++){
            var u=patrols[i];u.active=i==0;u.onFoot=false;u.down=u.pace=0;
            u.waypoint=0;u.pos=new(-76,0);u.yaw=90;
        }
        patrolReturn=0;
    }
    void Surrender(){
        if(!Wanted)return;
        ResetLaw();CalmStreet();Detained(false);
    }
    Vector3 StreetPoint(Vector2 p,float height=0)=>land.Local(p.x,Ground(p.x,p.y)+height,p.y);
    static bool ClearRay(Vector3 from,Vector3 to)=>!Physics.Linecast(from,to,1,QueryTriggerInteraction.Ignore);
    bool CanIdentify(Vector2 eye,Vector2 target,float range){
        return (eye-target).sqrMagnitude<range*range&&ClearRay(StreetPoint(eye,1.6f),StreetPoint(target,1.3f));
    }
    bool Witnessed(){
        if(inside>=0)return false;
        var p=LastPlayer;
        foreach(var u in patrols)if(u.active&&CanIdentify(u.onFoot?u.foot:u.pos,p,67))return true;
        var target=StreetPoint(p,1.4f);
        bool Saw(Transform witness,float distance){
            return witness&&witness.gameObject.activeInHierarchy&&
                (witness.position-target).sqrMagnitude<distance*distance&&
                ClearRay(witness.position+Vector3.up*1.45f,target);
        }
        foreach(var w in people)if(w.downTime<=0&&Saw(w.root,21))return true;
        foreach(var t in pack)if(t!=car&&Saw(t,16))return true;
        return false;
    }
    void ReportCrime(int severity,bool witnessed){
        if(noPolice||!free||(!witnessed&&!Witnessed()))return;
        if(inside<0&&severity>1)Panic(LastPlayer);
        bool already=Wanted;
        wantedLevel=Clamp(wantedLevel+Max(1,severity),1,4);
        reportPoint=LastPlayer;
        faceKnown|=walking||inside>=0;
        describedCar=walking?null:car;
        searchLeft=13+3*wantedLevel;
        if(!already){callTime=1.4f;visibleTime=pursuitAge=0;}
        if(inside>=0){
            // The alarm reports the shop address. A rear exit stays a useful option.
            reportPoint=Front(inside)-Vector2.up*1.6f;
            doorWatch=7.5f;
        }
        Summon();
        Say(inside>=0?"ALARM    /    POLICE DISPATCHED":"WITNESS REPORT    /    POLICE DISPATCHED",2.2f);
    }
    // Use the regular 100 m city grid and the curved highway beyond it.
    static Vector2 RoadFoot(Vector2 p){
        if(p.y< -30||p.y>530||Abs(p.x)<10&&(p.y<0||p.y>500))return new((float)Highlands.Road(p.y),p.y);
        if(p.y<0||p.y>500)return new(Clamp(p.x,-300,300),Clamp(p.y,0,500));
        float a=Clamp(Round(p.x/100)*100,-300,300),b=Clamp(Round(p.y/100)*100,0,500);
        return Abs(p.x-a)<Abs(p.y-b)?new(a,Clamp(p.y,0,500)):new(Clamp(p.x,-300,300),b);
    }
    static Vector2 RouteStep(Vector2 p,Vector2 goal){
        // When either end is outside town the only entry is along the north/south highway.
        if(p.y<0||p.y>500){
            float yNext=MoveTowards(p.y,goal.y,14);
            yNext=p.y<0?Min(yNext,0):Max(yNext,500);
            return new((float)Highlands.Road(yNext),yNext);
        }
        if(goal.y<0||goal.y>500){
            var bridge=new Vector2(0,goal.y<0?0:500);
            if((bridge-p).sqrMagnitude<.01f){
                float yNext=MoveTowards(bridge.y,goal.y,14);
                return new((float)Highlands.Road(yNext),yNext);
            }
            goal=bridge;
        }
        if((Abs(p.x-goal.x)<.02f&&Abs(p.x-Round(p.x/100)*100)<.02f)||
           (Abs(p.y-goal.y)<.02f&&Abs(p.y-Round(p.y/100)*100)<.02f))return goal;
        // Pick the first corner of the shortest Manhattan path, including partial blocks.
        bool alongX=Abs(p.y-Round(p.y/100)*100)<.02f;
        bool alongZ=Abs(p.x-Round(p.x/100)*100)<.02f;
        float best=float.PositiveInfinity;
        var next=p;
        void TryCorner(Vector2 q){
            float travel=(q-p).magnitude;
            if(travel<.01f)return;
            float cost=travel+Abs(goal.x-q.x)+Abs(goal.y-q.y);
            if(Abs(q.x-goal.x)>.02f&&Abs(q.y-goal.y)>.02f)cost+=.15f;
            if(cost<best){best=cost;next=q;}
        }
        if(alongX)for(int j=-3;j<=3;j++)TryCorner(new(j*100,p.y));
        if(alongZ)for(int j=0;j<=5;j++)TryCorner(new(p.x,j*100));
        return next;
    }
    bool Concealed(Vector2 place){
        var world=StreetPoint(place,1);
        var view=cam.WorldToViewportPoint(world);
        return view.z<0||view.x<-.12f||view.x>1.12f||view.y<-.12f||view.y>1.12f||
            !ClearRay(cam.transform.position,world);
    }
    void Deploy(Patrol u,int slot){
        Vector2 p=RoadFoot(reportPoint);
        for(int j=0;j<12;j++){
            float angle=(slot*113+j*90)*Deg2Rad;
            Vector2 delta=new Vector2(Cos(angle),Sin(angle))*(80+slot*40+12*j);
            var from=RoadFoot(p+delta);
            if((from-LastPlayer).sqrMagnitude<58*58||!Concealed(from))continue;
            u.officer.root.gameObject.SetActive(false);
            u.pos=from;u.active=true;u.pace=10;u.down=0;u.onFoot=false;
            var d=RouteStep(from,p)-from;
            u.yaw=Atan2(d.x,d.y)*Rad2Deg;
            return;
        }
    }
    void Summon(){
        for(int i=0;i<Min(3,wantedLevel);i++){
            var u=patrols[i];
            if(!u.active||((u.pos-reportPoint).sqrMagnitude>260*260&&Concealed(u.pos)))Deploy(u,i);
        }
        if(wantedLevel>=3){
            var forward=new Vector2(Sin(heading*Deg2Rad),Cos(heading*Deg2Rad));
            blockPoint=RoadFoot(reportPoint+forward*135);
        }
        if(wantedLevel>=4&&scout&&!scout.gameObject.activeSelf){
            airPos=reportPoint+new Vector2(-110,140);
            scout.gameObject.SetActive(true);
        }
    }
    bool LawBlocked(double a,double b){
        if(!free||inside>=0)return false;
        foreach(var u in patrols){
            if(!u.active||!u.body||!u.body.gameObject.activeInHierarchy)continue;
            var offset=new Vector3((float)(a-u.pos.x),0,(float)(b-u.pos.y));
            if(offset.sqrMagnitude>36)continue;
            offset=Quaternion.Euler(0,-u.yaw,0)*offset;
            if(Abs(offset.x)<(walking?1.24f:1.91f)&&Abs(offset.z)<(walking?2.53f:3.98f))return true;
        }
        return false;
    }
    void SteerPatrol(Patrol u,Vector2 goal,float dt,bool block){
        var next=RouteStep(u.pos,goal);var diff=next-u.pos;
        float remain=diff.magnitude;
        var desired=remain>.05f?Atan2(diff.x,diff.y)*Rad2Deg:u.yaw;
        float turn=Abs(DeltaAngle(desired,u.yaw));
        float limit=Wanted?32+3*wantedLevel:12;
        if(next!=goal)limit=Min(limit,9+remain*.86f);
        else limit=Min(limit,remain*1.6f);
        if(turn>62)limit=Min(limit,3);
        if(!Wanted&&inside<0&&walking){
            var relative=LastPlayer-u.pos;
            float along=Vector2.Dot(relative,diff.normalized);
            float side=Abs(relative.x*diff.normalized.y-relative.y*diff.normalized.x);
            if(along>0&&side<3.5f)limit=Min(limit,Max(0,(along-3)*1.55f));
        }
        if(block&&remain<.3f)desired=Abs(goal.y-Round(goal.y/100)*100)<.1f?0:90;
        u.yaw=MoveTowardsAngle(u.yaw,desired,230*dt);
        u.pace=MoveTowards(u.pace,limit,(u.pace>limit?27:12)*dt);
        var step=Vector2.MoveTowards(u.pos,next,dt*u.pace);
        float gap=walking?3.04f:4.9f;
        if(inside<0&&(step-LastPlayer).sqrMagnitude<gap*gap&&(step-LastPlayer).sqrMagnitude<(u.pos-LastPlayer).sqrMagnitude){
            u.pace=0;return;
        }
        foreach(var other in patrols)if(u!=other&&other.active&&(step-other.pos).sqrMagnitude<24&&
            (step-other.pos).sqrMagnitude<(u.pos-other.pos).sqrMagnitude){u.pace=0;return;}
        u.pos=step;u.roll=Repeat(u.roll+dt*u.pace*162,360);
    }
    bool AirWatch(float dt){
        if(!scout||wantedLevel<4)return false;
        var target=reportPoint+new Vector2(28*Sin(pursuitAge*.5f),32*Cos(pursuitAge*.5f));
        var diff=target-airPos;
        airPos=Vector2.MoveTowards(airPos,target,dt*44);
        airYaw=MoveTowardsAngle(airYaw,Atan2(diff.x,diff.y)*Rad2Deg,70*dt);
        var world=StreetPoint(airPos,Abs(airPos.x)<340&&airPos.y>0&&airPos.y<530?181:69);
        // Over high-rises keep altitude until the helicopter is clear of the skyline.
        world.y=Max(world.y,scout.position.y-12*dt);
        scout.SetPositionAndRotation(world,Quaternion.Euler(7,airYaw,-5));
        if(rotor)rotor.Rotate(0,1550*dt,0);
        return inside<0&&(seesSuspect||walking&&faceKnown||!walking&&car==describedCar)&&
            (airPos-LastPlayer).sqrMagnitude<95*95&&ClearRay(world,StreetPoint(LastPlayer,1.45f));
    }
    void TickLaw(float dt,Keyboard k){
        if(noPolice&&Wanted)ResetLaw();
        if(Wanted&&k!=null&&k.bKey.wasPressedThisFrame){Surrender();return;}
        if(TickFight(dt,k))return;
        if(!patrols[0].active&&!Wanted&&(patrolReturn-=dt)<=0){
            reportPoint=LastPlayer;Deploy(patrols[0],0);
        }
        bool inView=false,held=false;
        float nearest=float.PositiveInfinity;
        Patrol closest=null;
        var aim=LastPlayer;
        if(Wanted){
            pursuitAge+=dt;callTime=Max(0,callTime-dt);
            if(inside>=0){
                pinTime=0;
                if(seesSuspect){doorWatch=6;reportPoint=aim;}
            }
            doorWatch=Max(0,doorWatch-dt);
            inView=AirWatch(dt);
        }
        for(int i=0;i<patrols.Length;i++){
            var u=patrols[i];if(!u.active)continue;
            u.down=Max(0,u.down-dt);
            float distance=Vector2.Distance(u.pos,aim);
            bool block=i==2&&wantedLevel>=3&&Vector2.Distance(reportPoint,blockPoint)>8;
            Vector2 goal;
            if(!Wanted){
                if(i>0&&(distance>175||distance>45&&Concealed(u.pos))){
                    u.active=false;u.onFoot=false;
                    u.body.gameObject.SetActive(false);u.officer.root.gameObject.SetActive(false);
                    continue;
                }
                if((u.pos-beat[u.waypoint]).sqrMagnitude<1)u.waypoint=(u.waypoint+1)%beat.Length;
                goal=beat[u.waypoint];
            }else{
                goal=RoadFoot(reportPoint);
                if(block)goal=blockPoint;
                else if(!seesSuspect&&doorWatch<=0&&(u.pos-goal).sqrMagnitude<30*30){
                    float phase=Floor(pursuitAge/4)*1.57f+i*PI;
                    goal=RoadFoot(reportPoint+new Vector2(Cos(phase),Sin(phase))*26);
                }
            }
            if(distance<nearest){nearest=distance;closest=u;}
            bool sees=inside<0&&u.down<=0&&CanIdentify(u.onFoot?u.foot:u.pos,aim,u.onFoot?48:104);
            if(!Wanted&&sees&&stolen&&!walking&&car.name==unit.name&&!noPolice&&distance<60)
                ReportCrime(2,true);
            // A new vehicle away from all observers does not inherit the last vehicle's description.
            bool recognized=sees&&(seesSuspect||walking&&faceKnown||!walking&&car==describedCar||
                walking&&distance<22||distance<11&&faceKnown);
            if(recognized&&Wanted&&callTime<=0)inView=true;
            bool intercept=recognized&&(walking&&distance<28||Abs(speed)<1.3f&&distance<10);
            bool inspectDoor=doorWatch>0&&Vector2.Distance(u.pos,reportPoint)<22;
            if(!u.onFoot&&Wanted&&callTime<=0&&(intercept||inspectDoor)){
                u.onFoot=true;u.foot=u.pos+new Vector2(Cos(u.yaw*Deg2Rad),-Sin(u.yaw*Deg2Rad))*1.8f;
            }
            if(u.onFoot){
                u.pace=0;
                bool returnToCar=!Wanted||!walking&&Abs(speed)>4||Vector2.Distance(u.pos,reportPoint)>43||
                    inside>=0&&doorWatch<=0;
                Vector2 dest=returnToCar?u.pos:recognized?aim:reportPoint;
                float gap=Vector2.Distance(u.foot,dest);
                float pace=u.down>0||gap<(returnToCar?.6f:walking?1.45f:2.9f)?0:5.35f;
                if(!PedestrianStep(ref u.foot,dest,pace*dt))pace=0;
                var dir=dest-u.foot;
                u.officer.Pose(StreetPoint(u.foot),Atan2(dir.x,dir.y)*Rad2Deg,pace,dt);
                if(u.down>0)u.officer.Flinch(u.down);
                if(returnToCar&&(gap<.7f||distance>90&&!Wanted)){u.onFoot=false;u.officer.root.gameObject.SetActive(false);}
                if(recognized&&gap<(walking?2.05f:3.7f)&&Abs(speed)<1.5f&&dodgeLeft<=0&&u.down<=0)held=true;
            }else SteerPatrol(u,goal,dt,block);
            u.body.gameObject.SetActive(distance<480);
            var slope=Highlands.Road(u.pos.y+2)-Highlands.Road(u.pos.y-2);
            float incline=Ground(u.pos.x+(float)slope*.5f,u.pos.y+2)-Ground(u.pos.x-(float)slope*.5f,u.pos.y-2);
            u.body.SetPositionAndRotation(StreetPoint(u.pos,.032f),Quaternion.Euler(-Atan(incline*.25f)*Rad2Deg*Cos(u.yaw*Deg2Rad),u.yaw,0));
            Wheels(u.body,u.roll,0);
        }
        if(closest!=null&&inside<0&&walking&&!riding&&nearest<4.5f&&closest.pace<4&&PatrolTheft(closest.body)){
            closest.active=false;closest.body.gameObject.SetActive(false);closest.officer.root.gameObject.SetActive(false);
            patrolReturn=18;if(!Wanted&&!noPolice)ReportCrime(2,true);
            if(Wanted)Summon();
        }
        if(!Wanted||closest==null||nearest>165||inside>=0){
            if(siren.isPlaying)siren.Stop();
        }else{
            siren.transform.position=closest.body.position;siren.volume=seesSuspect?.16f:.074f;
            if(!siren.isPlaying)siren.Play();
        }
        if(!Wanted)return;
        seesSuspect=inView;
        if(inView){
            reportPoint=aim;describedCar=walking?null:car;faceKnown|=walking;
            searchLeft=10+2*wantedLevel;visibleTime+=dt;doorWatch=0;
            if(visibleTime>24&&wantedLevel<4){visibleTime=0;wantedLevel++;Summon();}
        }else if(callTime<=0&&doorWatch<=0){
            searchLeft-=dt;
            if(searchLeft<=0){
                wantedLevel=0;pinTime=0;faceKnown=false;describedCar=null;
                if(scout)scout.gameObject.SetActive(false);siren.Stop();
                Say("SEARCH ENDED    /    ALL CLEAR",3);return;
            }
        }
        pinTime=held?pinTime+dt:Max(0,pinTime-2*dt);
        if(pinTime>=HoldTime)Surrender();
    }
    void LawMap(System.Action<Vector3,int,Color32> dot){
        if(!free||inside>=0)return;
        var blue=new Color32(66,154,255,255);
        var color=Wanted&&Repeat(elapsed,.4f)<.2f?new Color32(251,70,54,255):blue;
        foreach(var u in patrols)if(u.active){
            dot(new Vector3(u.pos.x,0,u.pos.y),4,color);
            if(u.onFoot)dot(new Vector3(u.foot.x,0,u.foot.y),2,blue);
        }
        if(wantedLevel>=4&&scout)dot(new Vector3(airPos.x,0,airPos.y),5,color);
        if(!Wanted||seesSuspect)return;
        float radius=Clamp(searchLeft*4,9,62);
        for(int i=0;i<32;i++){
            float a=2*PI*i/32;
            dot(new Vector3(reportPoint.x+radius*Sin(a),0,reportPoint.y+radius*Cos(a)),1,new Color32(254,148,91,255));
        }
    }
}
