using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public sealed partial class Chennai : MonoBehaviour {
    public Camera cam;
    public Light sun;
    public Transform car,sedan;
    public Material cityMaterial;
    Texture2D landCover;
    UniversalRenderPipelineAsset activePipeline;
    float originalShadowRange;
    public Texture2D signs;
    [Serializable] public class Place {
        public string name,group,source,model,area,style,logo,street,mall,dealer;
        public int record,edge;
        public float fx,fz,facing,span;
        public string Description=>string.IsNullOrEmpty(area)?group:group+"   /   "+area;
        public float x,z,sx,sz,angle,yaw,distance,height,side,aim;
        public Vector3 Pin=>V(x,z);
        public Vector3 Road=>V(sx,sz);
    }
    [Serializable] public class Guide {
        public Place[] places;
        public int worldBytes;
        public int[] replaced;
    }
    HashSet<int> replaced;
    readonly List<int> tourStops=new();
    Place[] spots;
    readonly Dictionary<string,Mesh> models=new();
    ReflectionProbe probe;
    Transform ground;
    AudioSource motor;

    void LoadModels(){
        using(var file=File.OpenRead(FileAt("Models.gz")))ReadModels(file);
        using(var file=File.OpenRead(FileAt("Catalogue.gz")))ReadModels(file);
        LoadImports();
        // The bundled character pack shares the city's mesh format.
        var pack=Resources.Load<TextAsset>("Customs");
        if(pack){
            using(var data=new MemoryStream(pack.bytes))ReadModels(data,"Actor_HeadLocal");
            Resources.UnloadAsset(pack);
        }
    }
    void ReadModels(System.IO.Stream file,string only=null){
        using var r=new BinaryReader(new GZipStream(file,CompressionMode.Decompress));
        string Str()=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        Vector3 Vec()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        int count=r.ReadInt32();
        for(int i=0;i<count;i++){
            Str();string name=Str();Vec();
            int n=r.ReadInt32();
            if(only!=null && name!=only){
                r.ReadBytes(n*28);r.ReadBytes(r.ReadInt32()*4);
                continue;
            }
            var p=new Vector3[n];var normals=new Vector3[n];var c=new Color32[n];
            for(int j=0;j<n;j++)p[j]=Vec();
            for(int j=0;j<n;j++)normals[j]=Vec();
            for(int j=0;j<n;j++)c[j]=new(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            if(name.StartsWith("Home",StringComparison.Ordinal))
                for(int j=0;j<n;j++)if(c[j].a==6)c[j].a=36;
            int[] idx=new int[r.ReadInt32()];
            Buffer.BlockCopy(r.ReadBytes(idx.Length*4),0,idx,0,idx.Length*4);
            models[name]=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=p,normals=normals,colors32=c,triangles=idx};
            if(only!=null)break;
        }
    }
    Transform Model(string id,Vector3 p,float yaw,Transform parent=null){
        var go=new GameObject(id);go.transform.SetParent(parent,false);
        go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        go.AddComponent<MeshFilter>().sharedMesh=models[id];go.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        return go.transform;
    }
    void StartCity(){
        lowDetail=Application.isMobilePlatform||Application.platform==RuntimePlatform.WebGLPlayer||Array.IndexOf(Environment.GetCommandLineArgs(),"-chennaiLite")>=0;
        SetupLighting();
        SetupWeather();
        Application.targetFrameRate=90;Application.runInBackground=true;
        cityMaterial=new Material(cityMaterial);
        cityMaterial.SetTexture("_BaseMap",signs);
        landCover=new Texture2D(2,2,TextureFormat.RGB24,true,true){wrapMode=TextureWrapMode.Clamp};
        if(!landCover.LoadImage(File.ReadAllBytes(FileAt("Cover.png")),true))
            throw new InvalidDataException("Unreadable Cover.png");
        cityMaterial.SetTexture("_ChennaiCover",landCover);
        cityMaterial.SetFloat("_ChennaiClarity",1);
        activePipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(activePipeline)originalShadowRange=activePipeline.shadowDistance;
        network=new Network();
        LoadModels();OpenWorld();ReadStreets();OpenWater();
        var guide=JsonUtility.FromJson<Guide>(File.ReadAllText(FileAt("Places.json")));
        if(guide.worldBytes!=source.BaseStream.Length)throw new InvalidDataException("Run architecture.py after rebuilding the city tiles.");
        replaced=new HashSet<int>(guide.replaced);
        ReadGrounds();
        OpenDistricts();
        spots=guide.places;
        ReadServices();
        ReadSignals();
        ReadLetters();
        ReadHubs();
        ReadColleges();
        ReadDestinations();
        ReadLogos();
        ReadRoadSigns();
        PondyBazaar();
        MarinaWalk();
        ReadWorkplaces();
        ReadSouthParks();
        for(int i=0;i<spots.Length;i++){
            var s=spots[i];
            if(string.IsNullOrEmpty(s.model))continue;
            tourStops.Add(i);
            var model=Model(s.model,s.Pin,s.yaw);
            LandmarkSign(s,model);
            if(OutdoorStop(s))InstallMarinaStop(s,model);
            else model.gameObject.AddComponent<MeshCollider>().sharedMesh=models[s.model];
        }
        ground=new GameObject("Ground").transform;
        var mesh=new Mesh();
        mesh.vertices=new[]{V(-2000,-2000),V(-2000,2000),V(2000,2000),V(2000,-2000)};
        mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();
        var c=C(0xb9ad95,27);mesh.colors32=new[]{c,c,c,c};
        ground.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        ground.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        probe=new GameObject("Chennai reflections").AddComponent<ReflectionProbe>();
        probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.EveryFrame;
        probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution=lowDetail?128:256;probe.nearClipPlane=.42f;probe.farClipPlane=385;probe.cullingMask=1;
        foreach(var t in car.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
        SelectPowertrain("ApexGT","Apex GT",false,4.7f);
        SetupCones();SetupCockpit();SetupGuide();StationBuildings();SetupTraffic();Populate();PrepareDriver();Arrive(0,true);SetCursor();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-chennaiTest");
#if UNITY_STANDALONE_WIN
        int collection=Array.IndexOf(args,"-chennaiCollection");
        if(collection>=0&&collection+1<args.Length){StartCoroutine(FilmCollection(args[collection+1]));return;}
        int touchTest=Array.IndexOf(args,"-chennaiTouchTest");
        if(touchTest>=0&&touchTest+1<args.Length){StartCoroutine(TestThumbControls(args[touchTest+1]));return;}
#endif
        int film=Array.IndexOf(args,"-chennaiFilm");
        if(film>=0&&film+1<args.Length){StartCoroutine(Film(args[film+1]));return;}
        int waterReview=Array.IndexOf(args,"-chennaiWaterReview");
        if(waterReview>=0&&waterReview+1<args.Length)StartCoroutine(ReviewWater(args[waterReview+1]));
        int plants=Array.IndexOf(args,"-chennaiPlanting");
        if(plants>=0&&plants+1<args.Length)StartCoroutine(ReviewPlanting(args[plants+1]));
        int signals=Array.IndexOf(args,"-chennaiSignals");
        if(signals>=0&&signals+1<args.Length)StartCoroutine(ReviewSignals(args[signals+1]));
        int roaming=Array.IndexOf(args,"-chennaiRoaming");
        if(roaming>=0&&roaming+1<args.Length)StartCoroutine(ReviewRoaming(args[roaming+1]));
        if(Array.IndexOf(args,"-chennaiRoadMesh")>=0){StartCoroutine(RoadMeshTest());return;}
        if(at>=0 && at+1<args.Length)StartCoroutine(Tour(args[at+1]));
        int exercise=Array.IndexOf(args,"-chennaiRoadTest");
        if(exercise>=0&&exercise+1<args.Length)StartCoroutine(RoadTest(args[exercise+1]));
        int trace=Array.IndexOf(args,"-chennaiTrace");
        if(trace>=0 && trace+1<args.Length)StartCoroutine(ReviewTrace(args[trace+1]));
        int study=Array.IndexOf(args,"-chennaiStudy");
        if(study>=0 && study+1<args.Length)StartCoroutine(LandmarkReview(args[study+1],study:true));
        int weather=Array.IndexOf(args,"-chennaiWeather");
        if(weather>=0 && weather+1<args.Length)StartCoroutine(LandmarkReview(args[weather+1],weather:true));
        int lighting=Array.IndexOf(args,"-chennaiLighting");
        if(lighting>=0 && lighting+1<args.Length)StartCoroutine(LandmarkReview(args[lighting+1],lighting:true));
        int marina=Array.IndexOf(args,"-chennaiMarina");
        if(marina>=0&&marina+1<args.Length)StartCoroutine(LandmarkReview(args[marina+1],marina:true));
        int photos=Array.IndexOf(args,"-chennaiLandmarks");
        if(photos>=0 && photos+1<args.Length)StartCoroutine(LandmarkReview(args[photos+1]));
        int areas=Array.IndexOf(args,"-chennaiDistricts");
        if(areas>=0 && areas+1<args.Length)StartCoroutine(LandmarkReview(args[areas+1],true));
        int shops=Array.IndexOf(args,"-chennaiPlaces");
        if(shops>=0 && shops+1<args.Length)StartCoroutine(LandmarkReview(args[shops+1],places:true));
        int jobs=Array.IndexOf(args,"-chennaiWorkplaces");
        int checkout=Array.IndexOf(args,"-chennaiCheckout");
        if(checkout>=0&&checkout+1<args.Length)StartCoroutine(ReviewCheckout(args[checkout+1]));
        int dealers=Array.IndexOf(args,"-chennaiShowrooms");
        if(dealers>=0&&dealers+1<args.Length)StartCoroutine(ReviewShowrooms(args[dealers+1]));
        if(jobs>=0&&jobs+1<args.Length)StartCoroutine(ReviewWorkplaces(args[jobs+1]));
        int architecture=Array.IndexOf(args,"-chennaiArchitecture");
        if(architecture>=0&&architecture+1<args.Length)StartCoroutine(LandmarkReview(args[architecture+1],architecture:true));
        int streets=Array.IndexOf(args,"-chennaiStreets");
        if(streets>=0 && streets+1<args.Length)StartCoroutine(LandmarkReview(args[streets+1],streets:true));
    }
    void OnDestroy(){
        if(signalMesh)Destroy(signalMesh);
        DisposeVegetation();ReleaseWaterMap();ReleaseTrafficPool();
        ReleasePowertrain();ReleaseShowroomRigs();ReleaseImports();
        Destroy(clearGlass);Destroy(displayPane);
        if(southModel)Destroy(southModel.GetComponent<MeshFilter>().sharedMesh);
        foreach(var mesh in residentOutfits.Values)Destroy(mesh);
        if(models.TryGetValue("Actor_HeadLocal",out var localHead))Destroy(localHead);
        Destroy(coneMesh);ReleaseCockpit();RestoreWeather();
        RestoreLighting();
        if(activePipeline)activePipeline.shadowDistance=originalShadowRange;
        source?.Dispose();verge?.Dispose();districts?.Dispose();water?.Dispose();
        Destroy(shoreProfile);Destroy(logoSheet);Destroy(landCover);Cursor.lockState=CursorLockMode.None;
    }
    sealed class Fleet {
        public Transform body;
        public StreetCar variant;
        public MeshFilter shell;
        public Renderer finish;
        public float rolling;
        public Vector2 vehicleSize;
        public LineRun run;
        public BusRoute route;
        public UnityEngine.UI.Text[] signs;
        public string area;
        public int call,lastCall=-1;
        public float pause,stun,spin;
        public Vector3 drift,shove;
        public float metres,speed,loop,running,factor;
        public bool active;
        public Vector3 start,end;
        public int from,to;
        public int next;
        public float nextSpeed,nextOffset,cornerSpeed;
        public Vector3 enter,leave;
    }
    readonly List<Fleet> traffic=new();
    void SetupTraffic(){
        Coachwork();
        RailSetup();
        OpenTrafficPool();
        for(int i=0;i<104;i++){
            var key=motorPool[i%motorPool.Length];
            var body=NewVehicle(key);
            var npc=new Fleet{body=body,factor=.76f+.042f*(i%8)};
            if(key=="Rotate"){
                npc.shell=body.GetComponent<MeshFilter>();
                npc.finish=body.GetComponent<Renderer>();
            }
            traffic.Add(npc);
        }
    }
    void Transit(float dt){
        ConesStep(dt);StepSignals(dt);AnimateCity(dt);
        foreach(var line in railService)line.Step(dt);
        RiderImpacts(dt);
        MotorTraffic(dt);
        RollTraffic(dt);
    }
    enum Mode { Drive,Walk,Fly }
    Mode mode;
    Vector3 player;
    int target;
    float yaw,pitch,velocity,steer,roll,orbit,helpTime;
    bool map,hidden,review;
    readonly Vector4[] contacts=new Vector4[13];
    static Vector3 Forward(float angle)=>Quaternion.Euler(0,angle,0)*N;
    void Arrive(int i,bool direct=false){
        ResetDynamics();noticeUntil=0;nearestBus=null;avatar.downTime=0;carSlide=Vector3.zero;crashYaw=0;selection=-1;EndFare(false);
        routing=false;hint="";tour=false;target=i;var s=spots[i];player=s.Road;velocity=orbit=steer=0;pitch=10;
        yaw=s.angle;mode=Mode.Drive;map=false;helpTime=8;
        player.y=DeckHeight(player,Forward(yaw),true);
        Stream(player,true);Physics.SyncTransforms();
        if(direct)SafeArrival();
        ResetWater();
        PopulateParking();
        if(!direct && s.model.Length>0){
            car.SetPositionAndRotation(player+U*.035f,Quaternion.Euler(0,yaw,0));
            mode=Mode.Fly;LandmarkView(i,0);
        }
        foreach(var v in traffic){v.active=false;v.body.gameObject.SetActive(false);}
        spawnCenter=Vector3.positiveInfinity;
        foreach(var resident in people)resident.ready=false;
        nearPerson=-1;crowdTick=0;
        locality=null;SetCursor();ReadStreetName();CameraPose();
    }
    void SetCursor(){Cursor.lockState=TouchMode||map||mode==Mode.Drive||review||tour?CursorLockMode.None:CursorLockMode.Locked;}
    void ReturnCar(){
        ResetDynamics();mode=Mode.Drive;player=car.position;player.y+=submersion-.035f;yaw=car.eulerAngles.y;
        pitch=10;orbit=velocity=steer=0;Stream(player,true);ReadStreetName();enteredAt=Time.time;SetCursor();
    }
    void Move(Vector3 delta){
        if(mode==Mode.Fly){MoveStep(delta);return;}
        int count=Max(1,CeilToInt(delta.magnitude/.29f));
        for(int j=0;j<count;j++){
            var old=player;MoveStep(delta/count);
            if(old==player)break;
        }
    }
    void MoveStep(Vector3 delta){
        if(delta.sqrMagnitude<.0000001f)return;
        if(mode!=Mode.Fly){
            Vector3 next=player+delta;
            if(ObstacleImpact(next))return;
            if(mode==Mode.Drive)ScatterProps(next);
            if(mode==Mode.Walk&&Touches(car,next,.25f))return;
            if(mode==Mode.Walk)foreach(var t in parked)if(Touches(t,next,.25f)&& (next-t.position).sqrMagnitude<(player-t.position).sqrMagnitude){velocity=0;return;}
        }
        if(mode==Mode.Walk && Depth(player+delta)>.54f)return;
        if(mode==Mode.Drive){
            float radius=drivingExhibit?Max(.32f,driveBox.x-.035f):.9f;
            var axis=Forward(yaw)*(drivingExhibit?Max(.12f,driveBox.y-radius):1.31f);
            var centre=player+U*1.02f;
            if(Physics.CapsuleCast(centre-axis,centre+axis,radius,delta.normalized,out var hit,delta.magnitude+.016f)){
                Barrier(hit.point,hit.normal);
                return;
            }
        }else if(mode==Mode.Walk&&Physics.SphereCast(player+U*.91f,.31f,delta.normalized,out _,delta.magnitude+.04f))return;
        if(mode!=Mode.Fly){
            float h=DeckHeight(player+delta,delta,false,true);
            if(h==0)h=PromenadeHeight(player+delta);
            if(player.y>1 && h==0){velocity*=.24f;carSlide=default;return;}
            player.y=h;
        }
        player+=delta;player.x=Clamp(player.x,west+20,east-20);player.z=Clamp(player.z,south+20,north-20);
    }
    void Update(){
        if(!ready||review)return;
        var kb=Keyboard.current;var mouse=Mouse.current;
        if(TouchMode&&ReadTouchActions())return;
        if(previewSite!=null){SouthControls(kb,mouse);return;}
        ReadPads(mouse);
        SoundHorn(!hidden&&Down(Horn)||kb?.bKey.isPressed==true,Time.unscaledDeltaTime);
        if(kb==null&&Touchscreen.current==null)return;
        AdvanceWeather(Time.deltaTime);
        AdvanceLighting(Time.deltaTime);
        if(room){if(kb!=null||TouchMode)InteriorInput(kb,mouse);return;}
        if(!map && mode==Mode.Walk && (kb?.eKey.wasPressedThisFrame==true)){
            if(NearbyEntrance(out var entry))OpenInterior(entry);
            else Notify("Move closer to a doorway");
            return;
        }
        if(map){
            if((kb?.escapeKey.wasPressedThisFrame==true)){
                if(selection>=0)selection=-1;
                else{map=false;SetCursor();}
            }else if((kb?.enterKey.wasPressedThisFrame==true)){
                if(selection>=0)ChooseTrip(true);else if(found.Count>0)selection=found[0];
            }
            return;
        }
        if((kb?.tKey.wasPressedThisFrame==true)){
            if(!tour){Arrive(0);tour=true;shotTime=0;}
            else tour=false;
            SetCursor();
        }
        if(tour && ((kb?.rightArrowKey.wasPressedThisFrame==true) || (kb?.leftArrowKey.wasPressedThisFrame==true))){
            int step=(kb?.rightArrowKey.wasPressedThisFrame==true)?1:-1;
            Arrive(tourStops[(tourStops.IndexOf(target)+step+tourStops.Count)%tourStops.Count]);
            tour=true;shotTime=0;SetCursor();
        }
        if(tour && (Tap(Door)||(kb?.wKey.isPressed==true)||(kb?.aKey.isPressed==true)||(kb?.sKey.isPressed==true)||(kb?.dKey.isPressed==true)||(kb?.fKey.wasPressedThisFrame==true)||
            (kb?.eKey.isPressed==true)||(kb?.qKey.isPressed==true)||(kb?.cKey.wasPressedThisFrame==true)||(kb?.mKey.wasPressedThisFrame==true)||(kb?.escapeKey.wasPressedThisFrame==true)||
            (mouse!=null&&mouse.leftButton.wasPressedThisFrame))){tour=false;SetCursor();}
        if((kb?.mKey.wasPressedThisFrame==true)||(kb?.escapeKey.wasPressedThisFrame==true)){OpenGuide();return;}
        if((kb?.hKey.wasPressedThisFrame==true))hidden=!hidden;
        if((kb?.jKey.wasPressedThisFrame==true))ChangeWeather();
        if((kb?.lKey.wasPressedThisFrame==true))SwitchLight();
        else if((kb?.kKey.wasPressedThisFrame==true))cycling=!cycling;
        if((kb?.rKey.wasPressedThisFrame==true)){
            if(mode==Mode.Drive && (waterDepth>.05f||stranded)){RecoverVehicle();return;}
            if(routing)Directions(target);else Arrive(target);
        }
        if((kb?.xKey.wasPressedThisFrame==true)){routing=false;EndFare(false);}
        if((kb?.gKey.wasPressedThisFrame==true))OfferRide();
        if(mode==Mode.Drive&&(Tap(LightPad)||kb?.vKey.wasPressedThisFrame==true)){
            if(kb?.leftShiftKey.isPressed==true)manualLights=false;
            else ToggleLights();
        }
        if(!stranded && waterDepth<.48f)VehicleInput(kb,Min(.066f,Time.deltaTime));
        if((kb?.cKey.wasPressedThisFrame==true) && !stranded && waterDepth<.48f){
            if(mode==Mode.Fly)ReturnCar();
            else{player=cam.transform.position;mode=Mode.Fly;pitch=8;velocity=0;SetCursor();}
        }
        float dt=Min(.066f,Time.deltaTime);
        if(tour){
            shotTime+=dt;
            if(shotTime>=10){Arrive(tourStops[(tourStops.IndexOf(target)+1)%tourStops.Count]);tour=true;shotTime=0;SetCursor();}
            LandmarkView(target,shotTime);Transit(dt);CameraPose();return;
        }
        helpTime-=dt;
        var mouseDelta=TouchMode?lookDrag:mouse==null?Vector2.zero:mouse.delta.ReadValue()*.115f;
        float f=((kb?.wKey.isPressed==true)||(kb?.upArrowKey.isPressed==true)?1:0)-((kb?.sKey.isPressed==true)||(kb?.downArrowKey.isPressed==true)?1:0);
        float side=((kb?.dKey.isPressed==true)||(kb?.rightArrowKey.isPressed==true)?1:0)-((kb?.aKey.isPressed==true)||(kb?.leftArrowKey.isPressed==true)?1:0);
        f=Clamp(f+(Down(Gas)?1:0)-(Down(Back)?1:0),-1,1);
        side=Clamp(side+(Down(Right)?1:0)-(Down(Left)?1:0),-1,1);
        if(mode==Mode.Drive){
            float prior=velocity;
            braking=(kb?.spaceKey.isPressed==true)||Down(Stop)||f*velocity<0;
            if(TouchMode&&lookDrag!=Vector2.zero||mouse!=null && mouse.rightButton.isPressed)orbit+=mouseDelta.x;else orbit=LerpAngle(orbit,0,dt*5);
            DrivePowertrain(dt,f,side,braking);
            DriveGrip(dt,prior);
            yaw+=crashYaw*dt;crashYaw*=Exp(-4*dt);
            Move((Forward(yaw)*velocity+carSlide)*dt);carSlide*=Exp(-3.5f*dt);
            if(drivingExhibit)wheelTravel+=velocity*dt;
            else roll=Repeat(roll+velocity*dt*(car.name=="ApexGT"?161:171),360);
        }else{
            yaw+=mouseDelta.x;pitch=Clamp(pitch-mouseDelta.y,-84,84);
            float height=mode==Mode.Fly?((kb?.eKey.isPressed==true)?1:0)-((kb?.qKey.isPressed==true)?1:0):0;
            if(TouchMode){side+=stick.x;f+=stick.y;}
            var dir=Quaternion.Euler(0,yaw,0)*V(side,f,height);
            float pace=mode==Mode.Fly?((kb?.leftShiftKey.isPressed==true)?100:14):((kb?.leftShiftKey.isPressed==true)?6:2.45f);
            var before=player;
            Move(Vector3.ClampMagnitude(dir,1)*dt*pace);
            if(mode==Mode.Walk){
                this.pace=MoveTowards(this.pace,(player-before).magnitude/Max(.001f,dt),dt*24);
                if(dir.sqrMagnitude>.01f)walkYaw=MoveTowardsAngle(walkYaw,Atan2(dir.x,dir.z)*Rad2Deg,dt*500);
            }
            if(mode==Mode.Fly)player.y=Clamp(player.y,1.6f,340);
        }
        Stream(player,false);Transit(dt);Progress();CameraPose();
    }
    void CameraPose(){
        // Preserve sharp contact shadows while driving. Above the roofs the
        // nearest ground can be further away than the default shadow range.
        if(activePipeline){
            float range=lowDetail?Clamp(62+player.y*2,62,220):Clamp(90+Max(0,player.y-8)*3,90,410);
            if(Abs(range-activePipeline.shadowDistance)>5)activePipeline.shadowDistance=range;
        }
        if(mode!=Mode.Walk && avatar.root.gameObject.activeSelf)avatar.root.gameObject.SetActive(false);
        if(Time.time-lastStreet>.3f)ReadStreetName();
        ground.position=V(player.x,player.z,-.18f);
        if(mode==Mode.Drive){
            var heading=Forward(yaw);
            float grade=DeckHeight(player+heading,heading)-DeckHeight(player-heading,heading);
            float nose=Min(1.45f,submersion)*.19f;
            car.SetPositionAndRotation(player+U*(.035f-submersion),Quaternion.LookRotation(heading+U*(Clamp(grade*.5f,-.075f,.075f)-nose)));
            car.rotation*=Quaternion.Euler(springPitch,0,springRoll+BikeLean);
            if(drivingExhibit)UpdateShowroomRig(car,steer,wheelTravel,true);
            else foreach(Transform wheel in car){
                var p=wheel.localPosition;
                p.y=(car.name=="ApexGT"?.354f:.335f)+Clamp((p.z*springPitch-p.x*springRoll)*Deg2Rad,-.033f,.033f);
                wheel.localPosition=p;
                wheel.localRotation=Quaternion.Euler(-springPitch,p.z>0?steer*26:0,-springRoll)*Quaternion.Euler(roll,0,0);
            }
            Vector3 pivot=player+U*(drivingBike?1.24f:Max(1.36f,driveRoof*.8f));
            Vector3 dir=-Forward(yaw+orbit)*(drivingBike?5.25f:Max(7.1f,driveBox.y*3.1f))+U*(drivingBike?1.16f:1.6f);
            if(Physics.SphereCast(pivot,.25f,dir.normalized,out var hit,dir.magnitude))dir=dir.normalized*Max(.4f,hit.distance-.14f);
            cam.transform.position=pivot+dir;
            cam.transform.rotation=Quaternion.Euler(9,yaw+orbit,0);
        }else if(mode==Mode.Walk)WalkingView();
        else cam.transform.SetPositionAndRotation(player,Quaternion.Euler(pitch,yaw,0));
        VehicleLights();LightStreets();
        // In a street view or workplace orbit the car may be kilometres away.
        probe.transform.position=mode==Mode.Drive?car.position+U*1.6f:cam.transform.position;
        cityMaterial.SetVector("_ChennaiProbe",probe.transform.position);
        UpdateWaterMap(cam.transform.position);
        if(probe.texture)Shader.SetGlobalTexture("_RoadProbe",probe.texture);
        contacts[0]=new(car.position.x,car.position.z,car.forward.x,car.forward.z);
        int count=1;
        foreach(var t in parked){
            if(count>2)break;
            if((t.position-player).sqrMagnitude>50*50)continue;
            contacts[count++]=new(t.position.x,t.position.z,t.forward.x,t.forward.z);
        }
        foreach(var v in traffic){
            if(count==contacts.Length)break;
            if(!v.active || (v.body.position-player).sqrMagnitude>82*82 || v.body.name=="Scooter")continue;
            var p=v.body.position;var dir=v.body.forward;
            contacts[count++]=new(p.x,p.z,dir.x,dir.z);
        }
        while(count<contacts.Length)contacts[count++]=new(-55000,0,1,0);
        Shader.SetGlobalVectorArray("_Contact",contacts);
    }
    // Render the same tour camera even when the player has no visible window.
    IEnumerator LandmarkReview(string path,bool neighbourhoods=false,bool lighting=false,bool streets=false,bool weather=false,bool places=false,bool study=false,bool marina=false,bool architecture=false){
        review=true;tour=false;hidden=true;SetCursor();Directory.CreateDirectory(path);
        var targetTexture=new RenderTexture(1280,720,24);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        cam.targetTexture=targetTexture;
        void Capture(string name){
            if(!room)DrawGreenery();
            cam.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=targetTexture;
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(path,name+".png"),image.EncodeToPNG());
            Debug.Log("CHENNAI view "+name);
        }
        if(architecture){
            yield return ReviewArchitecture(Capture);
        }else if(marina){
            yield return ReviewMarina(Capture);
        }else if(study){
            yield return ReviewCity(path,Capture);
        }else if(places){
            yield return ReviewPlaces(Capture);
        }else if(streets){
            yield return ReviewStreets(Capture);
        }else if(weather){
            yield return ReviewWeather(Capture);
        }else if(lighting){
            yield return ReviewLighting(Capture);
        }else if(neighbourhoods){
            foreach(var (name,x,z,angle) in new[]{
                ("Mylapore",7360,3720,94),("George Town",8922,10188,118),
                ("Anna Nagar",796,9763,66),("Triplicane",8144,6685,103),
                ("Guindy",1368,959,18),("Adyar",6268,714,334),
                ("Velachery",2116,-3582,347),("Perambur",4558,12471,123),
                ("Tambaram",-9215,-8349,54),("Chromepet",-6382,-5289,19),
                ("Nungambakkam",4392,6866,125),("Thiruvanmiyur",6989,-1560,284)
            }){
                mode=Mode.Fly;player=V(x,z,112);yaw=angle;pitch=32;
                Stream(player,true);CameraPose();
                yield return null;
                Capture(name);
                yield return null;
            }
        }else foreach(int id in tourStops){
            Arrive(id);
            var place=spots[id];
            if(mode!=Mode.Fly || models[place.model].vertexCount<100)throw new InvalidDataException(place.model);
            yield return null;
            Capture(place.model);
            yield return null;
        }
        cam.targetTexture=null;
        Destroy(image);Destroy(targetTexture);
        Debug.Log(architecture?"CHENNAI ARCHITECTURE COMPLETE":marina?"CHENNAI MARINA COMPLETE":study?"CHENNAI STUDY COMPLETE":weather?"CHENNAI WEATHER COMPLETE":lighting?"CHENNAI LIGHTING COMPLETE":places?"CHENNAI PLACES COMPLETE":streets?"CHENNAI STREETS COMPLETE":neighbourhoods?"CHENNAI DISTRICTS COMPLETE":"CHENNAI LANDMARKS COMPLETE");Application.Quit();
    }
    void CaptureReviewFrame(string folder,string name,int width=1280,int height=720){
        if(!room)DrawGreenery();
        var texture=RenderTexture.GetTemporary(width,height,24);
        var previous=RenderTexture.active;
        var targetBefore=cam.targetTexture;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=texture;cam.Render();RenderTexture.active=texture;
            image.ReadPixels(new Rect(0,0,width,height),0,0);
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        }finally{
            RenderTexture.active=previous;cam.targetTexture=targetBefore;
            Destroy(image);RenderTexture.ReleaseTemporary(texture);
        }
    }
    IEnumerator Tour(string path){
        void Picture(string file){
            if(Application.isBatchMode)CaptureReviewFrame(path,Path.GetFileNameWithoutExtension(file));
            else ScreenCapture.CaptureScreenshot(file);
        }
        void Verify(bool ok,[System.Runtime.CompilerServices.CallerLineNumber]int line=0){if(!ok)Debug.LogError("CHENNAI check failed at "+line);}
        review=true;tour=false;SetCursor();Directory.CreateDirectory(path);
        foreach(int i in new[]{0,1,2,3,4,5,6,7,8,9,10}){
            Arrive(i);
            for(int j=0;j<15;j++){Transit(.08f);CameraPose();yield return null;}
            Picture(Path.Combine(path,i+".png"));
            Debug.Log("CHENNAI visit "+spots[i].name+" "+player);
            yield return null;
        }
        Arrive(6);
        for(int i=0;i<12;i++){Transit(.1f);CameraPose();yield return null;}
        int active=traffic.FindAll(v=>v.active).Count;
        Verify(active>50);Debug.Log("STREETS active vehicles "+active);
        Verify(models.ContainsKey("Shop11")&&models.ContainsKey("Home11"));
        var origin=player;
        for(int i=0;i<30;i++){Move(Forward(yaw)*.25f);CameraPose();yield return null;}
        Verify((player-origin).magnitude>7);Debug.Log("CHENNAI drive distance "+(player-origin).magnitude);
        Verify(ExitCar());CameraPose();yield return null;
        Picture(Path.Combine(path,"walk.png"));yield return null;
        var previous=car;
        Verify(ClosestDoor()==car);
        Interact(car,true,true,.016f);
        Verify(mode==Mode.Drive && car==previous);
        Verify(ExitCar());
        var parkedCar=parked.Find(t=>!owned.Contains(t));
        Verify(parkedCar!=null);
        if(parkedCar!=null){
            player=parkedCar.position+parkedCar.right*1.65f;
            Verify(ClosestDoor()==parkedCar);
            Interact(parkedCar,true,true,.5f);Verify(mode==Mode.Walk);
            Interact(parkedCar,false,true,.95f);
            Verify(mode==Mode.Drive&&car==parkedCar&&parked.Contains(previous));
            Debug.Log("CHENNAI checked walk, enter, hold and steal");
        }
        Directions(7);Verify(routing&&remaining>12000);
        Debug.Log("CHENNAI directions "+remaining+" m "+network.path.Count+" nodes");CameraPose();yield return null;
        Picture(Path.Combine(path,"route.png"));yield return null;
        Verify(!AtSea(spots[6].Pin) && !AtSea(spots[7].Pin) && AtSea(V(10200,-50)));
        OpenGuide();yield return null;Picture(Path.Combine(path,"map.png"));
        yield return null;map=false;
        if(routing && network.path.Count>15){
            float original=remaining;
            for(int i=1;i<=12;i++){
                player=network.path[i];
                yaw=Quaternion.LookRotation(network.path[i+1]-player).eulerAngles.y;
                Progress();
            }
            Verify(remaining<original && segment>=10);
            Stream(player,true);CameraPose();yield return null;
            Picture(Path.Combine(path,"guidance.png"));yield return null;
            player=network.path[16]+V(130,0);
            lastRoute=Time.time-4;Progress();
            Verify(routing && Time.time-lastRoute<1);
            Debug.Log("CHENNAI checked route progress and recalculation");
        }
        Arrive(6);
        network.shortest=false;Directions(7);float fast=network.suffix[0];
        network.shortest=true;Directions(7);
        Debug.Log("STREETS fastest "+fast+" shortest "+network.suffix[0]);
        Verify(network.suffix[0]<=fast+1);
        // Player test runs at 1280x720. Send pointer-up events through the same
        // hit testing and inverse projection as the interactive map.
        OpenGuide();TestMapClick(882,349);Verify(map&&selection==pinID);
        ChooseTrip(true);Verify(!map&&target==pinID&&routing);
        OpenGuide();TestMapClick(1107,157);Verify(map&&selection==3);
        Picture(Path.Combine(path,"choose.png"));yield return null;
        ChooseTrip(false);Verify(!map&&target==3&&!routing&&mode==Mode.Drive && (player-spots[3].Road).magnitude<35);
        Arrive(6);
        for(int i=0;i<6;i++)Verify(icons[i].width>100);
        Debug.Log("STREETS verified map pin, landmark selection and both route modes");
        var originStreet=player;int shots=0;
        foreach(var group in facades.Values){
            foreach(var bay in group){
                if(shots>=4)break;
                if(!bay.retail || (bay.center-originStreet).sqrMagnitude>155*155)continue;
                var eye=bay.center+bay.normal*6.3f+U*.39f+Vector3.Cross(U,bay.normal)*2.34f;
                if(Physics.Linecast(eye,bay.center+bay.normal*.25f)||Physics.CheckSphere(eye,.87f))continue;
                if(Vector3.Dot(-sun.transform.forward,bay.normal)<.06f)continue;
                mode=Mode.Fly;player=eye;
                yaw=Quaternion.LookRotation(bay.center-eye).eulerAngles.y;pitch=-5;hidden=true;CameraPose();yield return null;
                Picture(Path.Combine(path,"front"+shots+".png"));yield return null;shots++;
            }
        }
        Debug.Log("STREETS clear shop cameras "+shots);
        hidden=false;Arrive(7);
        nearPerson=0;OfferRide();Verify(passenger>=0&&routing);
        if(passenger>=0){player=spots[drop].Road;velocity=0;RiderImpacts(.04f);Verify(earned>0&&passenger<0);}
        var dummy=traffic[0];mode=Mode.Drive;velocity=14;yaw=0;
        dummy.body.SetPositionAndRotation(player+N*3.8f,Quaternion.identity);
        dummy.running=0;dummy.shove=default;
        Verify(HitCar(dummy,player+N*.19f)&&velocity<14&&dummy.running>0);
        dummy.body.position+=U*7;
        Verify(!HitCar(dummy,player+N*.19f));
        crowd[0].root.gameObject.SetActive(true);crowd[0].root.position=player+N*2;crowd[0].downTime=0;
        Verify(PersonHit(0,player,N,new(.98f,2.1f),N*11)&&crowd[0].downTime>1);
        Debug.Log("MOBILITY impact, grade separation, pedestrian and passenger checks finished");
        void View(Vector3 focus,Vector3 view){
            mode=Mode.Fly;player=view;Stream(player,true);
            var rot=Quaternion.LookRotation(focus-view);
            yaw=rot.eulerAngles.y;pitch=rot.eulerAngles.x;CameraPose();
        }
        int bridge=Array.FindIndex(spots,p=>p!=null&&p.name=="Kathipara Interchange Flyover"&&p.group=="Flyover");
        Verify(bridge>0);
        if(bridge>0){
            Arrive(bridge,true);Verify(player.y>2);
            Debug.Log("MOBILITY bridge "+player);
            var crossing=player;
            for(int j=0;j<26;j++)Move(Forward(yaw)*.28f);
            Debug.Log("MOBILITY driven on deck "+(player-crossing).magnitude+" m height "+player.y);
            Verify((player-crossing).magnitude>6&&player.y>2);
            helpTime=0;noticeUntil=0;
            View(crossing,crossing+V(76,-115,62));yield return null;
            Picture(Path.Combine(path,"bridge.png"));yield return null;
        }
        hidden=true;
        foreach(bool metro in new[]{true,false}){
            var run=railService.Find(r=>r.metro==metro&&r.Length>2100);
            Verify(run!=null);if(run==null)continue;
            var first=run.coaches[0];var before=first.position;
            for(int i=0;i<25;i++)run.Step(.1f);
            Verify((first.position-before).sqrMagnitude>4);
            View(first.position-first.forward*19+U,first.position+first.right*25+first.forward*21+U*8);
            yield return null;Picture(Path.Combine(path,metro?"metro.png":"rail.png"));yield return null;
        }
        var demo=buses.Find(b=>b.route.calls.Length>2&&b.route.number.Length>0&&b.run.Length>4500);
        Verify(demo!=null);
        if(demo!=null){
            demo.metres=demo.route.calls[0].m-14;demo.call=0;demo.pause=0;demo.running=4;
            player=demo.run.Sample(demo.metres);BusStep(.15f);BusStep(.15f);
            SetBoards(demo);Verify(demo.signs[0].text.Contains(demo.route.number));
            hidden=false;nearestBus=demo;noticeUntil=0;helpTime=0;
            target=Array.FindIndex(spots,p=>p!=null && p.name=="Otteri");if(target<0)target=7;
            var bus=demo.body;
            View(bus.position+U*1.8f,bus.position+bus.forward*11-bus.right*3.1f+U*2.43f);
            yield return null;Picture(Path.Combine(path,"bus.png"));yield return null;
            Debug.Log("MOBILITY bus "+demo.route.number+" "+demo.route.origin+" to "+demo.route.destination+" near "+demo.area);
        }
        Arrive(0,true);Verify(locality.name=="Park Town");
        var initialArea=locality;
        helpTime=0;
        foreach(var point in signChecks){
            Verify(ReviewSign(point));
            for(int i=0;i<5;i++){Transit(.05f);yield return null;}
            Picture(Path.Combine(path,"sign"+RoundToInt(point.x)+".png"));yield return null;
        }
        Verify(locality!=initialArea);
        Debug.Log("STREETS checked locality changes and road signs");
        for(int i=0;i<8;i++)yield return null;
        Debug.Log("CHENNAI TOUR COMPLETE");Application.Quit();
    }
}
