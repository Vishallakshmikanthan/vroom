using LivingCity;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    static readonly Color saffron=new(1,.72f,.31f);
    static readonly Color crimson=new(.95f,.31f,.31f);

    string GoalText(){
        if(extraGoal>=0&&!inPursuit&&!inMarinaRace)return "GPS   /   "+spots[extraGoal].name;
        if(inMarinaRace)return $"{(raceIsPractice?"PRACTICE":"MARINA MIDNIGHT")} · Gate {raceGateIndex+1}/4 · {MarinaGateNames[raceGateIndex]}";
        if(inPursuit)return $"M05 · EVADE PURSUER ({RoundToInt(Flat(player-pursuerPos).magnitude)} m)";
        if(InTrial)return (passedFuel?"Marina finish":"Pass Surya Fuel")+"   /   "+CeilToInt(trialSeconds)+" s";
        if(story.job==Career.Racing)return AtGarage?"Y   Start trial in stopped car":"Drive to Durga Motors";
        if(story.job!=Career.None)return (story.carrying?"Deliver to ":"Collect at ")+Lane(story.Objective.Value).name;
        if(story.invitation==Invitation.Ringing)return "Madhavan     P   Answer     O   Later";
        if(story.invitation==Invitation.Missed)return "Missed call    /    P   Call Madhavan";
        if(story.invitation==Invitation.Meet)return "M01 · Meet Madhavan outside your flat";
        if(story.invitation==Invitation.Breakfast)return "M01 · Join Madhavan at Lakshmi Tea Stall";

        var rec=story.GetRecord(story.tracked);
        var def=MissionCatalog.Get(story.tracked);
        if(rec.state is MissionState.Active or MissionState.Offered or MissionState.Suspended or MissionState.Available){
            if(story.tracked==MissionId.M02_TeaKadaiTalks&&story.m02OrderReserved)
                return "M02 · Shop closed — return at 06:00 (Sleep at flat)";
            if(story.tracked==MissionId.M04_MarinaMidnight&&rec.step==1&&AtMarinaStart)
                return "M04 · Press Y in stopped car to start Marina loop";
            if(story.tracked==MissionId.M05_WrongParcel&&rec.step==3)
                return "M05 · Meet "+(story.m05Branch==M05Branch.WarnedFriend?"Madhavan at Tea Stall":"Vikram at Surya Fuel");
            if(story.tracked==MissionId.Act_ParcelJob)
                return rec.step==0?"JOB · Pick up parcel at "+Lane(story.parcelPickup).name:"JOB · Deliver parcel to "+Lane(story.parcelDrop).name;
            int idx=Clamp(rec.step,0,def.steps.Length-1);
            string prefix=rec.state==MissionState.Suspended?"[SUSPENDED] ":"";
            return $"{prefix}{def.code} · {def.steps[idx].objective}";
        }
        if(story.districtJob==DistrictJob.Deliver)return "Jasmine   /   Temple tank   ·   E on foot";
        if(story.districtJob==DistrictJob.Ready)return "Mylapore   /   I   Contacts   ·   7   Malar";
        if(story.chapterPayoffDelivered)return "Free roam   /   P   Activities   ·   I   Contacts";
        return "Chapter 1 · Sleep at flat (1) or P Phone";
    }

    void StoryHUD(float w,float h){
        if(story==null||map)return;
        if(InCutscene){DrawCutsceneHUD(w,h);return;}
        if(hidden&&sheet==Sheet.None)return;
        if(saveFailed)Text(30,h*.54f,430,18,"Checkpoint failed. Check disk access.",saffron,true);
        if(sheet!=Sheet.None){DrawSheet(w,h);return;}
        if(tour||mode==Mode.Fly&&!room)return;

        float x=room?w-454:w*.5f-225;
        float width=446;
        float height=story.invitation==Invitation.Ringing?122:92;
        Panel(new Rect(x,24,width,height),dark);
        Panel(new Rect(x,24,4,height),practiceMode?crimson:story.CanCall?saffron:mint);

        int unread=story.UnreadMessages();
        string clockStr=$"Day {story.day} · {(int)story.clockHour:00}:{(int)((story.clockHour-(int)story.clockHour)*60):00}";
        string header=practiceMode
            ?$"PRACTICE REPLAY (SAVE PROTECTED)   /   {clockStr}"
            :story.invitation==Invitation.Ringing
                ?$"INCOMING   /   BEST FRIEND   /   {clockStr}"
                :$"ARJUN   /   Rs {story.cash}   /   {clockStr}"+(unread>0?$"   /   {unread} msg":"");
        Text(x+16,30,width-24,13,header,practiceMode?crimson:mint);
        Text(x+16,52,width-24,18,GoalText(),paper,true);
        Text(x+16,78,width-24,13,room
            ?"P   Phone & Journal     /     U   Subtitles "+(story.english?"EN":"TA")
            :"P Phone    I Contacts    N GPS    Z Radio "+(story.radioOn?"on":"off")+"     Tab   View     Home",paper);
        if(story.invitation==Invitation.Ringing){
            Text(x+16,102,width-24,13,"Keep exploring. You can call back anytime.",saffron);
            Panel(new Rect(x,24+height-3,width*Clamp01(ringTime/18),3),saffron);
        }

        // Race / Pursuit telemetry ribbon beneath top objective card
        if(inMarinaRace){
            Panel(new Rect(x,122,width,42),dark);
            Panel(new Rect(x,122,4,42),saffron);
            float rivalDist=rivalCar?Flat(player-rivalPos).magnitude:0;
            Text(x+16,127,width-24,14,$"TIME {raceElapsed:0.0}s / {raceTimeLimit:0}s     GATE {raceGateIndex+1}/4     RIVAL {RoundToInt(rivalDist)} m",saffron,true);
        }else if(inPursuit){
            Panel(new Rect(x,122,width,46),dark);
            Panel(new Rect(x,122,4,46),crimson);
            float pDist=Flat(player-pursuerPos).magnitude;
            Text(x+16,125,width-24,14,$"FIXER PURSUIT · GAP {RoundToInt(pDist)} m / 165 m · INTEGRITY {Max(0,3-pursuitHits)}/3",crimson,true);
            Panel(new Rect(x+16,154,(width-32)*Clamp01(evadeTimer/5f),6),mint);
        }

        // Madras Meter FM caption ticker when driving
        if(story.captions&&!room&&mode==Mode.Drive&&story.radioOn&&radioBannerTimer>0&&!string.IsNullOrEmpty(radioSub)){
            Panel(new Rect(236,h-124,w-472,56),dark);
            Panel(new Rect(236,h-124,4,56),mint);
            Text(250,h-121,w-494,13,radioHeadline+"   (Z Mute)",mint,true);
            GUI.Label(new Rect(250,h-103,w-494,34),radioSub,new GUIStyle(Style(13,paper)){wordWrap=true,alignment=TextAnchor.UpperLeft});
        }

        if(AtFlat){
            Panel(new Rect(26,h-116,560,89),dark);
            string home=visiting.place==Lane(LaneSite.Flat)?"MADHAVA LANE    /    TRIPLICANE":"MYLAPORE LOFT";
            Text(45,h-105,525,16,$"{home}    /    Day {story.day}    /    Rs {story.cash}",mint,true);
            Text(45,h-77,525,16,"1   Sleep     2   Shower     3   Bills     4   Home & upgrades",paper);
            Text(45,h-53,525,13,"Sleeping advances the day & triggers next-day story payoffs     /     E   Step outside",saffron);
        }
        CityHUD(w,h);
        if(room)return;

        if(NearbyResident() is ResidentId resident){
            bool paused=!string.IsNullOrEmpty(story.Memory(resident).pending);
            var box=new Rect(w*.5f-147,h-188,294,38);
            Panel(box,dark);
            Panel(new Rect(box.x,box.y,4,box.height),mint);
            Text(box.x+16,box.y+4,272,17,"Q    "+(paused?"Resume with ":"Talk to ")+resident,mint,true);
        }

        // World waypoint marker synced with GPS & Radar
        if(TrackedWorldPoint() is Vector3 point){
            var v=cam.WorldToViewportPoint(point+U*2.4f);
            if(v.z>1.5f&&v.z<280&&v.x>.06f&&v.x<.94f&&v.y>.22f&&v.y<.80f){
                float px=v.x*w,py=(1-v.y)*h;
                Panel(new Rect(px-42,py-26,84,27),dark);
                GUI.Label(new Rect(px-42,py-26,84,27),Metres(Vector3.Distance(player,point)),
                    new GUIStyle(Style(15,saffron,true)){alignment=TextAnchor.MiddleCenter});
                Panel(new Rect(px-2,py,4,12),saffron);
            }
        }
    }

    bool QuickResponse(float w,float h){
        if(sheet==Sheet.Conversation){
            string chatTitle=talkingTo+"    /    "+story.Relationship(talkingTo)+"    ·    Trust "+story.Trust(talkingTo);
            if(ShowCaption)CaptionBar(w,h,chatTitle,story.english?translation:line,154);
            float left=(w-812)/2;
            Panel(new Rect(left,h-68,812,44),dark);
            string offer=OfferLabel();
            Text(left+16,h-60,526,16,"1   Chat"+(offer==""?"":"      2   "+offer),mint,true);
            Text(left+560,h-59,245,14,"Move   Leave     Esc   Pause",paper,true);
            return true;
        }
        if(sheet==Sheet.Message){
            if(ShowCaption)CaptionBar(w,h,speaker,story.english?translation:line,123);
            return true;
        }
        (string title,string first,string second)=sheet switch {
            Sheet.Call=>("Madhavan    /    Breakfast","Enter    Meet downstairs","Esc    Call back later"),
            Sheet.AirportOffer=>("Meenakshi    /    Airport","1    Give a lift  + Rs 300","2    Decline"),
            Sheet.M02Choice=>("Lakshmi    /    Grocery run","1    Take Rs 150","2    Credit Meenakshi's tab"),
            Sheet.M03Choice=>("Surya Fuel    /    Rs 80 bonus",story.Has(Benefit.Fuel)?"1    Keep existing boost":story.cash<100?"1    Need Rs 100":"1    Fuel boost  − Rs 100","2    Keep cash"),
            Sheet.M04TimeSkip=>("Durga    /    Race after dark","1    Skip to 20:00","2    Keep exploring"),
            Sheet.M05Branch=>("Arjun    /    Wrong parcel","1    Warn Madhavan","2    Keep Vikram's secret"),
            _=>("","","")
        };
        if(title=="")return false;
        float x=w*.5f-360,y=h-154;
        Panel(new Rect(x,y,720,125),dark);
        Panel(new Rect(x,y,4,125),saffron);
        Text(x+20,y+8,675,16,title,mint,true);
        if(ShowCaption)Text(x+20,y+38,680,16,spokenText,paper);
        Panel(new Rect(x+20,y+70,334,40),new Color(.1f,.28f,.29f));
        Panel(new Rect(x+364,y+70,334,40),new Color(.11f,.18f,.22f));
        Text(x+33,y+76,310,18,first,mint,true);
        Text(x+377,y+76,310,18,second,paper,true);
        return true;
    }
    void DrawSheet(float w,float h){
        if(QuickResponse(w,h))return;
        if(sheet is Sheet.HomeShop or Sheet.Malar){DrawCitySheet(w,h);return;}
        bool tall=sheet==Sheet.Journal;
        float sw=tall?840:760, sh=tall?440:272;
        float x=(w-sw)*.5f, y=tall?(h-sh)*.5f:h-sh-28;
        Panel(new Rect(0,0,w,h),new Color(0,.025f,.04f,.45f));
        Panel(new Rect(x,y,sw,sh),new Color(.025f,.077f,.093f,.99f));
        Panel(new Rect(x,y,sw,4),saffron);
        x+=26;
        void Heading(string s)=>Text(x,y+16,sw-52,22,s,mint,true);
        void Row(int i,string s,Color c,float stepY=35)=>Text(x,y+60+stepY*i,sw-52,16,s,c);
        void Footer(string s)=>Text(x,y+sh-42,sw-52,14,s,saffron,true);
        void Block(float offset,string s,Color c,int size){
            GUI.Label(new Rect(x,y+offset,sw-52,68),s,new GUIStyle(Style(size,c)){wordWrap=true,alignment=TextAnchor.UpperLeft});
        }

        if(sheet==Sheet.Home){
            Heading("Return to Madhava Lane?");
            Row(0,"Free ride home with your car. Story leads and checkpoints stay safe.",paper);
            Row(1,"Active fares, races and pursuits suspend cleanly (never erased).",paper);
            Footer("Enter   Return home        /        Esc   Stay here");
        }else if(sheet==Sheet.CheckpointRetry){
            Heading(speaker);
            Block(58,line,paper,19);
            if(story.english)Block(122,translation,mint,16);
            Footer("Enter / 1   Retry from M05 Decision Checkpoint       /       Esc   Suspend & free roam");
        }else if(sheet==Sheet.Jobs){
            Heading("Krishna Dispatch     /     "+(story.HasKeys?"Office keys earned":"Choose a lead"));
            void Job(int i,Career c,string text){
                Row(i,(i+1)+"     "+text+(story.Finished(c)?"     /   Complete":story.job==c?"     /   Active":""),
                    story.Finished(c)?mint:paper,34);
            }
            Job(0,Career.Business,"Business   /   Help Lakshmi keep her stall   + Rs 160");
            Job(1,Career.Racing,"Racing   /   Durga's Marina time trial   + Rs 200");
            Job(2,Career.Underworld,"Underworld   /   Steal the ledger for Vikram   + Rs 240");
            if(story.StateOf(MissionId.Act_ParcelJob)!=MissionState.Locked)
                Row(3,"4     Repeatable Courier Parcel Run   + Rs 110",saffron,34);
            Footer(story.job!=Career.None?"Delete   Drop current job        /        Esc   Back":
                "1 - 4   Take a job        /        Esc   Back        /        N   Route after accepting");
        }else if(sheet==Sheet.Journal){
            string[] tabs={"Leads","Inbox","Activities","Replay","Contacts","Wallet","Audio"};
            Heading($"ARJUN'S PHONE   /   Day {story.day}   /   Rs {story.cash}"+(practiceMode?"   /   PRACTICE MODE":""));
            for(int t=0;t<tabs.Length;t++){
                var tr=new Rect(x+t*112,y+52,108,28);
                Panel(tr,t==journalTab?new Color(.14f,.35f,.38f):new Color(.05f,.13f,.16f));
                Text(tr.x+8,tr.y+4,174,13,tabs[t],t==journalTab?saffron:paper,t==journalTab);
            }
            if(journalTab>=4){ExtraPhoneHUD(x,y);return;}
            if(journalTab==0){
                MissionId[] ids={MissionId.M01_Breakfast,MissionId.M02_TeaKadaiTalks,MissionId.M03_PetrolKaasu,MissionId.M04_MarinaMidnight,MissionId.M05_WrongParcel};
                for(int i=0;i<ids.Length;i++){
                    var def=MissionCatalog.Get(ids[i]);
                    var r=story.GetRecord(ids[i]);
                    string mark=story.tracked==ids[i]?" [TRACKED]":"";
                    string extra=ids[i]==MissionId.M02_TeaKadaiTalks&&story.m02Choice!=M02Choice.None?" ("+story.m02Choice+")"
                        :ids[i]==MissionId.M04_MarinaMidnight&&story.m04Outcome!=M04Outcome.None?" ("+story.m04Outcome+")"
                        :ids[i]==MissionId.M05_WrongParcel&&story.m05Branch!=M05Branch.None?" ("+story.m05Branch+")":"";
                    var col=r.state==MissionState.Completed?mint:r.state==MissionState.Locked?new Color(.5f,.58f,.6f):paper;
                    Text(x,y+94+i*54,sw-52,16,$"{i+1}   {def.code} · {def.title}   —   {r.state}{extra}{mark}",col,r.state==MissionState.Active);
                    string sub=r.state==MissionState.Locked?"Complete earlier Chapter 1 lead to unlock.":
                        r.state==MissionState.Completed?"Completed! Replay safely in Practice tab (tab 4).":def.steps[Clamp(r.step,0,def.steps.Length-1)].objective;
                    Text(x+26,y+116+i*54,sw-78,13,sub,mint);
                }
                if(!string.IsNullOrEmpty(story.followUpLead))
                    Text(x,y+368,sw-52,14,"Next Chapter Lead (Phone): "+story.followUpLead,saffron,true);
                Footer("Left/Right (A/D)   Switch tab     /     1-5   Track lead     /     Enter   GPS     /     Esc   Close");
            }else if(journalTab==1){
                int shown=Min(story.messages.Count-5*messagePage,5);
                for(int i=0;i<shown;i++){
                    var m=story.messages[i+5*messagePage];
                    Text(x,y+92+i*58,sw-52,14,$"Day {m.day} · {m.sender}"+(m.unread?" [NEW]":""),saffron,true);
                    string body=story.english?m.english:m.tamil;
                    GUI.Label(new Rect(x,y+111+i*58,sw-52,36),body,new GUIStyle(Style(13,paper)){wordWrap=true,alignment=TextAnchor.UpperLeft});
                }
                Footer("Left/Right   Tabs     /     Up/Down   Messages     /     U   Language     /     Esc   Close");
            }else if(journalTab==2){
                Text(x,y+96,sw-52,16,$"1   Parcel Job ({story.StateOf(MissionId.Act_ParcelJob)})   —   Repeatable courier run (+ Rs 110)",paper);
                Text(x,y+134,sw-52,16,$"2   Grocery Favour ({story.StateOf(MissionId.Act_GroceryRun)})   —   Triplicane supply drop (+ Rs 70)",paper);
                Text(x,y+172,sw-52,16,$"3   Race Practice ({story.StateOf(MissionId.Act_RacePractice)})   —   Marina loop (Best: {(story.bestLapSeconds>0?story.bestLapSeconds.ToString("0.0")+"s":"--")})",paper);
                Text(x,y+210,sw-52,16,$"4   Nighttime Drive ({story.StateOf(MissionId.Act_NightDrive)})   —   Marina cruise after 19:00 (+ Rs 60)",paper);
                Text(x,y+254,sw-52,15,$"Side: Meenakshi's Airport Drop   —   {story.StateOf(MissionId.Side_AirportRequest)} ({story.airportOutcome})",mint);
                Text(x,y+288,sw-52,15,$"Recreation: Tea Stall Hangout (Y at Lakshmi's)   ·   Cab Fares (G in car)   ·   Radio (Z)",mint);
                Text(x,y+328,sw-52,14,$"Standing: Madhavan {story.trustMadhavan} · Lakshmi {story.trustLakshmi} · Meenakshi {story.trustMeenakshi} · Durga {story.respectDurga} · Vikram {story.standingVikram}",saffron);
                Footer("Left/Right (A/D)   Switch tab     /     1-4   Launch activity     /     Esc   Close");
            }else{
                Text(x,y+94,sw-52,15,"Practice Replay runs any completed story mission without altering your main save or cash.",mint);
                MissionId[] ids={MissionId.M01_Breakfast,MissionId.M02_TeaKadaiTalks,MissionId.M03_PetrolKaasu,MissionId.M04_MarinaMidnight,MissionId.M05_WrongParcel};
                for(int i=0;i<ids.Length;i++){
                    var def=MissionCatalog.Get(ids[i]);
                    bool done=story.StateOf(ids[i])==MissionState.Completed;
                    Text(x,y+134+i*38,sw-52,16,$"{i+1}   {def.code} · {def.title}   —   {(done?"Press "+(i+1)+" to replay in Practice Mode":"Complete in story first")}",done?paper:new Color(.5f,.58f,.6f));
                }
                if(practiceMode)Text(x,y+340,sw-52,16,"ACTIVE PRACTICE REPLAY: Press Backspace / Delete to exit and restore main save.",crimson,true);
                Footer("Left/Right (A/D)   Switch tab     /     1-5   Start practice     /     Esc   Close");
            }
        }
    }
}
