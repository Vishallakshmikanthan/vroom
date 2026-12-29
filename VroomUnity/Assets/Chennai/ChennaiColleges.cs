using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // All dimensions are metres. X runs across the principal elevation and
    // positive Z runs into the site. Draw directly into the streamed tile.
    sealed class CollegeFrame {
        readonly Chennai city;
        public readonly Vector3 origin,right,back;
        public CollegeFrame(Chennai city,Vector3 origin,float yaw){
            this.city=city;this.origin=origin;
            back=Forward(yaw);right=Vector3.Cross(U,back);
        }
        public Vector3 P(float x,float y,float z)=>origin+right*x+U*y+back*z;
        public void Box(float x,float y,float z,float width,float height,float depth,int rgb,int material=17,bool collides=false){
            city.solid=collides;
            city.Box(P(x,y,z),right*(width*.5f),back*(depth*.5f),height,C(rgb,material));
            city.solid=false;
        }
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb,int material=17){
            city.Quad(a,b,c,d,C(rgb,material));
        }
        public void Label(float x,float y,float z,float width,float height,string text,int ink,int background,string logo=null){
            city.Fascia(P(x,y,z),-back,width,height,text,ink,background,true,logo);
        }
    }

    [Serializable] sealed class CollegePlots {
        public int worldBytes,districtBytes;
        public Plot[] sites;
        public View[] views;
        [Serializable] public sealed class View {
            public string name,source,site,kind;
            public float x,z,yaw,width,depth,span,height;
            public int record,edge;
        }
        [Serializable] public sealed class Plot {public string source;public int[] blocks;}
    }
    sealed class CollegeSite {
        public CollegeFrame frame;
        public Action<CollegeFrame> build;
        public Vector3 eye,focus;
        public string name,terms;
        public float clearWidth,clearDepth;
        public CollegeSite gate;
        public bool overview,automatic;
        public float approach;
    }
    readonly List<Place> additionalColleges=new();
    readonly Dictionary<string,int> campusRecords=new();
    readonly Dictionary<int,int> collegeFronts=new();
    readonly Dictionary<string,CollegeSite> collegeViews=new();
    readonly Dictionary<Vector2Int,List<CollegeSite>> campusTiles=new();
    readonly Dictionary<int,string> teachingBlocks=new();
    readonly Dictionary<Vector2Int,List<CollegeSite>> collegeSights=new();

    void ReadColleges(){
        var data=JsonUtility.FromJson<CollegePlots>(File.ReadAllText(FileAt("Colleges.json")));
        if(data.worldBytes!=source.BaseStream.Length||data.districtBytes!=districts.BaseStream.Length)
            throw new InvalidDataException("Run colleges.py for the current street tiles");
        foreach(var site in data.sites)foreach(var record in site.blocks){
            if(campusUse.TryGetValue(record,out var use)&&use!=Campus.College)continue;
            teachingBlocks.Add(record,site.source);
        }
        CollegeSite Add(string name,Action<CollegeFrame> build,int record,Vector3 origin,float angle,
                        float width,float depth,float side,float height,float distance,float aim,string terms,params string[] ids){
            var f=new CollegeFrame(this,origin,angle);
            var site=new CollegeSite{frame=f,build=build,name=name,eye=f.P(side,height,-distance),
                focus=f.P(0,aim,0),terms=terms,clearWidth=width*.5f,clearDepth=depth*.5f};
            var key=Key(origin);
            if(!campusTiles.TryGetValue(key,out var list))campusTiles[key]=list=new();
            list.Add(site);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var cell=key+new Vector2Int(i,j);
                if(!collegeSights.TryGetValue(cell,out var sights))collegeSights[cell]=sights=new();
                sights.Add(site);
            }
            if(record!=0){
                if(!teachingBlocks.ContainsKey(record))throw new InvalidDataException("Check campus footprint for "+name);
                replaced.Add(record);
            }
            foreach(string id in ids)collegeViews.Add(id,site);
            return site;
        }
        Add("Presidency",Presidency,20754266,V(8864,6504),-78.5f,112,47,13,15,92,11,"chepauk marina chisholm","Q3276757","r14377740");
        Add("Loyola",Loyola,1524249,V(3769.5f,6771.35f),178.3f,19,42,12,12,78,23,"christ the king church nungambakkam","Q6694542","w24375417","n4421925894");
        Add("MCC",MadrasChristian,44914368,V(-8456,-8723),-176.4f,119,28,-11,13,75,6,"mcc tambaram","w28260605");
        Add("GuindyCourt",GuindyCourt,0,V(3847,1231),-172.3f,42,70,-3,8,54,15,
            "anna university ceg college of engineering guindy","n5846492985","r2451721","w24831558");
        var iit=Add("IITMadras",IITAdministration,19454260,V(3571.5f,-1019),178.8f,55,16,-15,11,50,12,
                    "iit iitm madras adyar","w24730814","w30029289","n13592766101");
        iit.gate=Add("IITGate",IITGate,0,V(4620.9f,708),-163.4f,36,7,-3,4.2f,24,3.3f,"");
        Add("Gajendra",Gajendra,0,V(3657.3f,-935.8f),-134,14,14,3,2.5f,14,2,"","n4384980791","n4384985391");
        var sist=Add("Sathyabama",Sathyabama,49999836,V(2376.9f,-14053.8f),-78.6f,76,30,-10,11,66,10,
                     "sist sathyabama university omr","w1067160183");
        sist.gate=Add("SathyabamaGate",SathyabamaGate,0,V(2818,-14059.4f),-84.3f,46,8,-6,5,33,6,"");
        // The library is built around several courts. Retain its mapped wings.
        Add("MadrasUniversity",ChepaukTower,0,V(9056,7459),-79.3f,23,35,-4,12,63,20,
            "madras university clock tower library chepauk","w23895842","n4318026597");
        Add("StellaMaris",StellaMaris,892429,V(5825.4f,5199.8f),-130.5f,69,30,-6,10,53,6.9f,
            "stella maris cathedral road main block","w23813849");
        Add("Doveton",DovetonHouse,1156727,V(5339.36f,7749.4f),2,54,30,5,8,50,6.4f,
            "wcc women's christian college doveton house nungambakkam","Q8030853","w28152150","n4421948894");
        var sec=Add("Sairam",SairamEngineering,49202979,V(-15460,-4400),11.2f,172,16,-5,6.5f,44,6.7f,
            "sri sai ram sec sairam engineering college west tambaram sai leo nagar","w740106806","r10230998","r10230999","w102655671");
        replaced.Add(49202588);
        sec.approach=-3.5f;
        sec.focus=sec.frame.P(-3.5f,6.7f,-5);
        sec.gate=new CollegeSite{frame=sec.frame,name="Sairam-aerial",focus=sec.frame.P(0,3,15),
            eye=sec.frame.P(49,99,-91),overview=true};
        // Join the public street to the campus service loop at the two
        // vertices used by navigation.py.
        var start=V(-15833.64f,-4449.79f);var end=V(-15831.23f,-4433.21f);
        Add("SairamDrive",drive=>{
            drive.Box(0,-.06f,0,5.4f,.069f,18.8f,0x605c56);
            for(int s=-1;s<=1;s+=2)drive.Box(2.73f*s,0,0,.19f,.13f,14,ivory);
        },0,(start+end)/2,Atan2(end.x-start.x,end.z-start.z)*Rad2Deg,6,18,0,1,0,1,"");
        Add("SairamInstitute",SairamInstitute,21930562,V(-15980.4f,-4348.1f),-95.53f,168,104,16,16,116,7,
            "sit sai ram institute of technology west tambaram poonthandalam","w740146569");
        var polytechnic=Add("SairamPolytechnic",SairamPolytechnic,34638445,V(-15195.5f,-4176.8f),96.6f,102,126,3,26,102,5,
            "sai ram polytechnic west tambaram poonthandalam","w740619001");
        polytechnic.focus=polytechnic.frame.P(0,3,46);
        Add("SairamSiddha",SairamSiddha,33430025,V(-15306,-4614.6f),-90.8f,103,64,6,10,70,5,
            "sai ram siddha medical research centre west tambaram poonthandalam","w740106807");
        foreach(var v in data.views){
            if(!string.IsNullOrEmpty(v.name))additionalColleges.Add(new Place{
                source=v.source,name=v.name,group="College",model="",x=v.x,z=v.z});
            if(collegeViews.ContainsKey(v.source))continue;
            if(v.kind=="landmark"&&v.site==v.source)continue;
            var f=new CollegeFrame(this,V(v.x,v.z),v.yaw);
            bool area=v.kind is "boundary" or "point";
            float reach=area?Clamp(Max(v.width,v.depth)*.64f,40,310):Clamp(Max(16,v.span*.65f,v.height*1.4f),16,160);
            float face=-v.depth*.5f;
            var site=new CollegeSite{frame=f,name=v.source,automatic=true,overview=area,
                terms=v.source switch {
                    "w158851236"=>"crescent institute vandalur",
                    "w30749075"=>"madras institute of technology mit chromepet",
                    "w24261542"=>"queen mary's college qmc",
                    "w23929908"=>"ramakrishna mission vivekananda college mylapore",
                    "w28120384" or "r14030682"=>"imu",_=>""
                },
                clearDepth=v.depth*.5f,clearWidth=v.width*.5f,
                eye=f.P(-reach*.14f,area?reach*1.25f:v.height*.8f+4,area?-reach:face-reach),
                focus=f.P(0,area?2:v.height*.45f,area?0:face)};
            if(v.kind=="landmark"){
                var p=Array.Find(spots,s=>s.source==v.site);
                site.eye=f.P(p.side,p.height,-p.distance);site.focus=f.P(0,p.aim,0);
            }
            collegeViews.Add(v.source,site);
            campusRecords.Add(v.source,v.record);
            if(v.record!=0)collegeFronts.TryAdd(v.record,v.edge);
        }
    }

    // Bind once, before the directory registers shop signs. Retain indices and
    // the road graph. Campus centroids can be hundreds of metres from a door.
    void BindCollege(Place p){
        if(!collegeViews.TryGetValue(p.source,out var site)||p.group=="Bus stop")return;
        if(p.source=="w102655671")p.name="Sri Sairam Institutions";
        // Never retain an unrelated nearest-wall sign or a door on a
        // replaced mesh. A boundary has no uniquely identified entrance.
        if(site.overview||replaced.Contains(p.record)||
           (campusRecords.TryGetValue(p.source,out int record)&&p.record!=record)){
            p.record=0;p.span=0;
        }
        if(site.overview&&p.Road!=Vector3.zero)return;
        var point=site.frame.origin;
        p.x=point.x;p.z=point.z;
        var access=site.frame.P(site.approach,0,-site.clearDepth-9);
        int node=network.Nearest(access);
        var road=network.node[node];
        p.sx=road.x;p.sz=road.z;
        p.angle=network.Departure(node);
        if(p.record==0)p.span=0;
    }
    void DrawColleges(Vector2Int key){
        if(!campusTiles.TryGetValue(key,out var sites))return;
        foreach(var site in sites)site.build(site.frame);
    }
    bool ObscuresCollege(Vector3 point){
        if(!collegeSights.TryGetValue(Key(point),out var sites))return false;
        foreach(var site in sites){
            var offset=point-site.frame.origin;
            float x=Vector3.Dot(offset,site.frame.right),z=Vector3.Dot(offset,site.frame.back);
            if(z>site.clearDepth+1)continue;
            if(z>=-site.clearDepth&&Abs(x)<site.clearWidth+1)return true;
            var eye=site.eye-site.frame.origin;
            float near=-Vector3.Dot(eye,site.frame.back);
            if(z>=-near-6&&z<0){
                float t=Clamp01((-z-site.clearDepth)/Max(1,near-site.clearDepth));
                if(Abs(x-t*Vector3.Dot(eye,site.frame.right))<Lerp(site.clearWidth+3,6,t))return true;
            }
        }
        return false;
    }
    void VisitCollege(int id,CollegeSite site){
        Arrive(id,true);
        mode=Mode.Fly;player=site.eye;
        Stream(player,true);Physics.SyncTransforms();
        if(site.automatic&&!site.overview){
            var point=site.focus-site.frame.back*1.6f;
            for(int i=0;i<6&&Physics.Linecast(point,player);i++)
                player=Vector3.Lerp(player,point,.23f)+U*Max(5,site.eye.y*.68f);
        }
        var look=Quaternion.LookRotation(site.focus-player).eulerAngles;
        yaw=look.y;pitch=DeltaAngle(0,look.x);
        SetCursor();ReadStreetName();CameraPose();
    }
    void WalkCollege(int id,CollegeSite site){
        Arrive(id,true);
        var f=site.frame;
        for(int j=0;j<16;j++){
            float side=j%2==0?j:-j;
            var pos=f.P(side+site.approach,0,-site.clearDepth-7-j*.7f);
            Stream(pos,true);Physics.SyncTransforms();
            if(Depth(pos)>.1f||Physics.CheckCapsule(pos+U*.4f,pos+U*1.52f,.36f)||
                Touches(car,pos,.42f)||parked.Exists(t=>Touches(t,pos,.42f)))continue;
            var look=Quaternion.LookRotation(site.focus-pos-U*1.55f).eulerAngles;
            player=pos;mode=Mode.Walk;walkYaw=yaw=look.y;pitch=Max(-25,DeltaAngle(0,look.x));
            pace=hold=0;candidate=null;SetCursor();ReadStreetName();CameraPose();
            return;
        }
        Notify("Forecourt blocked. Parked at the nearest road.");
    }
}
