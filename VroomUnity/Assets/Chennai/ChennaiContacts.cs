using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    Vector3 carSlide;
    float crashYaw,impactTimer;
    int passenger=-1,drop=-1,earned,price;
    bool SafePlace(Vector3 p){
        return !AtSea(p)&&Depth(p)<.1f&&!Physics.CheckBox(p+U*.93f,V(.98f,2.22f,.75f),Quaternion.Euler(0,yaw,0))
             && !parked.Exists(t=>owned.Contains(t)&&(t.position-p).sqrMagnitude<24)
             && !buses.Exists(b=>(b.body.position-p).sqrMagnitude<65);
    }
    void SafeArrival(){
        if(SafePlace(player))return;
        var axis=Forward(yaw);
        for(int i=1;i<=18;i++){
            var p=player+axis*((i%2==0?1:-1)*((i+1)/2)*3.2f);
            p.y=DeckHeight(p,axis,true);
            if(SafePlace(p)){player=p;return;}
        }
        var best=network.node[network.Nearest(player)];
        if(SafePlace(best))player=best;
    }
    static float Mass(Fleet b)=>b.route!=null?10900:b.body.name switch {"Scooter"=>195,"Auto"=>515,"SUV"=>1830,_=>1230};
    static Vector2 Dimensions(Fleet b)=>b.route!=null?new(1.4f,5.43f):b.body.name switch {
        "Scooter"=>new(.39f,.99f),"Auto"=>new(.75f,1.32f),"Hatch"=>new(.89f,1.93f),
        "Compact"=>new(.83f,1.73f),"SUV"=>new(.98f,2.25f),_=>new(.96f,2.19f)};
    // Separating-axis test for two oriented rectangles, with independent deck heights.
    static bool Contact(Vector3 p,Vector3 f,Vector2 size,Vector3 q,Vector3 g,Vector2 other,out Vector3 normal,out float depth){
        normal=default;depth=float.MaxValue;
        Vector3 delta=p-q;
        if(Abs(delta.y)>1.7f||delta.sqrMagnitude>145)return false;
        f=Flat(f).normalized;g=Flat(g).normalized;
        var r=Vector3.Cross(U,f);var s=Vector3.Cross(U,g);
        for(int i=0;i<4;i++){
            var axis=i==0?f:i==1?r:i==2?g:s;
            float along=Vector3.Dot(delta,axis);
            float overlap=size.x*Abs(Vector3.Dot(r,axis))+size.y*Abs(Vector3.Dot(f,axis))
                 +other.x*Abs(Vector3.Dot(s,axis))+other.y*Abs(Vector3.Dot(g,axis))-Abs(along);
            if(overlap<=0)return false;
            if(overlap<depth){depth=overlap;normal=along>=0?axis:-axis;}
        }
        return true;
    }
    Vector3 PlayerMotion=>Forward(yaw)*velocity+carSlide;
    static Vector3 Flow(Fleet v)=>v.body.forward*v.running+v.shove;
    void Incident(string message){
        if(impactTimer>0)return;
        impactTimer=1.5f;
        if(passenger>=0)price=Max(0,price-20);
        Notify(message);
    }
    void Impulse(Fleet v,Vector3 force){
        var dir=Flat(v.body.forward).normalized;
        float oldSpeed=v.running;
        v.running=Clamp(oldSpeed+Vector3.Dot(dir,force),0,23);
        v.pause=Max(v.pause,.8f);
        if(v.route!=null)return;
        v.shove=Vector3.ClampMagnitude(v.shove+force-dir*(v.running-oldSpeed),9);
        v.spin=Clamp(v.spin+Vector3.Dot(force,v.body.right)*12,-85,85);
        v.stun=Clamp(force.magnitude*.22f,.31f,2.35f);
    }
    bool HitCar(Fleet v,Vector3 next){
        var pos=v.body.position;
        if((next-pos).sqrMagnitude>121)return false;
        bool walk=mode==Mode.Walk;
        var f=Forward(yaw);
        if(!Contact(next,f,walk?new(.31f,.31f):new(.93f,2.09f),pos,v.body.forward,Dimensions(v),out var normal,out var depth))return false;
        if(walk){
            if(v.running>2){avatar.downTime=1.55f;Incident("Vehicle contact   /   Recovering");}
            v.pause=1.75f;v.running=0;
            if(!Physics.Raycast(player+U,normal,depth+.35f))player+=normal*Min(depth+.02f,.6f);
            return Vector3.Dot(next-player,normal)<0;
        }
        float closing=Vector3.Dot(Flow(v)-PlayerMotion,normal);
        if(closing>0){
            float inv=1/1450f+1/Mass(v);
            float impulse=(closing>3?1.17f:1.02f)*closing/inv;
            var contact=player-normal*(.97f+1.15f*Abs(Vector3.Dot(normal,f)))+U*.53f;
            ImpactFX(contact,normal,closing);
            var post=PlayerMotion+normal*(impulse/1450f);
            velocity=Clamp(Vector3.Dot(post,f),-12,54);
            carSlide=Vector3.ClampMagnitude(post-f*velocity,10);
            crashYaw=Clamp(Vector3.Cross(Flat(pos-player),normal).y*closing*1.5f,-108,108);
            Impulse(v,-normal*(impulse/Mass(v)));
            if(v.route==null)v.spin=Clamp(v.spin+Vector3.Cross(Flat(contact-pos),-normal).y*closing*3,-126,126);
            if(closing>2){Incident("Collision   /   Check the road");OnLivingCollision(closing);}
        }
        if(next==player && !Physics.Raycast(player+U,normal,depth+.91f))
            player+=normal*Min(.42f,depth+.008f);
        return Vector3.Dot(next-player,normal)<0;
    }
    bool PersonHit(int i,Vector3 p,Vector3 dir,Vector2 size,Vector3 motion){
        var person=crowd[i];var state=people[i];
        if(!person.root.gameObject.activeSelf||person.downTime>0||i==passenger)return false;
        if(!Contact(person.root.position,N,new(.29f,.29f),p,dir,size,out var normal,out var depth))return false;
        float speed=Vector3.Dot(motion,normal);
        if(speed<.4f)return false;
        person.downTime=Clamp(.63f+speed*.15f,.9f,3.8f);
        state.kick=normal*Clamp(speed*.68f,1.7f,6.3f);
        state.fear=4;state.wait=0;
        return true;
    }
    bool ObstacleImpact(Vector3 next){
        foreach(var v in traffic)if(v.active && HitCar(v,next))return true;
        foreach(var b in closeBuses)if(HitCar(b,next))return true;
        if(mode==Mode.Drive){
            for(int i=0;i<crowd.Count;i++)if(PersonHit(i,next,Forward(yaw),new(.95f,2.11f),PlayerMotion)){
                velocity*=.24f;carSlide*=.14f;Incident("Pedestrian contact   /   Stop and give space");return true;
            }
            foreach(var t in parked){
                if(!Contact(next,Forward(yaw),new(.96f,2.12f),t.position,t.forward,new(.95f,2.12f),out var n,out _))continue;
                if(Vector3.Dot(next-player,n)>=0)continue;
                float hit=-Vector3.Dot(PlayerMotion,n);
                if(hit>1){
                    ImpactFX(Vector3.Lerp(player,t.position,.5f)+U*.49f,n,hit);
                    var offset=-n*Min(1.7f,hit*.13f);
                    if(!Physics.SphereCast(t.position+U,.91f,-n,out _,offset.magnitude+1)&&!AtSea(t.position+offset))t.position+=offset;
                    Incident("Parked vehicle collision");
                }
                var rebound=PlayerMotion+n*(Max(0,hit)*1.09f);
                velocity=Vector3.Dot(rebound,Forward(yaw))*.94f;
                carSlide=Vector3.ClampMagnitude(rebound-Forward(yaw)*velocity,7);
                return true;
            }
        }
        return false;
    }
    void RiderImpacts(float dt){
        impactTimer-=dt;fxDelay-=dt;
        if(mode!=Mode.Fly)avatar.downTime=Max(0,avatar.downTime-dt);
        if(passenger>=0 && mode==Mode.Drive && Abs(velocity)<1 && (player-spots[drop].Road).sqrMagnitude<26*26)EndFare(true);
    }
    void MovingContacts(){
        if(mode==Mode.Fly)return;
        for(int i=0;i<traffic.Count;i++){
            var v=traffic[i];if(!v.active)continue;
            var pos=v.body.position;
            if((pos-player).sqrMagnitude>125*125)continue;
            HitCar(v,player);
            for(int j=0;j<crowd.Count;j++)if(PersonHit(j,pos,v.body.forward,Dimensions(v),Flow(v))){v.running=0;v.pause=2;}
            foreach(var bus in closeBuses){
                if((bus.body.position-pos).sqrMagnitude>90)continue;
                if(!Contact(pos,v.body.forward,Dimensions(v),bus.body.position,bus.body.forward,Dimensions(bus),out var push,out var gap))continue;
                float speed=Vector3.Dot(Flow(bus)-Flow(v),push);
                if(speed>.2f){
                    float force=1.1f*speed/(1/Mass(v)+1/Mass(bus));
                    Impulse(v,push*force/Mass(v));Impulse(bus,-push*force/Mass(bus));
                }
                v.drift+=push*Min(.23f,gap);
            }
            for(int j=0;j<i;j++){
                var b=traffic[j];if(!b.active||(pos-b.body.position).sqrMagnitude>28)continue;
                if(!Contact(pos,v.body.forward,Dimensions(v),b.body.position,b.body.forward,Dimensions(b),out var n,out var d))continue;
                float closing=Vector3.Dot(Flow(b)-Flow(v),n);
                if(closing>.1f){
                    float impulse=1.1f*closing/(1/Mass(v)+1/Mass(b));
                    Impulse(v,n*impulse/Mass(v));Impulse(b,-n*impulse/Mass(b));
                }
                v.drift+=n*Min(.17f,d*.51f);b.drift-=n*Min(.17f,d*.51f);
            }
        }
        foreach(var b in closeBuses){
            if((b.body.position-player).sqrMagnitude>120*120)continue;
            HitCar(b,player);
            for(int j=0;j<crowd.Count;j++)if(PersonHit(j,b.body.position,b.body.forward,Dimensions(b),Flow(b))){b.running=0;b.pause=2;}
        }
    }
    sealed class Resident {
        public Vector3 a,b,pos,kick;
        public float wait,fear;
        public bool ready;
    }
    readonly List<Resident> people=new();
    void Residents(float dt){
        if(crowdTick++%60==0)WalkingRoutes();
        float closest=13*13;nearPerson=-1;
        for(int i=0;i<crowd.Count;i++){
            var person=crowd[i];var st=people[i];
            if(i==passenger || i>=residentLimit){
                person.root.gameObject.SetActive(false);
                st.ready=false;continue;
            }
            if(!st.ready || (st.pos-player).sqrMagnitude>175*175){
                st.ready=false;person.root.gameObject.SetActive(false);
                if(footpaths.Count==0)continue;
                var span=footpaths[(i+crowdTick/7)%footpaths.Count];
                st.a=span[0];st.b=span[1];st.pos=Vector3.Lerp(st.a,st.b,Repeat(i*.618f+.22f,1));
                if(AtSea(st.pos)||Physics.CheckSphere(st.pos+U,.32f))continue;
                st.ready=true;person.downTime=st.fear=0;st.kick=default;st.wait=i%4*.41f;
            }
            var toPlayer=Flat(st.pos-player);
            var dir=(st.b-st.pos).normalized;
            float speed=1.06f+i%8*.097f;
            person.downTime=Max(0,person.downTime-dt);st.fear-=dt;st.wait-=dt;
            if((st.pos-st.b).sqrMagnitude<.46f){(st.a,st.b)=(st.b,st.a);st.wait=1+i%4;}
            if(mode==Mode.Drive && Abs(player.y-st.pos.y)<2 && toPlayer.sqrMagnitude<121 &&
                Vector3.Dot(toPlayer,PlayerMotion)>4 && Abs(Vector3.Dot(toPlayer,car.right))<2.5f)st.fear=1.2f;
            if(st.fear>0){dir=toPlayer.normalized;speed=3.6f;}
            if(st.wait>0||person.downTime>0)speed=0;
            var delta=(dir*speed+st.kick)*dt;st.kick*=Exp(-3.2f*dt);
            if(AtSea(st.pos+delta)||Physics.SphereCast(st.pos+U,.25f,delta.normalized,out _,delta.magnitude+.075f)){
                (st.a,st.b)=(st.b,st.a);st.wait=.5f;
            }else st.pos+=delta;
            person.Pose(st.pos-U*.06f,Atan2(dir.x,dir.z)*Rad2Deg,speed,dt);
            if(st.fear<=0 && person.downTime<=0 && (player-st.pos).sqrMagnitude<closest){
                closest=(player-st.pos).sqrMagnitude;nearPerson=i;
            }
        }
    }
    int nearPerson=-1;
    void OfferRide(){
        if(passenger>=0||mode!=Mode.Drive||Abs(velocity)>1||nearPerson<0)return;
        int id=-1;float best=5000;
        for(int j=0;j<pinID;j++){
            if(spots[j].group=="Flyover")continue;
            float d=(player-spots[j].Road).magnitude;
            if(d<360||d>best)continue;
            id=j;best=d;
        }
        if(id<0){Notify("No local trip available");return;}
        Directions(id);if(!routing)return;
        passenger=nearPerson;drop=id;price=Clamp(40+RoundToInt(remaining*.013f),45,440);
        crowd[passenger].root.gameObject.SetActive(false);
        story?.OnM03FareBooked();
        Notify("Passenger aboard   /   "+spots[id].name);
    }
    void EndFare(bool delivered){
        if(passenger<0)return;
        if(delivered){
            earned+=price;Notify("Trip complete   /   Rs "+price+"     Total Rs "+earned);
            if(story!=null){
                int paid=story.Fare(price);
                Notify("Trip complete   /   + Rs "+paid+"    Balance Rs "+story.cash);
                SaveStory();
            }
            routing=false;
        }else if(story!=null){
            bool hadM03=story.StateOf(LivingCity.MissionId.M03_PetrolKaasu)==LivingCity.MissionState.Active&&story.StepOf(LivingCity.MissionId.M03_PetrolKaasu)==2;
            story.OnM03FareCancelled();
            if(hadM03){SaveStory();Notify("Fare cancelled   /   Rebook another passenger (G) for M03");}
        }
        var st=people[passenger];st.pos=player+Forward(yaw+90)*2.6f;st.a=st.pos;st.b=st.a+Forward(yaw)*14;
        st.wait=2;passenger=drop=-1;
    }
    void PassengerHUD(float w,float h){
        if(passenger>=0)Text(40,177,470,17,"Passenger   /   Rs "+price+"   /   Stop within 26 m   /   X Cancel",paper);
        else if(nearPerson>=0 && mode==Mode.Drive && Abs(velocity)<1){
            Panel(new Rect(w*.5f-151,h-192,302,34),dark);
            Text(w*.5f-130,h-188,276,16,"G    Pick up nearby passenger",mint);
        }
    }
}
