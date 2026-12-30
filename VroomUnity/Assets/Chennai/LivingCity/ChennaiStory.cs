using System;
using System.Collections.Generic;

namespace LivingCity {
    public enum Invitation { Ringing, Missed, Meet, Breakfast, Finished }
    public enum Career { None, Business, Racing, Underworld }
    public enum LaneSite { Flat, Neighbour, Tea, Grocery, Stand, Garage, Mess, Fuel, Marina }
    public enum Benefit { Meal, Sleep, Shower, Fuel, Bills }

    // Pure C# durable living-city state & rules (independent of Unity camera, input and UI).
    // Decisions and rewards commit atomically with unique transaction IDs.
    [Serializable]
    public sealed partial class ChennaiStory {
        public const int CurrentVersion=4;
        public int version=CurrentVersion;

        // Round 1 core fields (retained for full save & test compatibility).
        public Invitation invitation;
        public bool english=true, introduced, carrying, atTea, useGT;
        public int cash=500, endings, benefits;
        public Career job;

        // Round 2 unified clock, mission states, choices, relationships, inbox and ledger.
        public int day=1;
        public float clockHour=8f;
        public MissionId tracked=MissionId.M01_Breakfast;
        public List<MissionRecord> missions=new();
        public List<string> txIds=new();
        public List<PhoneMessage> messages=new();
        public List<string> heardBulletins=new();

        public M02Choice m02Choice;
        public int m02Day;
        public bool m02OrderReserved, m02RecalledNextDay;

        public M03Choice m03Choice;
        public bool m03FareDone;

        public M04Outcome m04Outcome;
        public float bestLapSeconds;
        public bool m04ReminderSent;

        public M05Branch m05Branch;
        public int m05Day;
        public bool m05CheckpointSaved, chapterPayoffDelivered;
        public string followUpLead="";

        public AirportOutcome airportOutcome;
        public int airportOfferDay;

        public int trustMadhavan, trustLakshmi, trustMeenakshi, respectDurga, standingVikram;
        public int fareSeq, parcelSeq, grocerySeq, hangoutIndex;
        public LaneSite parcelPickup=LaneSite.Grocery, parcelDrop=LaneSite.Mess;
        public bool radioOn=true;

        // Non-serialized runtime domain events (subscribed by HUD/audio/telemetry adapters).
        [NonSerialized] public Action<MissionId,MissionState> OnMissionChanged;
        [NonSerialized] public Action<string,string> OnChoiceCommitted;
        [NonSerialized] public Action<string,int> OnFareCompleted;
        [NonSerialized] public Action<int> OnDayChanged;
        [NonSerialized] public Action<string> OnBulletinQueued;

        public ChennaiStory(){ EnsureInitialized(); }

        public void EnsureInitialized(){
            InitCity();
            if(version is 1 or 2 or 3)version=CurrentVersion;
            EnsureResidents();
            if(day<1)day=1;
            if(clockHour<0||clockHour>=24)clockHour=8f;
            missions??=new List<MissionRecord>();
            txIds??=new List<string>();
            messages??=new List<PhoneMessage>();
            heardBulletins??=new List<string>();
            followUpLead??="";

            foreach(var def in MissionCatalog.All){
                if(FindRecord(def.id)==null){
                    var initial=def.id==MissionId.M01_Breakfast
                        ?(invitation==Invitation.Finished?MissionState.Completed:
                          invitation is Invitation.Meet or Invitation.Breakfast?MissionState.Active:MissionState.Offered)
                        :MissionState.Locked;
                    int step=def.id==MissionId.M01_Breakfast
                        ?(invitation==Invitation.Breakfast?2:invitation==Invitation.Meet?1:0):0;
                    missions.Add(new MissionRecord{
                        id=def.id,state=initial,step=step,checkpointStep=step,
                        discoveredBy=initial!=MissionState.Locked?def.defaultSource:DiscoverySource.None,
                        completions=initial==MissionState.Completed?1:0
                    });
                }
            }
            // Migrate Round 1 completed breakfast saves so M02 & Chapter 1 leads unlock cleanly.
            if(invitation==Invitation.Finished){
                var m01=GetRecord(MissionId.M01_Breakfast);
                if(m01.state!=MissionState.Completed){
                    m01.state=MissionState.Completed;m01.step=2;m01.completions=Math.Max(1,m01.completions);
                }
                UnlockFrom(MissionId.M01_Breakfast);
                if(tracked==MissionId.M01_Breakfast)SelectNextTracked();
            }
            // Seed opening message from Madhavan if inbox is empty.
            if(messages.Count==0){
                AddMessage("m01_intro","Madhavan",
                    "Dei Arjun, naan veliya nikkaren. Call attend pannala naalum paravaala — P azhuthi thirumba koopdu.",
                    "Arjun, I'm outside on Madhava Lane. No rush if you miss the call — press P to call back anytime.");
            }
        }

