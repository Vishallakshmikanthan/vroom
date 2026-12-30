using System.Collections.Generic;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    enum Space { Home,Shop,Metro,Rail,Airport,Hall,Library,Temple,Church,Office,Arcade,Cinema,Dining }
    readonly struct Entry {
        public readonly Vector3 at;
        public readonly string title;
        public readonly Space use;
        public readonly int trade;
        public readonly Place place;
        public Entry(Vector3 at,string title,Space use,int trade=0,Place place=null){
            this.at=at;this.title=title;this.use=use;this.trade=trade;this.place=place;
        }
    }
    readonly Dictionary<Vector2Int,List<Entry>> doorways=new();
    List<Entry> localDoors;
    static readonly string[] trades={"Filter coffee","Tea stall","Fruit market","Pharmacy","Silks","Bakery"};
    bool PlaceEntry(int id,out Entry entry){
        if(story!=null&&id>=laneStart&&id<Id(LaneSite.Marina)){
            var site=(LaneSite)(id-laneStart);
            entry=LaneDoor(site);
            return site!=LaneSite.Neighbour&&(site!=LaneSite.Stand||story.HasKeys);
        }
        var p=spots[id];entry=default;
        var entrance=Entrance(p);
        if(entrance.record!=0){
            entry=entrance==p?StoreDoor(p):new Entry(StoreDoor(entrance).at,p.name,Venue(p),Trade(p),p);
            return true;
        }
        if(stations.TryGetValue(id,out var s)){
            entry=new Entry(V(s.ex,s.ez),p.name,s.mode==0?Space.Rail:Space.Metro,id);return true;
        }
        if(terminals.TryGetValue(id,out var t)){
            entry=new Entry(p.Pin,p.name,Space.Airport,t.number);return true;
        }
        if(string.IsNullOrEmpty(p.model) && id!=10 && id!=11)return false;
        if(OutdoorStop(p))return false;
        if(p.model is "Victory" or "Schmidt" or "Obelisk" or "MGR" or "Anna" or "Amma" or "Kalaignar")return false;
        Space use=p.model switch {
            ""=>Space.Arcade,
            "Books" or "Library"=>Space.Library,
            "Gopuram" or "Kalikambal" or "TwinTemples" or "Marundeeswarar" or "Mylapore" or "Velveeswarar" or "Triplicane" or "Thyagaraja"=>Space.Temple,
            "Santhome" or "Luz" or "FortChurch" or "Cathedral" or "Armenian"=>Space.Church,
            "Tidel" or "Ezhilagam" or "RailHQ" or "PostOffice"=>Space.Office,
            _=>Space.Hall
        };
        entry=new Entry(p.Pin,p.name,use,id);return true;
    }
    bool NearbyEntrance(out Entry entry){
        if(NearSite() is LaneSite site){entry=LaneDoor(site);return true;}
        entry=default;
        float best=4.8f;
        var key=Key(player);
        foreach(var pair in doorways){
            if((key-pair.Key).sqrMagnitude>2)continue;
            foreach(var e in pair.Value){
                if(story!=null && IsLaneDoor(e.at))continue;
                float d=(e.at-player).magnitude;
                if(d>=best||Physics.Linecast(player+U,e.at+U))continue;
                best=d;entry=e;
            }
        }
        foreach(var pair in stations){
            var s=pair.Value;
            if((player-V(s.ex,s.ez)).sqrMagnitude<36)return PlaceEntry(pair.Key,out entry);
        }
        foreach(var pair in terminals){
            var t=pair.Value;
            for(int j=0;j<t.Count;j++){
                var a=t.Point(j);var edge=t.Point((j+1)%t.Count)-a;
                var closest=a+edge*Clamp01(Vector3.Dot(player-a,edge)/Max(.01f,edge.sqrMagnitude));
                if((closest-player).sqrMagnitude<24)return PlaceEntry(pair.Key,out entry);
            }
        }
        if(entry.title!=null)return true;
        foreach(int id in tourStops){
            if((spots[id].Pin-player).sqrMagnitude<36*36 && PlaceEntry(id,out entry))return true;
        }
        return false;
    }

    // Rooms are instanced above the streaming world so exterior position, vehicle
    // ownership, transit and the current route survive the visit unchanged.
    const float InteriorY=1500;
    GameObject room;
    Entry visiting;
    Vector3 feet;
    float halfRoom,lengthRoom,leftWall,look,tilt,nearClip;
    readonly List<Rect> furniture=new();
    readonly List<(Drive.Walker rig,Vector3 p,float yaw)> visitors=new();
    void Visitor(Transform root,float x,float z,float angle,float y=0){
        int i=visitors.Count;
        var colour=(i%5) switch {0=>"aa4731",1=>"255370",2=>"eddbaf",3=>"24635a",_=>"ab713e"};
        var rig=new Drive.Walker(Instantiate(walker,root),colour,.9f+.035f*(i%4));
        var p=V(x,z,InteriorY+y);
        visitors.Add((rig,p,angle));
        rig.Pose(p,angle,0,0);
        furniture.Add(new Rect(x-.41f,z-.41f,.82f,.82f));
    }
    void OpenInterior(Entry e,bool breakfast=false){
        pace=0;
        walkingTogether=false;EndEncounter();
        if(cruiser)cruiser.gameObject.SetActive(false);
        if(malar!=null)malar.root.gameObject.SetActive(false);
        visiting=e;look=tilt=0;
        List<Place> tenants=null;
        if(e.place?.group=="Mall")mallShops.TryGetValue(e.place.source,out tenants);
        Place Tenant(int side,int j){
            int index=j+(side>0?3:0);
            return tenants!=null&&index<tenants.Count?tenants[index]:null;
        }
        bool small=e.use==Space.Shop || e.use==Space.Home;
        halfRoom=small?5:e.use==Space.Airport?16:10;
        lengthRoom=small?8:e.use==Space.Airport?21:14;
        leftWall=e.use==Space.Rail||e.use==Space.Metro?-5.95f:-halfRoom;
        feet=V(0,2-lengthRoom);nearClip=cam.nearClipPlane;cam.nearClipPlane=.075f;
        motor.volume=0;velocity=0;hold=0;candidate=null;hint="";
        furniture.Clear();BeginBatch();
        var boards=new List<(Vector3 p,float w,string text)>();
        void BoardAt(float x,float z,float y,float width,string text)=>boards.Add((V(x,z,y),width,text));
        float w=halfRoom,l=lengthRoom,h=small?6.6f:e.use==Space.Airport?12:9;
        bool rail=e.use==Space.Rail,metro=e.use==Space.Metro,airport=e.use==Space.Airport;
        bool temple=e.use==Space.Temple,church=e.use==Space.Church;
        Color32 tile=C(0xe0d9c8),oak=C(0x824c2b,15),light=C(0xfff0cf,4);
        var accent=C(metro?0x135980:airport?0xb37a35:rail?0x8f3524:temple?0xaa4732:0x34655d);
        bool cinema=e.use==Space.Cinema;
        var plaster=cinema?C(0x332331):cement;
        if(cinema){tile=C(0x2b2032);accent=C(0x231f2a);}
        if(e.use==Space.Dining)accent=C(0x68412b);
        var seat=church||temple?oak:accent;
        void Block(float x,float z,float y,float dx,float dz,float dy,Color32 c,bool barrier=false){
            Box(V(x,z,y),E*(dx*.5f),N*(dz*.5f),dy,c);
            if(barrier)furniture.Add(new Rect(x-dx*.5f-.23f,z-dz*.5f-.23f,dx+.46f,dz+.46f));
        }
        void Bench(float x,float z,float y){
            Block(x,z,y+.43f,2.35f,.53f,.12f,seat,true);
            Block(x,z+.25f,y+.54f,2.35f,.087f,.52f,seat);
            for(int s=-1;s<=1;s+=2){
                Block(x+s*.94f,z,y,.09f,.39f,.44f,metal);
                Block(x+s*.94f,z,y+.52f,.06f,.43f,.21f,metal);
            }
        }
        void Shelves(float x,float z,int count){
            Block(x,z,0,count*.27f,.52f,2.4f,oak,true);
            for(int j=0;j<5;j++){
                Block(x,z-.34f,.21f+j*.42f,count*.27f,.4f,.046f,cement);
                for(int i=0;i<count;i++){
                    int k=(j*7+i*11+e.trade)%fabrics.Length;
                    Block(x+(i-count*.5f+.5f)*.27f,z-.36f,.26f+j*.42f,.217f,.24f,.21f+k*.023f,C(fabrics[k]));
                }
            }
        }
        Block(0,0,-.22f,2*w,2*l,.22f,tile);
        Block(0,0,h,2*w,2*l,.2f,plaster);
        for(float i=-w+1;i<w;i++)Block(i,0,0,.013f,2*l,.003f,metal);
        for(float j=-l+1;j<l;j++)Block(0,j,0,2*w,.013f,.003f,metal);
        for(int s=-1;s<=1;s+=2){
            Block(0,s*l,0,2*w,.2f,h,plaster);
            Block(w*s,0,0,.2f,2*l,h,temple?C(0xe4b581):plaster);
            Block((w-.13f)*s,0,1,.12f,2*l,.21f,accent);
            if(cinema)for(int j=0;j<13;j++){
                float z=-l+1.2f+2*j;
                Block((w-.22f)*s,z,0,.22f,.83f,h-.5f,C(0x652131));
                Block((w-.37f)*s,z,1.3f,.065f,.39f,.18f,light);
            }
            else for(float z=-l+2;z<l;z+=4){
                Block((w-.18f)*s,z,1.51f,.11f,3.4f,h-2.6f,church?C(0x306098):pane);
                for(int k=-1;k<=1;k++)Block((w-.26f)*s,z+k,1.5f,.08f,.057f,h-2.5f,metal);
            }
            Block(1.25f*s,-l+.14f,0,2.41f,.1f,2.87f,pane);
            Block(.19f*s,-l+.25f,1,.055f,.06f,.6f,metal);
        }
        for(float z=-l+1;z<l;z+=3){
            Block(0,z,h-.41f,2*w,.19f,.42f,airport?accent:metal);
            if(!cinema)for(float x=-w+2;x<w;x+=4)Block(x,z,h-.47f,2.67f,.16f,.07f,light);
        }
        if(airport||church||temple){
            for(float z=-l+2;z<l;z+=airport?.55f:4){
                Vector3 Top(float x)=>V(x,z,h-2.4f+1.83f*Cos(x*PI/(2*w)));
                for(float x=-w;x<w;x++){
                    var a=Top(x);var b=Top(x+1);
                    Quad(a,b,b+.15f*N,a+.15f*N,accent);
                    Quad(a,a+.23f*U,b+.23f*U,b,airport?accent:oak);
                }
            }
        }
        // Eighteen 17 cm risers and an upper gallery. The walk surface and
        // rendered treads share the same origin and dimensions.
        for(int i=0;i<18;i++){
            float z=-3+(i+.5f)/3;
            Block(w-1.52f,z,0,2.94f,1f/3,.17f*(i+1),tile);
            Block(w-1.52f,z-.151f,.17f*(i+1),2.94f,.029f,.009f,accent);
            Block(w-2.91f,z,i*.17f,.08f,.065f,1.18f,metal);
            Block(w-2.91f,z,i*.17f+1.15f,.12f,.36f,.081f,oak);
        }
        float left=leftWall;
        Block((left+w)*.5f,(l+3)*.5f,0,w-left,l-3,3.06f,accent);
        Block((left+w)*.5f,(l+3)*.5f,3,w-left,l-3,.06f,tile);
        for(float x=left+.12f;x<w-3;x+=1)Block(x,3.06f,3.06f,.055f,.055f,1.03f,metal);
        Block((left+w-3)/2,3.06f,4.04f,w-3-left,.09f,.09f,metal);
        for(float x=left+1.6f;x<w-1;x+=3)Bench(x,l-1,3.06f);
        bool rented=story!=null&&e.place==Lane(LaneSite.Flat);
        if(rented&&story.atTea){story.atTea=false;SaveStory();}
        bool laneShop=story!=null&&(e.place==Lane(LaneSite.Tea)||e.place==Lane(LaneSite.Grocery));
        if(!cinema&&!rented&&!laneShop)BoardAt(0,l-.22f,5.2f,Min(10,w*1.75f),e.title);
        if(rail||metro){
            // Ribbed platform piers, ticket windows and illuminated route band.
            for(int j=-1;j<=1;j++){
                float x=3.2f*j;
                Block(x,2.69f,.72f,2.84f,.27f,1.33f,pane,true);
                Block(x,2.35f,.86f,2.96f,.55f,.14f,metal,true);
                for(int k=-1;k<=1;k++)Block(x+k*1.32f,2.48f,.97f,.062f,.083f,1.06f,metal);
                Block(x,2.41f,1.07f,.59f,.064f,.24f,iron);
            }
            for(int j=0;j<3;j++){
                float z=-10+j*5;
                Block(-4.43f,z,0,.53f,.65f,h,cement,true);
                Block(-4.43f,z,1.41f,.58f,.68f,.35f,accent);
                Block(-4.43f,z,3.82f,.79f,.86f,.24f,metal);
                Block(-4.43f,z,0,.72f,.83f,.45f,accent);
            }
            Block(-4.43f,0,4.06f,1,2*l,.63f,accent);
            Block(-4.97f,0,4.17f,.08f,2*l,.093f,light);
            Block(-5.35f,0,.007f,.33f,l*2,.024f,C(0xe7b231));
            for(float z=-l+1;z<l;z+=2)Block(-5.35f,z,.034f,.32f,.07f,.01f,iron);
            for(int i=0;i<4;i++){
                Block(2.1f+i*1.11f,-6,0,.28f,1.61f,1.02f,metal,true);
                Block(2.1f+i*1.11f,-6.54f,1.03f,.21f,.26f,.045f,C(0x59f2a4,4));
            }
            Bench(-2.85f,-4,0);Bench(-2.85f,-8,0);
            BoardAt(0,-4,3.6f,8,e.trade==9?"1   Airport      /      2   Wimco Nagar Depot":e.title+"    /    01");
            BoardAt(0,2.34f,2.47f,6,metro?"Tickets      /      Exit   >":"Enquiries     /     Tickets   >");
        }else if(airport){
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<4;j++){
                    float z=-17+j*5,x=11.8f*s;
                    Block(x,z,0,.74f,.74f,h-1.8f,tile,true);
                    for(int k=0;k<5;k++)Block(x,z,6.9f+k*.62f,.94f+k*.33f,.94f+k*.33f,.62f,accent);
                }
                for(int k=0;k<4;k++){
                    float x=s*(1.67f+k*2.7f);
                    for(int j=0;j<4;j++){
                        float z=-9+j*1.45f;
                        Block(x,z,0,.36f,.36f,.055f,metal,true);
                        Block(x,z,.055f,.071f,.071f,.89f,metal);
                        if(j<3)Block(x,z+.725f,.79f,.039f,1.46f,.084f,accent);
                    }
                }
            }
            for(int j=0;j<6;j++){
                float x=-11+j*4;
                Block(x,-2,0,3.1f,1.52f,1.14f,accent,true);
                Block(x,-2,1.14f,3.29f,1.6f,.09f,cement);
                Block(x,-2,1.23f,.87f,.31f,.49f,iron);
                Block(x,-2,2.79f,3.33f,.24f,.77f,iron);
                BoardAt(x,-2.15f,3.19f,3.06f,"T"+e.trade+"    /    0"+(j+1));
                for(int k=0;k<3;k++)Bench(x,7+k*3,3.06f);
            }
            for(int i=0;i<3;i++)for(int s=-1;s<=1;s+=2)Bench(s*7,-15+i*2,0);
            BoardAt(0,-8,4.15f,10,"Departures     /     Check-in     /     Gates   >");
        }else if(cinema){
            Block(0,2.98f,1.69f,13.6f,.24f,6.32f,C(0x161623));
            Block(0,2.82f,1.93f,13.09f,.15f,5.86f,C(0xdce6f3,4));
            BoardAt(0,2.69f,4.68f,8.1f,e.title+"    /    Screen 01");
            for(int side=-1;side<=1;side+=2){
                for(int row=0;row<6;row++){
                    float z=-9.4f+row*1.65f;
                    for(int col=0;col<6;col++){
                        float x=side*(1.48f+col*.92f);
                        Block(x,z,.09f,.83f,.78f,.36f,accent,true);
                        Block(x,z,.45f,.73f,.67f,.13f,C(0xa62139));
                        Block(x,z-.34f,.46f,.74f,.19f,.81f,C(0x851932));
                        Block(x+side*.404f,z,.51f,.089f,.63f,.21f,iron);
                    }
                    Block(side*.78f,z,.014f,.04f,.87f,.01f,light);
                }
            }
        }else if(e.use==Space.Dining){
            Block(-1,1.54f,0,10,.9f,1.02f,oak,true);
            Block(-1,1.54f,1.02f,10.2f,1.02f,.1f,tile);
            BoardAt(-1,2.7f,2.18f,8,e.title);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++){
                float x=side*4.1f,z=-10.9f+i*2.97f;
                Block(x,z,0,1.87f,.84f,.73f,oak,true);
                Block(x,z,.73f,1.96f,.93f,.06f,tile);
                Block(x,z,.79f,.18f,.18f,.29f,metal);
                for(int s=-1;s<=1;s+=2){
                    Block(x,z+s*.91f,0,1.76f,.49f,.45f,accent,true);
                    Block(x,z+s*1.1f,.45f,1.76f,.11f,.54f,oak);
                    Block(x+s*.53f,z,.79f,.34f,.34f,.027f,light);
                }
                Block(x,z,3.5f,.04f,.04f,h-3.5f,iron);
                Block(x,z,3.22f,.51f,.51f,.28f,light);
            }
        }else if(e.use==Space.Shop || e.use==Space.Library){
            int count=small?10:16;
            for(float x=-w+2;x<w-3-count*.135f;x+=small?3:5)Shelves(x,2.45f,count);
            Block(-1.75f,-.67f,0,2.86f,.8f,1.04f,oak,true);
            Block(-1.75f,-.67f,1.04f,2.94f,.88f,.08f,tile);
            if(small){
                if(laneShop)BoardAt(-1.54f,-.62f,2.98f,3.07f,e.title);
                else BoardAt(-.54f,.34f,2.69f,3.3f,e.title);
                if(story!=null&&e.place==Lane(LaneSite.Tea))BreakfastCounter();
                furniture.Add(new Rect(-3.58f,-.57f,4.12f,1.29f));
            }
            else for(int j=0;j<3;j++){
                Shelves(-5,-3-3*j,16);Shelves(4,-3-3*j,16);
            }
        }else if(e.use==Space.Arcade){
            for(int side=-1;side<=1;side+=2){
                var centre=V(9.38f*side,-6);
                Block(centre.x,centre.z,0,.97f,15.58f,3.65f,iron,true);
                Block(centre.x,centre.z,3.58f,2.46f,15.6f,.25f,accent);
                Block(8.35f*side,-6,3.49f,.13f,15.45f,.1f,light);
                for(int j=0;j<3;j++){
                    int trade=(e.trade+j+(side>0?3:0))%6;
                    if(Tenant(side,j)==null)Sign(V(side*8.71f,-11+5*j,3.11f),-N*(side*1.95f),Chennai.boards[trade],.39f);
                }
            }
            for(int i=0;i<3;i++){
                float z=-9+i*4;
                Bench(-2.3f,z,0);Bench(2.3f,z,0);
                Block(0,z,7,3.44f,3.5f,.08f,light);
            }
            BoardAt(0,2.86f,2.18f,7,"Food court     /     Level 1   >");
        }else if(e.use==Space.Home){
            Bench(-2,-2,0);Block(-2,-3.3f,0,1.45f,.64f,.44f,oak,true);
            if(rented){
                // A woven floor mat, cushions, a tumbler and Arjun's work table.
                var turmeric=C(0xffb937);var red=C(0xb14334);var cotton=C(0xffe9b4);
                Block(-1.55f,-3.05f,.006f,4.32f,2.75f,.012f,red);
                for(int s=-1;s<=1;s+=2){
                    for(int i=0;i<4;i++)
                        Block(-1.55f,-3.05f+s*(1.31f-i*.072f),.018f,4.31f,.035f,.006f,i%2==0?cotton:turmeric);
                    Block(-2+s*.76f,-2,.51f,.46f,.23f,.38f,s<0?turmeric:red);
                }
                Block(-1.62f,-3.3f,.44f,.13f,.13f,.19f,metal);
                Block(-2.22f,-3.32f,.44f,.39f,.25f,.034f,cotton);
                Block(-2.16f,-3.32f,.475f,.06f,.15f,.01f,iron);
                Shelves(-3.5f,2.31f,7);
                Block(-.7f,2.25f,.76f,2.6f,.8f,.09f,oak,true);
                for(int s=-1;s<=1;s+=2)Block(-.7f+1.12f*s,2.25f,0,.11f,.7f,.76f,oak);
                Block(-.7f,2.26f,.85f,.82f,.56f,.04f,iron);
                Block(-.7f,2.51f,.89f,.82f,.042f,.49f,iron);
                Block(-.7f,2.48f,.93f,.74f,.023f,.41f,C(0x477e9e,4));
                // Framed view of the striped Marina lighthouse above the desk.
                Block(-.35f,2.94f,1.56f,2.36f,.08f,1.23f,oak);
                Block(-.35f,2.89f,1.62f,2.24f,.03f,1.11f,C(0xff9d53));
                Block(-.35f,2.87f,1.62f,2.24f,.03f,.35f,C(0x387e8c));
                for(int i=0;i<6;i++)Block(.1f,2.83f,1.87f+i*.11f,.24f-.013f*i,.04f,.11f,i%2==0?red:cotton);
                Block(.1f,2.83f,2.53f,.31f,.06f,.05f,iron);
                Block(.1f,2.83f,2.58f,.14f,.04f,.09f,light);
                Block(-1,4.8f,3.7f,2.78f,1.51f,.07f,red);
                Block(-2,4.8f,3.77f,.43f,1.2f,.14f,cotton);
            }else Shelves(-2,2.31f,13);
            Block(-4.6f,-2,1.15f,.15f,2.23f,1.33f,pane);
            Block(-1,4.8f,3.06f,2.7f,1.47f,.45f,oak,true);
            Block(-1,4.8f,3.51f,2.73f,1.5f,.19f,tile);
        }else{
            for(int j=0;j<4;j++)for(int s=-1;s<=1;s+=2){
                float z=-10+j*3,x=5.91f*s;
                Block(x,z,0,.57f,.57f,h-.35f,temple?iron:tile,true);
                for(float y=.09f;y<1;y+=.26f)Block(x,z,y,.95f-y*.19f,.95f-y*.19f,.22f,accent);
                if(!temple)Bench(3*s,z,0);
                if(e.use==Space.Office)Block(s*3,z-.98f,0,2.55f,.89f,.83f,oak,true);
            }
            if(temple||church){
                Block(0,1.28f,0,3.7f,1.85f,.73f,oak,true);
                if(church){
                    Block(0,1.37f,.72f,.21f,.27f,2.93f,oak);
                    Block(0,1.37f,2.87f,1.42f,.27f,.21f,oak);
                }else for(int k=0;k<8;k++)Block(0,1.28f,.74f+k*.29f,2.48f-.24f*k,1.45f-.12f*k,.28f,C(0xce9b42,11));
            }
        }
        room=EndBatch(e.title);
        var root=room.transform;
        root.position=U*InteriorY;
        if(story!=null){friend.root.gameObject.SetActive(false);UpdateNamedResidents(0);}
        if(breakfast){
            var teaSpot=V(1.2f,-2.6f,InteriorY);
            visitors.Add((friend,teaSpot,180));
            friend.Pose(teaSpot,180,0,0);
            furniture.Add(new Rect(.79f,-3.01f,.82f,.82f));
        }else if(rail||metro){
            Visitor(root,-5.18f,-7,-78);Visitor(root,3.2f,-7.54f,9);
            Visitor(root,3.12f,1.56f,-4);Visitor(root,-2.9f,1.38f,11);
            Visitor(root,1.46f,4.7f,171,3.06f);
        }else if(airport){
            for(int i=0;i<6;i++)Visitor(root,-11+i*4,-3.29f,i*5-13);
            Visitor(root,-3.44f,-11,14);Visitor(root,5.1f,-12,179);
            Visitor(root,2.78f,5.5f,103,3.06f);
        }else if(e.use==Space.Dining){
            Visitor(root,-2,2.42f,180);Visitor(root,2,2.42f,180);
        }else if(e.use==Space.Library){
            Visitor(root,-3.89f,-4.16f,13);Visitor(root,4.2f,-7.14f,-12);
        }
        if(rail||metro)for(int j=-1;j<=1;j++)
            Model(metro?"Train":"Suburban",V(-7.93f,j*20.55f,InteriorY-.91f),0,root);
        if(e.use==Space.Arcade)for(int side=-1;side<=1;side+=2){
            for(int j=0;j<3;j++){
                var shop=Tenant(side,j);
                int trade=shop==null?(e.trade+j+(side>0?3:0))%6:Trade(shop);
                Model("Shop"+trade,V(side*8.85f,-11+5*j,InteriorY),side*90,root);
                if(shop!=null){
                    var board=Board(root,V(side*8.65f,-11+5*j,3.11f),side*90,4.6f,.81f,Color.white);
                    board.text=shop.name;
                    AddLogo(board,shop.logo);
                }
            }
            Visitor(root,side*6.97f,-8+side*2,side*81);
        }
        if(e.use==Space.Shop)Model("Shop"+e.trade,V(-1.52f,.47f,InteriorY),0,root).localScale=new(.73f,1,1);
        foreach(var sign in boards){
            var board=Board(root,sign.p,0,sign.w,.7f,new Color(1,.87f,.54f));
            board.text=sign.text;
            if(sign.text.StartsWith(e.title))AddLogo(board,e.place?.logo,true);
        }
        Cursor.lockState=review?CursorLockMode.None:CursorLockMode.Locked;
        IndoorView();
    }
    void IndoorView()=>RoomView();
    void CloseInterior(){
        visitors.Clear();
        residentCut=true;
        if(friend!=null)friend.root.gameObject.SetActive(false);
        Destroy(room.GetComponent<MeshFilter>().sharedMesh);room.SetActive(false);Destroy(room);room=null;
        pace=0;cam.nearClipPlane=nearClip;SetCursor();CameraPose();UpdateFriend(0);UpdateNamedResidents(0);
        if(extraGoal>=0&&!BusyCity)Track();
    }
    void IndoorStep(Vector3 offset){
        var next=feet+offset;
        if(next.x<leftWall+.37f||next.x>halfRoom-.37f||Abs(next.z)>lengthRoom-.37f)return;
        foreach(var r in furniture)if(r.Contains(new Vector2(next.x,next.z)))return;
        bool stairs=next.x>halfRoom-2.81f;
        next.y=next.z>=3?3.06f:stairs?.17f*Clamp(Ceil((next.z+3)*3),0,18):0;
        if(Abs(next.y-feet.y)>.2f)return;
        if(next.z<3&&next.z>-3&&Abs(next.x-halfRoom+2.91f)<.16f)return;
        feet=next;
    }
    void InteriorInput(Keyboard kb,Mouse mouse){
        if(kb.escapeKey.wasPressedThisFrame||kb.eKey.wasPressedThisFrame){CloseInterior();return;}
        foreach(var v in visitors)v.rig.Pose(v.p,v.yaw,0,Time.deltaTime);
        var delta=mouse==null?Vector2.zero:mouse.delta.ReadValue()*.11f;
        look+=delta.x;tilt=Clamp(tilt-delta.y,-80,80);
        var dir=Forward(look)*((kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0))+
                Forward(look+90)*((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0));
        var step=dir.normalized*Min(.06f,Time.deltaTime)*(kb.leftShiftKey.isPressed?5:2.9f);
        var old=feet;
        for(int i=0;i<3;i++){IndoorStep(E*step.x/3);IndoorStep(N*step.z/3);}
        pace=(feet-old).magnitude/Max(.001f,Time.deltaTime);
        IndoorView();
    }
}
