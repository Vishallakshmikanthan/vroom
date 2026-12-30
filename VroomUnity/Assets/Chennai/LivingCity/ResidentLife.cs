using System;
using System.Collections.Generic;

namespace LivingCity {
    // Explicit values are save IDs. The street crowd never acquires one.
    public enum ResidentId { Madhavan=0, Lakshmi=1, Meenakshi=2, Durga=3, Krishna=4 }
    public enum InvitationKind { None, Walk, Tea, Airport, Rematch, Referral, Dispatch }

    [Serializable]
    public sealed class ResidentMemory {
        public ResidentId id;
        public int lastDay;
        public string pending;
        public List<string> heard=new();
        public List<string> recent=new();

        public void FinishLine(){
            if(string.IsNullOrEmpty(pending))return;
            if(ResidentLines.IsReaction(pending)&&!heard.Contains(pending))heard.Add(pending);
            pending="";
        }
    }

    public sealed partial class ChennaiStory {
        public List<ResidentMemory> residents=new();
        public bool referralBooked,referralUsed;

        void EnsureResidents(){
            residents??=new();
            residents.RemoveAll(r=>r==null||!Enum.IsDefined(typeof(ResidentId),r.id));
            foreach(var id in ResidentLines.Cast){
                var r=Memory(id);
                if(r==null){r=new ResidentMemory{id=id};residents.Add(r);}
                r.heard??=new();
                r.recent??=new();
                if(!ResidentLines.BelongsTo(id,r.pending))r.pending="";
                residents.RemoveAll(other=>other.id==id&&other!=r);
            }
        }
        public ResidentMemory Memory(ResidentId id){
            foreach(var r in residents)if(r.id==id)return r;
            return null;
        }

        // Existing chapter counters stay authoritative, including on v1/v2 saves.
        public int Trust(ResidentId id)=>id switch {
            ResidentId.Madhavan=>trustMadhavan, ResidentId.Lakshmi=>trustLakshmi,
            ResidentId.Meenakshi=>trustMeenakshi, ResidentId.Durga=>respectDurga,
            ResidentId.Krishna=>fareSeq, _=>0
        };
        public bool DistantFriend=>StateOf(MissionId.M05_WrongParcel)==MissionState.Completed&&m05Branch==M05Branch.ProtectedClient;
        public string Relationship(ResidentId id)=>id switch {
            ResidentId.Madhavan=>DistantFriend?"Estranged":"Best friend",
            ResidentId.Durga=>m04Outcome==M04Outcome.None?"Mechanic":"Friendly rival",
            ResidentId.Krishna=>fareSeq>=3?"Trusted driver":"Dispatcher",
            ResidentId.Lakshmi=>trustLakshmi>=2?"Family friend":"Tea stall owner",
            _=>trustMeenakshi>0?"Close neighbour":"Next door"
        };

        public LaneSite? Routine(ResidentId id){
            float h=clockHour;
            switch(id){
                case ResidentId.Madhavan:
                    if(invitation==Invitation.Meet)return LaneSite.Flat;
                    if(invitation==Invitation.Breakfast||
                       (StateOf(MissionId.M05_WrongParcel)==MissionState.Active&&StepOf(MissionId.M05_WrongParcel)==3&&m05Branch==M05Branch.WarnedFriend))
                        return LaneSite.Tea;
                    if(h>=6&&h<12)return LaneSite.Flat;
                    return h>=12&&h<19?LaneSite.Garage:null;
                case ResidentId.Lakshmi:
                    if(invitation==Invitation.Breakfast||StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Active)return LaneSite.Tea;
                    return (h>=6&&h<11)||(h>=16&&h<22)?LaneSite.Tea:null;
                case ResidentId.Meenakshi:
                    if(StateOf(MissionId.Side_AirportRequest)==MissionState.Active)return null;
                    return h>=7&&h<12?LaneSite.Grocery:LaneSite.Neighbour;
                case ResidentId.Durga:
                    if(h>=6&&h<19)return LaneSite.Garage;
                    // A night belongs to the day it started, including just after midnight.
                    if(IsNight(h)&&((day-(h<5?1:0))%2==1))return LaneSite.Marina;
                    return null;
                case ResidentId.Krishna:
                    return h>=6&&h<19?LaneSite.Stand:LaneSite.Mess;
                default:return null;
            }
        }

        string Reaction(ResidentMemory r){
            string New(string key)=>r.heard.Contains(key)?null:key;
            switch(r.id){
                case ResidentId.Madhavan when StateOf(MissionId.M05_WrongParcel)==MissionState.Completed:
                    return New(DistantFriend?"quiet":"warn");
                case ResidentId.Lakshmi when day>m02Day&&m02Choice!=M02Choice.None:
                    return New(m02Choice==M02Choice.Cash?"cash":"credit");
                case ResidentId.Meenakshi:
                    if(airportOutcome!=AirportOutcome.None){
                        var ride=New(airportOutcome==AirportOutcome.Completed?"flight":"auto");
                        if(ride!=null)return ride;
                    }
                    if(m02Choice==M02Choice.NeighbourTab&&day>m02Day)return New("tab");
                    break;
                case ResidentId.Durga when m04Outcome!=M04Outcome.None:
                    return New(m04Outcome==M04Outcome.Won?"won":"lost");
                case ResidentId.Krishna when fareSeq>=3:return New("reliable");
            }
            return null;
        }

        public string Talk(ResidentId id,bool chat=false){
            var r=Memory(id);
            r.lastDay=day;
            if(id==ResidentId.Meenakshi)introduced=true;
            if(chat)r.FinishLine();
            // A new story beat takes precedence over interrupted small talk.
            var reaction=Reaction(r);
            if(reaction!=null)return r.pending=reaction;
            if(!string.IsNullOrEmpty(r.pending))return r.pending;
            var pool=ResidentLines.Pool(id,chat,id==ResidentId.Madhavan&&DistantFriend);
            foreach(var key in pool){
                if(r.recent.Contains(key))continue;
                r.recent.Add(key);
                return r.pending=key;
            }
            foreach(var key in pool)r.recent.Remove(key);
            r.recent.Add(pool[0]);
            return r.pending=pool[0];
        }

        public InvitationKind Offer(ResidentId id)=>id switch {
            ResidentId.Madhavan when invitation==Invitation.Finished&&!DistantFriend&&
                StateOf(MissionId.M05_WrongParcel)!=MissionState.Active=>InvitationKind.Walk,
            ResidentId.Lakshmi when StateOf(MissionId.Act_TeaHangout)==MissionState.Available=>InvitationKind.Tea,
            ResidentId.Meenakshi when airportOutcome==AirportOutcome.None&&
                StateOf(MissionId.Side_AirportRequest) is MissionState.Available or MissionState.Offered=>InvitationKind.Airport,
            ResidentId.Durga when StateOf(MissionId.Act_RacePractice)==MissionState.Available=>InvitationKind.Rematch,
            ResidentId.Krishna when fareSeq>=3&&!referralUsed=>InvitationKind.Referral,
            ResidentId.Krishna when introduced=>InvitationKind.Dispatch,
            _=>InvitationKind.None
        };
        public bool BookReferral(){
            if(Offer(ResidentId.Krishna)!=InvitationKind.Referral)return false;
            referralUsed=referralBooked=true;
            return true;
        }
    }
}