        MissionRecord FindRecord(MissionId id){
            for(int i=0;i<missions.Count;i++)if(missions[i].id==id)return missions[i];
            return null;
        }
        public MissionRecord GetRecord(MissionId id){
            var r=FindRecord(id);
            if(r==null){EnsureInitialized();r=FindRecord(id);}
            return r;
        }
        public MissionState StateOf(MissionId id)=>GetRecord(id).state;
        public int StepOf(MissionId id)=>GetRecord(id).step;

        void SetState(MissionId id,MissionState state,int? step=null,int? checkpoint=null,DiscoverySource? source=null){
            var r=GetRecord(id);
            bool changed=r.state!=state;
            r.state=state;
            if(step.HasValue)r.step=step.Value;
            if(checkpoint.HasValue)r.checkpointStep=checkpoint.Value;
            if(source.HasValue&&r.discoveredBy==DiscoverySource.None)r.discoveredBy=source.Value;
            if(changed)OnMissionChanged?.Invoke(id,state);
        }

        void UnlockFrom(MissionId completed){
            var def=MissionCatalog.Get(completed);
            foreach(var next in def.unlocks){
                var r=GetRecord(next);
                if(r.state==MissionState.Locked){
                    var nd=MissionCatalog.Get(next);
                    SetState(next,MissionState.Available,0,0,nd.defaultSource);
                    if(next==MissionId.Side_AirportRequest&&airportOfferDay==0)airportOfferDay=day;
                }
            }
        }

        public bool Track(MissionId id){
            var s=StateOf(id);
            if(s is MissionState.Locked or MissionState.Completed)return false;
            tracked=id;
            return true;
        }

        public void SelectNextTracked(){
            foreach(var m in MissionCatalog.All){
                if(!m.isStory)continue;
                var s=StateOf(m.id);
                if(s is MissionState.Active or MissionState.Offered or MissionState.Suspended or MissionState.Available){
                    tracked=m.id;return;
                }
            }
            foreach(var m in MissionCatalog.All){
                var s=StateOf(m.id);
                if(s is MissionState.Active or MissionState.Suspended or MissionState.Offered){
                    tracked=m.id;return;
                }
            }
        }

        // Shared rupee wallet with unique transaction IDs (prevents duplicate rewards on retry/reload).
        public bool HasTransaction(string txId)=>txIds.Contains(txId);
        public bool PayOnce(string txId,int delta){
            if(string.IsNullOrEmpty(txId)||txIds.Contains(txId))return false;
            if(delta<0&&cash+delta<0)return false;
            txIds.Add(txId);
            cash+=delta;
            history.Add(new EntryLine{id=txId,amount=delta,day=day,balance=cash});
            return true;
        }

        public void AddMessage(string id,string sender,string tamil,string english){
            for(int i=0;i<messages.Count;i++)if(messages[i].id==id)return;
            messages.Insert(0,new PhoneMessage{id=id,sender=sender,tamil=tamil,english=english,day=day,unread=true});
            if(messages.Count>24)messages.RemoveAt(messages.Count-1);
        }
        public int UnreadMessages(){
            int n=0;for(int i=0;i<messages.Count;i++)if(messages[i].unread)n++;return n;
        }
        public void MarkMessagesRead(){
            for(int i=0;i<messages.Count;i++)messages[i].unread=false;
        }

        // --- Round 1 compatibility properties & methods ---
        public bool Has(Benefit b)=>(benefits & (1<<(int)b))!=0;
        public bool Finished(Career c)=>(endings & (1<<(int)c))!=0;
        public bool HasKeys=>endings!=0||m04Outcome!=M04Outcome.None;
        public bool CanCall=>invitation is Invitation.Ringing or Invitation.Missed;
        public bool IsShopOpen(float hour)=>hour>=6f&&hour<22f;
        public bool IsNight(float hour)=>hour>=19f||hour<5f;

        public bool Valid=>version==CurrentVersion && cash>=0 && (endings & ~14)==0 && (benefits & ~31)==0
            && LedgerValid() && day>=1 && clockHour>=0 && clockHour<24
            && Enum.IsDefined(typeof(Invitation),invitation) && Enum.IsDefined(typeof(Career),job)
            && Enum.IsDefined(typeof(M02Choice),m02Choice) && Enum.IsDefined(typeof(M03Choice),m03Choice)
            && Enum.IsDefined(typeof(M04Outcome),m04Outcome) && Enum.IsDefined(typeof(M05Branch),m05Branch)
            && Enum.IsDefined(typeof(AirportOutcome),airportOutcome)
            && (!useGT||HasKeys) && (!atTea||invitation==Invitation.Finished)
            && (job==Career.None ? !carrying : introduced && !Finished(job));

