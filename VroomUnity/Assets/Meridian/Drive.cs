using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System;
using static UnityEngine.Mathf;

public sealed partial class Drive:MonoBehaviour {
    public Transform city,gt,unit,sable;
    public Material road;
    public Camera cam;
    Highlands land;
    Transform car;
    readonly Transform[] pack=new Transform[12];
    readonly float[] meters=new float[12];
    readonly Vector4[] contacts=new Vector4[13];
    AudioSource motor;
    ReflectionProbe reflections;
    double x,z;
    float heading,steer,speed,slide,spin,elapsed,travel,viewYaw;
    int gate,place;
    bool paused,free,done,started,snap;
    string test;
    static readonly Vector3[] route={
        new(0,0,-191),new(0,0,100),new(200,0,100),new(200,0,400),
        new(-200,0,400),new(-200,0,0),new(0,0,0),new(0,0,-220)
    };
    readonly float[] lengths=new float[route.Length];
    float Finish=>lengths[^1];
    Vector3 Line(float d){
        int i=1;while(i<route.Length-1&&d>lengths[i])i++;
        return route[i-1]+(route[i]-route[i-1]).normalized*(d-lengths[i-1]);
    }
    Vector3 Lane(float d,float offset){
        Vector3 p=(Line(d-14)+Line(d)*2+Line(d+14))*.25f;
        Vector3 tangent=(Line(d+13)-Line(d-13)).normalized;
        return p+Vector3.Cross(Vector3.up,tangent)*offset;
    }
    void Start(){
        Application.targetFrameRate=100;Application.runInBackground=true;
        for(int i=1;i<route.Length;i++)lengths[i]=lengths[i-1]+Vector3.Distance(route[i],route[i-1]);
        land=new Highlands(road);
        LoadArt();
        car=gt;
        string[] paint={"F0AE22","0C5970","D6D3C5","132534","3A659B","D18336","2D363C","EBE1CE","5A7280","1F9284","61364F","F4C544"};
        for(int i=0;i<12;i++){
            pack[i]=Instantiate(i%3==0?gt:sable);pack[i].gameObject.SetActive(true);pack[i].name="Club "+(i+1);
            ColorUtility.TryParseHtmlString("#"+paint[i],out var c);
            pack[i].GetComponent<Renderer>().material.SetColor("_Paint",c);
        }
        motor=gameObject.AddComponent<AudioSource>();motor.clip=Resources.Load<AudioClip>("motor");
        motor.loop=true;motor.volume=.22f;motor.Play();
        reflections=new GameObject("Bodywork reflections").AddComponent<ReflectionProbe>();
        reflections.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        reflections.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.EveryFrame;
        reflections.timeSlicingMode=UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
        reflections.resolution=128;reflections.farClipPlane=450;reflections.nearClipPlane=.3f;
        reflections.cullingMask=1;reflections.hdr=true;reflections.renderDynamicObjects=true;
        sable.GetComponent<Renderer>().material.SetColor("_Paint",new Color(.42f,.5f,.54f));
        foreach(var body in new[]{gt,unit,sable}){
            body.gameObject.layer=2;
            foreach(Transform wheel in body)wheel.gameObject.layer=2;
        }
        var args=Environment.GetCommandLineArgs();int k=Array.IndexOf(args,"-vroomTest");
        if(k>=0&&k+1<args.Length)test=args[k+1];
        StartParking();SetUpPeople();SetUpPier();InitialiseHUD();Roam();
        InitLaw();InitCity();
        if(test!=null){SetUpCapture();StartCoroutine(Review());}
    }
    void Grid(){
        if(ready)HideLaw();
        walking=riding=false;orbit=0;Cursor.lockState=CursorLockMode.None;
        x=2.44;z=-191;heading=elapsed=travel=speed=steer=slide=spin=0;gate=1;place=7;
        paused=started=done=free=false;snap=true;
        for(int i=0;i<12;i++)meters[i]=i<6?(3-i/2)*11f:-(1+(i-6)/2)*11f;
    }
    void Explore(double latitude){
        walking=riding=false;orbit=0;Cursor.lockState=CursorLockMode.None;
        free=true;started=true;done=paused=false;z=latitude;x=Highlands.Road(z)+2.4;
        heading=Atan2((float)(Highlands.Road(z+3)-Highlands.Road(z-3)),6)*Rad2Deg;
        speed=slide=steer=0;snap=true;
    }
    void Recover(){
        if(free){Explore(z);return;}
        float d=Clamp(travel,0,Finish-6);
        var pos=Lane(d,2.4f);x=pos.x;z=pos.z;
        heading=Quaternion.LookRotation(Lane(d+3,2.4f)-Lane(d-3,2.4f)).eulerAngles.y;
        speed=slide=steer=0;snap=true;
    }
    void Move(float dt,float throttle,float turn,bool drift){
        steer=MoveTowards(steer,turn,dt*(turn==0?7:4.6f));
        bool braking=throttle*speed<0;
        float power=braking?23:throttle<0?7.3f:13.2f;
        speed=Clamp(speed+power*throttle*dt,-14,free&&ready&&fleet.TryGetValue(car,out var ride)?24+.4f*ride.condition:64);
        bool dirt=free&&(z>652||z< -475)&&Math.Abs(x-Highlands.Road(z))>9;
        speed=MoveTowards(speed,0,(.38f+Abs(speed)*(dirt?.43f:.022f)+speed*speed*.0024f+(drift?11:0)+(throttle==0?1:0))*dt);
        float yaw=steer*Sign(speed)*Min(Abs(speed)*10,125-Abs(speed)*.86f)*(drift?1.48f:1);
        heading+=yaw*dt;
        slide=Lerp(slide,-yaw*(drift?.28f:.073f),dt*(drift?4:8));
        float angle=(heading+slide)*Deg2Rad;
        double a=x+Sin(angle)*speed*dt,b=z+Cos(angle)*speed*dt;
        if(Allowed(a,b)){x=a;z=b;}
        else{
            if(free&&test==null&&Abs(speed)>10&&impactDelay<=0){
                var vehicle=fleet[car];vehicle.condition=Max(0,vehicle.condition-Abs(speed)*.46f);
                impactDelay=1;Tone(73,.23f,.24f);
            }
            if(Allowed(a,z))x=a;else if(Allowed(x,b))z=b;
            speed=MoveTowards(speed,0,dt*95);
        }
        spin=(spin+speed*dt*155)%360;
        Shader.SetGlobalFloat("_Brake",braking||drift?1:0);
        if(z>525||z< -330)free=true;
        if(free)return;
        var p=new Vector3((float)x,0,(float)z);
        if(Vector3.Distance(p,route[gate])<15&&gate<route.Length-1)gate++;
        Vector3 prev=route[gate-1],dir=(route[gate]-prev).normalized;
        travel=Clamp(lengths[gate-1]+Vector3.Dot(p-prev,dir),lengths[gate-1],lengths[gate]);
        if(gate==route.Length-1&&z<=-219.5&&Abs((float)x)<10){done=true;speed=0;}
    }
    static void Wheels(Transform body,float roll,float steering){
        for(int j=0;j<body.childCount;j++){
            var w=body.GetChild(j);w.localRotation=Quaternion.Euler(0,w.localPosition.z>0?steering:0,0)*Quaternion.Euler(roll,0,0);
        }
    }
    // North and south through traffic, with city-only cars on cross streets.
    void Traffic(int i,Transform npc){
        bool cross=i>=8&&z>=-100&&z<600&&Math.Abs(x)<380;
        int dir=(i%2==0)?1:-1;
        float lane=(i%4<2?6.5f:2.34f)*dir;
        float pace=14.5f+(i%4)*2.17f;
        double distance=roadTime[i]*pace*dir+i*74+67;
        double Wrap(double offset,double period)=>offset-Math.Floor(offset/period+.5)*period;
        double b=z+Wrap(distance-z,910);
        double a=Highlands.Road(b)+lane;
        Vector3 forward;
        if(cross){
            b=i==9?-lane:(i-8)*100+100-lane;
            a=Wrap(distance,596);
            forward=Vector3.right*dir;
        }else{
            forward=new Vector3((float)(Highlands.Road(b+2)-Highlands.Road(b-2)),land.Height(a,b+2)-land.Height(a,b-2),4).normalized*dir;
        }
        float fade=Clamp01(((float)Math.Abs(b-z)-395)/54);
        if(cross)fade=Clamp01(((float)Math.Abs(a)-275)/21);
        npc.position=land.Local(a,.032f+Ground(a,b)-2.4f*fade,b);
        npc.rotation=Quaternion.LookRotation(forward);
        Wheels(npc,(float)(roadTime[i]%360)*pace*155,0);
        contacts[i]=new(npc.position.x,npc.position.z,forward.x,forward.z);
        if(!walking&&test==null&&Math.Abs(a-x)<1.95&&Math.Abs(b-z)<3.9&&Math.Abs(speed)>8){
            speed*=.77f;
            double pushed=x+(x>a?.28:-.28);
            if(Allowed(pushed,z))x=pushed;
        }
    }
    void Race(float dt){
        place=1;
        for(int i=0;i<12;i++){
            Transform npc=pack[i];
            if(free){YieldTraffic(i,npc,dt);Traffic(i,npc);continue;}
            float d=meters[i],lane=(i%2==0?-1:1)*(2.7f+.9f*Sin(i+elapsed*.4f));
            float pace=34+i%5*1.8f;
            for(int a=1;a<route.Length-1;a++)pace=Min(pace,13+Abs(d-lengths[a])*.36f);
            if(started&&!done)d+=Min(pace,elapsed*(8.45f+i%4*.8f))*dt;
            d=Min(Finish+105-i*7,d);
            var p=Lane(d,lane);
            if(i>=2&&meters[i-2]>=meters[i])d=Min(d,meters[i-2]-6);
            if(Abs(d-travel)<8&&Abs(p.x-(float)x)<2.03f&&Abs(p.z-(float)z)<4.4f&&started){
                if(d<travel)d=Min(d,travel-4.6f);
                else if(speed>pace)speed=Lerp(speed,pace*.74f,dt*7);
            }
            meters[i]=d;
            if(d>travel)place++;
            p=Lane(d,lane);
            npc.position=land.Local(p.x,.032f,p.z);
            npc.rotation=Quaternion.LookRotation(Lane(d+2,lane)-Lane(d-2,lane));
            Wheels(npc,d*155,0);
            contacts[i]=new(npc.position.x,npc.position.z,npc.forward.x,npc.forward.z);
        }
    }
    void Update(){
        var k=Controls;
        float dt=reviewKeys==null?Min(Time.unscaledDeltaTime,.06f):.05f;
        float gas=0,turn=0;bool drift=false;
        if(k!=null&&Playing){
            CityKeys(k,dt);
            gas=((k.wKey.isPressed||k.upArrowKey.isPressed)?1:0)-((k.sKey.isPressed||k.downArrowKey.isPressed)?1:0);
            turn=((k.dKey.isPressed||k.rightArrowKey.isPressed)?1:0)-((k.aKey.isPressed||k.leftArrowKey.isPressed)?1:0);
            drift=k.spaceKey.isPressed;
        }
        if(paused){motor.volume=0;HUD();return;}
        Atmosphere(dt);RoadSounds(dt);
        notice-=dt;keyTimer-=dt;
        if(!walking&&test==null){
            if(Mouse.current!=null&&Mouse.current.rightButton.isPressed)orbit+=Mouse.current.delta.x.ReadValue()*.25f;
            else orbit=LerpAngle(orbit,0,1-Exp(-dt*5));
        }
        if(gas!=0||free)started=true;
        if(started&&!done&&Playing){
            elapsed+=dt;
            int n=CeilToInt(dt/.012f);
            if(inside>=0)InsideMove(dt,gas,turn,k!=null&&k.leftShiftKey.isPressed);
            else if(walking){if(!riding)Foot(dt,gas,turn,k!=null&&k.leftShiftKey.isPressed,drift);}
            else for(int i=0;i<n;i++)Move(dt/n,gas,turn,drift);
        }
        cam.transform.position+=land.Stream(x,z);
        city.position=land.Local(0,0,0);city.gameObject.SetActive(Math.Abs(x)<1700&&Math.Abs(z-250)<1900);
        Physics.SyncTransforms();
        ParkedCars();Crowd(dt);Pier(dt);
        if(free)CityTick(dt,Playing?k:null);
        if(!walking||riding){rider.gameObject.SetActive(false);Shader.SetGlobalVector("_Walker",Vector4.zero);}
        float y=Ground(x,z);
        car.position=land.Local(x,y+.032f,z);
        float slopeX=(Ground(x+1,z)-Ground(x-1,z))*.5f;
        float slopeZ=(Ground(x,z+1.4)-Ground(x,z-1.4))/2.8f;
        Vector3 up=new Vector3(-slopeX,1,-slopeZ).normalized;
        car.rotation=Quaternion.FromToRotation(Vector3.up,up)*Quaternion.Euler(0,heading,-steer*Min(2,Abs(speed)*.07f));
        Wheels(car,spin,steer*27);
        reflections.transform.position=car.position+Vector3.up*1.58f;
        if(reflections.texture)Shader.SetGlobalTexture("_RoadProbe",reflections.texture);
        Race(Playing?dt:0);
        reflections.enabled=inside<0||onRoof;
        if(inside>=0)InsideCamera(dt);
        else if(walking)FootCamera(dt);
        CityProps(dt);
        contacts[12]=new(car.position.x,car.position.z,car.forward.x,car.forward.z);
        Shader.SetGlobalVectorArray("_Contact",contacts);
        if(walking){EaseCamera(dt);HUD();return;}
        motor.volume=Lerp(motor.volume,gas!=0?.35f:.14f,dt*6);motor.pitch=.76f+Abs(speed)*.012f+Repeat(Abs(speed),15)*.033f;
        viewYaw=snap?heading:LerpAngle(viewYaw,heading+.47f*slide,1-Exp(-dt*9));
        var f=Quaternion.Euler(0,viewYaw+orbit,0)*Vector3.forward;
        float zoom=Clamp01(Abs(speed)/55);
        Vector3 eye=car.position-f*(7.08f+zoom*.52f)+Vector3.up*(2.86f+zoom*.32f);
        eye.y=Max(eye.y,Ground(eye.x+land.ox,eye.z+land.oz)+2.1f);
        Vector3 pivot=car.position+Vector3.up*1.34f;
        if(Physics.SphereCast(pivot,.16f,(eye-pivot).normalized,out var hit,Vector3.Distance(eye,pivot),1))
            eye=pivot+(eye-pivot).normalized*Max(.38f,hit.distance-.12f);
        cam.transform.position=eye;
        cam.transform.rotation=Quaternion.LookRotation(car.position+f*5+Vector3.up*(1.03f+Vector3.Dot(car.forward,Vector3.up)*4)-eye);
        cam.fieldOfView=54+zoom*12;snap=false;EaseCamera(dt);
        HUD();
    }
    System.Collections.IEnumerator Review(){
        var wait=new WaitForSecondsRealtime(.48f);
        yield return wait;
        void Shot(string name){
            CaptureFrame(System.IO.Path.Combine(test,name+".png"));
            Debug.Log("VROOM CHECK "+name+" tiles="+land.Count+" x="+x+" z="+z+" local="+car.position+" rank="+place);
        }
        Shot("Waterfront");yield return wait;
        yield return StreetReview();Roam();yield return wait;
        x=100;z=143;heading=90;speed=10;notice=0;
        for(int n=0;n<220;n++)Move(.01f,0,0,false);
        if(x<117||Ground(x,z)<.35||Allowed(67.45,132.55))Debug.LogError("Park traversal failed");
        Debug.Log("ROAM PARK "+x+" "+z+" ground="+Ground(x,z)+" solid="+!Allowed(67.45,132.55));
        speed=0;yield return wait;Shot("Park");yield return wait;
        Door();
        for(int step=0;step<45;step++)Foot(.01f,1,0,false,false);
        yield return wait;Shot("Walk");
        Debug.Log("ROAM DOOR "+walking+" at "+x+" "+z);
        Door();Debug.Log("ROAM REENTER "+!walking);Roam();yield return wait;
        free=true;started=true;
        for(int j=0;j<220;j++)Move(.01f,1,0,false);
        Debug.Log("VROOM ACCEL "+speed+" z="+z);
        x=3.1;heading=0;z=52;speed=21;yield return wait;Shot("City");yield return wait;
        orbit=39;yield return wait;Shot("Quarter");yield return wait;
        evening=true;yield return wait;Shot("Evening");yield return wait;orbit=0;
        yield return wait;Shot("Dusk");yield return wait;evening=false;
        CycleRide();
        orbit=-32;yield return wait;Shot("Sedan");yield return wait;
        CycleRide();CycleRide();orbit=0;
        // Exercise city exit, neighbouring strips, shifting and recycling.
        z=489;heading=0;speed=40;
        for(int j=0;j<2350;j++){
            float target=Atan2((float)(Highlands.Road(z+18)+2.4-x),18)*Rad2Deg;
            Move(.01f,speed<42?1:0,Clamp(DeltaAngle(heading,target)*.16f,-1,1),false);
            if(j%60==0)yield return null;
            if(j==320)Shot("Exit");
        }
        Debug.Log("VROOM TRAVERSE z="+z+" lateral="+(x-Highlands.Road(z))+" tiles="+land.Count+" local="+car.position);
        Explore(1450);yield return wait;Shot("Pass");yield return wait;
        Explore(-100200);yield return wait;Shot("Far");yield return wait;
        Roam();yield return wait;Shot("Return");yield return wait;
        Grid();yield return wait;
        // Drive the same checkpoint and finish logic as the human player.
        started=true;
        for(int j=0;j<14000&&!done;j++){
            var pt=Lane(travel+9,2.4f);
            float desired=Atan2(pt.x-(float)x,pt.z-(float)z)*Rad2Deg;
            float next=lengths[gate]-travel;
            float cruise=next<33?10:25;
            float accel=speed>cruise+1?-1:speed<cruise?1:0;
            elapsed+=.01f;
            Move(.01f,accel,Clamp(DeltaAngle(heading,desired)*.093f,-1,1),false);
            Race(.01f);
            if(j%300==0)yield return null;
        }
        Debug.Log("VROOM RACE finish="+done+" gate="+gate+" x="+x+" z="+z+" progress="+travel+" elapsed="+elapsed+" place="+place);
        yield return wait;
        Shot("Finish");yield return wait;
        yield return DistrictReview();
        Application.Quit();
    }
}
public sealed partial class Drive {
    Text units,digits,mode,rank,suffix,clock,caption,hint,banner,turnSign;
    Texture2D radar;
    Color32[] pixels;
    float nextMap;
    static readonly Color mint=new(.42f,1f,.71f);
    Transform[] guides=new Transform[20];
    void InitialiseHUD(){
        var canvas=new GameObject("Instruments",typeof(RectTransform)).AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scale=canvas.gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new(1600,900);scale.matchWidthOrHeight=.55f;
        var title=Resources.Load<Font>("Display");var body=Resources.Load<Font>("Label");
        T Graphic<T>(string id,float x,float y,float w,float h,float ax,float ay) where T:Graphic{
            var o=new GameObject(id,typeof(RectTransform));o.transform.SetParent(canvas.transform,false);
            var g=o.AddComponent<T>();g.raycastTarget=false;
            var r=g.rectTransform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(ax,ay);r.anchoredPosition=new(x,y);r.sizeDelta=new(w,h);
            return g;
        }
        Text Label(string id,float x,float y,float width,int size,float ax=1,float ay=1,bool small=false){
            var t=Graphic<Text>(id,x,y,width,size*1.58f,ax,ay);
            t.font=small?body:title;t.fontSize=size;t.color=Color.white;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
            t.alignment=ax==1?TextAnchor.MiddleRight:ax==0?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            var shade=t.gameObject.AddComponent<Shadow>();shade.effectDistance=new(1.6f,-2.5f);shade.effectColor=new(0,0,0,.87f);
            return t;
        }
        radar=new Texture2D(176,176,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        pixels=new Color32[176*176];Graphic<RawImage>("Map",40,-39,192,192,0,1).texture=radar;
        mode=Label("District",136,-249,300,18,0,1,true);
        mode.rectTransform.anchoredPosition=new(47,-237);
        rank=Label("Rank",-116,-20,180,80);
        suffix=Label("Field",-48,-58,120,37);suffix.color=mint;
        clock=Label("Time",-49,-151,330,25,1,1,true);
        caption=Label("Event",-49,-119,330,19,1,1,true);caption.color=mint;
        digits=Label("Speed",-48,60,230,95,1,0);
        units=Label("Units",-52,45,150,21,1,0,true);units.text="K M / H";
        hint=Label("Keys",0,33,1080,19,.5f,0,true);
        banner=Label("Message",0,-190,900,71,.5f,1);
        turnSign=Label("Directions",0,-48,780,28,.5f,1,true);
        var mesh=new Mesh();
        mesh.vertices=new Vector3[]{new(-1,0,-.65f),new(0,0,.12f),new(1,0,-.65f),new(1,0,-.15f),new(0,0,.62f),new(-1,0,-.15f)};
        mesh.triangles=new[]{0,5,4,0,4,1,1,4,3,1,3,2};
        var colors=new Color32[6];for(int i=0;i<6;i++)colors[i]=new(34,255,127,4);
        mesh.colors32=colors;mesh.RecalculateNormals();
        for(int i=0;i<guides.Length;i++){
            var g=new GameObject("Apex "+i);g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=road;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;guides[i]=g.transform;
        }
    }
    void HUD(){
        digits.enabled=!walking;units.enabled=!walking;
        digits.text=RoundToInt(Abs(speed)*3.6f).ToString("000");
        rank.text=free?"":place.ToString("00");suffix.text=free?"":"/ 13";
        clock.text=free?((System.Math.Abs(z)/1000).ToString("0.00")+(z>=0?" KM   N":" KM   S")):
            System.TimeSpan.FromSeconds(elapsed).ToString(@"mm\:ss\.ff");
        caption.text=walking?"ON FOOT":free?"":"MERIDIAN SPRINT";
        if(free)clock.text=walking?RoundToInt((float)Math.Sqrt((parkX-x)*(parkX-x)+(parkZ-z)*(parkZ-z)))+" M   TO CAR":"";
        mode.text=z>650||z< -475||Math.Abs(x)>530?"SIERRA PASS":z<0?"SOUTH BRIDGE":z>240?"NORTHBANK":"PORT MERIDIAN";
        hint.text=paused?"":
            done?"ENTER   RACE AGAIN        TAB   FREE DRIVE":
            walking?(NearCar?"F   ENTER CAR      SHIFT   RUN      MOUSE   LOOK":notice>0?"WASD   MOVE      SHIFT   RUN      MOUSE   LOOK":""):
            free?(notice>0?"WASD   DRIVE       F   GET OUT       G   RECORD GUIDE       L   LIGHTING       ESC   CONTROLS":""):
            !started?"WASD   DRIVE      SPACE   DRIFT      TAB   LEAVE RACE":"";
        banner.text=paused?"":done?(place==1?"VICTORY":"FINISH   /   "+place+" OF 13"):"";
        float left=Vector3.Distance(route[gate],new Vector3((float)x,0,(float)z));
        turnSign.text=free||done||paused?"":((gate==route.Length-1?"FINISH":
            Vector3.Cross(route[gate]-route[gate-1],route[gate+1]-route[gate]).y>0?"RIGHT":"LEFT")+"     "+RoundToInt(left)+" M");
        for(int i=0;i<guides.Length;i++){
            var t=guides[i];float d=Floor(travel/5)*5+i*5+7;
            t.gameObject.SetActive(!free&&!done&&d<Finish);
            if(free)continue;
            t.position=Lane(d,2.4f)+Vector3.up*.073f;
            t.rotation=Quaternion.LookRotation(Lane(d+1,2.4f)-Lane(d-1,2.4f));
        }
        WorldHUD();
        CityHUD();
        if(Time.unscaledTime<nextMap)return;
        nextMap=Time.unscaledTime+.11f;
        for(int j=0;j<176;j++){
            double b=z+(j-88)*1.95,center=Highlands.Road(b);
            for(int i=0;i<176;i++){
                double a=x+(i-88)*1.95;
                float r=(i-88)*(i-88)+(j-88)*(j-88);
                bool street=Street(a,b);
                pixels[i+j*176]=r>7640?new(0,0,0,0):r>7130?new(225,233,221,235):
                    street?new(159,169,169,224):b< -10&&b> -490?new(14,60,76,216):new(22,32,38,210);
            }
        }
        void DotAt(Vector3 p,int radius,Color32 c){
            if(Abs(p.x-(float)x)>158||Abs(p.z-(float)z)>158)return;
            int a=88+RoundToInt((p.x-(float)x)/1.95f),b=88+RoundToInt((p.z-(float)z)/1.95f);
            if((a-88)*(a-88)+(b-88)*(b-88)>6300)return;
            for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++)
                if(i*i+j*j<=radius*radius)pixels[a+i+(b+j)*176]=c;
        }
        if(free){
            for(int i=0;i<6;i++)DotAt(new Vector3(Front(i).x,0,Front(i).y),4,pins[i]);
            LawMap(DotAt);
            if(inside<0&&z>1200)DotAt(new Vector3(Front(CabinId).x,0,Front(CabinId).y),5,pins[1]);
            if(HasTarget){
                var pin=Here+Vector2.ClampMagnitude(Target-Here,148);
                DotAt(new Vector3(pin.x,0,pin.y),7,new Color32(12,36,43,255));
                DotAt(new Vector3(pin.x,0,pin.y),5,Color.white);
            }
            DotAt(new Vector3(76,0,-23),5,new(55,211,248,255));
            if(guide)for(int j=0;j<drops.Length;j++)if(!found[j])
                DotAt(new Vector3(drops[j].x,0,drops[j].y),4,new(255,191,49,255));
            if(walking){
                foreach(var entry in parking)DotAt(new Vector3((float)entry.east,0,(float)entry.north),2,Color.white);
                foreach(var t in pack)DotAt(new Vector3((float)(t.position.x+land.ox),0,(float)(t.position.z+land.oz)),2,new(130,191,218,255));
            }
        }
        if(walking)DotAt(new Vector3((float)parkX,0,(float)parkZ),5,mint);
        if(!free){
            for(float d=travel;d<Min(travel+220,Finish);d+=1.5f)DotAt(Lane(d,2.4f),2,mint);
            foreach(var npc in pack)DotAt(npc.position,3,new(255,164,42,255));
        }
        float u=Sin(heading*Deg2Rad),v=Cos(heading*Deg2Rad);
        for(int j=-10;j<=10;j++)for(int i=-10;i<=10;i++){
            float up=i*u+j*v,side=Abs(i*v-j*u);
            if(up> -4-side*.45f&&up<10-side*2.38f)pixels[88+i+(88+j)*176]=Color.white;
        }
        radar.SetPixels32(pixels);radar.Apply(false);
    }
}
