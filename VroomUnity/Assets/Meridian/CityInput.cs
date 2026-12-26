using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    bool AtGrid=>!walking&&Abs(speed)<3&&Vector2.Distance(Here,new Vector2(2,-191))<18;
    void LeaveRace(){free=true;started=true;done=false;speed=0;snap=true;}
    void CityKeys(Keyboard k,float dt){
        if(k.escapeKey.wasPressedThisFrame||k.mKey.wasPressedThisFrame){
            if(hasPhone)ClosePhone();else OpenPhone();
            return;
        }
        if(hasPhone){
            int change=(k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame?1:0)
                      -(k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame?1:0);
            if(change!=0){row=(row+options.Count+change)%options.Count;RefreshPhone();}
            if(k.enterKey.wasPressedThisFrame)Choose(row);
            return;
        }
        if(!free){
            if(k.enterKey.wasPressedThisFrame)Grid();
            if(k.tabKey.wasPressedThisFrame)LeaveRace();
            if(k.rKey.wasPressedThisFrame)Recover();
            return;
        }
        if(k.gKey.wasPressedThisFrame)guide=!guide;
        if(inside>=0){
            if(k.eKey.wasPressedThisFrame){
                if(AtExit){
                    if(onRoof||suite&&inside!=CabinId)EnterRoom(inside,roomPos.y>0);
                    else ExitRoom(roomPos.y>0);
                }else if(AtCounter){
                    if(Venue==0&&Closed)Say("THE TILL IS EMPTY");
                    else if(Wanted&&Venue!=5&&Venue!=3)Say("SERVICE SUSPENDED DURING SEARCH");
                    else OpenPhone(Services);
                }
            }
            if(Venue==0&&AtCounter&&!Closed&&k.fKey.isPressed){
                holdCrime+=dt;
                if(holdCrime>.92f)RobShop();
            }else holdCrime=0;
            return;
        }
        if(k.eKey.wasPressedThisFrame){
            if(riding||walking&&NearPier)Board();
            else if(walking){
                int id=Nearby(out bool back);
                if(id>=0)EnterRoom(id,back);
            }else if(AtGrid&&!Wanted){SaveCity();Grid();}
            return;
        }
        if(riding)return;
        bool f=k.fKey.wasPressedThisFrame;
        if(!walking&&f)Door();
        else if(walking&&!patrolTarget){
            FindDoor();
            if(candidate==null)holdTime=0;
            else if(fleet.ContainsKey(candidate)?f:HoldCar(candidate))Door();
        }
        if(k.rKey.wasPressedThisFrame&&impactDelay<=0){Unstick();impactDelay=1;}
        if(!sandbox||walking)return;
        if(k.lKey.wasPressedThisFrame)evening=!evening;
        if(k.hKey.wasPressedThisFrame)Explore(1450);
        if(k.vKey.wasPressedThisFrame)CycleRide();
        if(k.tabKey.wasPressedThisFrame)Roam();
    }
    void RobShop(){
        if(Closed||Venue!=0||!AtCounter)return;
        holdCrime=0;profile.closure=95;ReportCrime(1,true);Settle(96,"ALARM   /   REAR EXIT STRAIGHT AHEAD");
    }
    void UpdateJob(){
        if(profile.job<0||walking||stolen||Wanted||Abs(speed)>2||Vector2.Distance(Here,JobPoint)>8)return;
        int current=profile.job;
        if(current==0||current==3){
            profile.job++;Say(current==0?"PASSENGER ABOARD   /   TIDE HOTEL":"CAR ATTACHED   /   RETURN TO GARAGE");
            SaveCity();return;
        }
        profile.job=-1;Settle(current==1?85:current==2?70:current==4?95:120,"JOB COMPLETE");
    }
    void CityTick(float dt,Keyboard k){
        patrolTarget=null;
        if(Playing)TickLaw(dt,k);
        impactDelay-=dt;
        if(Playing){
            profile.closure=Max(0,profile.closure-dt);
            if(profile.business)profile.dividend=Min(175,profile.dividend+.5f*dt);
            if(!sandbox){dayTimer+=dt;if(dayTimer>360){evening=!evening;dayTimer=0;}}
            if(nav>=0&&nav!=6&&Vector2.Distance(Here,nav==7?new Vector2(2,-191):Front(nav==8?CabinId:nav))<3)nav=-1;
            if(nav==6&&!walking)nav=-1;
            UpdateJob();
            if((autosave+=dt)>20){SaveCity();autosave=0;}
        }
    }
    float dayTimer;
    string IndoorHint(){
        if(AtExit&&suite&&inside!=CabinId)return "E    RETURN TO LOBBY";
        if(AtExit)return onRoof?"E    ELEVATOR TO LOBBY":roomPos.y<0?"E    FRONT EXIT":"E    REAR EXIT";
        if(onRoof)return "RETURN TO THE LOBBY DOOR TO DESCEND";
        if(AtCounter){
            if(Venue==0)return Closed?"SHOP CLOSED    /    FIND AN EXIT":holdCrime>0?"TAKING CASH    "+RoundToInt(holdCrime*100)+"%":"E    SHOP       HOLD F    ROB TILL";
            if(Venue==6)return "E    MAIL ROOM";
            if(Venue==7)return "E    REST OR CHANGE CLOTHES";
            return "E    "+places[Venue]+" SERVICES";
        }
        return "APPROACH THE COUNTER     /     E AT A DOOR TO EXIT";
    }
    void CityHUD(){
        wallet.text=alert.text=locationText.text=actionText.text="";
        if(!free||paused)return;
        wallet.text=(sandbox?"SANDBOX":"$"+cash)+(health<100?"    /    "+health+" HP":"");
        alert.text=LawStatus;
        if(Wanted)turnSign.text="";
        if(HasTarget)locationText.text=Destination+"\n"+Direction(Target);
        else if(inside<0&&!riding)locationText.text="M   CITY MENU";
        if(!guide&&!riding){caption.text="";clock.text="";}
        if(riding)return;
        if(inside>=0){
            mode.text=onRoof?"TIDE HOTEL    /    ROOF":suite&&inside!=CabinId?"APARTMENT":places[Venue];
            caption.text=clock.text="";hint.text="WASD    MOVE       MOUSE    LOOK       M    MENU";
            actionText.text=IndoorHint();
        }else if(walking){
            int id=Nearby(out bool back);
            if(id>=0){
                actionText.text=id==0&&Closed?"CLOSED    /    "+CeilToInt(profile.closure)+" S":"E    ENTER "+places[locations[id].kind]+(back?"   /   REAR":"");
                hint.text="";
            }else if(patrolTarget||candidate!=null){
                hint.text="";
                actionText.text=patrolTarget||!fleet.ContainsKey(candidate)?
                    (holdTime>0?"TAKING VEHICLE   "+Min(100,RoundToInt(holdTime*147))+"%":"HOLD F    STEAL VEHICLE"):"F    ENTER VEHICLE";
            }else if(!NearPier&&LawHint!="")hint.text=LawHint;
        }else{
            if(notice>0)hint.text="WASD    DRIVE       F    GET OUT       M    CITY MENU       ESC    PAUSE";
            if(AtGrid&&!Wanted)actionText.text="E    MERIDIAN SPRINT";
            else if(!HasTarget&&notice>0)actionText.text="SUNPIER MARKET     /     "+Direction(Front(0));
            if(stolen&&!guide)caption.text="STOLEN   /   "+CarName;
        }
        if(keyTimer>0){if(Wanted)actionText.text=status;else turnSign.text=status;}
        if(profile.job>=0&&(stolen||Wanted))actionText.text="JOB PAUSED   /   USE A LEGAL CAR AND LOSE POLICE";
    }
}