        // --- M01 · Machan, Enga Irukka? ---
        public void Miss(){
            if(!CanCall)return;
            invitation=Invitation.Missed;
            SetState(MissionId.M01_Breakfast,MissionState.Offered,0,0,DiscoverySource.Call);
        }
        public void Answer(){
            if(!CanCall)return;
            invitation=Invitation.Meet;
            SetState(MissionId.M01_Breakfast,MissionState.Active,1,1,DiscoverySource.Call);
            tracked=MissionId.M01_Breakfast;
        }
        public void Meet(){
            if(invitation!=Invitation.Meet)return;
            invitation=Invitation.Breakfast;
            introduced=true;
            trustMadhavan++;
            SetState(MissionId.M01_Breakfast,MissionState.Active,2,2);
            tracked=MissionId.M01_Breakfast;
        }
        public void Breakfast(){
            if(invitation!=Invitation.Breakfast)return;
            invitation=Invitation.Finished;
            atTea=true;
            Receive(Benefit.Meal);
            var r=GetRecord(MissionId.M01_Breakfast);
            r.completions++;
            SetState(MissionId.M01_Breakfast,MissionState.Completed,2,2);
            trustMadhavan++;
            UnlockFrom(MissionId.M01_Breakfast);
            AddMessage("m02_lead","Lakshmi",
                "Arjun, Ganesha Groceries-la en order ready-aa irukku. Kondu vandhu thariyaa?",
                "Arjun, my stall's grocery order is ready at Ganesha Groceries. Drop by Lakshmi Tea Stall when you have a minute.");
            AddMessage("s01_lead","Meenakshi",
                "Arjun, innikku airport poganum. Time irundha en veettu kathava thattu paa.",
                "Arjun, I need an airport drop today if you're free. Knock on my door next to yours.");
            SelectNextTracked();
        }

        // --- M02 · Tea Kadai Talks ---
        public bool StartM02(){
            var s=StateOf(MissionId.M02_TeaKadaiTalks);
            if(s is not (MissionState.Available or MissionState.Offered or MissionState.Suspended))return false;
            SetState(MissionId.M02_TeaKadaiTalks,MissionState.Active,1,1,DiscoverySource.Person);
            tracked=MissionId.M02_TeaKadaiTalks;
            return true;
        }
        // Returns true if collected; false if shop is closed (reserves order cleanly instead of failing).
        public bool TryCollectM02(float hour){
            var r=GetRecord(MissionId.M02_TeaKadaiTalks);
            if(r.state!=MissionState.Active||r.step!=1)return false;
            if(!IsShopOpen(hour)){
                m02OrderReserved=true;
                AddMessage("m02_closed","Ganesha Groceries",
                    "Kadai rathri moodiyaachu. Lakshmi order kaalai 6 manikku reserve panni vechirukkom.",
                    "Shop is closed for the night (22:00-06:00). Lakshmi's order is reserved for 06:00 reopening — rest at home or return in the morning.");
                return false;
            }
            m02OrderReserved=false;
            SetState(MissionId.M02_TeaKadaiTalks,MissionState.Active,2,2);
            return true;
        }
        public bool CommitM02(M02Choice choice){
            var r=GetRecord(MissionId.M02_TeaKadaiTalks);
            if(r.state!=MissionState.Active||r.step!=2||choice==M02Choice.None)return false;
            string txId="m02:"+choice;
            int payout=choice==M02Choice.Cash?150:0;
            if(!PayOnce(txId,payout))return false;
            m02Choice=choice;
            m02Day=day;
            m02OrderReserved=false;
            if(choice==M02Choice.Cash){trustLakshmi+=1;}
            else{trustLakshmi+=2;trustMeenakshi+=2;}
            r.completions++;
            SetState(MissionId.M02_TeaKadaiTalks,MissionState.Completed,2,2);
            OnChoiceCommitted?.Invoke("M02",choice.ToString());
            UnlockFrom(MissionId.M02_TeaKadaiTalks);
            AddMessage("m03_lead","Krishna",
                "Arjun, Krishna Dispatch-la cab booking irukku. Oru trip mudichittu Surya Fuel poitu vaa.",
                "Arjun, I've got a paid cab fare at Krishna Dispatch. Run a passenger drop and check Surya Fuel after.");
            SelectNextTracked();
            return true;
        }

