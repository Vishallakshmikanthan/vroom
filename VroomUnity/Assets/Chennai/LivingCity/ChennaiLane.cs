using LivingCity;
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    ChennaiStory story;
    string storyFile;
    int laneStart;
    Transform starter,gt;
    Drive.Walker friend;
    Vector3 friendPos;
    static readonly Vector3 Meeting=V(8055.6f,6754.7f);
    static readonly Vector3 TeaSeat=V(8050.35f,6677.95f);

    void BreakfastCounter(){
        void RoundItem(float x,float z,float bottom,float radius,float topRadius,float height,Color32 colour){
            var centre=V(x,z,bottom);var top=centre+U*height;
            for(int i=0;i<16;i++){
                var a=Forward(i*22.5f);var b=Forward((i+1)*22.5f);
                Quad(centre+a*radius,centre+b*radius,top+b*topRadius,top+a*topRadius,colour);
                int index=pos.Count;
                Vertex(top,colour);Vertex(top+a*topRadius,colour);Vertex(top+b*topRadius,colour);
                Tri(index,index+1,index+2);
            }
        }
        var steel=C(0xbac6c9,11);
        RoundItem(-2.58f,-.76f,1.12f,.2f,.2f,.55f,steel);
        RoundItem(-2.58f,-.76f,1.67f,.22f,.1f,.06f,iron);
        RoundItem(-2.58f,-.76f,1.73f,.045f,.045f,.04f,C(0x824c2b,15));
        for(int j=0;j<2;j++){
            float x=-1.85f+j*.83f;
            Box(V(x,-.87f,1.12f),E*.29f,N*.17f,.012f,C(0x548f37));
            for(int k=-1;k<=1;k++){
                float mid=x+.17f*k;
                RoundItem(mid,-.9f,1.132f,.083f,.076f,.033f,C(0xfff2cf));
                RoundItem(mid,-.9f,1.165f,.076f,.04f,.026f,C(0xfff9e4));
            }
            RoundItem(x-.12f,-.76f,1.132f,.053f,.06f,.061f,steel);
            RoundItem(x-.12f,-.76f,1.193f,.052f,.052f,.002f,C(0xe68d3f));
            RoundItem(x+.2f,-.58f,1.12f,.044f,.059f,.16f,steel);
            RoundItem(x+.2f,-.58f,1.28f,.05f,.05f,.002f,C(0xc77e43));
        }
    }

    // Surveyed entrance and motor graph node pairs in Chennai world metres.
    // Append before the map's movable pin to preserve every existing guide ID.
    void RegisterLane(){
        laneStart=spots.Length;
        Array.Resize(ref spots,laneStart+Enum.GetValues(typeof(LaneSite)).Length);
        void Add(LaneSite site,string name,string group,float x,float z,float sx,float sz,float angle){
            spots[Id(site)]=new Place{name=name,group=group,area=site==LaneSite.Marina?"Marina":"Triplicane",
                street=site<=LaneSite.Grocery?"Madhava Lane":"Marina route",model="",source="living-"+site,
                x=x,z=z,sx=sx,sz=sz,angle=angle};
        }
        Add(LaneSite.Flat,"Arjun's rented flat","Home",8053.269f,6756.862f,8063.107f,6757.743f,178.76f);
        Add(LaneSite.Neighbour,"Meenakshi's door","Neighbour",8052.919f,6765.683f,8063.107f,6757.743f,178.76f);
        Add(LaneSite.Tea,"Lakshmi Tea Stall","Breakfast",8048.666f,6678.833f,8059.76f,6680.675f,-176.03f);
        Add(LaneSite.Grocery,"Ganesha Groceries","Grocery shop",8048.92f,6682.499f,8059.76f,6680.675f,-176.03f);
        Add(LaneSite.Stand,"Krishna Dispatch","Job pickup",8035.664f,6504.092f,8043.971f,6496.981f,96);
        Add(LaneSite.Garage,"Durga Motors","Mechanic",8269.539f,6468.222f,8265.447f,6479.933f,103.43f);
        Add(LaneSite.Mess,"Annapurna Mess","Restaurant",8316.608f,6467.359f,8307.894f,6463.23f,116.66f);
        Add(LaneSite.Fuel,"Surya Fuel","Fuel stop",8631.517f,6411.195f,8637.252f,6399.65f,99.5f);
        Add(LaneSite.Marina,"Marina finish","Time trial",8891.34f,6026.95f,8891.34f,6026.95f,-172.25f);
    }
    int Id(LaneSite site)=>laneStart+(int)site;
    Place Lane(LaneSite site)=>spots[Id(site)];
    Entry LaneDoor(LaneSite site){
        var p=Lane(site);
        var use=site switch {
            LaneSite.Flat or LaneSite.Neighbour=>Space.Home,LaneSite.Mess=>Space.Dining,
            LaneSite.Stand or LaneSite.Garage or LaneSite.Fuel=>Space.Office,_=>Space.Shop
        };
        return new Entry(p.Pin,p.name,use,site==LaneSite.Tea?1:site==LaneSite.Grocery?2:0,p);
    }
    bool IsLaneDoor(Vector3 point){
        for(LaneSite site=LaneSite.Flat;site<LaneSite.Marina;site++)
            if((point-Lane(site).Pin).sqrMagnitude<.01f)return true;
        return false;
    }
    LaneSite? NearSite(){
        if(story==null||mode!=Mode.Walk||room)return null;
        LaneSite? result=null;
        float distance=3.2f*3.2f;
        for(LaneSite site=LaneSite.Flat;site<LaneSite.Marina;site++){
            var p=Lane(site).Pin;
            float d=(player-p).sqrMagnitude;
            if(d>=distance||Physics.Linecast(player+U,p+U))continue;
            distance=d;result=site;
        }
        return result;
    }
    void BeginStory(string path){
        storyFile=path;
        story=LoadStory(path)??LoadStory(path+".bak")??new ChennaiStory();
        story.EnsureInitialized();
        story.OnM03FareCancelled();
        story.SuspendActiveTimedWork();
        gt=car;
        starter=Instantiate(sedan);
        starter.name="Sedan";
        owned.Remove(gt);
        friend=new Drive.Walker(Instantiate(walker),"dc7221",.98f);
        friend.root.name="Madhavan";
        friend.root.gameObject.SetActive(false);
        SetupChapterWorld();
        SetupSound();SetupCity();
        SyncClockFromStory();
        GoHome(story.atTea);
        InstallLaneSigns();
    }
    void InstallLaneSigns(){
        for(LaneSite site=LaneSite.Flat;site<LaneSite.Marina;site++){
            var place=Lane(site);
            var outward=(place.Road-place.Pin).normalized;
            var pos=place.Pin+U*2.62f;
            if(Physics.Raycast(place.Pin+U,-outward,out var wall,2.5f)){
                outward=wall.normal;
                pos=wall.point+outward*.55f+U*1.62f;
            }
            bool awning=site is LaneSite.Tea or LaneSite.Grocery;
            if(awning)pos+=U*.082f+outward*.24f;
            var sign=Board(transform,pos,Quaternion.LookRotation(-outward).eulerAngles.y,
                site<=LaneSite.Neighbour?2.26f:awning?2.88f:3.16f,awning?.28f:.46f,saffron);
            sign.text=site==LaneSite.Flat?"12   /   Madhava Lane":place.name;
        }
    }
    static ChennaiStory LoadStory(string path){
        if(!File.Exists(path))return null;
        try{
            var state=JsonUtility.FromJson<ChennaiStory>(File.ReadAllText(path));
            if(state==null)return null;
            state.EnsureInitialized();
            return state.Valid?state:null;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException){
            Debug.LogWarning("Chennai checkpoint unreadable. "+e.Message);return null;
        }
    }
    bool saveFailed;
    void OnApplicationQuit(){
        if(!review)SaveStory();
    }
    void SaveStory(){
        // Practice mode replays are strictly isolated and never mutate the main save file.
        if(practiceMode||string.IsNullOrEmpty(storyFile)||story==null)return;
        if(!story.LedgerValid()){saveFailed=true;return;}
        try{
            string temp=storyFile+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(story,true));
            if(File.Exists(storyFile))File.Replace(temp,storyFile,LoadStory(storyFile)!=null?storyFile+".bak":null);
            else File.Move(temp,storyFile);
            saveFailed=false;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            saveFailed=true;Debug.LogWarning("Cannot save Chennai. "+e.Message);
        }
    }
    void UsePersonalCar(){
        RestoreBody();
        var next=story.useGT?gt:starter;
        if(car!=next){
            if(car==gt||car==starter)car.gameObject.SetActive(false);
            else{
                LeaveLights(car);
                foreach(var part in car.GetComponentsInChildren<Transform>())part.gameObject.layer=0;
                parked.Add(car);
            }
            parked.Remove(next);car=next;
        }
        var other=story.useGT?starter:gt;
        parked.Remove(other);owned.Remove(other);other.gameObject.SetActive(false);
        owned.Add(car);car.gameObject.SetActive(true);
        foreach(var part in car.GetComponentsInChildren<Transform>())part.gameObject.layer=2;
    }
    void GoHome(bool resumeTea=false){
        SuspendActiveMissionWork();
        if(room)CloseInterior();
        UsePersonalCar();
        var site=resumeTea?LaneSite.Tea:LaneSite.Flat;
        Arrive(Id(site),true);
        mode=Mode.Walk;
        player=Lane(site).Pin+E*1.1f;
        yaw=walkYaw=resumeTea?-90:155;pitch=6;pace=0;
        helpTime=0;SetCursor();CameraPose();
        if(!resumeTea)OpenInterior(LaneDoor(LaneSite.Flat));
        UpdateFriend(0);
        UpdateNamedResidents(0);
    }
    void UpdateFriend(float dt){
        if(story==null)return;
        bool before=story.invitation==Invitation.Meet;
        bool coming=story.invitation==Invitation.Breakfast;
        bool m05Contact=story.StateOf(MissionId.M05_WrongParcel)==MissionState.Active&&story.StepOf(MissionId.M05_WrongParcel)==3&&story.m05Branch==M05Branch.WarnedFriend;
        if(InCutscene||sheet==Sheet.Conversation)return;
        if(room||tour||mode!=Mode.Walk||(player-friendPos).sqrMagnitude>18*18||
            story.Offer(ResidentId.Madhavan)!=InvitationKind.Walk)walkingTogether=false;
        if(!before&&!coming&&!m05Contact&&!walkingTogether){
            PlaceResident(ResidentId.Madhavan,story.Routine(ResidentId.Madhavan),dt);
            return;
        }
        placedAt[(int)ResidentId.Madhavan]=null;
        if(room||tour||mode==Mode.Fly){
            friend.root.gameObject.SetActive(false);return;
        }
        float speed=0;
        if(before)friendPos=Meeting;
        else if(m05Contact)friendPos=TeaSeat;
        else if(coming&&(mode==Mode.Drive||friendPos==default||(player-friendPos).sqrMagnitude>18*18||
                (player-TeaSeat).sqrMagnitude<4*4))friendPos=TeaSeat;
        else if(walkingTogether||friendPos!=TeaSeat){
            var delta=Flat(player-friendPos);
            if(delta.magnitude>2.1f){
                speed=Min(5,delta.magnitude);
                float step=speed*dt;
                if(!Physics.SphereCast(friendPos+U,.3f,delta.normalized,out _,step+.05f)&&
                   !Touches(car,friendPos+delta.normalized*step,.3f))friendPos+=delta.normalized*step;
                else speed=0;
            }
        }
        if((player-friendPos).sqrMagnitude>100*100){friend.root.gameObject.SetActive(false);return;}
        var dir=player-friendPos;
        friend.Pose(friendPos,Atan2(dir.x,dir.z)*Rad2Deg,speed,dt);
    }
}
