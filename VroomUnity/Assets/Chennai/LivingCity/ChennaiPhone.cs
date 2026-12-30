using System;
using UnityEngine;
using UnityEngine.InputSystem;
using LivingCity;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    string incoming="";
    float incomingTime,nextRing=8;
    int extraGoal=-1,ledgerPage,messagePage;
    static readonly string[] Contacts={"Madhavan","Lakshmi","Meenakshi","Durga","Krishna","Vikram","Malar"};
    bool BusyCity=>inMarinaRace||inPursuit||InTrial||patrol.state!=PatrolState.Clear||
        passenger>=0||story.job!=Career.None||story.TrackedIsAirport()||story.invitation is Invitation.Meet or Invitation.Breakfast;
    bool PhoneTick(Keyboard kb,float dt){
        if(story.CanCall||practiceMode)return false;
        if(incoming!=""){
            story.RefreshCalls();
            if(BusyCity||!story.calls.Contains(incoming)){incoming="";nextRing=5;}
        }
        if(BusyCity||incoming==""&&Speaking&&!onAir)return false;
        if(incoming==""){
            nextRing-=dt;
            if(nextRing>0)return false;
            story.RefreshCalls();
            nextRing=5;
            if(story.calls.Count==0)return false;
            incoming=story.calls[0];incomingTime=13;
            if(onAir)StopLine();
            if(mode==Mode.Drive)Speak("Arjun","Incoming call. Let's see who it is.","inv");
            SaveStory();
        }
        incomingTime-=dt;
        bool answer=kb.pKey.wasPressedThisFrame;
        if(!answer&&incomingTime>0&&!kb.oKey.wasPressedThisFrame)return false;
        string who=incoming;incoming="";nextRing=35;StopLine();
        story.ResolveCall(who,answer);
        if(answer)CallContact(who);
        else {Notify("Missed call from "+who+"   /   P then Contacts");SaveStory();}
        return true;
    }
    void CallContact(string who){
        if(who==incoming){incoming="";nextRing=35;}
        if(who=="Madhavan"&&story.CanCall){
            story.Answer();SaveStory();UpdateFriend(0);Track();
            Speak("Madhavan","Come downstairs for breakfast.","breakfastCall");return;
        }
        string key,words;
        int dest;
        switch(who){
            case "Madhavan":
                key=story.chapterPayoffDelivered?(story.DistantFriend?"quiet":"warn"):"m.g1";
                words=ResidentLines.Text(key).english;
                dest=Id(story.Routine(ResidentId.Madhavan)??LaneSite.Flat);break;
            case "Lakshmi":
                bool order=story.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Available;
                key=order?"order":story.Owns(Upgrade.Stall)?"stock":"l.g1";dest=Id(LaneSite.Tea);
                words=order?"Come by the tea stall. I need a hand with an order.":key=="stock"?"Fresh stock! Business is good today.":"Arjun, strong or light?";break;
            case "Meenakshi":
                bool ride=story.Offer(ResidentId.Meenakshi)==InvitationKind.Airport;
                key=ride?"airport":story.trustMeenakshi>=2?"good":"a.g1";dest=Id(LaneSite.Neighbour);
                words=ride?"Can you drive me to the airport? Meet at my door.":key=="good"?"A neighbour like you is hard to find.":"How's the flat, Arjun?";break;
            case "Krishna":
                if(story.districtJob==DistrictJob.Ready){
                    key="tip";words="Malar needs a good driver in Mylapore.";dest=marketSpot;break;
                }
                key="cab";words="Stop at Krishna Dispatch for a paid fare.";dest=Id(LaneSite.Stand);break;
            case "Durga":key=story.m04Outcome==M04Outcome.None?"raceInvite":"rematch";
                words="Meet at Durga Motors for the Marina loop.";dest=Id(LaneSite.Garage);break;
            case "Vikram":key="contract";words="Meet me at dispatch about a parcel.";dest=Id(LaneSite.Stand);break;
            default:key=null;words="It's Malar. Find me by the Mylapore flower stand.";dest=marketSpot;break;
        }
        story.ResolveCall(who,true);
        story.AddMessage("call:"+who+":"+story.day,who,words,words+"   /   "+spots[dest].name);
        Speak(who,words,key);
        if(!BusyCity&&story.districtJob!=DistrictJob.Deliver){
            extraGoal=dest;
            if(!room)Directions(dest);
        }
        SaveStory();
    }
    void ExtraPhoneInput(Keyboard kb){
        if(journalTab==4){
            for(int i=0;i<Contacts.Length;i++)if(kb[UnityEngine.InputSystem.Key.Digit1+i].wasPressedThisFrame){
                if(i==6&&story.districtJob==DistrictJob.Locked||i==5&&story.StateOf(MissionId.M05_WrongParcel)==MissionState.Locked)return;
                sheet=Sheet.None;CallContact(Contacts[i]);return;
            }
        }else if(journalTab==5){
            if(kb.downArrowKey.wasPressedThisFrame)ledgerPage=Min((story.history.Count-1)/6,ledgerPage+1);
            if(kb.upArrowKey.wasPressedThisFrame)ledgerPage=Max(0,ledgerPage-1);
        }else{
            float Step(float x)=>x>=.99f?0:Min(1,x+.2f);
            if(kb.digit1Key.wasPressedThisFrame)story.voiceLevel=Step(story.voiceLevel);
            else if(kb.digit2Key.wasPressedThisFrame)story.musicLevel=Step(story.musicLevel);
            else if(kb.digit3Key.wasPressedThisFrame)story.effectsLevel=Step(story.effectsLevel);
            else if(kb.digit4Key.wasPressedThisFrame)story.captions=!story.captions;
            else if(kb.digit5Key.wasPressedThisFrame)ToggleRadio();
            else return;
            SaveStory();
        }
    }
    void ExtraPhoneHUD(float x,float y){
        void Row(int i,string value,Color c)=>Text(x,y+95+i*40,780,16,value,c,true);
        if(journalTab==4){
            for(int i=0;i<Contacts.Length;i++){
                string who=Contacts[i];
                bool locked=i==6&&story.districtJob==DistrictJob.Locked||i==5&&story.StateOf(MissionId.M05_WrongParcel)==MissionState.Locked;
                bool missed=story.missed.Contains(who);
                Row(i,locked?"—   Contact locked":$"{i+1}    {who}     /     "+(missed?"Missed call     ·     Call back":"Call & GPS"),missed?saffron:paper);
            }
        }else if(journalTab==5){
            Row(0,$"Rs {story.cash}    /    Trust {story.Neighbourhood}     Reliability {story.Reliability}     Racing {story.respectDurga}     Underworld {story.standingVikram}",mint);
            for(int i=0;i<6;i++){
                int n=story.history.Count-1-6*ledgerPage-i;
                if(n<0)break;
                var row=story.history[n];
                Row(i+1,$"Day {row.day}     /     {row.id}       {row.amount:+0;-0;0}       /       Rs {row.balance}",row.amount>=0?paper:saffron);
            }
        }else{
            Row(0,"Audio    /    Select a number to cycle the level",mint);
            Row(1,$"1    Speech    {story.voiceLevel:P0}",paper);
            Row(2,$"2    Radio music    {story.musicLevel:P0}",paper);
            Row(3,$"3    Vehicle effects    {story.effectsLevel:P0}",paper);
            Row(4,"4    Captions    "+(story.captions?"On":"Off"),paper);
            Row(5,"5    Station    "+(story.radioOn?"Madras Meter FM":"Off"),paper);
            Row(6,"U    Subtitle language    "+(story.english?"English":"Tanglish"),saffron);
        }
        Text(x,y+398,780,14,"Left / Right   Switch tab       Up / Down   Ledger pages       Esc   Close",saffron,true);
    }
    void CaptionBar(float w,float h,string name,string text,float bottom){
        float width=Min(800,w-468),left=(w-width)*.5f,top=h-bottom;
        Panel(new Rect(left,top,width,82),new Color(.018f,.049f,.064f,.93f));
        Panel(new Rect(left,top,4,82),saffron);
        Text(left+15,top+4,width-24,15,name,mint,true);
        GUI.Label(new Rect(left+15,top+28,width-30,52),text,new GUIStyle(Style(17,paper)){wordWrap=true,alignment=TextAnchor.UpperLeft});
    }
}