        // --- M03 · Petrol Kaasu ---
        public bool StartM03(){
            var s=StateOf(MissionId.M03_PetrolKaasu);
            if(s is not (MissionState.Available or MissionState.Offered or MissionState.Suspended))return false;
            m03FareDone=false;
            SetState(MissionId.M03_PetrolKaasu,MissionState.Active,1,1,DiscoverySource.Person);
            tracked=MissionId.M03_PetrolKaasu;
            return true;
        }
        public void OnM03FareBooked(){
            var r=GetRecord(MissionId.M03_PetrolKaasu);
            if(r.state==MissionState.Active&&r.step==1)SetState(MissionId.M03_PetrolKaasu,MissionState.Active,2,1);
        }
        public void OnM03FareCancelled(){
            var r=GetRecord(MissionId.M03_PetrolKaasu);
            if(r.state==MissionState.Active&&r.step==2)SetState(MissionId.M03_PetrolKaasu,MissionState.Active,1,1);
        }
        public void OnM03FareDelivered(){
            var r=GetRecord(MissionId.M03_PetrolKaasu);
            if(r.state==MissionState.Active&&(r.step==1||r.step==2)){
                m03FareDone=true;
                SetState(MissionId.M03_PetrolKaasu,MissionState.Active,3,3);
                tracked=MissionId.M03_PetrolKaasu;
            }
        }
        public bool CommitM03(M03Choice choice){
            var r=GetRecord(MissionId.M03_PetrolKaasu);
            if(r.state!=MissionState.Active||r.step!=3||choice==M03Choice.None)return false;
            if(choice==M03Choice.FuelBonus&&!Has(Benefit.Fuel)&&cash<100)return false;
            if(!PayOnce("m03:bonus",80))return false;
            if(choice==M03Choice.FuelBonus){
                if(!Has(Benefit.Fuel)){
                    PayOnce("m03:fuel_topup",-100);
                    Receive(Benefit.Fuel);
                }
            }
            m03Choice=choice;
            r.completions++;
            SetState(MissionId.M03_PetrolKaasu,MissionState.Completed,3,3);
            OnChoiceCommitted?.Invoke("M03",choice.ToString());
            UnlockFrom(MissionId.M03_PetrolKaasu);
            AddMessage("m04_lead","Durga",
                "Marina-la iruttu aana apram race irukku (7 PM - 5 AM). Durga Motors-kku vaa — early-aa vandha time skip pannalaam.",
                "Marina Midnight loop runs after dark (19:00-05:00). Come by Durga Motors — if you're early we can wait till dusk.");
            SelectNextTracked();
            return true;
        }

        // --- M04 · Marina Midnight ---
        public bool BriefM04(float hour){
            var r=GetRecord(MissionId.M04_MarinaMidnight);
            if(r.state is not (MissionState.Available or MissionState.Offered or MissionState.Suspended or MissionState.Active))return false;
            if(!IsNight(hour)){
                m04ReminderSent=true;
                SetState(MissionId.M04_MarinaMidnight,MissionState.Offered,0,0,DiscoverySource.Person);
                return false;
            }
            SetState(MissionId.M04_MarinaMidnight,MissionState.Active,1,1,DiscoverySource.Person);
            tracked=MissionId.M04_MarinaMidnight;
            return true;
        }
        public bool StartM04Race(float hour){
            var r=GetRecord(MissionId.M04_MarinaMidnight);
            if(r.state is not (MissionState.Active or MissionState.Suspended)||r.step<1)return false;
            if(!IsNight(hour)){
                m04ReminderSent=true;
                SetState(MissionId.M04_MarinaMidnight,MissionState.Suspended,1,1);
                AddMessage("m04_missed","Durga",
                    "Vidinjiduchu Arjun! Nalaikku rathri 8 manikku Marina-la thirumba paakkalaam. Durga Motors-la time skip irukku.",
                    "Dawn broke over Marina! I've moved the heat to tomorrow night at 20:00 — drop by Durga Motors to skip ahead.");
                return false;
            }
            SetState(MissionId.M04_MarinaMidnight,MissionState.Active,2,1);
            tracked=MissionId.M04_MarinaMidnight;
            return true;
        }
        public void SuspendM04(){
            var r=GetRecord(MissionId.M04_MarinaMidnight);
            if(r.state==MissionState.Active&&r.step==2)SetState(MissionId.M04_MarinaMidnight,MissionState.Suspended,1,1);
        }
        public bool FinishM04(bool won,float lapSeconds){
            var r=GetRecord(MissionId.M04_MarinaMidnight);
            if(r.state!=MissionState.Active||r.step!=2)return false;
            if(lapSeconds>1f&&(bestLapSeconds<=0||lapSeconds<bestLapSeconds))bestLapSeconds=lapSeconds;
            m04Day=day;
            m04Outcome=won?M04Outcome.Won:M04Outcome.Lost;
            int reward=won?250:75;
            PayOnce("m04:finish",reward);
            if(won)respectDurga+=2;else respectDurga+=1;
            r.completions++;
            SetState(MissionId.M04_MarinaMidnight,MissionState.Completed,2,2);
            OnChoiceCommitted?.Invoke("M04",m04Outcome.ToString());
            UnlockFrom(MissionId.M04_MarinaMidnight);
            AddMessage("m05_lead","Vikram",
                "Marina drive paththi kelvipatten. Krishna Dispatch-kku vaa — oru rush parcel job irukku, nalla kaasu.",
                "Heard about your Marina run. Meet me at Krishna Dispatch — I've got an urgent parcel job that pays well.");
            SelectNextTracked();
            return true;
        }

