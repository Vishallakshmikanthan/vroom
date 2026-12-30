using System;
using System.Collections.Generic;

namespace LivingCity {
    [Serializable] public sealed class EntryLine {
        public string id;
        public int day,amount,balance;
    }
    public enum Upgrade { Jacket, Tune, Parking, Loft, Stall }
    public enum DistrictJob { Locked, Ready, Deliver, Donated, Sold }
    public enum Encounter { None, Airport, Breakdown, Race, Mylapore }
    public enum PatrolState { Clear, Investigating, Pursuit, Search }

    public sealed class Patrol {
        public PatrolState state;
        public float time,seenX,seenZ;
        public int reports;
        public bool Report(bool witness,bool officer,float x,float z){
            if(!witness&&!officer)return false;
            reports++;
            seenX=x;seenZ=z;
            state=officer?PatrolState.Pursuit:PatrolState.Investigating;
            time=20;
            return true;
        }
        public void Tick(float dt,bool visible,float x,float z){
            if(state==PatrolState.Clear)return;
            if(visible){
                state=PatrolState.Pursuit;seenX=x;seenZ=z;time=2.5f;
            }else if((time-=dt)<=0){
                if(state==PatrolState.Pursuit){state=PatrolState.Search;time=18;}
                else Clear();
            }
        }
        public void Clear(){state=PatrolState.Clear;time=0;reports=0;}
    }

    public sealed partial class ChennaiStory {
        public List<EntryLine> history=new();
        public int assets,arrests,repairs,localReports,helpedDay,lastRaceInvite,airportReminder;
        public float voiceLevel=1,musicLevel=.65f,effectsLevel=1;
        public bool captions=true,wearJacket,overheardFlowers;
        public int m04Day;
        public DistrictJob districtJob;
        public double nextEncounter;
        public List<string> missed=new(),calls=new(),offeredCalls=new();
        public double CityHours=>(day-1)*24d+clockHour;
        public double RadioSeconds=>CityHours*120%600;
        public int Neighbourhood=>trustMeenakshi+trustLakshmi+trustMadhavan-localReports;
        public int Reliability=>fareSeq+GetRecord(MissionId.Act_ParcelJob).completions;
        public void InitCity(){
            calls??=new();missed??=new();offeredCalls??=new();history??=new();
            if(version<4){history.Clear();voiceLevel=effectsLevel=1;musicLevel=.65f;captions=true;}
            if(history.Count==0)history.Add(new EntryLine{id=version<4?"Carried balance":"Opening balance",day=day,amount=cash,balance=cash});
            if(chapterPayoffDelivered&&districtJob==DistrictJob.Locked)districtJob=DistrictJob.Ready;
        }
        public bool LedgerValid(){
            int balance=0;
            foreach(var row in history){
                if(row==null||string.IsNullOrEmpty(row.id)||row.balance!=(balance+=row.amount)||balance<0)return false;
            }
            return history.Count>0&&cash==balance;
        }

        public static readonly int[] Prices={60,240,180,450,350};
        public bool Owns(Upgrade item)=>(assets&(1<<(int)item))!=0;
        public bool Purchase(Upgrade item){
            if(!Enum.IsDefined(typeof(Upgrade),item)||Owns(item))return false;
            if(item==Upgrade.Stall&&StateOf(MissionId.M02_TeaKadaiTalks)!=MissionState.Completed)return false;
            if(!PayOnce("Buy "+item,-Prices[(int)item]))return false;
            assets|=1<<(int)item;
            if(item==Upgrade.Jacket)wearJacket=true;
            return true;
        }
        public int SettleFine(int reports){
            int paid=Math.Min(cash,50*Math.Max(1,reports));
            PayOnce("Fine "+(++arrests),-paid);
            return paid;
        }
        public bool FixCar(){
            if(!PayOnce("Repair "+(repairs+1),-40))return false;
            repairs++;return true;
        }
        public bool HelpDriver(){
            if(day==helpedDay||!PayOnce("Roadside "+day,90))return false;
            helpedDay=day;trustLakshmi++;return true;
        }
        public bool FinishDistrict(DistrictContent content,bool donate){
            if(districtJob!=DistrictJob.Deliver||!content.Valid||!PayOnce(content.jobId,donate?0:content.price))return false;
            districtJob=donate?DistrictJob.Donated:DistrictJob.Sold;
            if(donate)trustMeenakshi+=content.goodwill;
            AddMessage(content.jobId,content.resident,donate?"Pookkal ellam pakkathu veettukku pochu.":"Order correct-aa pochu!",
                donate?$"The neighbours got the {content.goods}. You have friends in {content.area} now.":$"The hotel paid Rs {content.price}. You have a new business contact.");
            return true;
        }

        public void OfferCall(string id){
            if(offeredCalls.Contains(id))return;
            offeredCalls.Add(id);calls.Add(id);
        }
        public void RefreshCalls(){
            void Lead(MissionId id,string name){
                if(StateOf(id)==MissionState.Available)OfferCall(name);
                else {calls.Remove(name);missed.Remove(name);}
            }
            Lead(MissionId.M02_TeaKadaiTalks,"Lakshmi");
            Lead(MissionId.M03_PetrolKaasu,"Krishna");
            Lead(MissionId.M04_MarinaMidnight,"Durga");
            Lead(MissionId.M05_WrongParcel,"Vikram");
            if(chapterPayoffDelivered){
                OfferCall("Madhavan");
                if(districtJob==DistrictJob.Locked)districtJob=DistrictJob.Ready;
            }
        }
        public void ResolveCall(string id,bool answer){
            calls.Remove(id);
            if(answer)missed.Remove(id);
            else if(!missed.Contains(id))missed.Add(id);
        }
        public bool FreshBulletin(string id){
            if(!radioOn||heardBulletins.Contains(id)||id!=ActiveRadioBulletinId())return false;
            if(id.StartsWith("rj_m05"))return day==m05Day+1;
            if(id.StartsWith("rj_m04"))return day<=m04Day+1;
            return id=="rj_triplicane_tea"&&day<=m02Day+1;
        }
        public Encounter PickEncounter(bool busy,bool wet,bool lane,bool garage,bool mylapore){
            if(busy||CityHours<nextEncounter)return Encounter.None;
            if(mylapore&&districtJob==DistrictJob.Ready)return Encounter.Mylapore;
            if(lane&&StateOf(MissionId.Side_AirportRequest)==MissionState.Available&&airportReminder!=day)return Encounter.Airport;
            if(garage&&wet&&helpedDay!=day)return Encounter.Breakdown;
            if(garage&&IsNight(clockHour)&&respectDurga>0&&lastRaceInvite!=day)return Encounter.Race;
            return Encounter.None;
        }
    }
}
