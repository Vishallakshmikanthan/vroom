using System;
using System.Collections.Generic;

namespace LivingCity {
    public enum MissionId {
        M01_Breakfast,
        M02_TeaKadaiTalks,
        M03_PetrolKaasu,
        M04_MarinaMidnight,
        M05_WrongParcel,
        Side_AirportRequest,
        Act_ParcelJob,
        Act_GroceryRun,
        Act_RacePractice,
        Act_TeaHangout,
        Act_NightDrive
    }

    public enum MissionState {
        Locked,
        Available,
        Offered,
        Active,
        Suspended,
        Completed,
        Failed
    }

    public enum M02Choice { None, Cash, NeighbourTab }
    public enum M03Choice { None, FuelBonus, KeepCash }
    public enum M04Outcome { None, Won, Lost }
    public enum M05Branch { None, WarnedFriend, ProtectedClient }
    public enum AirportOutcome { None, Completed, DeclinedOrMissed }
    public enum DiscoverySource { None, Person, Call, Message, Overheard, MapMarker, Encounter }

    [Serializable]
    public sealed class MissionRecord {
        public MissionId id;
        public MissionState state;
        public int step;
        public int checkpointStep;
        public DiscoverySource discoveredBy;
        public int completions;
    }

    [Serializable]
    public sealed class PhoneMessage {
        public string id;
        public string sender;
        public string tamil;
        public string english;
        public int day;
        public bool unread;
    }

    public sealed class StepDef {
        public readonly string id;
        public readonly string objective;
        public readonly LaneSite? site;
        public readonly bool atAirport;
        public readonly string trigger;
        public readonly int checkpointStep;
        public readonly string recovery;

        public StepDef(string id,string objective,LaneSite? site,string trigger,int checkpointStep,string recovery,bool atAirport=false){
            this.id=id;this.objective=objective;this.site=site;this.trigger=trigger;
            this.checkpointStep=checkpointStep;this.recovery=recovery;this.atAirport=atAirport;
        }
    }

    public sealed class MissionDef {
        public readonly MissionId id;
        public readonly string code;
        public readonly string title;
        public readonly bool isStory;
        public readonly bool repeatable;
        public readonly DiscoverySource defaultSource;
        public readonly string leadHint;
        public readonly int baseReward;
        public readonly StepDef[] steps;
        public readonly MissionId[] unlocks;

        public MissionDef(MissionId id,string code,string title,bool isStory,bool repeatable,
            DiscoverySource defaultSource,string leadHint,int baseReward,StepDef[] steps,MissionId[] unlocks){
            this.id=id;this.code=code;this.title=title;this.isStory=isStory;this.repeatable=repeatable;
            this.defaultSource=defaultSource;this.leadHint=leadHint;this.baseReward=baseReward;
            this.steps=steps;this.unlocks=unlocks;
        }
    }