        // --- M05 · Wrong Parcel ---
        public bool StartM05(){
            var s=StateOf(MissionId.M05_WrongParcel);
            if(s is not (MissionState.Available or MissionState.Offered or MissionState.Suspended))return false;
            SetState(MissionId.M05_WrongParcel,MissionState.Active,1,1,DiscoverySource.Person);
            tracked=MissionId.M05_WrongParcel;
            return true;
        }
        public bool CommitM05Decision(M05Branch branch){
            var r=GetRecord(MissionId.M05_WrongParcel);
            if(r.state!=MissionState.Active||r.step!=1||branch==M05Branch.None)return false;
            m05Branch=branch;
            m05CheckpointSaved=true;
            if(branch==M05Branch.WarnedFriend){
                trustMadhavan+=3;standingVikram-=1;
                followUpLead="Madhavan's Cooperative Garage Lead";
            }else{
                trustMadhavan-=2;standingVikram+=3;
                followUpLead="Vikram's Harbour Contract";
            }
            SetState(MissionId.M05_WrongParcel,MissionState.Active,2,2);
            tracked=MissionId.M05_WrongParcel;
            OnChoiceCommitted?.Invoke("M05",branch.ToString());
            return true;
        }
        public void RetryM05Checkpoint(){
            var r=GetRecord(MissionId.M05_WrongParcel);
            if(r.state is MissionState.Active or MissionState.Suspended or MissionState.Failed && m05CheckpointSaved)
                SetState(MissionId.M05_WrongParcel,MissionState.Active,2,2);
        }
        public void SuspendM05(){
            var r=GetRecord(MissionId.M05_WrongParcel);
            if(r.state==MissionState.Active&&r.step==2)SetState(MissionId.M05_WrongParcel,MissionState.Suspended,2,2);
        }
        public bool OnM05Evaded(){
            var r=GetRecord(MissionId.M05_WrongParcel);
            if(r.state!=MissionState.Active||r.step!=2)return false;
            SetState(MissionId.M05_WrongParcel,MissionState.Active,3,3);
            tracked=MissionId.M05_WrongParcel;
            return true;
        }
        public LaneSite M05ContactSite=>m05Branch==M05Branch.ProtectedClient?LaneSite.Fuel:LaneSite.Tea;
        public bool CompleteM05(){
            var r=GetRecord(MissionId.M05_WrongParcel);
            if(r.state!=MissionState.Active||r.step!=3)return false;
            int payout=m05Branch==M05Branch.ProtectedClient?320:220;
            if(!PayOnce("m05:complete",payout))return false;
            m05Day=day;
            r.completions++;
            SetState(MissionId.M05_WrongParcel,MissionState.Completed,3,3);
            AddMessage("m05_rest","Arjun",
                "Innikku romba periya naal. Veetukku poi thoonginaa (1 at flat) naalaikku kaalai ellam theriyum.",
                "Long night. Head back to the flat and sleep until morning (1) to see how Triplicane reacts tomorrow.");
            SelectNextTracked();
            return true;
        }

