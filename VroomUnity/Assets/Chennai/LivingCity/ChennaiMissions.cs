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
}
