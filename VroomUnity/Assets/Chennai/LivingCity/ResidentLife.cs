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
}
