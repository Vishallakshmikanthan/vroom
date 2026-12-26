using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    Transform fareTop,parcel,dolly,towed,shutter;
    Walker passenger,shopper;
    Transform cabSign;
    float cabWait,cabCooldown;
    bool MarketRoute=>free&&z>=-100&&z<600&&System.Math.Abs(x)<380;
    // The westbound taxi uses the existing traffic handoff, so it can be taken
    // just like any other occupied car while the passenger visits the market.
    void MarketStop(Transform cab,float dt){
        cabWait=Max(0,cabWait-dt);cabCooldown=Max(0,cabCooldown-dt);
        if(!MarketRoute||Closed||Wanted){cabWait=0;return;}
        if(cabCooldown>0||cabWait>0)return;
        float east=cab.position.x+(float)land.ox;
        if(east>=35.5f&&east<=36.6f){
            cabWait=12;cabCooldown=28;
        }
    }
    void MarketVisitor(float dt){
        bool nearby=MarketRoute&&Vector2.Distance(Here,Front(0))<175;
        cabSign.gameObject.SetActive(nearby);
        if(nearby)cabSign.SetPositionAndRotation(pack[9].TransformPoint(0,1.39f,0),pack[9].rotation);
        shopper.root.gameObject.SetActive(false);
        if(!nearby||cabWait<=0||Closed)return;
        float age=12-cabWait;
        bool returning=age>7;
        if(age<.65f||age>11.7f||age>5.3f&&!returning)return;
        var curb=new Vector2(pack[9].position.x+(float)land.ox,8.45f);
        var door=Front(0)-Vector2.up*.92f;
        var p=Vector2.Lerp(curb,door,(returning?11.7f-age:age-.65f)/4.65f);
        shopper.Pose(land.Local(p.x,Ground(p.x,p.y),p.y),returning?180:0,1.85f,dt);
    }
    Vector2 trail;
    void SetUpProps(){
        fareTop=LawMesh("FareTop");parcel=LawMesh("Cargo");dolly=LawMesh("Dolly");
        shutter=LawMesh("Shutter");shutter.SetParent(locations[0].shutter,false);
        passenger=Person(40);shopper=Person(44);cabSign=LawMesh("FareTop");
        Paint(pack[9],Tint("FFB11E"));
        towed=CopyCar(sable,Tint("AF6043"));
        foreach(var t in new[]{fareTop,parcel,dolly,towed,passenger.root,shutter})t.gameObject.SetActive(false);
    }
    void CityProps(float dt){
        MarketVisitor(dt);shutter.gameObject.SetActive(Closed);
        int job=free&&!stolen?profile.job:-1;
        fareTop.gameObject.SetActive(job==0||job==1);
        parcel.gameObject.SetActive(job==2||job==5);
        dolly.gameObject.SetActive(job==4);
        towed.gameObject.SetActive(job==3||job==4);
        passenger.root.gameObject.SetActive(job==0);
        if(job<0)return;
        var body=car;
        if(job==0){
            var p=JobPoint;
            passenger.Pose(land.Local(p.x,Ground(p.x,-10.35),-10.35),0,0,dt);
        }
        if(job==3)towed.SetPositionAndRotation(land.Local(JobPoint.x,.032f,JobPoint.y),Quaternion.Euler(0,90,0));
        else if(job==4){
            Vector2 lead=walking?new Vector2((float)parkX,(float)parkZ):Here;
            Vector2 hitch=lead-new Vector2(body.forward.x,body.forward.z)*2.2f;
            if((trail-hitch).sqrMagnitude>100||(trail-hitch).sqrMagnitude<.1f)trail=lead-(lead-hitch)*2.48f;
            var forward=(hitch-trail).normalized;
            trail=hitch-forward*3.25f;
            var q=Quaternion.LookRotation(new Vector3(forward.x,0,forward.y));
            var pos=land.Local(trail.x,Ground(trail.x,trail.y)+.10f,trail.y);
            towed.SetPositionAndRotation(pos,q);
            dolly.SetPositionAndRotation(pos+q*new Vector3(0,-.07f,5.45f),q);
            Wheels(towed,spin,0);
        }else{
            var mount=job==0||job==1?fareTop:parcel;
            mount.SetPositionAndRotation(body.TransformPoint(0,body.name==gt.name?1.39f:1.52f,body.name==unit.name?-.51f:0),body.rotation);
        }
    }
}
