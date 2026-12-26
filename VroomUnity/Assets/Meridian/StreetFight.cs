using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    float dodgeLeft,dodgeCooldown,hitCooldown,streetEvent=24;
    Vector2 dodgeStep,panicAt;
    Walker heckler,opponent;
    bool closeFight;
    string LawHint=>inside>=0||!walking||riding?"":Aiming?"LMB   FIRE      K   DODGE      T   HOLSTER":
        AtQuay?"WEST QUAY    /    J   STRIKE      K   DODGE      T   DRAW":
        closeFight?"J   STRIKE      K   DODGE      T   DRAW":"";
    bool PedestrianStep(ref Vector2 p,Vector2 dest,float step){
        if(step<=0)return false;
        var travel=Vector2.MoveTowards(p,dest,step)-p;
        bool Pass(Vector2 q){
            if(Abs(q.x)>332&&q.y<530&&q.y> -355||q.y< -30&&q.y> -355&&Abs(q.x)>8.8f)return false;
            var pos=StreetPoint(q,.81f);
            return !Physics.CheckSphere(pos,.29f,1,QueryTriggerInteraction.Ignore)&&
                (car.position-pos).sqrMagnitude>2.2f;
        }
        if(Pass(p+travel)){p+=travel;return true;}
        var sideways=new Vector2(-travel.y,travel.x);
        if(Pass(p+sideways)){p+=sideways;return true;}
        if(Pass(p-sideways)){p-=sideways;return true;}
        return false;
    }
    void CalmStreet(){
        closeFight=false;heckler=opponent=null;dodgeLeft=dodgeCooldown=hitCooldown=0;
        player.guard=player.punch=0;
        foreach(var w in people){
            w.angry=false;w.punch=w.windup=w.downTime=w.reaction=0;
        }
    }
    Vector2 PedestrianPosition(Walker w){
        var p=w.root.position;
        return new Vector2((float)(p.x+land.ox),(float)(p.z+land.oz));
    }
    void Panic(Vector2 p,Walker except=null){
        panicAt=p;
        foreach(var w in people){
            if(w==except||w.angry||w.path.z==0||!w.root.gameObject.activeInHierarchy)continue;
            var here=PedestrianPosition(w);
            if((p-here).sqrMagnitude>12*12||!CanIdentify(p,here,12))continue;
            w.streetPos=here;w.reaction=3.6f;
        }
    }
    // Walkers temporarily leave their sidewalk routines when a disturbance breaks out.
    bool StreetReaction(Walker w,Vector2 path,float dt){
        if(w.reaction<=0)return false;
        w.reaction-=dt;w.downTime=Max(0,w.downTime-dt);w.reload=Max(0,w.reload-dt);
        w.punch=Max(0,w.punch-dt);
        var target=LastPlayer;
        var d=target-w.streetPos;
        float dist=d.magnitude;
        bool arguing=(w==heckler||w==opponent)&&w.reaction>1;
        if(arguing)target=(w==heckler?opponent:heckler).streetPos;
        if(w.angry&&(!walking||inside>=0||riding||dist>11||w.reaction<1.7f)){
            w.angry=false;w.windup=0;
        }
        float pace=0;
        if(w.downTime>0)w.windup=0;
        else if(w.angry||arguing){
            float gap=Vector2.Distance(w.streetPos,target);
            if(gap>1.33f)pace=arguing?1.8f:3.85f;
            if(gap<1.8f&&w.reload<=0&&w.windup<=0){
                w.windup=.54f;w.reload=2.05f;
            }
            if(w.windup>0){
                w.windup-=dt;
                if(w.windup<=0){
                    w.punch=.34f;
                    if(w.angry&&!arguing&&gap<2.05f&&dodgeLeft<=0&&CanIdentify(w.streetPos,target,2.1f)){
                        health=Max(0,health-12);Tone(98,.095f);
                        Say("HIT    /    K   DODGE",1.1f);
                    }
                }
            }
        }else if(w.reaction>1.65f){
            target=w.streetPos+(w.streetPos-panicAt).normalized*5;
            pace=4.6f;
        }else{
            target=path;pace=3;
            if((path-w.streetPos).sqrMagnitude>.6f)w.reaction=Max(.12f,w.reaction);
            else w.reaction=0;
        }
        if(!PedestrianStep(ref w.streetPos,target,pace*dt))pace=0;
        var direction=target-w.streetPos;
        w.Pose(StreetPoint(w.streetPos),Atan2(direction.x,direction.y)*Rad2Deg,pace,dt);
        return true;
    }
    void StreetEncounter(float dt){
        if(inside>=0||Wanted||test!=null||AtQuay||riding)return;
        streetEvent-=dt;
        if(streetEvent>0)return;
        streetEvent=5;
        foreach(var a in people){
            if(!a.root.gameObject.activeInHierarchy||a.path.z==0||a.reaction>0)continue;
            var pos=PedestrianPosition(a);
            float range=(pos-LastPlayer).magnitude;
            if(range<5||range>43)continue;
            foreach(var b in people){
                if(a==b||!b.root.gameObject.activeInHierarchy||b.path.z==0||b.reaction>0)continue;
                var other=PedestrianPosition(b);
                if(!CanIdentify(pos,other,7))continue;
                heckler=a;opponent=b;a.streetPos=pos;b.streetPos=other;
                a.reaction=b.reaction=7.4f;a.reload=0;b.reload=1.3f;
                streetEvent=63;
                return;
            }
        }
    }
    bool TickFight(float dt,Keyboard k){
        if(health<=0){
            ResetLaw();CalmStreet();Detained(true);return true;
        }
        TickQuay(dt);StreetEncounter(dt);
        dodgeLeft=Max(0,dodgeLeft-dt);dodgeCooldown=Max(0,dodgeCooldown-dt);
        hitCooldown=Max(0,hitCooldown-dt);player.punch=Max(0,player.punch-dt);
        player.guard=dodgeLeft;closeFight=false;
        if(!walking||riding||inside>=0){if(Aiming)Holster();return false;}
        Vector2 forward=new(Sin(heading*Deg2Rad),Cos(heading*Deg2Rad));
        if(k!=null&&k.kKey.wasPressedThisFrame&&dodgeCooldown<=0){
            dodgeLeft=.4f;dodgeCooldown=1.15f;
            float side=k.dKey.isPressed?1:k.aKey.isPressed?-1:0;
            dodgeStep=(new Vector2(forward.y,-forward.x)*side-forward*.84f).normalized;
        }
        if(dodgeLeft>0){
            if(tracer)tracer.enabled=false;
            flash=0;
            var retreat=LastPlayer+dodgeStep*(dt*6.25f);
            if(Allowed(retreat.x,retreat.y)){x=retreat.x;z=retreat.y;}
            return false;
        }
        if(TickPulse(dt,k))return false;
        Walker target=null;Patrol guard=null;
        float nearest=2.38f;
        void Check(Walker w,Patrol owner){
            if(w.downTime>0||!w.root.gameObject.activeInHierarchy)return;
            var at=PedestrianPosition(w);
            var offset=at-LastPlayer;
            if(offset.sqrMagnitude>16)return;
            closeFight=true;
            if(Vector2.Dot(forward,offset.normalized)<.16f||!CanIdentify(LastPlayer,at,nearest))return;
            nearest=offset.magnitude;target=w;guard=owner;
        }
        foreach(var w in people)if(w.path.z>0)Check(w,null);
        foreach(var u in patrols)if(u.active&&u.onFoot&&u.down<=0)Check(u.officer,u);
        if(k==null||!k.jKey.wasPressedThisFrame||hitCooldown>0)return false;
        player.punch=.34f;hitCooldown=.49f;facing=heading;
        if(target==null)return false;
        var point=PedestrianPosition(target);
        facing=Atan2(point.x-(float)x,point.y-(float)z)*Rad2Deg;
        Tone(92,.09f,.17f);
        if(guard!=null){guard.down=2;pinTime=0;ReportCrime(2,true);}
        else{
            if(target==heckler||target==opponent)heckler=opponent=null;
            bool retreat=target.angry;
            target.downTime=retreat?2.8f:.51f;
            target.angry=!retreat;
            target.windup=target.punch=0;
            target.reaction=retreat?6:9;
            target.streetPos=point;
            ReportCrime(1,false);
            QuayHit(target,retreat);
        }
        Panic(LastPlayer,target);
        return false;
    }
}
