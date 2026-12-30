using System;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    DistrictContent district;
    int marketSpot=-1,tankSpot=-1;
    Drive.Walker malar,motorist;
    Transform brokenCar;
    Encounter nearbyEvent;
    float eventTimer,wear;
    Vector3 marketPosition,breakdownPosition;
    bool wasWearing;
    float CarPower=>story==null?1:(story.Owns(Upgrade.Tune)?1.12f:1)*(1-.18f*wear);
    bool AtMarket=>marketSpot>=0&&Flat(player-spots[marketSpot].Road).sqrMagnitude<50*50;
    bool AtDelivery=>tankSpot>=0&&Flat(player-spots[tankSpot].Road).sqrMagnitude<22*22;
    bool NearMalar=>malar!=null&&malar.root.gameObject.activeSelf&&(player-marketPosition).sqrMagnitude<4*4;
    bool NearBreakdown=>nearbyEvent==Encounter.Breakdown&&(player-breakdownPosition).sqrMagnitude<5*5;

    Transform CityCar(string label,int colour){
        var t=Instantiate(sedan);t.name=label;
        var block=new MaterialPropertyBlock();
        block.SetColor("_Paint",C(colour));
        block.SetVector("_CarState",new Vector4(1,1,0,2));
        t.GetComponent<Renderer>().SetPropertyBlock(block);
        t.gameObject.SetActive(false);
        return t;
    }
    void SetupCity(){
        district=Resources.Load<DistrictContent>("Mylapore");
        marketSpot=Array.FindIndex(spots,p=>p?.name==district.pickup);
        tankSpot=Array.FindIndex(spots,p=>p?.name==district.destination);
        malar=CreateNamedNpc(district.resident,district.colour,.97f,1);
        motorist=CreateNamedNpc("Stranded driver","939456",.97f,3);
        brokenCar=CityCar("Breakdown",0xc99940);
        cruiser=CityCar("Traffic patrol",0xe8eeee);
        for(int i=0;i<2;i++){
            var light=new GameObject("Patrol beacon").AddComponent<Light>();
            light.transform.SetParent(cruiser,false);
            light.transform.localPosition=V(i==0?-.48f:.48f,0,1.65f);
            light.color=i==0?Color.red:Color.blue;light.range=8;
            beacons[i]=light;
        }
        ApplyJacket();
    }
    readonly Light[] beacons=new Light[2];
    void ApplyJacket(){
        wasWearing=story.wearJacket;
        var props=new MaterialPropertyBlock();
        props.SetColor("_Paint",story.wearJacket?C(0xb84c2c):C(0x277982));
        foreach(var part in avatar.root.GetComponentsInChildren<MeshRenderer>(true))part.SetPropertyBlock(props);
    }
    void EndEncounter(){
        nearbyEvent=Encounter.None;eventTimer=0;
        if(brokenCar)brokenCar.gameObject.SetActive(false);
        if(motorist!=null)motorist.root.gameObject.SetActive(false);
    }
    bool FindKerb(int id,out Vector3 point,bool carSpace=false){
        var place=spots[id];
        for(int i=0;i<20;i++){
            var axis=Forward(place.angle+(i%2==0?90:-90));
            point=place.Road+axis*(4.6f+i/6)+Forward(place.angle)*((i/2%3-1)*6);
            if(!ResidentClear(point)||Physics.Linecast(point+U,place.Road+U))continue;
            if(carSpace&&(!SafePlace(point)||(point-car.position).sqrMagnitude<30))continue;
            return true;
        }
        point=default;return false;
    }
    int flowerChat;
    bool FlowerTalk(){
        if(story.overheardFlowers||story.districtJob!=DistrictJob.Ready||mode!=Mode.Walk||
            !npcLakshmi.root.gameObject.activeSelf||!npcMeenakshi.root.gameObject.activeSelf||
            (player-Lane(LaneSite.Tea).Pin).sqrMagnitude>12*12){flowerChat=0;return false;}
        switch(flowerChat++){
            case 0:Speak("Lakshmi","Does Malar still need a driver in Mylapore?","lead");break;
            case 1:Speak("Meenakshi","Yes! Flowers for the temple tank. Send Arjun.","reply");break;
            default:
                Speak("Lakshmi","I'll tell Arjun to call her.","hand");
                story.overheardFlowers=true;
                story.AddMessage("overheard","Lakshmi","Malar-kku call pannu.","Call Malar in Contacts for the Mylapore flower run.");
                SaveStory();break;
        }
        return true;
    }
    void CityTick(float dt){
        if(story==null||!cruiser)return;
        if(wasWearing!=story.wearJacket)ApplyJacket();
        PoliceTick(dt);
        for(int i=0;i<2;i++)beacons[i].intensity=PoliceActive&&((int)(Time.time*6)%2)==i?12:0;
        if(tour||room||mode==Mode.Fly){
            EndEncounter();malar.root.gameObject.SetActive(false);return;
        }
        if(extraGoal>=0&&(player-spots[extraGoal].Road).sqrMagnitude<16*16)extraGoal=-1;
        if(AtMarket&&story.districtJob!=DistrictJob.Locked){
            if(!malar.root.gameObject.activeSelf&&!FindKerb(marketSpot,out marketPosition))return;
            var d=player-marketPosition;
            malar.Pose(marketPosition,Atan2(d.x,d.z)*Rad2Deg,0,dt);
        }else malar.root.gameObject.SetActive(false);

        bool critical=BusyCity||story.CanCall||story.StateOf(MissionId.M05_WrongParcel)==MissionState.Active
            ||story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Active||practiceMode;
        if(critical){EndEncounter();return;}
        if(nearbyEvent!=Encounter.None){
            eventTimer-=dt;
            if(eventTimer<=0||nearbyEvent==Encounter.Breakdown&&(player-breakdownPosition).sqrMagnitude>120*120)EndEncounter();
            return;
        }
        if(Speaking&&!onAir||incoming!=""||InCutscene||sheet!=Sheet.None)return;
        if(FlowerTalk())return;
        bool lane=(player-Lane(LaneSite.Neighbour).Pin).sqrMagnitude<32*32;
        bool garage=(player-Lane(LaneSite.Garage).Road).sqrMagnitude<72*72;
        var evt=story.PickEncounter(false,rain>.35f,lane,garage,AtMarket);
        if(evt==Encounter.None)return;
        switch(evt){
            case Encounter.Breakdown:
                if(!FindKerb(Id(LaneSite.Garage),out var pos,true))return;
                var angle=Lane(LaneSite.Garage).angle;
                breakdownPosition=pos+Forward(angle)*3;
                if(!ResidentClear(breakdownPosition))return;
                brokenCar.SetPositionAndRotation(pos+U*.04f,Quaternion.Euler(0,angle,0));
                brokenCar.gameObject.SetActive(true);
                motorist.Pose(breakdownPosition,angle+180,0,dt);
                Speak("Arjun","A driver needs help. Stop by the yellow sedan.","rainHelp");
                break;
            case Encounter.Airport:
                story.airportReminder=story.day;
                Speak("Meenakshi","Can you take me to the airport?","airport");break;
            case Encounter.Race:
                story.lastRaceInvite=story.day;
                Speak("Durga","Want a practice run at Marina?","raceInvite");break;
            case Encounter.Mylapore:
                Speak(district.resident,"Over here! Could you take a basket of jasmine to the temple tank?");break;
        }
        nearbyEvent=evt;eventTimer=evt==Encounter.Breakdown?65:12;
        story.nextEncounter=story.CityHours+.5;SaveStory();
    }

    bool CityInput(Keyboard kb,float dt){
        if(PoliceActive&&kb.bKey.wasPressedThisFrame){
            if(Abs(velocity)<1)Surrender();else Notify("Stop first, then press B");
            return true;
        }
        if(PhoneTick(kb,dt))return true;
        if(kb.iKey.wasPressedThisFrame){sheet=Sheet.Journal;journalTab=4;hidden=false;return true;}
        if(AtFlat&&kb.digit4Key.wasPressedThisFrame){sheet=Sheet.HomeShop;return true;}
        if(room)return false;
        if(nearbyEvent==Encounter.Race&&kb.yKey.wasPressedThisFrame&&!BusyCity){
            EndEncounter();Arrive(Id(LaneSite.Marina),true);BeginMarinaLoop(true);return true;
        }
        if(mode!=Mode.Walk||PoliceActive)return false;
        if(kb.qKey.wasPressedThisFrame&&NearMalar){
            if(story.districtJob==DistrictJob.Ready){sheet=Sheet.Malar;SpeakChoice();}
            else Say(district.resident,"Vanakkam, Arjun!",story.districtJob==DistrictJob.Deliver?"Take the flowers to the tank.":story.districtJob==DistrictJob.Donated?"The lane still smells of jasmine. Thank you.":"That hotel wants our next shipment too.");
            return true;
        }
        if(kb.eKey.wasPressedThisFrame){
            if(NearBreakdown){
                if(story.HelpDriver()){EndEncounter();SaveStory();Say("Driver","Nandri!","The engine started! Here's ninety rupees for helping out.");}
                return true;
            }
            if(story.districtJob==DistrictJob.Deliver&&AtDelivery){
                sheet=Sheet.Malar;
                Speak("Malar","One to sell to the hotel. Two to give the flowers to the neighbourhood.");return true;
            }
        }
        if(AtMarket&&kb.yKey.wasPressedThisFrame&&story.Owns(Upgrade.Loft)){
            OpenInterior(new Entry(player,"Mylapore loft",Space.Home,0,spots[marketSpot]));return true;
        }
        return false;
    }
    void CitySheetInput(Keyboard kb,bool back){
        if(back){sheet=Sheet.None;return;}
        if(sheet==Sheet.Malar){
            if(story.districtJob==DistrictJob.Ready){
                if(!kb.digit1Key.wasPressedThisFrame)return;
                story.districtJob=DistrictJob.Deliver;extraGoal=tankSpot;Track();
                story.AddMessage(district.jobId+".pickup",district.resident,"Kulatthukku kondu po.",$"Take the {district.goods} to {district.destination}. Press E on foot.");
            }else{
                if(!kb.digit1Key.wasPressedThisFrame&&!kb.digit2Key.wasPressedThisFrame)return;
                story.FinishDistrict(district,kb.digit2Key.wasPressedThisFrame);
                extraGoal=-1;routing=false;
            }
            sheet=Sheet.None;EndEncounter();SaveStory();return;
        }
        for(int i=0;i<5;i++)if(kb[UnityEngine.InputSystem.Key.Digit1+i].wasPressedThisFrame){
            var item=(Upgrade)i;
            if(story.Owns(item)){
                if(item==Upgrade.Jacket)story.wearJacket=!story.wearJacket;
                if(item==Upgrade.Parking){story.useGT=story.HasKeys&&!story.useGT;sheet=Sheet.None;GoHome();}
                if(item==Upgrade.Loft){extraGoal=marketSpot;sheet=Sheet.None;CloseInterior();Track();}
                if(item==Upgrade.Stall&&story.StateOf(MissionId.Act_GroceryRun)==MissionState.Available){
                    story.StartGroceryRun();sheet=Sheet.None;CloseInterior();Track();
                }
            }else if(!story.Purchase(item)){Speak("Arjun","Check your balance and unlock requirements.");return;}
            ApplyJacket();SaveStory();return;
        }
        if(kb.digit6Key.wasPressedThisFrame&&wear>0&&story.FixCar()){wear=0;SaveStory();}
    }
    void DrawCitySheet(float w,float h){
        float x=(w-720)/2,y=(h-378)/2;
        Panel(new Rect(x,y,720,378),dark);Panel(new Rect(x,y,720,4),mint);x+=25;
        if(sheet==Sheet.Malar){
            bool pickup=story.districtJob==DistrictJob.Ready;
            Text(x,y+30,665,25,district.area+"   /   "+district.resident,mint,true);
            Text(x,y+100,665,19,pickup?$"Deliver {district.goods} to {district.destination}?":"The hotel is here. The neighbours are waiting too.",paper);
            Text(x,y+174,665,18,pickup?"1     Take the basket and start GPS":"1     Sell to the hotel   + Rs "+district.price,mint);
            if(!pickup)Text(x,y+220,665,18,"2     Donate to the lane   + "+district.goodwill+" neighbourhood trust",saffron);
        }else{
            Text(x,y+22,650,22,"Home   /   Rs "+story.cash,mint,true);
            string[] options={"Jacket   /   Change outfit","Engine tune   /   +12% acceleration","Parking   /   Bring personal car home","Mylapore loft   /   GPS, then Y on foot","Stall share   /   M02 required   ·   Staff pay Rs 55 per supply run"};
            for(int i=0;i<5;i++)Text(x,y+70+i*40,670,16,$"{i+1}    "+options[i]+"    /    "+(story.Owns((Upgrade)i)?"Owned":"Rs "+ChennaiStory.Prices[i]),story.Owns((Upgrade)i)?mint:paper);
            Text(x,y+272,660,16,"6    Repair   /   Rs 40     ·     Wear "+RoundToInt(wear*100)+"%",paper);
        }
        Text(x,y+326,650,15,"Esc    Back",saffron,true);
    }
    void CityHUD(float w,float h){
        string info="";
        if(PoliceActive)info="THEFT    /    "+patrol.state+"   ·   "+(patrol.state==PatrolState.Pursuit?"Break sight":CeilToInt(patrol.time)+" s")+"    B   Surrender stopped";
        else if(incoming!="")info=incoming+" calling    P   Answer     O   Later";
        else if(!room){
            if(nearbyEvent==Encounter.Breakdown)info=NearBreakdown?"E   Help driver    + Rs 90":"Yellow sedan    /    "+Metres((player-breakdownPosition).magnitude)+"   Stop and walk over";
            else if(nearbyEvent==Encounter.Race)info="Y   Meet Durga at Marina for practice";
            else if(AtDelivery&&story.districtJob==DistrictJob.Deliver)info="E   Hand over jasmine on foot";
            else if(AtMarket)info=(NearMalar?"Q   Talk to Malar":malar.root.gameObject.activeSelf?"Malar    "+Metres((player-marketPosition).magnitude):"Mylapore")+(story.Owns(Upgrade.Loft)?"     Y   Loft":"");
        }
        if(info!=""){
            Panel(new Rect(w/2-248,156,496,39),dark);Text(w/2-231,161,473,16,info,PoliceActive?crimson:saffron,true);
        }
        if(!onAir&&Speaking&&(ShowCaption))CaptionBar(w,h,spokenBy,spokenText,room?218:275);
    }
}