        // --- Unified Clock, Day Advance & Chapter 1 Payoff ---
        public void AdvanceClock(float hours){
            if(hours<=0)return;
            clockHour+=hours;
            while(clockHour>=24f){
                clockHour-=24f;
                AdvanceDay();
            }
        }
        public void SleepUntilMorning(){
            clockHour=8f;
            AdvanceDay();
        }
        public void SkipToHour(float targetHour){
            targetHour=(targetHour%24f+24f)%24f;
            if(targetHour<=clockHour)AdvanceDay();
            clockHour=targetHour;
        }
        void AdvanceDay(){
            day++;
            // Check missed airport appointment cleanly (never strands chapter).
            var air=GetRecord(MissionId.Side_AirportRequest);
            if(airportOutcome==AirportOutcome.None&&air.state is MissionState.Available or MissionState.Offered or MissionState.Suspended
                &&airportOfferDay>0&&day>airportOfferDay){
                airportOutcome=AirportOutcome.DeclinedOrMissed;
                SetState(MissionId.Side_AirportRequest,MissionState.Completed,0,0);
                AddMessage("s01_missed","Meenakshi",
                    "Paravaala Arjun, naan auto pidichu airport poitten. Apram paakkalaam!",
                    "No worries Arjun, I caught an auto to the airport in time. Catch you around the lane!");
            }
            // M02 next-day memory from Lakshmi.
            if(StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Completed&&!m02RecalledNextDay&&day>m02Day){
                m02RecalledNextDay=true;
                if(m02Choice==M02Choice.NeighbourTab)
                    AddMessage("m02_nextday","Lakshmi",
                        "Kaalai vanakkam Arjun! Meena akka unna romba paaraattinaa. Unakku innikku tea free!",
                        "Good morning Arjun! Meenakshi praised you all morning for clearing her tab. Tea's on the house today.");
                else
                    AddMessage("m02_nextday","Lakshmi",
                        "Kaalai vanakkam! Nethu kaasu vaangittu pona — innikku nalla velaikku kelambu paa.",
                        "Good morning! Glad that Rs 150 came in handy yesterday — drop by the stall whenever you need tea.");
            }
            // Chapter 1 Payoff: morning after M05!
            if(StateOf(MissionId.M05_WrongParcel)==MissionState.Completed&&!chapterPayoffDelivered&&day>m05Day){
                chapterPayoffDelivered=true;
                districtJob=DistrictJob.Ready;
                if(m05Branch==M05Branch.WarnedFriend){
                    AddMessage("payoff_friend","Madhavan",
                        "Machan, nethu night nee alert pannadhala dhaan thappichen. Tea kadai-kku vaa — namma pudhu cooperative lead pesalaam: "+followUpLead+".",
                        "Thanks for warning me last night, machan — you saved my skin. Next lead unlocked: "+followUpLead+".");
                }else{
                    AddMessage("payoff_friend","Madhavan",
                        "Arjun... Surya Fuel aalunga nethu en lane pakkam vandhaanga. Andha parcel pathi unakku theriyuma? Vikram-oda "+followUpLead+" unakku vandhirukkum, pesalaam.",
                        "Arjun... Vikram's people showed up near my lane. You knew about that parcel, didn't you? Phone lead unlocked: "+followUpLead+".");
                }
                AddMessage("payoff_lead","Chennai Dispatch",
                    "Chapter 1 mudinjudhu! Radio ketkalainaalum paravaala — adutha chapter lead: "+followUpLead+".",
                    "Chapter 1 complete! Even if you skipped the radio, your next lead is saved here: "+followUpLead+".");
                OnBulletinQueued?.Invoke("rj_m05_payoff");
            }
            OnDayChanged?.Invoke(day);
        }

        public string ActiveRadioBulletinId(){
            if(chapterPayoffDelivered)return m05Branch==M05Branch.WarnedFriend?"rj_m05_warned":"rj_m05_protected";
            if(StateOf(MissionId.M04_MarinaMidnight)==MissionState.Completed)return m04Outcome==M04Outcome.Won?"rj_m04_won":"rj_m04_lost";
            if(StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Completed)return "rj_triplicane_tea";
            return "rj_morning_pilot";
        }

