using System;

namespace LivingCity {
    public enum Invitation { Ringing, Missed, Meet, Breakfast, Finished }
    public enum Career { None, Business, Racing, Underworld }
    public enum LaneSite { Flat, Neighbour, Tea, Grocery, Stand, Garage, Mess, Fuel, Marina }
    public enum Benefit { Meal, Sleep, Shower, Fuel, Bills }

    // Only durable choices live here. A conversation can be closed at any point
    // without committing it. Timed runs always resume at the garage.
    [Serializable]
    public sealed class ChennaiStory {
        public int version=1;
        public Invitation invitation;
        public bool english=true, introduced, carrying, atTea, useGT;
        public int cash=500, endings, benefits;
        public Career job;
        public bool Has(Benefit b)=>(benefits & (1<<(int)b))!=0;
        public bool Finished(Career c)=>(endings & (1<<(int)c))!=0;
        public bool HasKeys=>endings!=0;
        public bool CanCall=>invitation is Invitation.Ringing or Invitation.Missed;
        public bool Valid=>version==1 && cash>=0 && (endings & ~14)==0 && (benefits & ~31)==0
            && Enum.IsDefined(typeof(Invitation),invitation) && Enum.IsDefined(typeof(Career),job)
            && (!useGT||HasKeys) && (!atTea||invitation==Invitation.Finished)
            && (job==Career.None ? !carrying : introduced && !Finished(job));

        public void Miss(){if(CanCall)invitation=Invitation.Missed;}
        public void Answer(){if(CanCall)invitation=Invitation.Meet;}
        public void Meet(){
            if(invitation!=Invitation.Meet)return;
            invitation=Invitation.Breakfast;
            introduced=true;
        }
        public void Breakfast(){
            if(invitation!=Invitation.Breakfast)return;
            invitation=Invitation.Finished;
            atTea=true;
            Receive(Benefit.Meal);
        }
        public void Receive(Benefit b)=>benefits|=1<<(int)b;
        public bool Buy(Benefit b){
            int price=b switch {Benefit.Meal=>20,Benefit.Fuel=>100,Benefit.Bills=>80,_=>0};
            if(Has(b)||cash<price)return false;
            cash-=price;
            Receive(b);
            return true;
        }
        public int Fare(int price){
            int tip=(Has(Benefit.Shower)?10:0)+(Has(Benefit.Bills)?15:0);
            cash+=price+tip;
            return price+tip;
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
            cash+=job switch {Career.Business=>160,Career.Racing=>200,_=>240};
            Cancel();
            return true;
        }
    }
}
