using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    enum Sheet {
        None, Call, Home, Jobs, Journal, Message, Conversation,
        M02Choice, M03Choice, M04TimeSkip, M05Branch, CheckpointRetry, AirportOffer, Malar, HomeShop
    }
    Sheet sheet;
    int journalTab; // Leads, Inbox, Activities, Replay, Contacts, Wallet, Audio
    string speaker,line,translation;
    float ringTime=18,trialSeconds;
    bool passedFuel;
    bool AtFlat=>room&&(visiting.place==Lane(LaneSite.Flat));
    bool MeetHere=>story.invitation==Invitation.Meet&&(player-Meeting).sqrMagnitude<3.6f*3.6f;
    bool InTrial=>story?.job==Career.Racing&&story.carrying;
    float RunSpeed=>story==null?6:6+(story.Has(Benefit.Meal)?.75f:0)+(story.Has(Benefit.Sleep)?.75f:0);
    bool AtGarage=>mode==Mode.Drive&&(player-Lane(LaneSite.Garage).Road).sqrMagnitude<18*18;
    bool AtMarinaStart=>mode==Mode.Drive&&(player-Lane(LaneSite.Marina).Road).sqrMagnitude<28*28;

    void Say(string who,string tamil,string english){
        speaker=who;line=tamil;translation=english;sheet=Sheet.Message;
        string key=who switch {
            "Lakshmi   /   + Rs 150"=>"paid","Lakshmi   /   Goodwill"=>"credited",
            "Lakshmi   /   Business   + Rs 160"=>"stall","Meenakshi   /   + Rs 300"=>"aboard",
            "Ganesha Groceries" when tamil.StartsWith("Lakshmi")=>"collect",
            "Surya Fuel   /   + Rs 80"=>"keep","Surya Fuel   /   Fuel Bonus"=>"boost",
            "Lakshmi Tea Stall   /   Hangout"=>"hangout",
            _ when who.StartsWith("Ganesha Groceries   /")=>"closed",
            _ when who.StartsWith("Arjun   /   Day")=>"rest",
            "Meenakshi"=>"decline","Krishna" when tamil.StartsWith("Adutha")=>"booked",_=>null};
        Speak(who,english,key);
    }
    void InterruptTrial(){
        if(!InTrial)return;
        story.InterruptRun();
        if(target==Id(LaneSite.Marina))routing=false;
        SaveStory();
    }
    void TrialTick(float dt){
        if(!InTrial)return;
        trialSeconds-=dt;
        if(mode!=Mode.Drive||stranded||trialSeconds<=0){
            InterruptTrial();
            Say("Durga","Paravaala, Arjun. Garage-kku vaa. Innoru round polaam.",
                "Come back to the garage for another run. There's no entry fee.");
            return;
        }
        if(!passedFuel&&(player-Lane(LaneSite.Fuel).Road).sqrMagnitude<28*28){
            passedFuel=true;Directions(Id(LaneSite.Marina));
        }
        if(passedFuel&&(player-Lane(LaneSite.Marina).Road).sqrMagnitude<22*22)FinishJob(LaneSite.Marina,true);
    }
    void FinishJob(LaneSite site,bool validFinish=false){
        var job=story.job;
        if(!story.Deliver(site,validFinish))return;
        if(target==Id(site)&&passenger<0)routing=false;
        if(job==Career.Business)
            Say("Lakshmi   /   Business   + Rs 160","Kadai namma kaiya vittu pogala. Inime nee en pangudhaarar!",
                "We kept the stall. From today, you're my business partner.");
        else if(job==Career.Racing)
            Say("Durga   /   Racing   + Rs 200","Marina varaikkum ore vegam! Adutha race-la nee dhaan captain.",
                "You kept that pace all the way to Marina. You'll lead our team.");
        else Say("Madhavan   /   Underworld   + Rs 240","Vikram-kitta kanakku book-a kuduthiya? Enna kooda nambalaiya da?",
                "You gave Vikram our ledger? You're in his crew now. I thought you trusted me.");
        SaveStory();
    }
    LaneSite? TrackedSite=>InTrial&&!passedFuel?LaneSite.Fuel:story.Objective;
    void Track(){
        if(room||tour||mode==Mode.Fly||passenger>=0)return;
        LaneSite? site=TrackedSite;
        if(site==null&&story.introduced)site=LaneSite.Stand;
        if(site.HasValue)Directions(Id(site.Value));
    }
    void BenefitAction(Benefit b){
        if(!story.Buy(b)){
            Say("Arjun",story.Has(b)?"Adhu mudinjudhu.":"Ippo kaasu illa.",
                story.Has(b)?"You already have this bonus.":"Not enough cash. You can still travel and work.");return;
        }
        if(b==Benefit.Sleep){lightHour=Morning;ApplyLighting();}
        SaveStory();
        string result=b switch {
            Benefit.Meal=>"A hot meal adds 0.75 m/s to your running speed.",
            Benefit.Sleep=>"It's 8 AM. Rest adds 0.75 m/s to your running speed.",
            Benefit.Shower=>"Fresh shirt, better tips. Earn Rs 10 extra per fare.",
            Benefit.Bills=>"Phone bill paid. Earn Rs 15 extra per fare.",
            _=>"Fuel topped up. Your car accelerates 10% faster."
        };
        Say("Arjun","Seri, kelambalaam!",result);
    }
    string FocusPrompt(){
        if(MeetHere)return "E   /   Meet Madhavan";
        var site=NearSite();
        if(site==null)return null;
        if(site==LaneSite.Tea&&story.invitation==Invitation.Breakfast)return "E   /   Breakfast with Madhavan";
        if(story.job!=Career.None&&site==story.Objective&&story.job!=Career.Racing)
            return story.carrying?"E   /   Hand over the delivery":"E   /   Collect the delivery";
        return site switch {
            LaneSite.Neighbour=>"E   /   Knock for Meenakshi",
            LaneSite.Stand=>story.HasKeys?"E   Jobs     Y   Your dispatch office":"E   /   Krishna Dispatch jobs",
            LaneSite.Fuel=>"E   Fuel stop     Y   Top up Rs 100",
            LaneSite.Mess or LaneSite.Tea=>"E   Enter     Y   Meal Rs 20",
            LaneSite.Garage when story.HasKeys=>"E   Enter     Y   Switch personal car",
            _=>null
        };
    }
    bool LaneAction(bool extra){
        if(!extra&&MeetHere){
            story.Meet();SaveStory();
            Say("Madhavan","Vaada! Lakshmi akka kadaikku polaam. Car edutha naan anga paakkaren.",
                "Let's walk to Lakshmi's. If you drive, I'll meet you there. I put your name in at Krishna Dispatch.");
            return true;
        }
        if(NearSite() is not LaneSite site)return false;
        if(extra){
            if(site==LaneSite.Stand&&story.HasKeys)OpenInterior(LaneDoor(site));
            else if(site==LaneSite.Fuel)BenefitAction(Benefit.Fuel);
            else if(site is LaneSite.Mess or LaneSite.Tea)BenefitAction(Benefit.Meal);
            else if(site==LaneSite.Garage&&story.HasKeys){
                if(passenger>=0){Notify("Finish the fare first");return true;}
                story.useGT=!story.useGT;SaveStory();
                UsePersonalCar();Arrive(Id(LaneSite.Garage),true);
                Notify(story.useGT?"Personal car   /   GT":"Personal car   /   Sedan");
            }else return false;
            return true;
        }
        if(site==LaneSite.Tea&&story.invitation==Invitation.Breakfast){
            story.Breakfast();SaveStory();UpdateFriend(0);
            OpenInterior(LaneDoor(site));
            Say("Madhavan","Rendu plate idli, akka! Bill enakku. Arjun, nee chatniya mattum micham vei.",
                "Two plates of idli, please! My treat. Arjun, leave some chutney for me.");
        }else if(site==LaneSite.Neighbour){
            story.introduced=true;SaveStory();
            Say("Meenakshi","Arjun, Krishna Dispatch-la un pera sollitten. Neraa poi kelu.",
                "I've put in a word at Krishna Dispatch. Ask there for work. Press N outside for directions.");
        }else if(site==LaneSite.Stand){
            if(story.introduced)sheet=Sheet.Jobs;
            else Say("Krishna","Meenakshi akka illa Madhavan kitta pesittu vaa.",
                "Ask Meenakshi next door or meet Madhavan for an introduction.");
        }else if(story.job!=Career.Racing&&story.job!=Career.None&&site==story.Objective){
            if(story.carrying)FinishJob(site);
            else if(story.PickUp(site)){
                SaveStory();
                if(story.job==Career.Business)Say("Lakshmi","Indha arisiya mess-la kudu. Appo dhaan kadai vaadagai katta mudiyum.",
                    "Deliver this rice to Annapurna Mess. The payment will cover our stall rent.");
                else Say("Vikram","Kanakku book-a Surya Fuel-kku kondu vaa. Madhavan-kitta sollaadha.",
                    "Bring the ledger to Surya Fuel. Don't tell Madhavan.");
            }
        }else return false;
        return true;
    }
    void SheetInput(Keyboard kb){
        bool back=kb.escapeKey.wasPressedThisFrame||kb.oKey.wasPressedThisFrame;
        bool enter=kb.enterKey.wasPressedThisFrame||kb.numpadEnterKey.wasPressedThisFrame;
        if(sheet==Sheet.Call){
            if(!back&&!enter)return;
            if(back)story.Miss();else story.Answer();
            SaveStory();UpdateFriend(0);
        }else if(sheet==Sheet.Home){
            if(!back&&!enter)return;
            if(enter){
                story.atTea=false;SaveStory();GoHome();
            }
        }else if(sheet==Sheet.Jobs&&!back){
            if(kb.deleteKey.wasPressedThisFrame&&story.job!=Career.None)story.Cancel();
            else{
                Career choice=kb.digit1Key.wasPressedThisFrame?Career.Business:kb.digit2Key.wasPressedThisFrame?
                    Career.Racing:kb.digit3Key.wasPressedThisFrame?Career.Underworld:Career.None;
                if(!story.Start(choice))return;
            }
            SaveStory();
        }else if(!back&&!enter&&!kb.pKey.wasPressedThisFrame)return;
        sheet=Sheet.None;
    }
    bool StoryInput(Keyboard kb,float dt){
        if(kb==null)return false;
        TickSpeech(dt);TickRadio(dt);
        if(CutsceneInput(kb,dt))return true;
        if(kb.uKey.wasPressedThisFrame){story.english=!story.english;SaveStory();}
        if(sheet!=Sheet.None){SheetInput(kb);return true;}
        if(!room)TrialTick(dt);
        if(sheet!=Sheet.None)return true;
        if(kb.homeKey.wasPressedThisFrame){sheet=Sheet.Home;hidden=false;return true;}
        if(tour||(!room&&mode==Mode.Fly))return false;
        if(kb.tabKey.wasPressedThisFrame){ViewKey();return true;}
        if(kb.pKey.wasPressedThisFrame){hidden=false;sheet=story.CanCall?Sheet.Call:Sheet.Journal;return true;}
        if(story.invitation==Invitation.Ringing){
            ringTime-=dt;
            if(ringTime<=0||kb.oKey.wasPressedThisFrame){story.Miss();SaveStory();}
        }
        if(room){
            if(AtFlat){
                if(kb.digit1Key.wasPressedThisFrame)BenefitAction(Benefit.Sleep);
                if(kb.digit2Key.wasPressedThisFrame)BenefitAction(Benefit.Shower);
                if(kb.digit3Key.wasPressedThisFrame)BenefitAction(Benefit.Bills);
            }
            return sheet!=Sheet.None;
        }
        if(kb.nKey.wasPressedThisFrame){Track();return true;}
        if(story.job==Career.Racing&&!story.carrying&&AtGarage&&kb.yKey.wasPressedThisFrame){
            if(passenger>=0||Abs(velocity)>1){Notify("Stop without a passenger to start");return true;}
            story.PickUp(LaneSite.Garage);passedFuel=false;trialSeconds=120;Track();return true;
        }
        if(mode!=Mode.Walk)return false;
        if(kb.eKey.wasPressedThisFrame)return LaneAction(false);
        return kb.yKey.wasPressedThisFrame&&LaneAction(true);
    }
}