        // --- Chapter 1 Side Story & Repeatable Activities ---
        public bool AcceptAirport(){
            var r=GetRecord(MissionId.Side_AirportRequest);
            if(r.state is not (MissionState.Available or MissionState.Offered or MissionState.Suspended)||airportOutcome!=AirportOutcome.None)return false;
            SetState(MissionId.Side_AirportRequest,MissionState.Active,1,1,DiscoverySource.Person);
            tracked=MissionId.Side_AirportRequest;
            return true;
        }
        public void DeclineAirport(){
            if(airportOutcome!=AirportOutcome.None)return;
            airportOutcome=AirportOutcome.DeclinedOrMissed;
            SetState(MissionId.Side_AirportRequest,MissionState.Completed,0,0);
            AddMessage("s01_declined","Meenakshi",
                "Seri paa, naan cab book pannikkiren. Neenga unga velaiya paarunga!",
                "No problem Arjun, I'll grab another ride to the airport. Good luck today!");
            SelectNextTracked();
        }
        public bool CompleteAirport(){
            var r=GetRecord(MissionId.Side_AirportRequest);
            if(r.state!=MissionState.Active)return false;
            if(!PayOnce("side:airport",300))return false;
            airportOutcome=AirportOutcome.Completed;
            trustMeenakshi+=3;
            r.completions++;
            SetState(MissionId.Side_AirportRequest,MissionState.Completed,1,1);
            AddMessage("s01_thanks","Meenakshi",
                "Time-kku flight pidichitten Arjun! Romba nandri paa.",
                "Made my flight with time to spare! Thank you so much, Arjun.");
            SelectNextTracked();
            return true;
        }

        public bool StartParcelJob(){
            var r=GetRecord(MissionId.Act_ParcelJob);
            if(r.state is MissionState.Locked or MissionState.Active)return false;
            parcelSeq++;
            parcelPickup=(parcelSeq%2==1)?LaneSite.Grocery:LaneSite.Garage;
            parcelDrop=(parcelSeq%2==1)?LaneSite.Mess:LaneSite.Fuel;
            SetState(MissionId.Act_ParcelJob,MissionState.Active,0,0,DiscoverySource.MapMarker);
            tracked=MissionId.Act_ParcelJob;
            return true;
        }
        public bool PickUpParcel(){
            var r=GetRecord(MissionId.Act_ParcelJob);
            if(r.state!=MissionState.Active||r.step!=0)return false;
            SetState(MissionId.Act_ParcelJob,MissionState.Active,1,1);
            return true;
        }
        public bool DeliverParcel(){
            var r=GetRecord(MissionId.Act_ParcelJob);
            if(r.state!=MissionState.Active||r.step!=1)return false;
            if(!PayOnce("parcel:"+parcelSeq,110))return false;
            r.completions++;
            SetState(MissionId.Act_ParcelJob,MissionState.Available,0,0);
            SelectNextTracked();
            return true;
        }

        public bool StartGroceryRun(){
            var r=GetRecord(MissionId.Act_GroceryRun);
            if(r.state is MissionState.Locked or MissionState.Active)return false;
            grocerySeq++;
            SetState(MissionId.Act_GroceryRun,MissionState.Active,0,0,DiscoverySource.Person);
            tracked=MissionId.Act_GroceryRun;
            return true;
        }
        public bool PickUpGrocery(float hour){
            var r=GetRecord(MissionId.Act_GroceryRun);
            if(r.state!=MissionState.Active||r.step!=0||!IsShopOpen(hour))return false;
            SetState(MissionId.Act_GroceryRun,MissionState.Active,1,1);
            return true;
        }
        public bool DeliverGrocery(){
            var r=GetRecord(MissionId.Act_GroceryRun);
            if(r.state!=MissionState.Active||r.step!=1)return false;
            if(!PayOnce("grocery:"+grocerySeq,70))return false;
            if(Owns(Upgrade.Stall))PayOnce("Stall supply "+grocerySeq,55);
            trustLakshmi++;
            r.completions++;
            SetState(MissionId.Act_GroceryRun,MissionState.Available,0,0);
            SelectNextTracked();
            return true;
        }

        public bool StartRacePractice(){
            var r=GetRecord(MissionId.Act_RacePractice);
            if(r.state==MissionState.Locked)return false;
            SetState(MissionId.Act_RacePractice,MissionState.Active,1,0,DiscoverySource.Person);
            tracked=MissionId.Act_RacePractice;
            return true;
        }
        public void FinishRacePractice(float lapSeconds){
            var r=GetRecord(MissionId.Act_RacePractice);
            if(r.state!=MissionState.Active)return;
            if(lapSeconds>1f&&(bestLapSeconds<=0||lapSeconds<bestLapSeconds))bestLapSeconds=lapSeconds;
            r.completions++;
            PayOnce("practice:first",50);
            SetState(MissionId.Act_RacePractice,MissionState.Available,0,0);
            SelectNextTracked();
        }

        public string CompleteTeaHangout(){
            var r=GetRecord(MissionId.Act_TeaHangout);
            if(r.state==MissionState.Locked)return "";
            Receive(Benefit.Meal);
            AdvanceClock(1f);
            r.completions++;
            int clue=hangoutIndex++%3;
            SetState(MissionId.Act_TeaHangout,MissionState.Available,0,0);
            return clue switch {
                0=>"Overheard at Lakshmi's: Durga's Marina racers gather after 19:00 near Kamarajar Salai.",
                1=>"Overheard at Lakshmi's: Krishna Dispatch pays bonus tips when you keep a clean cab run.",
                _=>"Overheard at Lakshmi's: Locals say Vikram's couriers always swap parcels by Durga Motors."
            };
        }