    // Declarative Chapter 1 mission and activity catalog. Independent of Unity scene names.
    public static class MissionCatalog {
        static readonly MissionDef[] all={
            new(MissionId.M01_Breakfast,"M01","Machan, Enga Irukka?",true,false,DiscoverySource.Call,
                "Answer Madhavan's call or call back with P.",0,
                new[]{
                    new StepDef("m01_call","Answer Madhavan (P) or call back",LaneSite.Flat,"Phone call",0,"Missed call stays callable via P."),
                    new StepDef("m01_meet","Meet Madhavan downstairs outside your flat",LaneSite.Flat,"Talk at flat lane",1,"Madhavan waits downstairs until met."),
                    new StepDef("m01_breakfast","Reach Lakshmi Tea Stall for breakfast",LaneSite.Tea,"Arrive at Tea Stall",2,"Walk or drive; Madhavan waits at the stall.")
                },
                new[]{MissionId.M02_TeaKadaiTalks,MissionId.Side_AirportRequest,MissionId.Act_TeaHangout}),

            new(MissionId.M02_TeaKadaiTalks,"M02","Tea Kadai Talks",true,false,DiscoverySource.Person,
                "Visit Lakshmi at Lakshmi Tea Stall about a grocery favour.",150,
                new[]{
                    new StepDef("m02_talk","Meet Lakshmi at Lakshmi Tea Stall",LaneSite.Tea,"Talk at Tea Stall",0,"Lakshmi is at the stall every day."),
                    new StepDef("m02_collect","Collect Lakshmi's order at Ganesha Groceries",LaneSite.Grocery,"Collect at Grocery",1,"If closed at night (22:00-06:00), order is reserved for 06:00 reopening."),
                    new StepDef("m02_deliver","Deliver the groceries to Lakshmi Tea Stall",LaneSite.Tea,"Deliver & choose reward",2,"Choose Rs 150 cash or credit Meenakshi's tab.")
                },
                new[]{MissionId.M03_PetrolKaasu,MissionId.Act_GroceryRun,MissionId.Act_ParcelJob}),

            new(MissionId.M03_PetrolKaasu,"M03","Petrol Kaasu",true,false,DiscoverySource.Message,
                "Talk to Krishna at Krishna Dispatch to take a paid cab fare.",80,
                new[]{
                    new StepDef("m03_accept","Speak with Krishna at Krishna Dispatch",LaneSite.Stand,"Talk at Dispatch",0,"Accept the Triplicane cab fare lead."),
                    new StepDef("m03_pickup","Drive and pick up a passenger (G)",LaneSite.Stand,"Pick up passenger",1,"A cancelled fare can always be rebooked with G."),
                    new StepDef("m03_dropoff","Drop the passenger at their destination",null,"Complete cab fare",1,"Cancelling with X returns to passenger pickup."),
                    new StepDef("m03_fuel","Visit Surya Fuel after the fare",LaneSite.Fuel,"Interact at Surya Fuel",3,"Choose fuel bonus (Rs 100) or keep your earnings.")
                },
                new[]{MissionId.M04_MarinaMidnight,MissionId.Act_NightDrive}),

            new(MissionId.M04_MarinaMidnight,"M04","Marina Midnight",true,false,DiscoverySource.Message,
                "Meet Durga at Durga Motors after dark (19:00-05:00) for the Marina loop.",250,
                new[]{
                    new StepDef("m04_meet","Meet Durga at Durga Motors after dark",LaneSite.Garage,"Talk after 19:00 or skip time",0,"If early, Durga offers a time skip to 20:00."),
                    new StepDef("m04_line","Drive to Marina start line (Y to start)",LaneSite.Marina,"Start night race",1,"If dawn breaks, skip to next night at Durga Motors."),
                    new StepDef("m04_race","Race the 4-gate Marina Midnight loop",LaneSite.Marina,"Cross all 4 gates",1,"Win earns respect; loss opens practice and still advances.")
                },
                new[]{MissionId.M05_WrongParcel,MissionId.Act_RacePractice}),

            new(MissionId.M05_WrongParcel,"M05","Wrong Parcel",true,false,DiscoverySource.Message,
                "Meet Vikram at Krishna Dispatch for an urgent courier run.",220,
                new[]{
                    new StepDef("m05_take","Accept Vikram's courier job at Krishna Dispatch",LaneSite.Stand,"Talk at Dispatch",0,"Urgent parcel waiting at Durga Motors."),
                    new StepDef("m05_inspect","Collect the parcel at Durga Motors",LaneSite.Garage,"Inspect & decide branch",1,"Warn Madhavan or protect Vikram's confidence."),
                    new StepDef("m05_evade","Evade the pursuing fixer vehicle!",LaneSite.Marina,"Escape pursuer in car",2,"After a wreck or arrest box-in, retry from decision checkpoint."),
                    new StepDef("m05_contact","Meet your contact to close the job",LaneSite.Tea,"Meet branch contact",3,"Contact location matches your M05 decision.")
                },
                Array.Empty<MissionId>()),

            new(MissionId.Side_AirportRequest,"S01","Meenakshi's Airport Drop",false,false,DiscoverySource.Person,
                "Knock on Meenakshi's door during daytime — she needs a ride to the airport.",300,
                new[]{
                    new StepDef("s01_talk","Check in at Meenakshi's door",LaneSite.Neighbour,"Talk to Meenakshi",0,"If declined or missed, she catches another ride safely."),
                    new StepDef("s01_drive","Drive Meenakshi to Chennai International Airport",null,"Arrive at Airport in car",1,"Cancel safely anytime; never blocks Chapter 1.",atAirport:true)
                },
                Array.Empty<MissionId>()),

            new(MissionId.Act_ParcelJob,"JOB","Courier Parcel Run",false,true,DiscoverySource.MapMarker,
                "Repeatable neighbourhood parcel deliveries from Krishna Dispatch.",110,
                new[]{
                    new StepDef("job_p_pick","Collect parcel from pickup shop",LaneSite.Grocery,"Pick up parcel",0,"Cancel from Journal anytime."),
                    new StepDef("job_p_drop","Deliver parcel to dropoff site",LaneSite.Mess,"Deliver parcel",1,"Pays once per job instance via shared wallet.")
                },
                Array.Empty<MissionId>()),

            new(MissionId.Act_GroceryRun,"JOB","Neighbourhood Grocery Favour",false,true,DiscoverySource.Person,
                "Help Ganesha Groceries deliver fresh stock around Triplicane.",70,
                new[]{
                    new StepDef("job_g_pick","Pick up supply crate at Ganesha Groceries",LaneSite.Grocery,"Collect crate",0,"Open 06:00-22:00."),
                    new StepDef("job_g_drop","Deliver crate to Annapurna Mess",LaneSite.Mess,"Deliver crate",1,"Pays once per run via shared wallet.")
                },
                Array.Empty<MissionId>()),

            new(MissionId.Act_RacePractice,"REC","Marina Race Practice",false,true,DiscoverySource.Person,
                "Run the marked Marina loop at Durga Motors to sharpen your lap time.",50,
                new[]{
                    new StepDef("rec_r_line","Drive to Marina start line (Y to start)",LaneSite.Marina,"Start practice lap",0,"Available anytime after M04."),
                    new StepDef("rec_r_lap","Complete the 4-gate Marina practice loop",LaneSite.Marina,"Cross finish gate",0,"Tracks personal best without changing M04 story outcome.")
                },
                Array.Empty<MissionId>()),

            new(MissionId.Act_TeaHangout,"REC","Tea Stall Hangout",false,true,DiscoverySource.Overheard,
                "Grab tea at Lakshmi Tea Stall to hear neighbourhood clues and unwind.",0,
                new[]{
                    new StepDef("rec_t_hang","Hang out at Lakshmi Tea Stall (Y)",LaneSite.Tea,"Hang out at Tea Stall",0,"Reveals leads and grants meal perk.")
                },
                Array.Empty<MissionId>()),

            new(MissionId.Act_NightDrive,"REC","Marina Nighttime Drive",false,true,DiscoverySource.Overheard,
                "Cruise Kamarajar Salai after dark from Marina past Triumph of Labour to Gandhi Statue.",60,
                new[]{
                    new StepDef("rec_n_start","Drive onto Marina Beach after 19:00",LaneSite.Marina,"Cruise north at night",0,"Scenic drive available after 19:00."),
                    new StepDef("rec_n_north","Pass Triumph of Labour along Kamarajar Salai",null,"Pass north Marina",0,"Keep driving south to Gandhi Statue."),
                    new StepDef("rec_n_south","Finish the night cruise at Gandhi Statue",null,"Reach Gandhi Statue",0,"Un-timed scenic night drive.")
                },
                Array.Empty<MissionId>())
        };

