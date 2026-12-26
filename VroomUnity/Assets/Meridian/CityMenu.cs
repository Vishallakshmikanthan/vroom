using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
public sealed partial class Drive {
    Text wallet,alert,locationText,actionText,panelTitle,panelList,panelSide,panelFoot;
    GameObject panel;
    readonly List<(string name,Action fire)> options=new();
    int nav=-1,row;
    float holdCrime,impactDelay,autosave;
    bool hasPhone=>panel&&panel.activeSelf;
    const int Services=1,Directory=2,Work=3,Tools=4;
    Vector2 JobPoint=>profile.job switch{
        0=>new Vector2(45,-6),1=>new Vector2(133,6),2=>new Vector2(-154,6),
        3=>new Vector2(-175,105),4=>new Vector2(-35,6),5=>new Vector2(0,500),_=>default};
    string JobTitle=>profile.job switch{
        0=>"TAXI PICKUP",1=>"TIDE HOTEL FARE",2=>"WEST QUAY DELIVERY",3=>"TOW PICKUP",4=>"RETURN TO GARAGE",5=>"NORTHBANK COURIER",_=>""};
    bool HasTarget=>profile.job>=0||nav>=0;
    Vector2 Target=>profile.job>=0?JobPoint:nav==6?new Vector2((float)parkX,(float)parkZ):nav==7?new Vector2(2,-191):Front(nav==8?CabinId:nav);
    string Destination=>profile.job>=0?JobTitle:nav==6?"YOUR CAR":nav==7?"MERIDIAN SPRINT":nav==8?places[7]:places[nav];
    string Direction(Vector2 p){
        var d=p-Here;
        string[] words={"N","NE","E","SE","S","SW","W","NW"};
        return words[(RoundToInt(Atan2(d.x,d.y)*Rad2Deg/45)+8)%8]+"   "+RoundToInt(d.magnitude)+" M";
    }
    void SetUpPhone(){
        var canvas=hint.transform.parent;
        var font=Resources.Load<Font>("Label");
        var display=Resources.Load<Font>("Display");
        RectTransform Rect(string id,Transform parent,float a,float b,float u,float v,float w,float h){
            var t=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent,false);t.anchorMin=t.anchorMax=t.pivot=new Vector2(a,b);
            t.anchoredPosition=new(u,v);t.sizeDelta=new(w,h);return t;
        }
        Text Write(RectTransform rect,int size,Color c,TextAnchor align,bool bold=false){
            var label=rect.gameObject.AddComponent<Text>();label.font=bold?display:font;label.fontSize=size;
            label.color=c;label.alignment=align;label.raycastTarget=false;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Overflow;
            var shadow=label.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(0,0,0,.88f);
            return label;
        }
        wallet=Write(Rect("Balance",canvas,1,1,-48,-35,430,48),28,Color.white,TextAnchor.MiddleRight,true);
        alert=Write(Rect("Police",canvas,.5f,1,0,-36,760,55),24,new Color(1,.64f,.35f),TextAnchor.MiddleCenter,true);
        locationText=Write(Rect("Route",canvas,0,1,47,-272,420,75),18,mint,TextAnchor.UpperLeft);
        actionText=Write(Rect("Action",canvas,.5f,0,0,78,980,46),23,mint,TextAnchor.MiddleCenter,true);
        var shade=Rect("Meridian",canvas,.5f,.5f,0,0,4000,4000);
        shade.gameObject.AddComponent<Image>().color=new Color(.016f,.033f,.055f,.81f);
        panel=shade.gameObject;
        var card=Rect("Directory",shade,.5f,.5f,0,0,1000,650);
        card.gameObject.AddComponent<Image>().color=new Color(.035f,.072f,.1f,.97f);
        Rect("Accent",card,0,1,0,0,1000,6).gameObject.AddComponent<Image>().color=mint;
        panelTitle=Write(Rect("Heading",card,0,1,48,-40,880,65),42,Color.white,TextAnchor.MiddleLeft,true);
        panelList=Write(Rect("Options",card,0,1,52,-136,520,420),23,Color.white,TextAnchor.UpperLeft);
        panelList.lineSpacing=1.28f;
        panelSide=Write(Rect("Guide",card,0,1,615,-137,355,435),19,new Color(.71f,.81f,.85f),TextAnchor.UpperLeft);
        panelSide.lineSpacing=1.36f;
        panelFoot=Write(Rect("Navigation",card,0,0,50,33,920,40),18,mint,TextAnchor.MiddleLeft);
        panel.SetActive(false);
    }
    void ClosePhone(){
        paused=false;panel.SetActive(false);AudioListener.pause=false;
        if(test==null)Cursor.lockState=walking?CursorLockMode.Locked:CursorLockMode.None;
    }
    void OpenPhone(int section=0){
        row=0;options.Clear();
        paused=true;AudioListener.pause=true;panel.SetActive(true);Cursor.lockState=CursorLockMode.None;
        string title=section switch{Services=>places[Venue],Directory=>"CITY DIRECTORY",Work=>"DISPATCH",Tools=>"SANDBOX",_=>sandbox?"PORT MERIDIAN    /    SANDBOX":"PORT MERIDIAN"};
        panelTitle.text=title;
        panelFoot.text="W / S   SELECT          ENTER   CONFIRM          ESC   CLOSE";
        panelSide.text=(sandbox?"UNLIMITED CASH":"$"+cash)+"    /    "+health+" HP\n\n"+CarName+"    "+(stolen?"STOLEN":"")+"\n"+RoundToInt(fleet[car].condition)+"% CONDITION\n\nF   GET IN OR OUT\nE   INTERACT\nG   RECORD GUIDE\nSPACE   BRAKE / JUMP\nJ   STRIKE     K   DODGE\nT   ARM     B   SURRENDER";
        void Add(string name,Action fire)=>options.Add((name,fire));
        void Service(string name,Action action)=>Add(name,()=>{action();SaveCity();});
        if(section==Services){
            switch(Venue){
            case 0:
                Service("Buy lunch    $8",()=>{if(Spend(8)){health=Min(100,health+35);Say("LUNCH    /    "+health+" HP");}});
                Add("Take a delivery    +$70",()=>StartJob(2));
                Service(profile.business?"Collect stall income    $"+(int)profile.dividend:"Buy a market stall    $420",()=>{
                    if(profile.business){Settle((int)profile.dividend,"STALL INCOME");profile.dividend=0;}
                    else if(Spend(420)){profile.business=true;Say("STALL PURCHASED   /   $30 PER MINUTE");}
                });
                Add("Ask about the neighborhood",()=>Say("THE GARAGE IS WEST.  TRY THE ALLEY BEHIND US.",6));break;
            case 1:
            case 7:
                if(Venue==1&&(profile.home||profile.rented))Add("Go upstairs",()=>EnterRoom(inside,false,false,true));
                Service(profile.home||suite?"Sleep until morning":"Rent room overnight    $18",()=>{if(profile.home||suite||Spend(18)){if(!suite)profile.rented=true;dayTimer=0;evening=false;health=100;profile.closure=0;Say("RESTED    /    100 HP");}});
                if(!profile.home&&!suite)Service("Buy apartment    $290",()=>{if(Spend(290)){profile.home=true;Say("APARTMENT PURCHASED");}});
                Service("Next jacket    $22 first wear",()=>{
                    int next=(profile.jacket+1)%(jackets.Length+1);
                    if((profile.closet&(1<<next))==0&&!Spend(22))return;
                    profile.closet|=1<<next;profile.jacket=next;Dress();Say("JACKET   "+(next+1));
                });
                Service("Save game",()=>Say("PROGRESS SAVED"));break;
            case 2:
                Service("Repair current car    $25",()=>{if(Spend(25)){fleet[car].condition=100;Say("REPAIRED");}});
                Service("Next paint color    $35",PaintRide);
                if(recordCount==6)Service("Apply gold finish",()=>Paint(car,Tint("FFC240")));
                Service(stolen?"Sell stolen vehicle    +$115":"Store personal vehicle",()=>Trade(stolen));
                Service("Retrieve stored vehicle",()=>Retrieve(false));
                Service("Buy an Apex GT    $340",()=>BuyRide(gt,340));
                Service("Buy a Sable    $210",()=>BuyRide(sable,210));
                Add("Tow a car    +$95",()=>StartJob(3));break;
            case 3:
                Add("Elevator to roof",()=>EnterRoom(inside,false,true));
                Add("Ask for courier work    +$120",()=>StartJob(5));break;
            case 4:
                Service("Get treatment    $15",()=>{if(Spend(15)){health=100;Say("HEALTH RESTORED");}});break;
            case 5:
                if(Wanted)Add("Surrender",Surrender);
                else Service("Release impounded car    $30",()=>Retrieve(true));break;
            case 6:
                Add("Visit the furnished suite",()=>EnterRoom(inside,false,false,true));
                Add("Take a parcel to Northbank    +$120",()=>StartJob(5));
                Add("View building directory",()=>OpenPhone(Directory));break;
            }
            Add("Leave counter",()=>{});
        }else if(section==Directory){
            for(int i=0;i<9;i++){
                int id=i;Vector2 goal=i==6?new Vector2((float)parkX,(float)parkZ):i==7?new Vector2(2,-191):Front(i==8?CabinId:i);
                if(i==6&&!walking)continue;
                Add((i==6?"YOUR CAR":i==7?"MERIDIAN SPRINT":i==8?places[7]:places[i])+"    "+Direction(goal),()=>{nav=id;Say("DESTINATION SET");});
            }
            Add("Clear marker",()=>nav=-1);
            panelSide.text="SET A DESTINATION\n\nFollow the white dot on\nyour map. The compass\nshows the distance.\n\nLook for a lit door and\nwalk up to enter with E.\n\nActive jobs take priority.";
        }else if(section==Work){
            if(profile.job>=0)Service("End job",()=>{profile.job=-1;Say("OFF DUTY");});
            else{
                Add("Taxi fare    +$85",()=>StartJob(0));
                Add("Market delivery    +$70",()=>StartJob(2));
                Add("Tow request    +$95",()=>StartJob(3));
                Add("Northbank parcel    +$120",()=>StartJob(5));
            }
            panelSide.text="DRIVE FOR THE CITY\n\nUse a legal vehicle.\nFollow the white dot and\nstop at each destination.\n\nNo timer. Leave a job at\nany time from this menu.";
        }else if(section==Tools){
            Service(noPolice?"Enable police":"Disable police",()=>{noPolice=!noPolice;ResetLaw();});
            Service("Toggle daylight",()=>evening=!evening);
            if(inside<0&&!walking){
                Add("Spawn next car",CycleRide);
                Add("Travel to Sierra Pass",()=>Explore(1450));Add("Return to Sunpier",Roam);
            }
        }else{
            Add("Resume",()=>{});
            if(free){
                Add("City directory",()=>OpenPhone(Directory));
                Add(profile.job>=0?"Manage job":"Find work",()=>OpenPhone(Work));
                if(!Wanted&&!riding&&inside<0){
                    if(walking)Add("Cab to your car    $5",CallTaxi);
                    else Add("Tow to the waterfront    $12",()=>{if(Spend(12)){Roam();SaveCity();}});
                    Add("Unstick nearby",Unstick);
                }
                if(!riding&&inside<0&&profile.home&&!Wanted)Add("Go home",GoHome);
                if(sandbox)Add("Sandbox tools",()=>OpenPhone(Tools));
                Add("Save progress",SaveCity);
                Add(sandbox?"Switch to City Life":"Switch to Sandbox",SwitchProfile);
            }else{Add("Restart sprint",Grid);Add("Return to free roam",LeaveRace);}
            Add(ultra?"Graphics    High  >  Performance":"Graphics    Performance  >  High",()=>SetGraphics(!ultra));
            Add("Save and quit",()=>{SaveCity();Application.Quit();});
        }
        RefreshPhone();
    }
    void RefreshPhone(){
        var labels=new string[options.Count];
        for(int i=0;i<labels.Length;i++)labels[i]=i==row?"<color=#70F7B5>>    "+options[i].name+"</color>":"      "+options[i].name;
        panelList.text=string.Join("\n",labels);
    }
    void Choose(int index){
        var fire=options[index].fire;
        ClosePhone();fire();
    }
    void BuyRide(Transform model,int price){
        if(stolen){Say("SELL STOLEN CAR FIRST");return;}
        if(!Spend(price))return;
        var v=fleet[car];if(v.id.StartsWith("loan-"))v.sold=true;else v.stored=true;
        fleet.Remove(car);Destroy(car.gameObject);NewRide(model,Tint("155A7D"),new Vector2(-32,6),false);
        Say(CarName+"    /    READY OUTSIDE");
    }
    void CycleRide(){
        var model=car.name==gt.name?sable:car.name==sable.name?unit:gt;
        fleet[car].sold=true;fleet.Remove(car);Destroy(car.gameObject);
        NewRide(model,Tint("C03736"),Here,true);Say(CarName);SaveCity();
    }
    void GoHome(){
        riding=false;
        if(!walking){parkX=x;parkZ=z;parkYaw=heading;}
        var p=Front(1);x=p.x;z=p.y-1.5;EnterRoom(1,false,false,true);Cursor.lockState=CursorLockMode.Locked;
    }
    void CallTaxi(){
        if(!Spend(5))return;
        x=parkX;z=parkZ;heading=parkYaw;walking=false;speed=0;snap=true;
        Cursor.lockState=CursorLockMode.None;Say("BACK AT YOUR CAR");SaveCity();
    }
    void Unstick(){
        for(int d=1;d<=18;d++)for(int a=0;a<12;a++){
            double u=x+d*Sin(a*PI/6),v=z+d*Cos(a*PI/6);
            if(!Allowed(u,v))continue;
            x=u;z=v;speed=hop=vertical=0;snap=true;return;
        }
    }
    void StartJob(int index){
        if(stolen||Wanted){Say("LEGAL CAR AND CLEAR RECORD REQUIRED");return;}
        profile.job=index;Say(JobTitle+"    /    FOLLOW THE WHITE DOT");SaveCity();
    }
}