        public bool StartNightDrive(float hour){
            var r=GetRecord(MissionId.Act_NightDrive);
            if(r.state==MissionState.Locked||!IsNight(hour))return false;
            SetState(MissionId.Act_NightDrive,MissionState.Active,0,0,DiscoverySource.Overheard);
            tracked=MissionId.Act_NightDrive;
            return true;
        }
        public bool AdvanceNightDrive(){
            var r=GetRecord(MissionId.Act_NightDrive);
            if(r.state!=MissionState.Active)return false;
            if(r.step<2){
                SetState(MissionId.Act_NightDrive,MissionState.Active,r.step+1,0);
                return false;
            }
            r.completions++;
            PayOnce("nightdrive:"+r.completions,60);
            SetState(MissionId.Act_NightDrive,MissionState.Available,0,0);
            SelectNextTracked();
            return true;
        }

        public void SuspendActiveTimedWork(){
            InterruptRun();
            SuspendM04();
            SuspendM05();
            if(StateOf(MissionId.Act_RacePractice)==MissionState.Active)
                SetState(MissionId.Act_RacePractice,MissionState.Available,0,0);
            if(StateOf(MissionId.Act_NightDrive)==MissionState.Active)
                SetState(MissionId.Act_NightDrive,MissionState.Available,0,0);
        }

        // --- Round 1 Perks, Fares & Dispatch Careers ---
        public void Receive(Benefit b)=>benefits|=1<<(int)b;
        public bool Buy(Benefit b){
            int price=b switch {Benefit.Meal=>20,Benefit.Fuel=>100,Benefit.Bills=>80,_=>0};
            if(Has(b)||cash<price)return false;
            if(!PayOnce("Benefit "+b,-price))return false;
            Receive(b);
            return true;
        }
        public int Fare(int price){
            int tip=(Has(Benefit.Shower)?10:0)+(Has(Benefit.Bills)?15:0);
            int total=price+tip+(referralBooked?50:0);
            referralBooked=false;
            fareSeq++;
            PayOnce("fare:"+fareSeq,total);
            OnFareCompleted?.Invoke("fare:"+fareSeq,total);
            OnM03FareDelivered();
            return total;
        }

        public LaneSite? TrackedLaneSite(){
            if(job!=Career.None)return Objective;
            var r=GetRecord(tracked);
            if(r.state is MissionState.Locked or MissionState.Completed)return Objective;
            if(tracked==MissionId.M05_WrongParcel&&r.step==3)return M05ContactSite;
            if(tracked==MissionId.Act_ParcelJob)return r.step==0?parcelPickup:parcelDrop;
            var def=MissionCatalog.Get(tracked);
            int idx=Math.Clamp(r.step,0,def.steps.Length-1);
            return def.steps[idx].site;
        }
        public bool TrackedIsAirport(){
            if(job!=Career.None)return false;
            var r=GetRecord(tracked);
            return tracked==MissionId.Side_AirportRequest&&r.state==MissionState.Active&&r.step==1;
        }

        public LaneSite? Objective=>job switch {
            Career.Business=>carrying?LaneSite.Mess:LaneSite.Grocery,
            Career.Racing=>carrying?LaneSite.Marina:LaneSite.Garage,
            Career.Underworld=>carrying?LaneSite.Fuel:LaneSite.Garage,
            _=>invitation switch {
                Invitation.Meet=>LaneSite.Flat, Invitation.Breakfast=>LaneSite.Tea, _=>(LaneSite?)null
            }
        };
        public bool Start(Career choice){
            if(!introduced||choice==Career.None||Finished(choice)||job!=Career.None)return false;
            job=choice;
            return true;
        }
        public void Cancel(){job=Career.None;carrying=false;}
        public void InterruptRun(){if(job==Career.Racing)carrying=false;}
        public bool PickUp(LaneSite site){
            if(job==Career.None||carrying||site!=Objective)return false;
            carrying=true;
            return true;
        }
        public bool Deliver(LaneSite site,bool validFinish=false){
            if(!carrying||site!=Objective||(job==Career.Racing&&!validFinish))return false;
            endings|=1<<(int)job;
            int payout=job switch {Career.Business=>160,Career.Racing=>200,_=>240};
            PayOnce("career:"+job,payout);
            Cancel();
            return true;
        }
    }
}