        static readonly Dictionary<MissionId,MissionDef> byId=BuildMap();
        static Dictionary<MissionId,MissionDef> BuildMap(){
            var map=new Dictionary<MissionId,MissionDef>();
            foreach(var m in all)map[m.id]=m;
            return map;
        }

        public static IReadOnlyList<MissionDef> All=>all;
        public static MissionDef Get(MissionId id)=>byId[id];

        // Validates links, duplicate IDs, missing steps/destinations, checkpoint bounds, and story reachability.
        public static bool Validate(out List<string> errors){
            errors=new List<string>();
            var seenMissions=new HashSet<MissionId>();
            var seenSteps=new HashSet<string>();
            foreach(var m in all){
                if(!seenMissions.Add(m.id))errors.Add("Duplicate mission ID: "+m.id);
                if(string.IsNullOrWhiteSpace(m.code)||string.IsNullOrWhiteSpace(m.title))
                    errors.Add("Missing code/title on "+m.id);
                if(m.steps==null||m.steps.Length==0){
                    errors.Add("Mission has no steps: "+m.id);continue;
                }
                for(int i=0;i<m.steps.Length;i++){
                    var s=m.steps[i];
                    if(string.IsNullOrWhiteSpace(s.id)||!seenSteps.Add(s.id))
                        errors.Add("Duplicate/empty step ID in "+m.id+": "+s.id);
                    if(string.IsNullOrWhiteSpace(s.objective))
                        errors.Add("Empty objective on "+s.id);
                    if(s.checkpointStep<0||s.checkpointStep>i)
                        errors.Add("Invalid checkpointStep on "+s.id);
                }
                foreach(var u in m.unlocks)
                    if(!byId.ContainsKey(u))errors.Add("Broken unlock link "+m.id+" -> "+u);
            }
            // Verify full Chapter 1 reachability from M01.
            var reached=new HashSet<MissionId>();
            var queue=new Queue<MissionId>();
            queue.Enqueue(MissionId.M01_Breakfast);
            reached.Add(MissionId.M01_Breakfast);
            while(queue.Count>0){
                var cur=queue.Dequeue();
                foreach(var next in byId[cur].unlocks)
                    if(reached.Add(next))queue.Enqueue(next);
            }
            foreach(var m in all)
                if(m.isStory&&!reached.Contains(m.id))errors.Add("Unreachable story mission: "+m.id);
            return errors.Count==0;
        }
    }
}
