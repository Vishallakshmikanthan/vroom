using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly List<int> spawnNodes=new();
    readonly System.Random drivers=new(678);
    Vector3 spawnCenter=Vector3.positiveInfinity;
    // Reuse rotating vehicle slots while keeping regular street traffic.
    static readonly string[] motorPool={
        "Rotate","Auto","Rotate","Taxi","Sedan","Rotate","Scooter","Rotate","Hatch","Auto","Rotate","Scooter","Rotate",
        "Rotate","Auto","SUV","Scooter","Rotate","Compact","Rotate","Auto","Rotate","Estate","Scooter","Rotate","Rotate"
    };
    static readonly int[] carColours={0xe4e1d5,0xaab3b6,0xf8f4ef,0x28323c,0x833529,0x4a656d,0x38538d,0xd4c6af};
    Transform NewVehicle(string model){
        if(model=="Rotate")model="Hatch";
        var t=model=="Sedan"?Instantiate(sedan):Model(model,default,0);
        t.gameObject.SetActive(false);
        var paint=new MaterialPropertyBlock();
        paint.SetColor("_Paint",C(model=="Taxi"?0xf3eee2:carColours[drivers.Next(carColours.Length)]));
        if(model!="Scooter"&&model!="Auto")paint.SetVector("_CarState",new Vector4(0,0,0,2));
        t.GetComponent<Renderer>().SetPropertyBlock(paint);
        ApplyBodyTexture(t.GetComponent<Renderer>(),model);
        return t;
    }
    bool Continue(Fleet v,int from,int at){
        float speed=v.nextSpeed,offset=v.nextOffset;
        int next=from<0?network.Next(from,at,drivers,out speed,out offset):v.next;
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
        v.next=network.Next(at,next,drivers,out v.nextSpeed,out v.nextOffset);
        var along=(v.end-v.start).normalized;
        v.enter=from<0?along:v.leave;
        var outgoing=v.next<0?along:(network.node[v.next]-network.node[next]).normalized;
        v.leave=(along+outgoing).normalized;
        v.cornerSpeed=Lerp(3.2f,v.speed,Clamp01(Vector3.Dot(along,outgoing)));
        return v.loop>.01f;
    }
    // Blend the headings only near the node. A long avenue still follows its own lane.
    static Vector3 LanePosition(Fleet v,float metres){
        var along=(v.end-v.start).normalized;
        float radius=Min(6,v.loop*.49f);
        float f=Clamp01(1-metres/radius);
        float g=Clamp01(1-(v.loop-metres)/radius);
        return v.start+along*metres+(v.enter-along)*(metres*f*f)
             -(v.leave-along)*((v.loop-metres)*g*g);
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
            givingWay.Remove(v);
            RotateTrafficModel(v);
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
            float cruise=Min(v.speed,Sqrt(v.cornerSpeed*v.cornerSpeed+8*Max(0,v.loop-v.metres-3)));
            void Yield(Vector3 obstacle,float gap){
                var d=obstacle-p;
                if(d.sqrMagnitude>19*19)return;
                float forward=Vector3.Dot(d,dir);
                if(forward<=0 || d.sqrMagnitude-forward*forward>3.38f)return;
                cruise=Min(cruise,Max(0,(forward-gap)*1.06f));
            }
            var size=Dimensions(v);
            float signalGap=SignalGap(p,dir,size.y,v.running);
            cruise=Min(cruise,ApproachSpeed(signalGap,4.3f,dt));
            var refuge=HornResponse(v,p,dir,size,signalGap,ref cruise);
            Yield(car.position,Max(5.4f,size.y+driveBox.y+.84f));
            if(mode==Mode.Walk)Yield(player,3.84f);
            foreach(var t in parked)Yield(t.position,5.06f);
            foreach(var bus in closeBuses)Yield(bus.body.position,8.21f);
            foreach(var other in traffic)if(v!=other&&other.active){
                Yield(other.body.position,Max(4.91f,Dimensions(v).y+Dimensions(other).y+.55f));
                if(v.to!=other.to||v.from==other.from||v.loop-v.metres>23)continue;
                // At a shared crossing let the nearer approach clear first.
                float gap=other.loop-other.metres;
                if(gap>16||other.running<.4f||Abs(v.end.y-other.end.y)>2)continue;
                float diff=v.loop-v.metres-gap;
                if(diff>.5f||Abs(diff)<=.5f&&v.from>other.from)
                    cruise=Min(cruise,Max(0,v.loop-v.metres-5.6f));
            }
            if(v.pause>0||v.stun>0){cruise=0;v.pause=Max(0,v.pause-dt);v.stun=Max(0,v.stun-dt);}
            if((p-player).sqrMagnitude<140*140)
                for(int i=0;i<crowd.Count;i++)
                    if(crowd[i].root.gameObject.activeSelf&&!WaitingToCross(i))Yield(crowd[i].root.position,Max(4.7f,size.y+1.8f));
            v.running=MoveTowards(v.running,cruise,dt*(cruise<v.running?12:2.7f));
            if(dt>0)v.running=Min(v.running,signalGap/dt);
            v.metres+=dt*v.running;
            for(int i=0;i<6&&v.metres>=v.loop;i++){
                v.metres-=v.loop;
                if(!Continue(v,v.from,v.to)){v.active=false;v.body.gameObject.SetActive(false);break;}
            }
            if(!v.active)continue;
            var tangent=LanePosition(v,Min(v.metres+.32f,v.loop))-LanePosition(v,Max(0,v.metres-.32f));
            var rotation=Quaternion.RotateTowards(v.body.rotation,Quaternion.LookRotation(tangent),dt*141);
            if(v.stun>0){
                var drift=Vector3.ClampMagnitude(v.drift+v.shove*dt,3.1f);
                var shift=drift-v.drift;
                if(shift.sqrMagnitude>.00001f&&Physics.SphereCast(p+U,Dimensions(v).x*.92f,shift.normalized,out _,shift.magnitude+.07f)){
                    v.shove=default;v.spin*=.5f;
                }else v.drift=drift;
                rotation=v.body.rotation*Quaternion.Euler(0,v.spin*dt,0);
            }else v.drift=Vector3.MoveTowards(v.drift,refuge,dt*1.1f);
            v.spin*=Exp(-3*dt);v.shove*=Exp(-3.2f*dt);
            v.body.SetPositionAndRotation(LanePosition(v,v.metres)+v.drift+U*.031f,rotation);
        }
        MovingContacts();
    }

    readonly Dictionary<Fleet,float> givingWay=new();
    float trafficHornCooldown;
    Vector3 HornResponse(Fleet v,Vector3 p,Vector3 dir,Vector2 size,float signalGap,ref float cruise){
        if(mode!=Mode.Drive||Abs(p.y-player.y)>1.5f||signalGap<26||v.stun>0)return default;
        var relative=player-p;
        if(relative.sqrMagnitude>32*32)return default;
        float ahead=Vector3.Dot(relative,dir);
        var left=Vector3.Cross(dir,U).normalized;
        float offset=Vector3.Dot(relative,left);
        // Only a driver facing an actual obstruction sounds a short warning.
        if(ahead>4&&ahead<10&&Abs(offset)<1.46f&&Abs(velocity)<.8f&&v.running<1.2f&&
           trafficHornCooldown<=0&&horn&&trafficHorn&&!review&&!tour){
            trafficHorn.transform.position=p+U;
            trafficHorn.pitch=v.body.name=="Scooter"?1.42f:v.body.name=="Auto"?1.21f:.94f;
            trafficHorn.PlayOneShot(horn.clip,.23f);
            trafficHornCooldown=7.3f;
        }
        // A horn from behind requests space, never permission to run a light.
        if(ahead< -2&&Abs(offset)<3.3f&&Vector3.Dot(car.forward,dir)>.71f&&
           Time.unscaledTime<hornUntil&&v.running>1)givingWay[v]=signalClock+2.1f;
        if(!givingWay.TryGetValue(v,out float until)||signalClock>=until||ahead>5)return default;
        cruise*=.68f;
        // Nudge towards the kerb only if that lane really has spare pavement.
        if(v.loop-v.metres<6||!details.TryGetValue(Key(p),out var tile))return default;
        var centre=p-v.drift;
        foreach(var road in tile.roads){
            var span=road.b-road.a;
            if(Abs(Vector3.Dot(span.normalized,dir))<.97f)continue;
            float t=Clamp01(Vector3.Dot(centre-road.a,span)/Max(.01f,span.sqrMagnitude));
            var q=Vector3.Lerp(road.a,road.b,t);
            if((centre-q).sqrMagnitude>2.45f*2.45f)continue;
            float room=Min(.92f,road.half-size.x-.24f-Vector3.Dot(centre-q,left));
            if(room<.12f)return default;
            var shift=left*room;
            if(!Physics.CheckBox(centre+shift+U,V(size.x,size.y,.73f),Quaternion.LookRotation(dir)))return shift;
            break;
        }
        return default;
    }
}
