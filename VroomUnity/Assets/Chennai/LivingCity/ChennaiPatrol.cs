using LivingCity;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly Patrol patrol=new();
    Transform cruiser;
    Vector3 policePosition;
    Vector3 LastSeen=>V(patrol.seenX,patrol.seenZ);
    bool PoliceActive=>patrol.state!=PatrolState.Clear;
    float policeSpeed;
    bool CanIdentify(Vector3 from,float range){
        if(room||tour||mode==Mode.Fly)return false;
        var to=player+U*1.15f;
        return (player-from).sqrMagnitude<range*range&&!Physics.Linecast(from+U*1.45f,to);
    }

    void TheftReport(){
        if(story==null)return;
        bool witness=false;
        for(int i=0;i<people.Count;i++){
            var st=people[i];
            if(!st.ready||!crowd[i].root.gameObject.activeSelf||!CanIdentify(st.pos,29))continue;
            st.wait=0;st.fear=6;witness=true;
        }
        foreach(var id in ResidentLines.Cast){
            var t=ResidentActor(id).root;
            if(t.gameObject.activeSelf&&CanIdentify(t.position,24))witness=true;
        }
        bool officer=cruiser.gameObject.activeSelf&&CanIdentify(policePosition,66);
        if(!patrol.Report(witness,officer,player.x,player.z))return;
        EndEncounter();
        if(witness)story.localReports++;
        if(!cruiser.gameObject.activeSelf){
            network??=new Network();
            policePosition=network.node[network.Nearest(player-Forward(yaw)*76)];
            cruiser.position=policePosition;cruiser.gameObject.SetActive(true);
        }
        SaveStory();
        Speak("Dispatch",officer?"Vehicle theft spotted. Stop and press B to surrender.":"Vehicle theft reported. Leave the area before the patrol arrives.");
    }
    void PoliceTick(float dt){
        if(!cruiser)return;
        if(room||tour||mode==Mode.Fly){cruiser.gameObject.SetActive(false);return;}
        if(!PoliceActive){
            var post=Lane(LaneSite.Stand).Road+Forward(Lane(LaneSite.Stand).angle+90)*4.4f;
            policePosition=post;
            cruiser.gameObject.SetActive((post-player).sqrMagnitude<130*130&&!Touches(car,post,.5f));
            cruiser.SetPositionAndRotation(post+U*.04f,Quaternion.Euler(0,Lane(LaneSite.Stand).angle,0));
            policeSpeed=0;return;
        }
        cruiser.gameObject.SetActive(true);
        var old=patrol.state;
        patrol.Tick(dt,CanIdentify(policePosition,old==PatrolState.Pursuit?95:55),player.x,player.z);
        if(!PoliceActive){
            cruiser.gameObject.SetActive(false);Notify("All clear");return;
        }
        if(old!=patrol.state){
            if(patrol.state==PatrolState.Pursuit)Speak("Dispatch","Patrol has identified you. Break sight or stop and surrender.");
            else if(patrol.state==PatrolState.Search)Speak("Dispatch","They lost sight. Stay clear of the search area.");
        }
        var aim=LastSeen;
        if(patrol.state==PatrolState.Search&&(aim-policePosition).sqrMagnitude<25*25)
            aim+=Forward(patrol.time*24)*14;
        var delta=Flat(aim-policePosition);
        float range=delta.magnitude;
        policeSpeed=MoveTowards(policeSpeed,Min(Max(0,range-4)*2,patrol.state==PatrolState.Pursuit?26+Min(8,patrol.reports*2):14),dt*12);
        if(range<3.8f||policeSpeed<.1f)return;
        var dir=delta.normalized;
        float distance=Min(range-3.5f,dt*policeSpeed);
        for(int i=0;i<5;i++){
            var step=Quaternion.Euler(0,(i%2==0?-1:1)*((i+1)/2)*37,0)*dir;
            var next=policePosition+step*distance;
            if(AtSea(next)||Depth(next)>.3f||Physics.SphereCast(policePosition+U,.94f,step,out _,distance+1.8f))continue;
            policePosition=next;policePosition.y=DeckHeight(next,step,true);
            cruiser.SetPositionAndRotation(policePosition+U*.035f,Quaternion.RotateTowards(cruiser.rotation,Quaternion.LookRotation(step),dt*180));
            break;
        }
    }
    void Surrender(){
        int fine=story.SettleFine(patrol.reports);
        patrol.Clear();cruiser.gameObject.SetActive(false);
        if(car!=starter&&car!=gt)owned.Remove(car);
        story.atTea=false;GoHome();SaveStory();
        Say("Dispatch","Seri, veetukku kelambunga.",$"Released. Fine paid, {fine} rupees. Your own car is back at home.");
    }
    void PatrolMap(Rect area,System.Func<Vector3,Vector2> pixel){
        if(!PoliceActive)return;
        var p=pixel(LastSeen);
        if(!area.Contains(p))return;
        Panel(new Rect(p.x-8,p.y-8,16,16),crimson);
        Text(p.x+12,p.y-14,210,14,"Last sighting",crimson,true);
    }
}
