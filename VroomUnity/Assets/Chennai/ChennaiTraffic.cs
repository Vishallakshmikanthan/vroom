using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly List<int> spawnNodes=new();
    readonly System.Random drivers=new(678);
    Vector3 spawnCenter=Vector3.positiveInfinity;
    static readonly string[] motorPool={"Hatch","Auto","SUV","Taxi","Sedan","Auto","Compact","Sedan","Estate","Auto","Scooter","Scooter","Scooter"};
    static readonly int[] carColours={0xe4e1d5,0xaab3b6,0xf8f4ef,0x28323c,0x833529,0x4a656d,0x38538d,0xd4c6af};
    Transform NewVehicle(string model){
        var t=model=="Sedan"?Instantiate(sedan):Model(model,default,0);
        t.gameObject.SetActive(false);
        var paint=new MaterialPropertyBlock();
        paint.SetColor("_Paint",C(model=="Taxi"?0xf3eee2:carColours[drivers.Next(carColours.Length)]));
        t.GetComponent<Renderer>().SetPropertyBlock(paint);
        return t;
    }
    bool Continue(Fleet v,int from,int at){
        int next=network.Next(from,at,drivers,out float speed,out float offset);
        if(next<0)return false;
        var d=network.node[next]-network.node[at];
        var left=Vector3.Cross(d.normalized,U)*offset;
        if(v.body.name=="Scooter")left*=1.15f;
        v.start=from<0?network.node[at]+left:v.end;
        if(from<0)v.start.y=DeckHeight(network.node[at],d,true);
        v.end=network.node[next]+left;
        v.end.y=DeckHeight(network.node[next],d,true);
        v.loop=Vector3.Distance(v.start,v.end);
        v.from=at;v.to=next;v.speed=speed*v.factor;
        return v.loop>.01f;
    }
    bool Seed(Fleet v){
        if(spawnNodes.Count==0)return false;
        for(int attempt=0;attempt<10;attempt++){
            int at=spawnNodes[drivers.Next(spawnNodes.Count)];
            if(!Continue(v,-1,at))continue;
            float dist=(v.start-player).sqrMagnitude;
            if(dist<21*21 || (attempt<7 && dist>208*208))continue;
            bool clear=true;
            foreach(var car2 in traffic)
                if(car2!=v&&car2.active&&(v.start-car2.body.position).sqrMagnitude<60){clear=false;break;}
            if(!clear || Physics.CheckSphere(v.start+U,.88f))continue;
            v.drift=v.shove=default;v.stun=v.spin=v.pause=0;
            v.metres=0;v.running=v.speed*.61f;v.active=true;
            v.body.SetPositionAndRotation(v.start+U*.03f,Quaternion.LookRotation(v.end-v.start));
            v.body.gameObject.SetActive(true);return true;
        }
        return false;
    }
    void MotorTraffic(float dt){
        if((player-spawnCenter).sqrMagnitude>67*67){
            network.Nearby(player,spawnNodes);spawnCenter=player;
        }
        foreach(var v in traffic){
            var p=v.body.position;
            if(!v.active||(p-player).sqrMagnitude>445*445){
                v.active=false;v.body.gameObject.SetActive(false);
                if(!Seed(v))continue;
                p=v.body.position;
            }
            var dir=(v.end-v.start).normalized;
            float cruise=v.speed;
            void Yield(Vector3 obstacle,float gap){
                var d=obstacle-p;
                if(d.sqrMagnitude>19*19)return;
                float forward=Vector3.Dot(d,dir);
                if(forward<=0 || d.sqrMagnitude-forward*forward>3.38f)return;
                cruise=Min(cruise,Max(0,(forward-gap)*1.06f));
            }
            Yield(car.position,5.4f);
            if(mode==Mode.Walk)Yield(player,3.84f);
            foreach(var t in parked)Yield(t.position,5.06f);
            foreach(var bus in closeBuses)Yield(bus.body.position,8.21f);
            foreach(var other in traffic)if(v!=other&&other.active)Yield(other.body.position,4.91f);
            if(v.pause>0||v.stun>0){cruise=0;v.pause=Max(0,v.pause-dt);v.stun=Max(0,v.stun-dt);}
            if((p-player).sqrMagnitude<140*140)
                foreach(var person in crowd)if(person.root.gameObject.activeSelf)Yield(person.root.position,4.7f);
            v.running=MoveTowards(v.running,cruise,dt*(cruise<v.running?12:2.7f));
            v.metres+=dt*v.running;
            for(int i=0;i<6&&v.metres>=v.loop;i++){
                v.metres-=v.loop;
                if(!Continue(v,v.from,v.to)){v.active=false;v.body.gameObject.SetActive(false);break;}
            }
            if(!v.active)continue;
            var rotation=Quaternion.RotateTowards(v.body.rotation,Quaternion.LookRotation(v.end-v.start),dt*141);
            if(v.stun>0){
                v.drift=Vector3.ClampMagnitude(v.drift+v.shove*dt,2.3f);
                rotation=v.body.rotation*Quaternion.Euler(0,v.spin*dt,0);
            }else v.drift=Vector3.MoveTowards(v.drift,Vector3.zero,dt*1.1f);
            v.spin*=Exp(-3*dt);v.shove*=Exp(-3.2f*dt);
            v.body.SetPositionAndRotation(Vector3.Lerp(v.start,v.end,v.metres/v.loop)+v.drift+U*.031f,rotation);
        }
        MovingContacts();
    }
}
