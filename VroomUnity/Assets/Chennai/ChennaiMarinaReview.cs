using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    IEnumerator ReviewMarina(Action<string> capture){
        int failures=0;
        void Check(bool ok,string test){
            if(!ok){Debug.LogError("MARINA FAILED "+test);failures++;}
        }
        query=MarinaTrail;Search();
        Check(found.Count==4,"four guide results");
        Debug.Log("MARINA guide matches="+found.Count+" tour stops="+tourStops.Count);
        foreach(int id in new[]{gandhi,labour,pillar,napier}){
            var s=spots[id];
            Check(found.Contains(id)&&tourStops.Contains(id)&&!PlaceEntry(id,out _),s.model+" guide");
            Arrive(0,true);Directions(id);
            Check(routing&&Flat(network.path[^1]-s.Road).magnitude<40,s.model+" route");
            lightHour=9;ApplyLighting();
            Arrive(id);
            for(int i=0;i<12;i++){CameraPose();yield return null;}
            capture(s.model);
            LandmarkView(id,5);CameraPose();yield return null;
            capture(s.model+"-front");
            if(id==pillar){
                for(int j=1;j<=4;j++){
                    LandmarkView(id,2*j);CameraPose();yield return null;
                    capture("Column-"+j);
                }
            }
            lightHour=20;ApplyLighting();LandmarkView(id,9);CameraPose();yield return null;
            capture(s.model+"-night");
            lightHour=12;ApplyLighting();WalkToStop(id);yield return null;
            Check(mode==Mode.Walk&&!Physics.CheckSphere(player+U,.3f),s.model+" walk");
            capture(s.model+"-walk");
            var start=player;
            Move(Forward(yaw)*1.1f);
            Check(Flat(player-start).magnitude>1,s.model+" step");
            if(id!=napier){
                Check(id==pillar||player.y>.06f,s.model+" paving");
                Move(Forward(yaw)*9);
                Check(Flat(player-s.Pin).magnitude>1.3f&&Flat(player-s.Pin).magnitude<4,s.model+" pedestal");
            }
            Arrive(id,true);yield return null;
            Check(mode==Mode.Drive&&SafePlace(player),s.model+" road");
            capture(s.model+"-car");
            Debug.Log("MARINA "+s.name+" pin "+s.Pin+" road "+player+" verts "+models[s.model].vertexCount);
        }
        // Traverse actual centre lines, including both ramp joins and the crown.
        foreach(bool northbound in new[]{true,false}){
            Arrive(napier,true);
            player=northbound?westEnd:eastEnd+bridgeRun;
            var delta=bridgeRun*(northbound?1:-1);
            yaw=spots[napier].angle+(northbound?0:180);velocity=13;
            var start=player;
            for(int k=0;k<64;k++){
                Move(delta/64);CameraPose();
                if(k==31){
                    Check(player.y>4.8f,"deck crown");
                    capture(northbound?"Napier-north":"Napier-south");
                }
            }
            Check((player-start-delta).magnitude<.3f,"bridge direction "+northbound+" "+player);
            yield return null;
        }
        Debug.Log("MARINA REVIEW failures="+failures);
    }
}
