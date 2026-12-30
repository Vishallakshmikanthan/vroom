using System;
using System.Collections.Generic;
using System.IO;
using LivingCity;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // --- Verified Round 2 coordinates (Triplicane, Marina Midnight loop & Airport) ---
    static readonly Vector3[] MarinaLoopGates={
        V(9060.47f,7098.55f), // Gate 1: Triumph of Labour (North Marina)
        V(8721.90f,6941.90f), // Gate 2: M. A. Chidambaram Stadium (Chepauk)
        V(8637.25f,6399.65f), // Gate 3: Surya Fuel Chicane (Triplicane)
        V(8891.34f,6026.95f)  // Gate 4: Marina Beach Finish
    };
    static readonly string[] MarinaGateNames={
        "Triumph of Labour","Chepauk Stadium","Surya Fuel Chicane","Marina Finish"
    };
    static readonly Vector3[] NightDriveWaypoints={
        V(8891.34f,6026.95f), // Marina Beach
        V(9060.47f,7098.55f), // Triumph of Labour
        V(8666.74f,4799.85f)  // Gandhi Statue, Marina
    };

    // Named neighbourhood residents (separate from ambient street crowd; reserved during scenes).
    Drive.Walker npcLakshmi,npcMeenakshi,npcDurga,npcKrishna,npcVikram;
    Transform raceGateProp,parcelProp,groceryProp;
    Transform rivalCar,pursuerCar;
    bool livingPropsLoaded;
    int airportSpotId=-1;

    // Practice replay isolation state.
    bool practiceMode;
    string practiceSnapshot;
    MissionId practiceMission;

    // M04 / Race Practice runtime state.
    bool inMarinaRace,raceIsPractice;
    int raceGateIndex;
    float raceElapsed,raceTimeLimit=155f;
    readonly List<Vector3> rivalPath=new();
    int rivalPathIndex;
    Vector3 rivalPos;
    float rivalYaw;

    // M05 Pursuit runtime state.
    bool inPursuit;
    Vector3 pursuerPos;
    float pursuerYaw,pursuerSpeed,evadeTimer,boxInTimer;
    int pursuitHits;

    // Madras Meter FM Radio pilot state.
    float radioBannerTimer;
    string radioHeadline="",radioSub="";


    // Story clock sync (2 real minutes = 1 game hour during Living City story play).
    const double StorySecondsPerHour=120.0;

    void LoadLivingProps(){
        if(livingPropsLoaded)return;
        string path=FileAt("LivingProps.gz");
        if(File.Exists(path)){
            try{
                using var file=File.OpenRead(path);
                ReadModels(file);
                livingPropsLoaded=true;
            }catch(Exception e){
                Debug.LogWarning("LivingProps.gz load skipped: "+e.Message);
            }
        }
        if(models.ContainsKey("RaceGate")){
            raceGateProp=Model("RaceGate",Vector3.zero,0);
            raceGateProp.gameObject.SetActive(false);
        }
        if(models.ContainsKey("CourierParcel")){
            parcelProp=Model("CourierParcel",Vector3.zero,0);
            parcelProp.gameObject.SetActive(false);
        }
        if(models.ContainsKey("GroceryCrate")){
            groceryProp=Model("GroceryCrate",Vector3.zero,0);
            groceryProp.gameObject.SetActive(false);
        }
    }

    Drive.Walker CreateNamedNpc(string name,string hex,float scale,int outfitVariant){
        var rig=Instantiate(walker);
        rig.name=name;
        foreach(var piece in rig.GetComponentsInChildren<MeshFilter>(true)){
            var mesh=piece.sharedMesh;
            if(piece.name=="Actor_Head"&&models.TryGetValue("Actor_HeadLocal",out var alt))mesh=alt;
            if(mesh&&mesh.isReadable)piece.sharedMesh=Drive.Outfit(mesh,outfitVariant,piece.name,residentOutfits);
        }
        var w=new Drive.Walker(rig,hex,scale);
        rig.gameObject.SetActive(false);
        return w;
    }

    void SetupChapterWorld(){
        LoadLivingProps();
        airportSpotId=Array.FindIndex(spots,p=>p!=null&&p.name!=null&&p.name.Contains("International Airport"));
        if(airportSpotId<0)airportSpotId=Min(17,spots.Length-1);

        if(npcLakshmi==null){
            npcLakshmi=CreateNamedNpc("Lakshmi","a64e74",.93f,1);
            npcMeenakshi=CreateNamedNpc("Meenakshi","359c99",.91f,2);
            npcDurga=CreateNamedNpc("Durga","2c3a47",.96f,3);
            npcKrishna=CreateNamedNpc("Krishna","326480",.99f,0);
            npcVikram=CreateNamedNpc("Vikram","6b2226",1.01f,3);
        }
        if(rivalCar==null){
            rivalCar=Instantiate(gt);
            rivalCar.name="RivalGT";
            var paint=new MaterialPropertyBlock();
            paint.SetColor("_Paint",C(0x1db89e));
            paint.SetVector("_CarState",new Vector4(1,1,0,1));
            rivalCar.GetComponent<Renderer>().SetPropertyBlock(paint);
            rivalCar.gameObject.SetActive(false);
        }
        if(pursuerCar==null){
            pursuerCar=models.ContainsKey("SUV")?Model("SUV",Vector3.zero,0):Instantiate(sedan);
            pursuerCar.name="ClientPursuer";
            var paint=new MaterialPropertyBlock();
            paint.SetColor("_Paint",C(0x5c1418));
            paint.SetVector("_CarState",new Vector4(1,1,0,2));
            pursuerCar.GetComponent<Renderer>().SetPropertyBlock(paint);
            pursuerCar.gameObject.SetActive(false);
        }
        if(!MissionCatalog.Validate(out var catalogErrors))
            foreach(var err in catalogErrors)Debug.LogError("MISSION CATALOG ERROR: "+err);
    }

    void SyncClockFromStory(){
        if(story==null)return;
        lightHour=story.clockHour;
        ApplyLighting();
    }

    void AdvanceStoryClock(float dt){
        if(story==null||map||sheet!=Sheet.None||InCutscene||tour)return;
        float hours=(float)(dt/(cycling?SecondsPerHour:StorySecondsPerHour));
        int oldDay=story.day;
        story.AdvanceClock(hours);
        lightHour=story.clockHour;
        ApplyLighting();
        if(story.day!=oldDay){
            SaveStory();
            if(story.chapterPayoffDelivered)QueueRadioBulletin(true);
        }
    }

    void SetStoryTime(float targetHour,bool nextMorning=false){
        if(story==null)return;
        int oldDay=story.day;
        if(nextMorning)story.SleepUntilMorning();
        else story.SkipToHour(targetHour);
        SyncClockFromStory();
        SaveStory();
        if(story.day!=oldDay&&story.chapterPayoffDelivered)QueueRadioBulletin(true);
    }

    // Named resident placement & prop markers (never duplicates residents, hides in rooms/fly/tour).
    void UpdateNamedResidents(float dt){
        if(story==null||npcLakshmi==null)return;
        bool hide=room||tour||mode==Mode.Fly;
        void PlaceNpc(Drive.Walker npc,Vector3 pos,bool show){
            if(hide||!show||(player-pos).sqrMagnitude>110*110){
                npc.root.gameObject.SetActive(false);return;
            }
            var lookDir=Flat(player-pos);
            float ang=lookDir.sqrMagnitude>.01f?Atan2(lookDir.x,lookDir.z)*Rad2Deg:0;
            npc.Pose(pos,ang,0,dt);
        }
        foreach(var id in ResidentLines.Cast)
            if(id!=ResidentId.Madhavan)PlaceResident(id,story.Routine(id),dt);
        residentCut=false;
        bool showVikram=story.StateOf(MissionId.M05_WrongParcel) is MissionState.Available or MissionState.Offered or MissionState.Active;
        Vector3 vikramSpot=story.StepOf(MissionId.M05_WrongParcel)==3&&story.m05Branch==M05Branch.ProtectedClient
            ?Lane(LaneSite.Fuel).Pin+E*.9f:Lane(LaneSite.Stand).Pin-N*1.2f+E*.9f;
        PlaceNpc(npcVikram,vikramSpot,showVikram);

        // Place additive Blender props at active pickup/drop sites.
        if(groceryProp){
            bool showCrate=!hide&&((story.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Active&&story.StepOf(MissionId.M02_TeaKadaiTalks)==1)
                ||(story.StateOf(MissionId.Act_GroceryRun)==MissionState.Active&&story.StepOf(MissionId.Act_GroceryRun)==0));
            groceryProp.gameObject.SetActive(showCrate);
            if(showCrate)groceryProp.SetPositionAndRotation(Lane(LaneSite.Grocery).Pin+E*.75f,Quaternion.Euler(0,18,0));
        }
        if(parcelProp){
            bool m05Parcel=story.StateOf(MissionId.M05_WrongParcel)==MissionState.Active&&story.StepOf(MissionId.M05_WrongParcel)==1;
            bool jobParcel=story.StateOf(MissionId.Act_ParcelJob)==MissionState.Active&&story.StepOf(MissionId.Act_ParcelJob)==0;
            bool showParcel=!hide&&(m05Parcel||jobParcel);
            parcelProp.gameObject.SetActive(showParcel);
            if(showParcel){
                var site=m05Parcel?LaneSite.Garage:story.parcelPickup;
                parcelProp.SetPositionAndRotation(Lane(site).Pin+E*.7f+N*.4f,Quaternion.Euler(0,-22,0));
            }
        }
    }

    // --- M04 Marina Midnight Race & Race Practice ---
    void PositionRaceGate(int gateIdx){
        if(!raceGateProp)return;
        if(!inMarinaRace||gateIdx<0||gateIdx>=MarinaLoopGates.Length){
            raceGateProp.gameObject.SetActive(false);return;
        }
        var p=MarinaLoopGates[gateIdx];
        p.y=DeckHeight(p,Forward(yaw),true);
        var prev=gateIdx==0?Lane(LaneSite.Marina).Road:MarinaLoopGates[gateIdx-1];
        var fwd=Flat(p-prev);
        float ang=fwd.sqrMagnitude>.1f?Atan2(fwd.x,fwd.z)*Rad2Deg:0;
        raceGateProp.SetPositionAndRotation(p,Quaternion.Euler(0,ang,0));
        raceGateProp.gameObject.SetActive(true);
    }

    void RouteToWorldPoint(Vector3 worldRoad,string label){
        if(mode==Mode.Fly)ReturnCar();
        tour=false;map=false;
        network??=new Network();
        var node=network.node[network.Nearest(worldRoad)];
        spots[pinID]=new Place{name=label,source="mission-gate",group="Objective",model="",
            x=worldRoad.x,z=worldRoad.z,sx=node.x,sz=node.z};
        Directions(pinID);
    }

    void BuildRivalRoute(){
        rivalPath.Clear();
        rivalPathIndex=0;
        var prev=Lane(LaneSite.Marina).Road;
        for(int g=0;g<MarinaLoopGates.Length;g++){
            if(network.Find(prev,MarinaLoopGates[g],default)){
                foreach(var pt in network.path)rivalPath.Add(pt);
            }else rivalPath.Add(MarinaLoopGates[g]);
            prev=MarinaLoopGates[g];
        }
        rivalPos=Lane(LaneSite.Marina).Road+Forward(Lane(LaneSite.Marina).angle+90)*2.4f;
        rivalYaw=Lane(LaneSite.Marina).angle;
    }

    void BeginMarinaLoop(bool isPractice){
        if(!isPractice&&!story.StartM04Race(story.clockHour)){
            Say("Durga","Iruttu aagattum Arjun! Durga Motors-la time skip panni 8 PM-kku vaa.",
                "Marina Midnight runs after dark (19:00-05:00). Drop by Durga Motors to skip to 20:00.");
            SaveStory();return;
        }
        if(isPractice&&!story.StartRacePractice())return;
        inMarinaRace=true;
        raceIsPractice=isPractice;
        raceGateIndex=0;
        raceElapsed=0;
        raceTimeLimit=165f;
        BuildRivalRoute();
        if(rivalCar){
            rivalCar.SetPositionAndRotation(rivalPos+U*.04f,Quaternion.Euler(0,rivalYaw,0));
            rivalCar.gameObject.SetActive(true);
        }
        PositionRaceGate(0);
        RouteToWorldPoint(MarinaLoopGates[0],"Gate 1   /   "+MarinaGateNames[0]);
        Notify(isPractice?"Practice lap started   /   4 Marina gates":"Marina Midnight GO!   /   Beat Durga's rival");
        SaveStory();
    }

    void CleanupRace(){
        inMarinaRace=false;
        if(raceGateProp)raceGateProp.gameObject.SetActive(false);
        if(rivalCar)rivalCar.gameObject.SetActive(false);
    }

    void UpdateMarinaRace(float dt){
        if(!inMarinaRace)return;
        if(room||mode!=Mode.Drive||stranded){
            CleanupRace();
            if(!raceIsPractice){
                story.SuspendM04();SaveStory();
                Notify("Race suspended   /   Return to Marina start line in your car");
            }
            return;
        }
        raceElapsed+=dt;
        // Advance Rival GT smoothly along the Marina loop.
        if(rivalCar&&rivalPathIndex<rivalPath.Count){
            float rivalSpeed=raceIsPractice?17.5f:19.2f;
            var goal=rivalPath[rivalPathIndex];
            var delta=Flat(goal-rivalPos);
            float step=rivalSpeed*dt;
            if(delta.magnitude<=step+1.5f){
                rivalPos=goal;rivalPathIndex++;
            }else{
                rivalPos+=delta.normalized*step;
                rivalYaw=MoveTowardsAngle(rivalYaw,Atan2(delta.x,delta.z)*Rad2Deg,dt*220);
            }
            rivalPos.y=DeckHeight(rivalPos,Forward(rivalYaw),true);
            rivalCar.SetPositionAndRotation(rivalPos+U*.04f,Quaternion.Euler(0,rivalYaw,0));
        }

        // Check if player crossed active checkpoint gate.
        var gate=MarinaLoopGates[raceGateIndex];
        if(Flat(player-gate).sqrMagnitude<26*26){
            raceGateIndex++;
            if(raceGateIndex>=MarinaLoopGates.Length){
                bool rivalAlreadyFinished=rivalPathIndex>=rivalPath.Count;
                CompleteMarinaRace(!rivalAlreadyFinished&&raceElapsed<=raceTimeLimit);
                return;
            }
            PositionRaceGate(raceGateIndex);
            RouteToWorldPoint(MarinaLoopGates[raceGateIndex],$"Gate {raceGateIndex+1}   /   {MarinaGateNames[raceGateIndex]}");
            Notify($"Gate {raceGateIndex}/4 cleared!   Next: {MarinaGateNames[raceGateIndex]}");
        }else if(raceElapsed>raceTimeLimit||(rivalPathIndex>=rivalPath.Count&&!raceIsPractice)){
            CompleteMarinaRace(false);
        }
    }

    void CompleteMarinaRace(bool won){
        float lap=raceElapsed;
        bool isPractice=raceIsPractice;
        CleanupRace();
        routing=false;
        if(isPractice){
            story.FinishRacePractice(lap);
            SaveStory();
            Say("Durga",$"Practice mudinjudhu! Lap {lap:0.0}s. Best: {story.bestLapSeconds:0.0}s.",
                $"Practice loop complete in {lap:0.0}s (Best: {story.bestLapSeconds:0.0}s). Main story outcome unchanged.");
            return;
        }
        story.FinishM04(won,lap);
        SaveStory();
        if(won){
            StartScene(player,new[]{
                new SceneBeat("Durga",$"Mass drive Arjun! {lap:0.0}s-la Marina loop-a mudichitta. Rival-kooda unna madhikkuraan.",
                    $"Incredible run, Arjun! You took the Marina loop in {lap:0.0}s and earned the rival crew's respect."),
                new SceneBeat("Durga","Rs 250 prize + GT keys unakku. Adutha message vanthirukku — Vikram unna theduraan.",
                    "Rs 250 prize and garage respect are yours. Race practice is unlocked, and Vikram just messaged you for a parcel job.")
            },()=>{if(practiceMode)EndPracticeReplay();});
        }else{
            StartScene(player,new[]{
                new SceneBeat("Durga","Paravaala Arjun! First midnight run-la close-aa vandha. Practice open aayiduchu — rematch podalaam.",
                    "Don't sweat the loss, Arjun! Race Practice is now open at Durga Motors whenever you want a rematch."),
                new SceneBeat("Durga","Rs 75 entry bonus vaangikko. Story nikkala — Vikram Krishna Dispatch-la unna paakka solraan.",
                    "Take Rs 75 for showing up. Your story still moves forward — Vikram is asking for you at Krishna Dispatch.")
            },()=>{if(practiceMode)EndPracticeReplay();});
        }
    }

    // --- M05 Pursuing Fixer Vehicle & Checkpoint Retry ---
    void BeginM05Pursuit(){
        inPursuit=true;
        evadeTimer=0;
        boxInTimer=0;
        pursuitHits=0;
        var origin=Lane(LaneSite.Garage).Road;
        var ang=Lane(LaneSite.Garage).angle;
        pursuerPos=origin-Forward(ang)*22f;
        pursuerPos.y=DeckHeight(pursuerPos,Forward(ang),true);
        pursuerYaw=ang;
        pursuerSpeed=8f;
        if(pursuerCar){
            pursuerCar.SetPositionAndRotation(pursuerPos+U*.04f,Quaternion.Euler(0,pursuerYaw,0));
            pursuerCar.gameObject.SetActive(true);
        }
        Notify("Client's fixer is chasing you!   Open 165 m gap to evade!");
    }

    void CleanupPursuit(){
        inPursuit=false;
        if(pursuerCar)pursuerCar.gameObject.SetActive(false);
    }

    void OnLivingCollision(float closingSpeed){
        if(closingSpeed>=4.5f)PauseForImpact();
        if(!inPursuit||closingSpeed<4.5f)return;
        pursuitHits++;
        if(pursuitHits>=3)TriggerM05WreckRetry("Vehicle wrecked during pursuit!");
    }

    void TriggerM05WreckRetry(string reason){
        CleanupPursuit();
        story.SuspendM05();
        SaveStory();
        speaker="Checkpoint   /   M05 Decision";
        line=reason+" Thirumba decision checkpoint-la irundhu try pannalaama?";
        translation=reason+" Retry cleanly from the M05 decision checkpoint outside Durga Motors.";
        sheet=Sheet.CheckpointRetry;
    }

    void ExecuteM05CheckpointRetry(){
        Arrive(Id(LaneSite.Garage),true);
        story.RetryM05Checkpoint();
        SaveStory();
        BeginM05Pursuit();
    }

    void UpdateM05Pursuit(float dt){
        if(!inPursuit)return;
        if(room||tour||mode==Mode.Fly){
            CleanupPursuit();
            story.SuspendM05();SaveStory();
            return;
        }
        if(stranded){
            TriggerM05WreckRetry("Car stranded during pursuit!");return;
        }
        var toPlayer=Flat(player-pursuerPos);
        float dist=toPlayer.magnitude;
        if(dist>1f){
            var dir=toPlayer/dist;
            float targetSpeed=Clamp(Abs(velocity)+5.5f,11f,27f);
            pursuerSpeed=MoveTowards(pursuerSpeed,targetSpeed,dt*9f);
            float step=pursuerSpeed*dt;
            var next=pursuerPos+dir*step;
            if(!Physics.SphereCast(pursuerPos+U,.85f,dir,out _,step+.4f)&&!AtSea(next)){
                pursuerPos=next;
            }else{
                var side=Vector3.Cross(U,dir);
                var alt=pursuerPos+side*step;
                if(!Physics.SphereCast(pursuerPos+U,.85f,side,out _,step+.4f))pursuerPos=alt;
            }
            pursuerPos.y=DeckHeight(pursuerPos,dir,true);
            pursuerYaw=MoveTowardsAngle(pursuerYaw,Atan2(dir.x,dir.z)*Rad2Deg,dt*260);
            if(pursuerCar)pursuerCar.SetPositionAndRotation(pursuerPos+U*.04f,Quaternion.Euler(0,pursuerYaw,0));
        }

        // Check contact / boxed-in arrest condition.
        if(dist<5.5f){
            pursuitHits++;
            if(pursuitHits>=3){TriggerM05WreckRetry("Pursuer rammed your car!");return;}
            pursuerPos-=toPlayer.normalized*4.5f;
        }
        if(dist<11f&&Abs(velocity)<2.2f){
            boxInTimer+=dt;
            if(boxInTimer>=4f){TriggerM05WreckRetry("Fixer boxed you in!");return;}
        }else boxInTimer=Max(0,boxInTimer-dt*2f);

        // Check evasion success (only counts while driving!).
        if(mode==Mode.Drive&&(dist>165f||(dist>110f&&Physics.Linecast(pursuerPos+U*1.4f,player+U*1.4f)))){
            evadeTimer+=dt*(dist>165f?2.5f:1f);
            if(evadeTimer>=5f){
                CleanupPursuit();
                story.OnM05Evaded();
                SaveStory();
                var contactSite=story.M05ContactSite;
                extraGoal=-1;Directions(Id(contactSite));
                Speak("Arjun",contactSite==LaneSite.Tea?"Meet Madhavan at the tea stall.":"Meet Vikram at the fuel stop.",contactSite==LaneSite.Tea?"meetFriend":"meetClient");
                Notify("Pursuer lost!   Meet your contact at "+Lane(contactSite).name);
            }
        }else evadeTimer=Max(0,evadeTimer-dt);
    }

    // --- Airport Request & Nighttime Drive Updates ---
    float airportDriven;
    Vector3 airportLast;
    void UpdateSideActivities(float dt){
        if(story==null||room||tour||mode==Mode.Fly)return;
        // Meenakshi's Airport Request completion when driving to Chennai International Airport.
        if(story.StateOf(MissionId.Side_AirportRequest)==MissionState.Active&&story.StepOf(MissionId.Side_AirportRequest)==1
            &&mode==Mode.Drive&&airportSpotId>=0){
            float step=Flat(player-airportLast).magnitude;
            airportLast=player;
            if(step<6)airportDriven+=step;
            var airportRoad=spots[airportSpotId].Road;
            if(airportDriven>=25&&Flat(player-airportRoad).sqrMagnitude<36*36&&Abs(velocity)<3f){
                story.CompleteAirport();
                SaveStory();
                routing=false;
                Say("Meenakshi   /   + Rs 300","Time-kku vanthutom Arjun! Romba nandri paa — indha Rs 300 vechukko.",
                    "Right on time for my flight! Thank you so much, Arjun — here's Rs 300.");
            }
        }
        // Scenic Nighttime Drive along Marina Beach Road.
        if(story.StateOf(MissionId.Act_NightDrive)==MissionState.Active&&mode==Mode.Drive){
            int step=Clamp(story.StepOf(MissionId.Act_NightDrive),0,NightDriveWaypoints.Length-1);
            if(Flat(player-NightDriveWaypoints[step]).sqrMagnitude<30*30){
                bool done=story.AdvanceNightDrive();
                SaveStory();
                if(done){
                    routing=false;
                    Say("Arjun   /   Nighttime Drive   + Rs 60","Marina kaathum night lights-um vera level!",
                        "Cool sea breeze and quiet Marina lights — night drive complete (+ Rs 60).");
                }else{
                    int next=story.StepOf(MissionId.Act_NightDrive);
                    RouteToWorldPoint(NightDriveWaypoints[next],"Night Drive   /   "+(next==1?"Triumph of Labour":"Gandhi Statue"));
                    Notify("Marina cruise checkpoint "+(next)+"/3");
                }
            }
        }
    }

    // --- Madras Meter FM Radio Pilot (Conditional Non-Spoiler Bulletins) ---
    void ToggleRadio(){
        if(story==null)return;
        story.radioOn=!story.radioOn;
        SaveStory();
        if(story.radioOn){
            radioSlot=-1;
            QueueRadioBulletin(true);
            Notify("Madras Meter FM   /   On (Z to mute)");
        }else{
            radioBannerTimer=0;
            if(onAir)StopLine();
            if(station)station.Stop();
            Notify("Madras Meter FM   /   Off");
        }
    }

    // --- Suspension Hook (Map teleport / Fly / Tour / Home never wins timed work) ---
    void SuspendActiveMissionWork(){
        if(story==null)return;
        CleanupRace();
        CleanupPursuit();
        airportDriven=0;airportLast=default;
        story.SuspendActiveTimedWork();
    }

    // --- Practice Mode Replay Isolation (never mutates main save on disk) ---
    bool BeginPracticeReplay(MissionId id){
        if(story==null||practiceMode)return false;
        var def=MissionCatalog.Get(id);
        if(!def.isStory||story.StateOf(id)!=MissionState.Completed)return false;
        practiceSnapshot=JsonUtility.ToJson(story,true);
        practiceMode=true;
        practiceMission=id;
        // Reset only the replayed mission in memory; main file on disk stays untouched.
        var rec=story.GetRecord(id);
        rec.state=MissionState.Available;
        rec.step=0;
        rec.checkpointStep=0;
        if(id==MissionId.M01_Breakfast){story.invitation=Invitation.Ringing;rec.state=MissionState.Offered;}
        else if(id==MissionId.M02_TeaKadaiTalks){story.m02Choice=M02Choice.None;story.txIds.Remove("m02:Cash");story.txIds.Remove("m02:NeighbourTab");}
        else if(id==MissionId.M03_PetrolKaasu){story.m03Choice=M03Choice.None;story.txIds.Remove("m03:bonus");story.txIds.Remove("m03:fuel_topup");}
        else if(id==MissionId.M04_MarinaMidnight){story.m04Outcome=M04Outcome.None;story.txIds.Remove("m04:finish");story.clockHour=20f;SyncClockFromStory();}
        else if(id==MissionId.M05_WrongParcel){story.m05Branch=M05Branch.None;story.txIds.Remove("m05:complete");}
        story.tracked=id;
        Notify("Practice replay started: "+def.code+" "+def.title+" (main save protected)");
        return true;
    }

    void EndPracticeReplay(){
        if(!practiceMode)return;
        CleanupRace();
        CleanupPursuit();
        if(!string.IsNullOrEmpty(practiceSnapshot)){
            story=JsonUtility.FromJson<ChennaiStory>(practiceSnapshot);
            story.EnsureInitialized();
            SyncClockFromStory();
        }
        practiceMode=false;
        practiceSnapshot=null;
        Notify("Practice replay ended   /   Main save restored unchanged");
    }

    void UpdateMissions(float dt){
        if(story==null)return;
        AdvanceStoryClock(dt);
        UpdateNamedResidents(dt);
        UpdateMarinaRace(dt);
        UpdateM05Pursuit(dt);
        UpdateSideActivities(dt);
        CityTick(dt);
    }

    // Unified world point for HUD marker, Radar dot, and GPS routing so all three agree.
    Vector3? TrackedWorldPoint(){
        if(story==null)return null;
        if(inMarinaRace&&raceGateIndex<MarinaLoopGates.Length)return MarinaLoopGates[raceGateIndex];
        if(story.StateOf(MissionId.Act_NightDrive)==MissionState.Active){
            int step=Clamp(story.StepOf(MissionId.Act_NightDrive),0,NightDriveWaypoints.Length-1);
            return NightDriveWaypoints[step];
        }
        if(story.TrackedIsAirport()&&airportSpotId>=0)return spots[airportSpotId].Road;
        if(extraGoal>=0)return spots[extraGoal].Road;
        if(story.districtJob==DistrictJob.Deliver)return spots[tankSpot].Road;
        if(TrackedSite is LaneSite site)
            return site==LaneSite.Flat&&story.invitation==Invitation.Meet?Meeting:InTrial?Lane(site).Road:Lane(site).Pin;
        return null;
    }
}
