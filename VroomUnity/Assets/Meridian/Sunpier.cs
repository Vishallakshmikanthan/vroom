using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    readonly Vector2[] drops={
        new(46,-19),new(-185,-17),new(121,151),new(-174,230),new(215,309),new(0,506)
    };
    readonly string[] venues={"SUNPIER MARKET","WEST QUAY","SCULPTURE GARDEN","PALM WALK","EAST ARCADE","NORTHBANK"};
    readonly Transform[] discs=new Transform[6],cabins=new Transform[24];
    readonly bool[] found=new bool[6];
    Transform rim;
    float wheelAngle,rideProgress;
    bool riding,guide=true;
    int seat,recordCount;
    bool NearPier=>Math.Abs(x-76)<7.2&&Math.Abs(z+22.75)<4.6;
    void SetUpPier(){
        rim=GameObject.Find("Orbit rim").transform;
        for(int i=0;i<24;i++)cabins[i]=GameObject.Find("Gondola "+i).transform;
        discs[0]=GameObject.Find("Gold vinyl").transform;
        for(int i=1;i<discs.Length;i++)discs[i]=Instantiate(discs[0],city);
    }
    void Board(){
        if(!walking||!NearPier)return;
        if(riding){LeavePier();return;}
        seat=((24-RoundToInt(wheelAngle/15))%24+24)%24;
        riding=true;rideProgress=0;notice=keyTimer=0;
        rider.gameObject.SetActive(false);
    }
    void LeavePier(){
        riding=false;pitch=9;heading=facing=0;boom=3.6f;
        x=76;z=-22;notice=2;footPace=hop=0;
    }
    void Pier(float dt){
        if(riding){
            rideProgress+=dt;
            if(rideProgress>=36)LeavePier();
        }
        wheelAngle=Repeat(wheelAngle+dt*(riding?10:4.1f),360);
        rim.localRotation=Quaternion.Euler(0,0,wheelAngle);
        for(int i=0;i<24;i++){
            float a=Deg2Rad*(i*15+wheelAngle);
            cabins[i].localPosition=rim.localPosition+new Vector3(20*Sin(a),-20*Cos(a),0);
        }
        for(int i=0;i<drops.Length;i++){
            if(found[i])continue;
            var d=drops[i];
            float y=Ground(d.x,d.y)+1.3f+Sin(Time.time*2.7f+i)*.14f;
            discs[i].position=land.Local(d.x,y,d.y);
            discs[i].rotation=Quaternion.Euler(7,Time.time*73+i*15,0);
            discs[i].gameObject.SetActive(free);
            if(free&&inside<0&&!riding&&Math.Abs(d.x-x)<2.35&&Math.Abs(d.y-z)<2.35){
                found[i]=true;discs[i].gameObject.SetActive(false);
                recordCount++;
                if(recordCount==drops.Length){
                    Paint(car,new Color(.99f,.68f,.19f));Say("FULL COLLECTION    /    GOLD PAINT UNLOCKED",6);
                }else Say("GOLD RECORD    /    "+venues[i]+"     "+recordCount+" OF "+drops.Length,3.4f);
                SaveCity();
            }
        }
    }
    void RideView(){
        Vector3 at=cabins[seat].position+Vector3.down*1.69f;
        float wide=SmoothStep(0,1,Clamp01((rideProgress-2)*.31f))*SmoothStep(0,1,Clamp01((34-rideProgress)*.31f));
        var offset=new Vector3(10*Sin(rideProgress*.21f),2.3f+wide*5,-10-wide*8);
        Vector3 eye=at+offset;
        cam.transform.position=eye;
        cam.transform.LookAt(at+new Vector3(0,wide*1.8f,wide*7));
        cam.fieldOfView=62;
    }
    string Compass(){
        if(!guide||recordCount==6||!free||riding)return "";
        int nearest=0;double best=double.MaxValue;
        for(int i=0;i<drops.Length;i++){
            if(found[i])continue;
            var d=drops[i];double range=(d.x-x)*(d.x-x)+(d.y-z)*(d.y-z);
            if(range<best){best=range;nearest=i;}
        }
        var p=drops[nearest];
        float angle=Atan2((float)(p.x-x),(float)(p.y-z))*Rad2Deg;
        var compass=new[]{"N","NE","E","SE","S","SW","W","NW"};
        return venues[nearest]+"    "+compass[(RoundToInt(angle/45)+8)%8]+"   "+RoundToInt((float)Math.Sqrt(best))+" M";
    }
    void WorldHUD(){
        if(!free||paused)return;
        if(riding){
            mode.text="SUNPIER";caption.text="SUNPIER";clock.text=CeilToInt(36-rideProgress)+" S";
            hint.text="E    LEAVE THE WHEEL";return;
        }
        if(NearPier||z< -10&&z> -33&&x>21&&x<130)mode.text="SUNPIER";
        if(guide){
            caption.text=recordCount==6?"GOLD EDITION":"GOLD RECORDS    "+recordCount+" / 6";
            clock.text=Compass();
        }
        if(walking){
            if(NearPier)hint.text="E   RIDE THE WHEEL";
            else if(candidate!=null)hint.text=candidate==car?"F   GET BACK IN":candidateSlot>=0?"F   TAKE DRIVER'S SEAT":"F   ENTER PARKED CAR";
            else if(notice>0)hint.text="WASD   MOVE      SHIFT   RUN      SPACE   JUMP      MOUSE   LOOK";
            if(guide)turnSign.text="CAR    "+RoundToInt((float)Math.Sqrt((parkX-x)*(parkX-x)+(parkZ-z)*(parkZ-z)))+" M";
        }else if(NearPier)hint.text="STOP AND PRESS F TO VISIT SUNPIER";
        if(keyTimer>0)turnSign.text=status;
    }
}
