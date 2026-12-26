using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    bool walking,evening;
    float twilight;
    void Atmosphere(float dt){
        twilight=MoveTowards(twilight,evening?1:0,dt*.88f);
        Shader.SetGlobalFloat("_Evening",twilight);
        if(RenderSettings.sun)RenderSettings.sun.intensity=Lerp(2.48f,.17f,twilight);
    }
    double parkX,parkZ;
    float parkYaw,pitch,orbit,hop,vertical,notice;
    bool NearCar=>Math.Abs(x-parkX)<4.4 && Math.Abs(z-parkZ)<4.4;
    void Roam(){
        Grid();free=true;walking=false;orbit=pitch=0;
        x=22;z=-19;heading=91;notice=7;
        for(int n=0;n<12&&TouchesCar(x,z);n++)x+=5.6;
        Cursor.lockState=CursorLockMode.None;
    }
    static bool Street(double a,double b){
        if(b>510||b< -10)return Math.Abs(a-Highlands.Road(b))<=9.5;
        return Math.Abs(a)<310 && Math.Min(Math.Abs(a-Math.Round(a/100)*100),Math.Abs(b-Math.Round(b/100)*100))<=10.5;
    }
    bool Allowed(double a,double b){
        if(free&&ready&&LawBlocked(a,b))return false;
        // Only the edge of the island, bridge railings and solid props block travel.
        float radius=walking?.29f:1.01f;
        double offset=Math.Abs(a-Highlands.Road(b));
        bool island=Math.Abs(a)<336-radius && b> -31+radius && b<531-radius;
        bool pier=Math.Abs(a)<33-radius && b> -355 && b< -315;
        bool bridge=(b<0&&b>=-315&&Math.Abs(a)<9.94-radius)||offset<9.29-radius;
        bool mainland=b>650||b< -475||Math.Abs(a)>530;
        if(!island&&!pier&&!bridge&&!mainland&&land.CoastHeight(a,b)<-2.4f)return false;
        if(!island&&!pier&&!mainland&&((b< -31&&b> -315)||(b< -355&&b> -475)||b>530)&&offset>9.24-radius&&offset<10.7+radius)return false;
        var p=land.Local(a,Ground(a,b)+.83f,b);
        if(walking){
            var dir=Quaternion.Euler(0,-parkYaw,0)*new Vector3((float)(a-parkX),0,(float)(b-parkZ));
            if(Abs(dir.x)<1.23f&&Abs(dir.z)<2.43f)return false;
        }
        if(TouchesCar(a,b))return false;
        if(land.TrunkAt(a,b,radius))return false;
        return !Physics.CheckBox(p,new Vector3(radius,.69f,walking?.29f:2.05f),Quaternion.Euler(0,heading,0),1,QueryTriggerInteraction.Ignore);
    }
    float Ground(double a,double b){
        if(Math.Abs(a)<337&&b>=-32&&b<=532){
            if(b<0&&Math.Abs(a)<10.8)return 0;
            if(Math.Abs(a)>311||b< -11||b>511)return -.06f;
            double u=Math.Abs(a-Math.Round(a/100)*100),v=Math.Abs(b-Math.Round(b/100)*100);
            float curb=SmoothStep(0,.217f,(float)((Math.Min(u,v)-10.1)/.98));
            if((Math.Abs(a-150)<33&&Math.Abs(b-150)<33)||(Math.Abs(a+150)<33&&Math.Abs(b-250)<33))return .455f;
            return curb;
        }
        if(Math.Abs(a)<33.9&&b> -356&&b<-314)return 0;
        return land.Height(a,b);
    }
    Vector3 lastEye;
    Quaternion lastLook;
    float pan;
    void CameraChange(){
        pan=.37f;lastEye=cam.transform.position;lastLook=cam.transform.rotation;
    }
    void EaseCamera(float dt){
        if(pan<=0)return;
        pan-=dt;float t=SmoothStep(0,1,1-pan/.37f);
        if((lastEye-cam.transform.position).sqrMagnitude<144)
            cam.transform.SetPositionAndRotation(Vector3.Lerp(lastEye,cam.transform.position,t),Quaternion.Slerp(lastLook,cam.transform.rotation,t));
    }
    void Door(){
        if(!free||riding)return;
        if(Abs(speed)>2.5f){Say("SLOW DOWN TO GET OUT",1.5f);return;}
        if(walking){TakeWheel();}else{
            parkX=x;parkZ=z;parkYaw=heading;
            walking=true;
            foreach(float s in new[]{-1.96f,1.96f,-1.61f,1.61f}){
                double a=x+s*Cos(heading*Deg2Rad),b=z-s*Sin(heading*Deg2Rad);
                if(!Allowed(a,b))continue;
                x=a;z=b;pitch=9;boom=3.7f;hop=vertical=speed=footPace=0;notice=5;keyTimer=0;
                facing=heading;CameraChange();
                if(test==null)Cursor.lockState=CursorLockMode.Locked;
                return;
            }
            walking=false;
        }
    }
    void Foot(float dt,float gas,float side,bool sprint,bool jump){
        var delta=Mouse.current?.delta.ReadValue()??Vector2.zero;
        if(test==null){
            heading+=delta.x*.105f;pitch=Clamp(pitch-delta.y*.095f,-19,62);
            if(Keyboard.current.qKey.isPressed)heading-=dt*105;
            if(!NearPier&&Keyboard.current.eKey.isPressed)heading+=dt*105;
        }
        if(jump&&hop==0)vertical=4.1f;
        vertical-=dt*12;hop=Max(0,hop+vertical*dt);
        if(hop==0)vertical=0;
        Vector3 dir=Quaternion.Euler(0,heading,0)*Vector3.ClampMagnitude(new Vector3(side,0,gas),1);
        var step=dir*(dt*(sprint?6.6f:3.1f));
        double oldX=x,oldZ=z;
        if(Allowed(x+step.x,z))x+=step.x;
        if(Allowed(x,z+step.z))z+=step.z;
        Vector2 moved=new((float)(x-oldX),(float)(z-oldZ));
        if(moved.sqrMagnitude>.0000001f)
            facing=MoveTowardsAngle(facing,Atan2(moved.x,moved.y)*Rad2Deg,dt*590);
        footPace=MoveTowards(footPace,moved.magnitude/Max(dt,.0001f),dt*26);
    }
    void FootCamera(float dt){
        car.position=land.Local(parkX,Ground(parkX,parkZ)+.032f,parkZ);
        car.rotation=Quaternion.Euler(0,parkYaw,0);
        motor.volume=0;
        if(riding)RideView();
        else {FindDoor();ShoulderView(dt);}
    }
    void OnApplicationFocus(bool focused){
        if(focused&&walking&&!paused&&test==null)Cursor.lockState=CursorLockMode.Locked;
    }
    void OnDisable(){Cursor.lockState=CursorLockMode.None;}
}
