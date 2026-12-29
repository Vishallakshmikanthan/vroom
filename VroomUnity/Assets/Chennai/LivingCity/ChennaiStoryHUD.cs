using LivingCity;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    static readonly Color saffron=new(1,.72f,.31f);
    string GoalText(){
        if(InTrial)return (passedFuel?"Marina finish":"Pass Surya Fuel")+"   /   "+CeilToInt(trialSeconds)+" s";
        if(story.job==Career.Racing)return AtGarage?"Y   Start trial in stopped car":"Drive to Durga Motors";
        if(story.job!=Career.None)return (story.carrying?"Deliver to ":"Collect at ")+Lane(story.Objective.Value).name;
        return story.invitation switch {
            Invitation.Ringing=>"Madhavan     P   Answer     O   Later",
            Invitation.Missed=>"Missed call    /    P   Call Madhavan",
            Invitation.Meet=>"Meet Madhavan outside your flat",
            Invitation.Breakfast=>"Join Madhavan at Lakshmi Tea Stall",
            _=>"Krishna Dispatch    /    P   Journal"
        };
    }
    void StoryHUD(float w,float h){
        if(story==null||map||hidden&&sheet==Sheet.None)return;
        if(saveFailed)Text(30,h*.54f,430,18,"Checkpoint failed. Check disk access.",saffron,true);
        if(sheet!=Sheet.None){DrawSheet(w,h);return;}
        if(tour||mode==Mode.Fly&&!room)return;
        float x=room?w-436:w*.5f-211;
        float height=story.invitation==Invitation.Ringing?117:88;
        Panel(new Rect(x,24,412,height),dark);
        Panel(new Rect(x,24,4,height),story.CanCall?saffron:mint);
        Text(x+18,31,382,13,(story.invitation==Invitation.Ringing?"INCOMING   /   BEST FRIEND":"ARJUN   /   Rs "+story.cash)
            +"    /    Tab   View    Home   Return",mint);
        Text(x+18,54,385,19,GoalText(),paper,true);
        Text(x+18,79,380,14,room?"P   Phone      /      U   English subtitles "+(story.english?"on":"off"):
            "P   Phone      /      N   Directions      /      U   Subtitles",paper);
        if(story.invitation==Invitation.Ringing){
            Text(x+18,103,370,14,"Keep exploring. You can call back anytime.",saffron);
            Panel(new Rect(x,24+height-3,412*Clamp01(ringTime/18),3),saffron);
        }
        if(AtFlat){
            Panel(new Rect(26,h-116,522,89),dark);
            Text(45,h-105,483,16,"MADHAVA LANE    /    TRIPLICANE     /     Rs "+story.cash,mint,true);
            Text(45,h-77,482,16,"1   Sleep until 8 AM       2   Shower       3   Pay bill Rs 80",paper);
            Text(45,h-53,490,13,"Optional perks     /     E   Step outside and explore Chennai",saffron);
        }
        if(room)return;
        LaneSite? objective=TrackedSite;
        if(objective.HasValue){
            var point=objective==LaneSite.Flat?Meeting:InTrial?Lane(objective.Value).Road:Lane(objective.Value).Pin;
            var v=cam.WorldToViewportPoint(point+U*2.25f);
            if(v.z>1.5f&&v.z<135&&v.x>.06f&&v.x<.94f&&v.y>.24f&&v.y<.79f){
                float px=v.x*w,py=(1-v.y)*h;
                Panel(new Rect(px-39,py-26,78,27),dark);
                GUI.Label(new Rect(px-39,py-26,78,27),Metres(Vector3.Distance(player,point)),
                    new GUIStyle(Style(15,saffron,true)){alignment=TextAnchor.MiddleCenter});
                Panel(new Rect(px-2,py,4,12),saffron);
            }
        }
    }
    void DrawSheet(float w,float h){
        float x=(w-760)*.5f,y=h-282;
        Panel(new Rect(0,0,w,h),new Color(0,.025f,.04f,.37f));
        Panel(new Rect(x,y,760,254),new Color(.025f,.077f,.093f,.99f));
        Panel(new Rect(x,y,760,4),saffron);
        x+=26;
        void Heading(string s)=>Text(x,y+16,706,23,s,mint,true);
        void Row(int i,string s,Color c)=>Text(x,y+62+37*i,709,17,s,c);
        void Footer(string s)=>Text(x,y+205,710,15,s,saffron,true);
        void Block(float offset,string s,Color c,int size){
            GUI.Label(new Rect(x,y+offset,706,64),s,new GUIStyle(Style(size,c)){wordWrap=true,alignment=TextAnchor.UpperLeft});
        }
        if(sheet==Sheet.Home){
            Heading("Return to Madhava Lane?");
            Row(0,"Free ride home with your car. Your invitation and deliveries stay open.",paper);
            Row(1,"This ends active fares, navigation and timed runs.",paper);
            Footer("Enter   Return home        /        Esc   Stay here");
        }else if(sheet==Sheet.Jobs){
            Heading("Krishna Dispatch     /     "+(story.HasKeys?"Office keys earned":"Choose a lead"));
            void Job(int i,Career c,string text){
                Row(i,(i+1)+"     "+text+(story.Finished(c)?"     /   Complete":story.job==c?"     /   Active":""),
                    story.Finished(c)?mint:paper);
            }
            Job(0,Career.Business,"Business   /   Help Lakshmi keep her stall   + Rs 160");
            Job(1,Career.Racing,"Racing   /   Durga's Marina time trial   + Rs 200");
            Job(2,Career.Underworld,"Underworld   /   Steal the ledger for Vikram   + Rs 240");
            Footer(story.job!=Career.None?"Delete   Drop current job        /        Esc   Back":
                "1 - 3   Take a job        /        Esc   Back        /        N   Route after accepting");
        }else if(sheet==Sheet.Journal){
            Heading("Arjun    /    Rs "+story.cash);
            Row(0,GoalText(),paper);
            Row(1,story.HasKeys?"Y   Switch cars at Durga Motors or enter your office at Krishna Dispatch.":
                "Complete a dispatch job to earn a GT and the keys to your own office.",paper);
            Row(2,story.invitation==Invitation.Breakfast?"Madhavan will wait for you at breakfast.":"Home   Free ride to your flat",mint);
            Footer("Esc   Back     /     M   Search places outside     /     N   Route to the next stop");
        }else{
            bool call=sheet==Sheet.Call;
            Heading(call?"Madhavan    /    Best friend":speaker);
            Block(61,call?"Dei Arjun, innum thoonguriya? Idli aari poidum da! Keezha vaa, naan veliya nikkaren.":line,paper,21);
            if(story.english)Block(132,call?"Arjun, still asleep? The idlis will get cold! Come downstairs. I'm waiting outside.":translation,mint,17);
            Footer((call?"Enter   Join for breakfast       /       Esc   Later":"Enter   Continue       /       Esc   Close")+"       /       U   English "+(story.english?"on":"off"));
        }
    }
}
