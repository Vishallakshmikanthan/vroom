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
    bool AtFlat=>room&&(visiting.place==Lane(LaneSite.Flat)||marketSpot>=0&&visiting.place==spots[marketSpot]&&visiting.use==Space.Home);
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
        if(story==null)return;
        if(InTrial){
            story.InterruptRun();
            if(target==Id(LaneSite.Marina))routing=false;
        }
        SuspendActiveMissionWork();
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
    LaneSite? TrackedSite=>InTrial&&!passedFuel?LaneSite.Fuel:story.TrackedLaneSite();
    void Track(){
        if(room||tour||mode==Mode.Fly||passenger>=0)return;
        if(inMarinaRace&&raceGateIndex<MarinaLoopGates.Length){
            RouteToWorldPoint(MarinaLoopGates[raceGateIndex],$"Gate {raceGateIndex+1}   /   {MarinaGateNames[raceGateIndex]}");
            return;
        }
        if(story.StateOf(MissionId.Act_NightDrive)==MissionState.Active){
            int step=Clamp(story.StepOf(MissionId.Act_NightDrive),0,NightDriveWaypoints.Length-1);
            RouteToWorldPoint(NightDriveWaypoints[step],"Marina Night Drive");
            return;
        }
        if(story.TrackedIsAirport()&&airportSpotId>=0){
            Directions(airportSpotId);
            return;
        }
        if(extraGoal>=0){Directions(extraGoal);return;}
        if(story.districtJob==DistrictJob.Deliver){Directions(tankSpot);return;}
        LaneSite? site=TrackedSite;
        if(site==null&&story.introduced)site=LaneSite.Stand;
        if(site.HasValue)Directions(Id(site.Value));
    }
    void BenefitAction(Benefit b){
        if(b==Benefit.Sleep){
            bool hadSleep=story.Has(Benefit.Sleep);
            story.Receive(Benefit.Sleep);
            SetStoryTime(8f,true);
            string extra=story.chapterPayoffDelivered
                ?" Morning after M05: Check your Phone (P) for Madhavan's message, Madras Meter FM news, and Lakshmi's stall!"
                :story.m02RecalledNextDay?" Morning arrived — Lakshmi at the tea stall remembers your M02 choice."
                :" It's 8 AM (Day "+story.day+").";
            Say("Arjun   /   Day "+story.day+" · 08:00","Kaalai vanakkam! Kelambalaam.",
                (hadSleep?"Rested until morning.":"Rest adds 0.75 m/s to your running speed.")+extra);
            return;
        }
        if(!story.Buy(b)){
            Say("Arjun",story.Has(b)?"Adhu mudinjudhu.":"Ippo kaasu illa.",
                story.Has(b)?"You already have this bonus.":"Not enough cash. You can still travel and work.");return;
        }
        SaveStory();
        string result=b switch {
            Benefit.Meal=>"A hot meal adds 0.75 m/s to your running speed.",
            Benefit.Shower=>"Fresh shirt, better tips. Earn Rs 10 extra per fare.",
            Benefit.Bills=>"Phone bill paid. Earn Rs 15 extra per fare.",
            _=>"Fuel topped up. Your car accelerates 10% faster."
        };
        Say("Arjun","Seri, kelambalaam!",result);
    }

    // Focus prompt resolves one clear primary interaction before doorway handling.
    string FocusPrompt(){
        if(MeetHere)return "E   /   Meet Madhavan";
        var site=NearSite();
        if(site==null)return null;
        if(site==LaneSite.Tea&&story.invitation==Invitation.Breakfast)return "E   /   Breakfast with Madhavan";
        if(story.job!=Career.None&&site==story.Objective&&story.job!=Career.Racing)
            return story.carrying?"E   /   Hand over the delivery":"E   /   Collect the delivery";

        // Active / Available Chapter 1 mission prompts
        var m02=story.GetRecord(MissionId.M02_TeaKadaiTalks);
        if(site==LaneSite.Tea&&m02.state is MissionState.Available or MissionState.Offered)
            return "E   M02 Tea Kadai Talks     Y   Tea hangout";
        if(site==LaneSite.Grocery&&m02.state==MissionState.Active&&m02.step==1)
            return story.IsShopOpen(story.clockHour)?"E   /   Collect Lakshmi's grocery order":"E   /   Grocery closed (06:00 reopen)";
        if(site==LaneSite.Tea&&m02.state==MissionState.Active&&m02.step==2)
            return "E   /   Deliver groceries to Lakshmi";

        var m03=story.GetRecord(MissionId.M03_PetrolKaasu);
        if(site==LaneSite.Stand&&m03.state is MissionState.Available or MissionState.Offered)
            return "E   M03 Petrol Kaasu     Y   Dispatch board";
        if(site==LaneSite.Fuel&&m03.state==MissionState.Active&&m03.step==3)
            return "E   /   Petrol Kaasu fuel stop";

        var m04=story.GetRecord(MissionId.M04_MarinaMidnight);
        if(site==LaneSite.Garage&&m04.state is MissionState.Available or MissionState.Offered or MissionState.Suspended)
            return "E   M04 Marina Midnight     Y   Garage";

        var m05=story.GetRecord(MissionId.M05_WrongParcel);
        if(site==LaneSite.Stand&&m05.state is MissionState.Available or MissionState.Offered)
            return "E   M05 Wrong Parcel     Y   Dispatch board";
        if(site==LaneSite.Garage&&m05.state==MissionState.Active&&m05.step==1)
            return "E   /   Collect Vikram's courier parcel";
        if(m05.state==MissionState.Active&&m05.step==3&&site==story.M05ContactSite)
            return story.m05Branch==M05Branch.WarnedFriend?"E   /   Meet Madhavan (M05)":"E   /   Meet Vikram (M05)";

        // Chapter 1 repeatable activities & side story prompts
        var parcel=story.GetRecord(MissionId.Act_ParcelJob);
        if(parcel.state==MissionState.Active&&((parcel.step==0&&site==story.parcelPickup)||(parcel.step==1&&site==story.parcelDrop)))
            return parcel.step==0?"E   /   Pick up courier parcel":"E   /   Deliver courier parcel";
        var groc=story.GetRecord(MissionId.Act_GroceryRun);
        if(groc.state==MissionState.Active&&((groc.step==0&&site==LaneSite.Grocery)||(groc.step==1&&site==LaneSite.Mess)))
            return groc.step==0?"E   /   Collect grocery crate":"E   /   Deliver grocery crate";

        var air=story.GetRecord(MissionId.Side_AirportRequest);
        if(site==LaneSite.Neighbour&&air.state is MissionState.Available or MissionState.Offered&&story.airportOutcome==AirportOutcome.None)
            return "E   /   Meenakshi's airport request";

        return site switch {
            LaneSite.Neighbour=>"E   /   Knock for Meenakshi",
            LaneSite.Stand=>story.HasKeys?"E   Jobs     Y   Your dispatch office":"E   /   Krishna Dispatch jobs",
            LaneSite.Fuel=>"E   Fuel stop     Y   Top up Rs 100",
            LaneSite.Tea=>story.StateOf(MissionId.Act_TeaHangout)!=MissionState.Locked?"E   Enter     Y   Tea hangout":"E   Enter     Y   Meal Rs 20",
            LaneSite.Mess=>"E   Enter     Y   Meal Rs 20",
            LaneSite.Grocery=>story.StateOf(MissionId.Act_GroceryRun)!=MissionState.Locked?"E   Enter     Y   Grocery favour":"E   /   Enter Ganesha Groceries",
            LaneSite.Garage when story.HasKeys=>"E   Enter     Y   Switch personal car",
            _=>null
        };
    }

    void TriggerM04Meet(){
        if(!story.IsNight(story.clockHour)){
            story.BriefM04(story.clockHour);SaveStory();
            sheet=Sheet.M04TimeSkip;
            return;
        }
        StartScene(Lane(LaneSite.Garage).Pin,new[]{
            new SceneBeat("Durga","Iruttu vanthuduchu, Arjun! Marina-la naalu checkpoint gate irukku — Triumph of Labour, Chepauk, Surya Fuel, thirumba Marina.",
                "Night's here, Arjun! Four lit gates around the Marina Midnight loop: Triumph of Labour, Chepauk Stadium, Surya Fuel, back to Marina."),
            new SceneBeat("Durga","Jeicha rival respect + Rs 250. Thothaalum paravaala — practice open aagum, story munnadi pogum. Marina start line-kku po!",
                "Win for rival respect and Rs 250. Lose and practice opens while the story still moves on. Drive to the Marina start line and press Y!")
        },()=>{
            story.BriefM04(story.clockHour);
            SaveStory();
            if(story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Active)Directions(Id(LaneSite.Marina));
        });
    }

    bool LaneAction(bool extra){
        if(!extra&&MeetHere){
            StartScene(Meeting,new[]{
                new SceneBeat("Madhavan","Vaada! Lakshmi akka kadaikku polaam. Car edutha naan anga paakkaren. Krishna Dispatch-la un pera sollirukken.",
                    "Let's walk to Lakshmi's. If you drive, I'll meet you there. I put your name in at Krishna Dispatch.")
            },()=>{
                story.Meet();SaveStory();UpdateFriend(0);
            });
            return true;
        }
        if(NearSite() is not LaneSite site)return false;
        if(extra){
            if(site==LaneSite.Stand){
                if(story.StateOf(MissionId.M03_PetrolKaasu) is MissionState.Available or MissionState.Offered
                    ||story.StateOf(MissionId.M05_WrongParcel) is MissionState.Available or MissionState.Offered){
                    sheet=Sheet.Jobs;return true;
                }
                if(story.HasKeys){OpenInterior(LaneDoor(site));return true;}
            }else if(site==LaneSite.Fuel){BenefitAction(Benefit.Fuel);return true;}
            else if(site==LaneSite.Tea&&story.StateOf(MissionId.Act_TeaHangout)!=MissionState.Locked){
                TeaHangout();
                return true;
            }else if(site is LaneSite.Mess or LaneSite.Tea){BenefitAction(Benefit.Meal);return true;}
            else if(site==LaneSite.Grocery&&story.StateOf(MissionId.Act_GroceryRun)!=MissionState.Locked){
                if(story.StateOf(MissionId.Act_GroceryRun)==MissionState.Available){
                    story.StartGroceryRun();SaveStory();Track();UpdateNamedResidents(0);
                    Notify("Grocery Favour started   /   Collect crate at Ganesha Groceries");
                    return true;
                }
            }else if(site==LaneSite.Garage&&story.HasKeys){
                if(passenger>=0){Notify("Finish the fare first");return true;}
                story.useGT=!story.useGT;SaveStory();
                UsePersonalCar();Arrive(Id(LaneSite.Garage),true);
                Notify(story.useGT?"Personal car   /   GT":"Personal car   /   Sedan");
                return true;
            }
            return false;
        }

        // --- Primary E interactions (prioritise focused story steps before doorway entry) ---
        if(site==LaneSite.Tea&&story.invitation==Invitation.Breakfast){
            StartScene(Lane(LaneSite.Tea).Pin,new[]{
                new SceneBeat("Madhavan","Rendu plate idli, akka! Bill enakku. Arjun, nee chatniya mattum micham vei.",
                    "Two plates of idli, please! My treat. Arjun, leave some chutney for me.")
            },()=>{
                story.Breakfast();SaveStory();UpdateFriend(0);
                OpenInterior(LaneDoor(site),true);
                if(practiceMode)EndPracticeReplay();
            });
            return true;
        }

        // Round 1 Dispatch Careers (only when actively running one)
        if(story.job!=Career.Racing&&story.job!=Career.None&&site==story.Objective){
            if(story.carrying)FinishJob(site);
            else if(story.PickUp(site)){
                SaveStory();
                if(story.job==Career.Business)Say("Lakshmi","Indha arisiya mess-la kudu. Appo dhaan kadai vaadagai katta mudiyum.",
                    "Deliver this rice to Annapurna Mess. The payment will cover our stall rent.");
                else Say("Vikram","Kanakku book-a Surya Fuel-kku kondu vaa. Madhavan-kitta sollaadha.",
                    "Bring the ledger to Surya Fuel. Don't tell Madhavan.");
            }
            return true;
        }

        // M02 · Tea Kadai Talks
        var m02=story.GetRecord(MissionId.M02_TeaKadaiTalks);
        if(site==LaneSite.Tea&&m02.state is MissionState.Available or MissionState.Offered){
            StartScene(Lane(LaneSite.Tea).Pin,new[]{
                new SceneBeat("Lakshmi","Arjun paa, Ganesha Groceries-la paal-masala order ready-aa irukku. Kondu vandhu kudutha periya udhavi.",
                    "Arjun, my morning milk and spice order is waiting at Ganesha Groceries. Could you bring it over?"),
                new SceneBeat("Lakshmi","Kadai 6 AM to 10 PM dhaan open. Rathri moodiyirundha kaalai reserve aagidum — kavalai illa.",
                    "They're open 06:00 to 22:00. If you catch them closed at night, they'll hold the order till morning.")
            },()=>{
                story.StartM02();SaveStory();Track();UpdateNamedResidents(0);
            });
            return true;
        }
        if(site==LaneSite.Grocery&&m02.state==MissionState.Active&&m02.step==1){
            if(story.TryCollectM02(story.clockHour)){
                SaveStory();Track();
                Say("Ganesha Groceries","Lakshmi akka order pack pannitten! Tea stall-la kuduthuru paa.",
                    "Lakshmi's grocery crate is packed and ready. Bring it back to Lakshmi Tea Stall.");
            }else{
                SaveStory();
                Say("Ganesha Groceries   /   Closed (22:00-06:00)","Kadai moodiyaachu paa! Order kaalai 6 manikku reserve panni vechirukkom. Veetukku poi thoongittu vaa.",
                    "Closed for the night! Your order is reserved for 06:00 reopening — head to your flat and sleep (1), or return at dawn.");
            }
            return true;
        }
        if(site==LaneSite.Tea&&m02.state==MissionState.Active&&m02.step==2){
            StartScene(Lane(LaneSite.Tea).Pin,new[]{
                new SceneBeat("Lakshmi","Nandri Arjun! Correct time-kku kondu vandhutta. Indha order-kku Rs 150 aagudhu.",
                    "Right on time, Arjun! That grocery run is worth Rs 150 to me.")
            },()=>{
                sheet=Sheet.M02Choice;
            });
            return true;
        }

        // M03 · Petrol Kaasu
        var m03=story.GetRecord(MissionId.M03_PetrolKaasu);
        if(site==LaneSite.Stand&&m03.state is MissionState.Available or MissionState.Offered){
            StartScene(Lane(LaneSite.Stand).Pin,new[]{
                new SceneBeat("Krishna","Arjun, M03 Petrol Kaasu booking irukku! Car-la poi oru passenger pick pannu (G), drop mudichittu Surya Fuel poitu vaa.",
                    "Arjun, I've got a paid cab lead for you. Pick up a passenger in your car (G), complete the drop, then swing by Surya Fuel."),
                new SceneBeat("Krishna","Fare cancel aanaalum (X) kavalai illa — thirumba innoru passenger pick panna podhum.",
                    "If a fare gets cancelled (X), no stress — just pick up another passenger to rebook.")
            },()=>{
                story.StartM03();SaveStory();
            });
            return true;
        }
        if(site==LaneSite.Fuel&&m03.state==MissionState.Active&&m03.step==3){
            StartScene(Lane(LaneSite.Fuel).Pin,new[]{
                new SceneBeat("Surya Fuel","Nalla cab trip pola! Dispatch bonus + Rs 80 ready. Fuel additive top-up (Rs 100) podalaama, illa kaasa vechukkalama?",
                    "Clean fare run! Your Rs 80 dispatch bonus is ready. Want the Rs 100 fuel performance bonus or keep all the cash?")
            },()=>{
                sheet=Sheet.M03Choice;
            });
            return true;
        }

        // M04 · Marina Midnight
        var m04=story.GetRecord(MissionId.M04_MarinaMidnight);
        if(site==LaneSite.Garage&&m04.state is MissionState.Available or MissionState.Offered or MissionState.Suspended){
            TriggerM04Meet();
            return true;
        }

        // M05 · Wrong Parcel
        var m05=story.GetRecord(MissionId.M05_WrongParcel);
        if(site==LaneSite.Stand&&m05.state is MissionState.Available or MissionState.Offered){
            StartScene(Lane(LaneSite.Stand).Pin,new[]{
                new SceneBeat("Vikram","Arjun, Durga Motors-la oru parcel irukku. Kelvi kekkaama eduthuttu vaa — nalla payment kidaikkum.",
                    "Arjun, there's an urgent parcel waiting by Durga Motors. Pick it up, no questions asked, and you'll earn well.")
            },()=>{
                story.StartM05();SaveStory();Track();UpdateNamedResidents(0);
            });
            return true;
        }
        if(site==LaneSite.Garage&&m05.state==MissionState.Active&&m05.step==1){
            StartScene(Lane(LaneSite.Garage).Pin,new[]{
                new SceneBeat("Arjun","Idhu normal parcel illa — Madhava Lane-la Madhavan workshop-a kaali panna fake debt ledger! Vikram-oda black SUV veliya varudhu!",
                    "Wait — this isn't a normal parcel. It's a forged debt ledger targeting Madhavan's workshop, and Vikram's fixer SUV just pulled up!"),
                new SceneBeat("Arjun","Madhavan-kku ippo call panni warn pannalaama, illa Vikram client confidence kaappaathalaama?",
                    "Do I warn Madhavan right now, or stay silent to protect Vikram's client confidence?")
            },()=>{
                sheet=Sheet.M05Branch;
            });
            return true;
        }
        if(m05.state==MissionState.Active&&m05.step==3&&site==story.M05ContactSite){
            bool warned=story.m05Branch==M05Branch.WarnedFriend;
            StartScene(Lane(site).Pin,new[]{
                warned
                    ?new SceneBeat("Madhavan","Machan, nee warn pannadhala ellam safe-aa shift pannitten! Unakku Rs 220 + en nambikkai eppovum irukku.",
                        "You saved me by calling ahead, machan! Here's Rs 220 — head home and sleep till morning, we'll plan our next move.")
                    :new SceneBeat("Vikram","Vaai moodi correcta mudicha, Arjun. Indha Rs 320 + harbour contract lead. Nalla business pannalaam.",
                        "You kept quiet and shook the heat cleanly. Here's Rs 320 and my harbour contract lead. Get some sleep till morning.")
            },()=>{
                story.CompleteM05();SaveStory();
                if(practiceMode)EndPracticeReplay();
            });
            return true;
        }

        // Repeatable Parcel Job & Grocery Run
        var parcel=story.GetRecord(MissionId.Act_ParcelJob);
        if(parcel.state==MissionState.Active){
            if(parcel.step==0&&site==story.parcelPickup){
                story.PickUpParcel();SaveStory();Track();
                Notify("Parcel collected   /   Deliver to "+Lane(story.parcelDrop).name);
                return true;
            }
            if(parcel.step==1&&site==story.parcelDrop){
                story.DeliverParcel();SaveStory();routing=false;
                Say("Krishna Dispatch   /   Parcel + Rs 110","Parcel correcta serndhuduchu! Balance: Rs "+story.cash,
                    "Parcel delivered cleanly (+ Rs 110 via shared wallet).");
                return true;
            }
        }
        var groc=story.GetRecord(MissionId.Act_GroceryRun);
        if(groc.state==MissionState.Active){
            if(groc.step==0&&site==LaneSite.Grocery){
                if(story.PickUpGrocery(story.clockHour)){
                    SaveStory();Track();Notify("Grocery crate collected   /   Deliver to Annapurna Mess");
                }else Say("Ganesha Groceries","Kadai 6 AM-kku open aagum paa.","Shop opens at 06:00.");
                return true;
            }
            if(groc.step==1&&site==LaneSite.Mess){
                story.DeliverGrocery();SaveStory();routing=false;
                Say("Annapurna Mess   /   Favour + Rs 70","Nandri paa! Indha Rs 70 vechukko.","Thanks for the fresh stock (+ Rs 70).");
                return true;
            }
        }

        // Meenakshi's door: Airport Request side story OR Round 1 introduction
        if(site==LaneSite.Neighbour){
            var air=story.GetRecord(MissionId.Side_AirportRequest);
            if(air.state is MissionState.Available or MissionState.Offered&&story.airportOutcome==AirportOutcome.None){
                sheet=Sheet.AirportOffer;return true;
            }
            if(story.Routine(ResidentId.Meenakshi)==LaneSite.Neighbour)TalkTo(ResidentId.Meenakshi);
            else if(air.state==MissionState.Active)Notify("Meenakshi is waiting for her airport drop");
            else Notify("Meenakshi is at Ganesha Groceries until noon");
            return true;
        }
        if(site==LaneSite.Stand){
            if(story.introduced)sheet=Sheet.Jobs;
            else Say("Krishna","Meenakshi akka illa Madhavan kitta pesittu vaa.",
                "Ask Meenakshi next door or meet Madhavan for an introduction.");
            return true;
        }
        return false;
    }

    void SheetInput(Keyboard kb){
        bool back=kb.escapeKey.wasPressedThisFrame||kb.oKey.wasPressedThisFrame;
        bool enter=kb.enterKey.wasPressedThisFrame||kb.numpadEnterKey.wasPressedThisFrame;
        if(sheet==Sheet.HomeShop||sheet==Sheet.Malar){CitySheetInput(kb,back);return;}
        if(sheet==Sheet.Conversation){ConversationInput(kb,back,enter);return;}
        if(sheet==Sheet.Call){
            if(!back&&!enter)return;
            if(back){story.Miss();StopLine();}else story.Answer();
            SaveStory();UpdateFriend(0);
            sheet=Sheet.None;
            return;
        }
        if(sheet==Sheet.Home){
            if(!back&&!enter)return;
            if(enter){
                story.atTea=false;SaveStory();GoHome();
            }
            sheet=Sheet.None;
            return;
        }
        if(sheet==Sheet.M02Choice){
            if(kb.digit1Key.wasPressedThisFrame){
                story.CommitM02(M02Choice.Cash);SaveStory();sheet=Sheet.None;
                Say("Lakshmi   /   + Rs 150","Indha Rs 150 vechukko Arjun. Naalaikku kaalai tea kudikka vaa!",
                    "Here's your Rs 150 cash, Arjun. Drop by tomorrow morning — and Krishna has a cab fare lead for you.");
                if(practiceMode)EndPracticeReplay();
            }else if(kb.digit2Key.wasPressedThisFrame){
                story.CommitM02(M02Choice.NeighbourTab);SaveStory();sheet=Sheet.None;
                Say("Lakshmi   /   Goodwill","Meena akka kanakkula serthutten! Naalaikku ava romba sandhoshappaduvaa.",
                    "Credited toward Meenakshi's tab! She'll remember that tomorrow — and Krishna just sent you a cab fare lead.");
                if(practiceMode)EndPracticeReplay();
            }else if(back)sheet=Sheet.None;
            return;
        }
        if(sheet==Sheet.M03Choice){
            if(kb.digit1Key.wasPressedThisFrame){
                if(story.CommitM03(M03Choice.FuelBonus)){
                    SaveStory();sheet=Sheet.None;
                    Say("Surya Fuel   /   Fuel Bonus","Rs 100 fuel top-up + Rs 80 dispatch bonus settled! Car pick-up 10% fast aagum.",
                        "Fuel bonus applied (+10% acceleration) and Rs 80 dispatch bonus settled! Check your phone for Durga's Marina invite.");
                    if(practiceMode)EndPracticeReplay();
                }else Notify("Need Rs 100 cash for fuel bonus — press 2 to keep your money");
            }else if(kb.digit2Key.wasPressedThisFrame){
                story.CommitM03(M03Choice.KeepCash);SaveStory();sheet=Sheet.None;
                Say("Surya Fuel   /   + Rs 80","Kaasa kaiyila vechukkitta! + Rs 80 dispatch bonus. Durga unakku message anupirukkaa.",
                    "Kept your cash plus Rs 80 dispatch bonus! Durga just messaged you about Marina Midnight.");
                if(practiceMode)EndPracticeReplay();
            }else if(back)sheet=Sheet.None;
            return;
        }
        if(sheet==Sheet.M04TimeSkip){
            if(kb.digit1Key.wasPressedThisFrame){
                SetStoryTime(20f,false);
                sheet=Sheet.None;
                TriggerM04Meet();
            }else if(kb.digit2Key.wasPressedThisFrame||back){
                sheet=Sheet.None;
                Notify("Reminder set   /   Meet Durga after 19:00 or return to skip time");
            }
            return;
        }
        if(sheet==Sheet.M05Branch){
            if(kb.digit1Key.wasPressedThisFrame){
                sheet=Sheet.None;
                Arrive(Id(LaneSite.Garage),true);
                story.CommitM05Decision(M05Branch.WarnedFriend);SaveStory();
                BeginM05Pursuit();Speak("Arjun","Lose the black car!","escape");
            }else if(kb.digit2Key.wasPressedThisFrame){
                sheet=Sheet.None;
                Arrive(Id(LaneSite.Garage),true);
                story.CommitM05Decision(M05Branch.ProtectedClient);SaveStory();
                BeginM05Pursuit();Speak("Arjun","Lose the black car!","escape");
            }
            return;
        }
        if(sheet==Sheet.CheckpointRetry){
            if(enter||kb.digit1Key.wasPressedThisFrame){
                sheet=Sheet.None;
                ExecuteM05CheckpointRetry();
            }else if(back){
                sheet=Sheet.None;
                Notify("M05 suspended at decision checkpoint   /   Return to Durga Motors or press P");
            }
            return;
        }
        if(sheet==Sheet.AirportOffer){
            if(kb.digit1Key.wasPressedThisFrame||enter){
                story.AcceptAirport();SaveStory();sheet=Sheet.None;UpdateNamedResidents(0);
                if(airportSpotId>=0)Directions(airportSpotId);
                airportDriven=0;airportLast=player;
                Notify("Meenakshi aboard!   Drive to Chennai International Airport");
            }else if(kb.digit2Key.wasPressedThisFrame||back){
                story.DeclineAirport();SaveStory();sheet=Sheet.None;
                Say("Meenakshi","Paravaala Arjun, naan auto pidikkiren. Un velaiya paarunga!",
                    "No problem Arjun, I'll grab another ride. Good luck today!");
            }
            return;
        }
        if(sheet==Sheet.Jobs){
            if(!back){
                if(kb.deleteKey.wasPressedThisFrame&&story.job!=Career.None)story.Cancel();
                else if(kb.digit4Key.wasPressedThisFrame&&story.StateOf(MissionId.Act_ParcelJob)!=MissionState.Locked){
                    story.StartParcelJob();SaveStory();Track();UpdateNamedResidents(0);sheet=Sheet.None;
                    Notify("Parcel job started   /   Collect at "+Lane(story.parcelPickup).name);
                    return;
                }else{
                    Career choice=kb.digit1Key.wasPressedThisFrame?Career.Business:kb.digit2Key.wasPressedThisFrame?
                        Career.Racing:kb.digit3Key.wasPressedThisFrame?Career.Underworld:Career.None;
                    if(!story.Start(choice))return;
                }
                SaveStory();
            }
            sheet=Sheet.None;
            return;
        }
        if(sheet==Sheet.Journal){
            if(back||kb.pKey.wasPressedThisFrame){sheet=Sheet.None;return;}
            if(kb.leftArrowKey.wasPressedThisFrame||kb.aKey.wasPressedThisFrame){journalTab=(journalTab+6)%7;if(journalTab==1){story.MarkMessagesRead();SaveStory();}return;}
            if(kb.rightArrowKey.wasPressedThisFrame||kb.dKey.wasPressedThisFrame){journalTab=(journalTab+1)%7;if(journalTab==1){story.MarkMessagesRead();SaveStory();}return;}
            if(journalTab>=4){ExtraPhoneInput(kb);return;}
            if(journalTab==1){
                if(kb.downArrowKey.wasPressedThisFrame)messagePage=Min((story.messages.Count-1)/5,messagePage+1);
                if(kb.upArrowKey.wasPressedThisFrame)messagePage=Max(0,messagePage-1);
                return;
            }
            if(journalTab==0){
                // Track story mission 1-5 directly
                MissionId[] ids={MissionId.M01_Breakfast,MissionId.M02_TeaKadaiTalks,MissionId.M03_PetrolKaasu,MissionId.M04_MarinaMidnight,MissionId.M05_WrongParcel};
                for(int i=0;i<ids.Length;i++){
                    var key=UnityEngine.InputSystem.Key.Digit1+i;
                    if(kb[key].wasPressedThisFrame&&story.Track(ids[i])){
                        extraGoal=-1;SaveStory();sheet=Sheet.None;Track();
                        Notify("Tracking "+MissionCatalog.Get(ids[i]).code+" · "+MissionCatalog.Get(ids[i]).title);
                        return;
                    }
                }
            }else if(journalTab==2){
                if(kb.digit1Key.wasPressedThisFrame&&story.StartParcelJob()){extraGoal=-1;SaveStory();sheet=Sheet.None;Track();return;}
                if(kb.digit2Key.wasPressedThisFrame&&story.StartGroceryRun()){extraGoal=-1;SaveStory();sheet=Sheet.None;Track();return;}
                if(kb.digit3Key.wasPressedThisFrame&&story.StateOf(MissionId.Act_RacePractice)!=MissionState.Locked){
                    sheet=Sheet.None;Arrive(Id(LaneSite.Marina),true);BeginMarinaLoop(true);return;
                }
                if(kb.digit4Key.wasPressedThisFrame){
                    if(story.StartNightDrive(story.clockHour)){
                        SaveStory();sheet=Sheet.None;RouteToWorldPoint(NightDriveWaypoints[0],"Night Drive   /   Marina");
                        Notify("Nighttime Drive started   /   Cruise Kamarajar Salai");
                    }else Notify("Nighttime Drive unlocks after M03 and runs after 19:00");
                    return;
                }
            }else if(journalTab==3){
                if(practiceMode&&(kb.backspaceKey.wasPressedThisFrame||kb.deleteKey.wasPressedThisFrame)){
                    EndPracticeReplay();sheet=Sheet.None;return;
                }
                MissionId[] ids={MissionId.M01_Breakfast,MissionId.M02_TeaKadaiTalks,MissionId.M03_PetrolKaasu,MissionId.M04_MarinaMidnight,MissionId.M05_WrongParcel};
                for(int i=0;i<ids.Length;i++){
                    var key=UnityEngine.InputSystem.Key.Digit1+i;
                    if(kb[key].wasPressedThisFrame&&BeginPracticeReplay(ids[i])){sheet=Sheet.None;return;}
                }
            }
            if(enter){sheet=Sheet.None;Track();}
            return;
        }
        if(!back&&!enter&&!kb.pKey.wasPressedThisFrame)return;
        sheet=Sheet.None;
    }

    bool StoryInput(Keyboard kb,float dt){
        if(kb==null)return false;
        TickSpeech(dt);TickRadio(dt);
        if(CutsceneInput(kb,dt))return true;
        if(kb.uKey.wasPressedThisFrame){story.english=!story.english;SaveStory();}
        bool moving=kb.wKey.isPressed||kb.aKey.isPressed||kb.sKey.isPressed||kb.dKey.isPressed;
        if(sheet==Sheet.Conversation&&(moving||(!Speaking&&OfferLabel()==""))){
            ConversationInput(kb,false,true);
        }
        if(sheet==Sheet.Message&&(mode==Mode.Drive&&!room||moving)){
            sheet=Sheet.None;
        }
        if(sheet!=Sheet.None){
            var previous=sheet;
            if(sheet==Sheet.Message&&!Speaking)sheet=Sheet.None;
            else SheetInput(kb);
            if(sheet!=previous){
                if(sheet==Sheet.None&&previous!=Sheet.Call&&previous!=Sheet.Journal&&!inPursuit)StopLine();
                if(previous==Sheet.AirportOffer&&story.TrackedIsAirport())Speak("Meenakshi","Take your time. No hurry.","taxi");
                SpeakChoice();
            }
            return true;
        }
        if(!room)TrialTick(dt);
        if(sheet!=Sheet.None)return true;
        if(kb.homeKey.wasPressedThisFrame){Speak("Arjun","Enough for today. Let's head home.","home");sheet=Sheet.Home;hidden=false;return true;}
        if(tour||(!room&&mode==Mode.Fly))return false;
        if(kb.tabKey.wasPressedThisFrame){ViewKey();return true;}
        if(CityInput(kb,dt))return true;
        if(kb.pKey.wasPressedThisFrame){
            hidden=false;messagePage=ledgerPage=0;
            if(story.CanCall){
                Speak("Madhavan","Arjun, come downstairs. Let's get breakfast.","breakfastCall");
                if(mode==Mode.Drive&&!room){story.Answer();SaveStory();UpdateFriend(0);Track();}
                else sheet=Sheet.Call;
            }
            else{sheet=Sheet.Journal;if(journalTab==1){story.MarkMessagesRead();SaveStory();}}
            return true;
        }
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
        if(mode==Mode.Drive&&kb.zKey.wasPressedThisFrame){ToggleRadio();return true;}
        if(kb.nKey.wasPressedThisFrame){Track();return true;}
        // Marina Midnight race start / Race Practice start at Marina line (in stopped car)
        if(AtMarinaStart&&kb.yKey.wasPressedThisFrame&&!inMarinaRace){
            var m04=story.GetRecord(MissionId.M04_MarinaMidnight);
            if(m04.state is MissionState.Active or MissionState.Suspended&&m04.step==1){
                if(passenger>=0||Abs(velocity)>2){Notify("Stop without a passenger to start Marina Midnight");return true;}
                BeginMarinaLoop(false);return true;
            }
            if(story.StateOf(MissionId.Act_RacePractice) is MissionState.Available or MissionState.Active){
                if(passenger>=0||Abs(velocity)>2){Notify("Stop without a passenger to start Race Practice");return true;}
                BeginMarinaLoop(true);return true;
            }
        }
        // Round 1 Racing career at Durga Motors
        if(story.job==Career.Racing&&!story.carrying&&AtGarage&&kb.yKey.wasPressedThisFrame){
            if(passenger>=0||Abs(velocity)>1){Notify("Stop without a passenger to start");return true;}
            story.PickUp(LaneSite.Garage);passedFuel=false;trialSeconds=120;Track();return true;
        }
        // Allow triggering M04 meet or M05 checkpoint retry from car at Durga Motors with Y
        if(AtGarage&&kb.yKey.wasPressedThisFrame){
            var m04=story.GetRecord(MissionId.M04_MarinaMidnight);
            if(m04.state is MissionState.Available or MissionState.Offered or MissionState.Suspended){
                TriggerM04Meet();return true;
            }
            var m05=story.GetRecord(MissionId.M05_WrongParcel);
            if(m05.state==MissionState.Suspended&&m05.step==2&&story.m05CheckpointSaved){
                ExecuteM05CheckpointRetry();return true;
            }
        }
        if(mode!=Mode.Walk)return false;
        if(kb.qKey.wasPressedThisFrame&&NearbyResident() is ResidentId id){TalkTo(id);return true;}
        if(kb.eKey.wasPressedThisFrame){
            if(NearSite() is LaneSite current&&extraGoal==Id(current))extraGoal=-1;
            bool taken=LaneAction(false);
            if(!InCutscene)SpeakChoice();
            return taken;
        }
        return kb.yKey.wasPressedThisFrame&&LaneAction(true);
    }
}
