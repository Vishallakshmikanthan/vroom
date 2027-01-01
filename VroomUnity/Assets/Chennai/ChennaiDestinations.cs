using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] sealed class Destinations {
        public int worldBytes,districtBytes;
        public Place[] places,upgrades;
    }
    int firstDestination;
    readonly Dictionary<(int,int),Place> tenancies=new();
    readonly Dictionary<Vector2Int,List<Place>> roadside=new();
    readonly HashSet<int> nonRetail=new();
    readonly Dictionary<string,List<Place>> mallShops=new();
    readonly Dictionary<string,Place> malls=new();
    readonly HashSet<string> namedShops=new();
    readonly Dictionary<Vector2Int,List<Place>> approaches=new();
    bool ObscuresVenue(Vector3 point){
        if(!approaches.TryGetValue(Cell(point),out var entries))return false;
        foreach(var p in entries){
            var local=Quaternion.Euler(0,-p.facing,0)*(point-V(p.fx,p.fz));
            if(IsDealer(p)){
                if(local.z> -9&&local.z<20&&Abs(local.x)<p.span*.5f+1)return true;
            }else if(p.record==0){
                if(Abs(local.z)<2&&Abs(local.x)<p.span*.5f+1)return true;
            }else if(local.z>-.3f&&local.z<(p.group=="Mall"?34:22)&&Abs(local.x)<Min(p.span*.53f,11))return true;
        }
        return false;
    }
    void ReadDestinations(){
        var data=JsonUtility.FromJson<Destinations>(File.ReadAllText(FileAt("Destinations.json")));
        if(data.worldBytes!=source.BaseStream.Length||data.districtBytes!=districts.BaseStream.Length)
            throw new InvalidDataException("Rebuild Destinations.json for the current street tiles");
        firstDestination=spots.Length;
        // Bind the original guide IDs in place. Travel, station and tour indices are stable.
        foreach(var p in data.upgrades){
            int i=Array.FindIndex(spots,s=>s.source==p.source);
            if(i<0 || !string.IsNullOrEmpty(spots[i].model))throw new InvalidDataException(p.source);
            var original=spots[i];
            p.name=original.name;
            if(original.group is not ("City highlights" or "Shopping"))p.area=original.group;
            // Keep the point inside the mapped polygon used for the wall and road search.
            spots[i]=p;
        }
        Array.Resize(ref spots,spots.Length+data.places.Length+additionalColleges.Count);
        data.places.CopyTo(spots,firstDestination);
        additionalColleges.CopyTo(spots,firstDestination+data.places.Length);
        ReadShopfronts();
        foreach(var p in spots){
            BindCollege(p);
            if(GenericShop(p)){namedShops.Add(p.source);p.span=0;p.record=0;continue;}
            if(p.group=="Mall"&&p.record!=0)malls.Add(p.source,p);
            if(!string.IsNullOrEmpty(p.mall)){
                namedShops.Add(p.source);
                if(!mallShops.TryGetValue(p.mall,out var tenants))mallShops[p.mall]=tenants=new();
                if(!tenants.Exists(t=>t.name==p.name)){
                    if(p.logo=="mch")tenants.Insert(0,p);
                    else tenants.Add(p);
                }
            }
            if(p.span<=0)continue;
            bool showroom=RegisterRetail(p);
            if(showroom||IsDealer(p)||p.record==0||!string.IsNullOrEmpty(p.style)||!string.IsNullOrEmpty(p.logo)||p.group is "Mall" or "Industry"){
                var cell=Cell(V(p.fx,p.fz));
                int radius=p.group=="Mall"?2:1;
                for(int i=-radius;i<=radius;i++)for(int j=-radius;j<=radius;j++){
                    var key=cell+new Vector2Int(i,j);
                    if(!approaches.TryGetValue(key,out var entries))approaches[key]=entries=new();
                    entries.Add(p);
                }
            }
            namedShops.Add(p.source);
            if(p.record!=0){
                tenancies.Add((p.record,p.edge),p);
                if(IsBuilding(p)||IsDealer(p)||p.group=="Mall")nonRetail.Add(p.record);
            }else{
                var key=Key(V(p.fx,p.fz));
                if(!roadside.TryGetValue(key,out var list))roadside[key]=list=new();
                list.Add(p);
            }
        }
    }
    Place Entrance(Place p)=>p.record==0&&!string.IsNullOrEmpty(p.mall)&&malls.TryGetValue(p.mall,out var mall)?mall:p;
    void StreetView(int id){
        Arrive(id,true);
        var p=Entrance(spots[id]);
        var n=Forward(p.facing);var mid=V(p.fx,p.fz);
        bool mall=p.group=="Mall",large=mall||p.group is "Apartment" or "Industry";
        float distance=p.record==0?7:Clamp(p.span*(large?1.08f:.75f),7,mall?27:17);
        float focus=p.group=="Fuel"?3.45f:p.record==0?1.85f:mall?7.3f:large?4.6f:Min(3.8f,2.4f+p.span*.11f);
        bool showroom=retailSites.TryGetValue(p.record,out var site)&&site.store==p;
        if(IsDealer(p)){
            focus=2.12f;
            distance=Max(8,p.span*.83f);
        }
        if(showroom){
            focus=site.height*.49f;
            distance=Max(site.height*1.11f,site.half*1.21f,12);
        }
        var aim=mid+U*focus;
        var eye=mid+n*distance+Vector3.Cross(U,n)*distance*.14f+U*(large?3.1f:2.2f);
        if(showroom){
            // Cross the T. Nagar viaduct above deck level. Stand in the
            // forecourt at VR and Nexus so the neighbouring towers stay clear.
            var (depth,across,rise)=p.source switch {
                "w1127416926"=>(26f,-1f,15.5f),
                "n4688947790"=>(17f,1f,11.5f),
                "n10296863774"=>(24f,1f,11.6f),
                "w1127413858"=>(29f,2f,14.3f),
                "w634144271"=>(41f,11f,5.9f),
                "w355637768"=>(30f,-5f,6f),
                "w635188365"=>(46f,-11f,13f),
                _=>(distance,-distance*.14f,Max(2.3f,focus*.54f))
            };
            eye=mid+n*depth+Vector3.Cross(n,U)*across+U*rise;
        }
        Stream(eye,true);Physics.SyncTransforms();
        var start=mid+n*(p.record==0?1.16f:.95f)+U*(showroom?eye.y:2.2f);
        if(Physics.Linecast(start,eye,out var hit))
            eye=Vector3.MoveTowards(hit.point,start,.48f);
        var angles=Quaternion.LookRotation(aim-eye).eulerAngles;
        mode=Mode.Fly;player=eye;yaw=angles.y;pitch=DeltaAngle(0,angles.x);
        SetCursor();ReadStreetName();CameraPose();
    }
    static int Trade(Place p)=>p.group switch {
        "Restaurant" or "Cafe & food"=>0,"Pharmacy"=>3,"Fashion & jewellery" or "Shopping"=>4,_=>1
    };
    static Space Venue(Place p)=>p.group switch {
        "Cinema"=>Space.Cinema,"Theatre" or "Hall" or "Museum" or "Sports & leisure"=>Space.Hall,
        "Showroom" when IsDealer(p)=>Space.Dealer,
        "Showroom" or "Mall" or "Commercial complex"=>Space.Arcade,
        "Apartment"=>Space.Home,"Library"=>Space.Library,
        "Restaurant" or "Cafe & food"=>Space.Dining,
        "Bank" or "Hotel"=>Space.Office,_ when IsBuilding(p)=>Space.Office,_=>Space.Shop
    };
    static Entry StoreDoor(Place p)=>new(V(p.fx,p.fz)+Forward(p.facing)*.95f,p.name,Venue(p),Trade(p),p);

    // Keep the geometry in the sector mesh. Only nearby lettering needs an active Canvas.
    sealed class Lettering {
        public Vector3 center,normal;
        public string text,logo;
        public float width,height;
        public int ink,background;
        public bool bold;
        public GameObject face;
    }
    readonly Dictionary<Vector2Int,List<Lettering>> lettering=new();
    List<Lettering> localLetters;
    void Fascia(Vector3 center,Vector3 normal,float w,float h,string text,int ink,int background,bool bold=false,string logo=null){
        localLetters.Add(new Lettering{center=center,normal=normal,width=w,height=h,
            text=text,ink=ink,background=background,bold=bold,logo=logo});
    }
    static Color Enamel(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    void NearbyLettering(){
        foreach(var pair in lettering)foreach(var item in pair.Value){
            bool near=(player-item.center).sqrMagnitude<155*155;
            if(near&&!item.face){
                var letters=Board(live[pair.Key].transform,item.center,Quaternion.LookRotation(-item.normal).eulerAngles.y,
                    item.width,item.height,Enamel(item.ink));
                item.face=letters.transform.parent.gameObject;
                item.face.GetComponent<Image>().color=Enamel(item.background);
                if(item.bold)letters.font=display;
                // A fixed canvas resolution avoids huge dynamic font atlas entries on long walls.
                var rt=(RectTransform)item.face.transform;
                rt.sizeDelta=new Vector2(item.width/item.height,1)*82;
                rt.localScale=Vector3.one*(item.height/82);
                letters.resizeTextMaxSize=64;
                letters.text=item.text.Replace(' ','\u00a0');
                AddLogo(letters,item.logo,item.logo=="casagrand");
            }else if(item.face&&item.face.activeSelf!=near)item.face.SetActive(near);
        }
    }
    void Storefront(Place place,Vector3 left,Vector3 right,float height){
        var mid=V(place.fx,place.fz);
        var d=(right-left).normalized;var n=Vector3.Cross(U,d);
        if(IsBuilding(place)){BuildingEntrance(place,mid,d,n,height);return;}
        float half=place.span*.49f;
        bool mall=place.group=="Mall",special=place.style.Length>0||mall;
        bool cinema=place.group is "Cinema" or "Theatre",food=place.group is "Restaurant" or "Cafe & food";
        bool coffee=place.logo=="mch"&&half>=3.6f;
        bool pharmacy=place.group=="Pharmacy";
        int seed=FrontSeed(place);
        if(mall && half>7 && height>6){
            MallEntrance(place,mid,d,n,half,height,seed);
            return;
        }
        var (back,ink,trim)=place.style switch {
            "bilal"=>(0x231b17,0xffd582,0xb87a3e),
            "saravana stores"=>(0xba1b2d,0xffe278,0xe9b348),
            "pothys"=>(0xfffbe9,0xb31c27,0x07714f),
            "max"=>(0x103d86,0xffffff,0xe53236),
            "trends"=>(0x182340,0xfffefd,0xde3653),
            "pantaloons"=>(0x008d8e,0xffffff,0x84dbc7),
            "pvr"=>(0x191822,0xffce46,0xd9a541),
            _ when cinema=>(0x2e1c34,0xffdf81,0xab3840),
            _ when mall=>(0x20303b,0xffecc1,0xd3ae73),
            _ when coffee=>(0x682418,0xffedd3,0xe5a541),
            _ when pharmacy&&place.name.StartsWith("Apollo")=>(0x00666b,0xfffdf0,0xe6bd50),
            _ when food=>(diningPaint[seed%diningPaint.Length],0xffefd2,0xd2a452),
            _ when place.group=="Pharmacy"=>(0x146652,0xffffff,0x8aca8c),
            _ when place.group=="Showroom"=>(0xf1eee3,0x142539,0xb8292d),
            _=>(paintwork[seed%paintwork.Length],0xfff3d5,0xe9c488)
        };
        float lintel=Min(height*.73f,special?3.45f:2.72f);
        float band=Min(height-lintel,Clamp(half*.24f,.82f,special?2.45f:1.27f));
        var width=d*half;
        var gold=C(trim);var light=C(0xffdda0,4);
        localDoors.Add(StoreDoor(place));
        Box(mid+n*.09f,width,n*.08f,lintel,C(food?0x653727:0x263c47));
        int bays=Clamp(RoundToInt(half/(1.55f+.17f*(seed%4))),1,10);
        if(special||coffee||pharmacy&&half>3.5f)bays=Max(3,bays%2==0?bays-1:bays);
        if(coffee)bays=half>6?5:3;
        float bay=2*half/bays;
        for(int k=0;k<bays;k++){
            var center=mid+d*((k+.5f)*bay-half);
            if((special||coffee||pharmacy&&bays>=3)&&k==bays/2){
                for(int s=-1;s<=1;s+=2){
                    var door=center+d*(s*bay*.245f)+n*.24f;
                    Box(door,d*(bay*.238f),n*.05f,lintel,pane);
                    Box(door-d*(s*bay*.217f)+n*.08f+U*.81f,d*.036f,n*.045f,.72f,gold);
                    Box(door+n*.061f+U*1.55f,d*(bay*.236f),n*.01f,.055f,light);
                }
                Box(center+n*.42f,d*(bay*.49f),n*.41f,.082f,C(0xd5caba));
            }else if(coffee){
                CoffeeCounter(center,d,n,bay,lintel,k);
            }else if(cinema){
                Box(center+n*.23f,d*(bay*.46f),n*.055f,lintel,pane);
                Box(center+n*.31f+U*.32f,d*.76f,n*.045f,2.03f,gold);
                var poster=center+n*.37f+U*.39f;
                Box(poster,d*.71f,n*.012f,1.9f,C(k%2==0?0x293952:0x752334));
                for(int j=-3;j<=3;j++)
                    Box(poster+d*(j*.18f)+n*.032f,d*.085f,n*.02f,.28f+.14f*((j*j+k)%5),iron);
                Box(poster+n*.036f+U*1.53f,d*.53f,n*.02f,.067f,light);
            }else if(special&&k%2==0&&!food&&!mall&&bay>=2.8f){
                Box(center+n*.23f,d*(bay*.47f),n*.05f,lintel,pane);
                for(int s=-1;s<=1;s+=2){
                    var stand=center+n*.42f+d*(s*bay*.23f);
                    Box(stand,d*(bay*.19f),n*.22f,.31f,cement);
                    Box(stand+U*.31f,d*.054f,n*.055f,1.79f,metal);
                    var fabric=C(fabrics[(k+3+s)%fabrics.Length]);
                    for(int j=0;j<9;j++){
                        float size=.22f+Abs(j-5)*.036f;
                        Box(stand+U*(.55f+j*.145f),d*size,n*.125f,.147f,fabric);
                    }
                    Box(stand+U*1.87f,d*.123f,n*.115f,.25f,cement);
                    Box(stand+n*.15f+U*1.08f,d*.27f,n*.016f,.06f,gold);
                }
            }else if(!cinema&&!mall&&place.group!="Showroom"&&place.group!="Bank"&&place.group!="Hotel")
                Detail(center+n*.19f,n,bay-.1f,lintel,Trade(place)+6*((k+seed)%2),true);
            else {
                Box(center+n*.2f,d*(bay*.47f),n*.02f,lintel,pane);
                Box(center+n*.245f+U*(lintel*.45f),d*(bay*.47f),n*.02f,.08f,gold);
            }
            Box(center+n*.69f+U*(lintel-.09f),d*(bay*.32f),n*.055f,.054f,light);
        }
        for(int i=0;i<=bays;i++)
            Box(mid-width+d*(bay*i)+n*.29f,d*.072f,n*.18f,lintel,C(back));
        var beam=mid+U*lintel;
        Box(beam-U*.07f,width,n*.84f,.12f,gold);
        Box(beam,width,n*.375f,band,C(back));
        Box(beam+U*band,width,n*.41f,.078f,gold);
        var text=place.style switch {
            "max"=>"max", "pantaloons"=>"Pantaloons", "trends" when place.name=="Reliance Trends"=>"TRENDS",
            "pvr"=>"PVR CINEMAS", _=>place.name.ToUpperInvariant()
        };
        var face=beam+U*(band*.5f)+n*.405f;
        float inset=pharmacy||coffee?Min(half*.36f,band*1.12f):0;
        if(inset>0)TradeEmblem(face+d*(inset*.52f-half)+n*.055f,d,n,inset*.92f,pharmacy?3:0);
        RaisedSign(face+d*(inset*.5f),n,half*1.93f-inset,band*.96f,text,ink,back);
        if(cinema||place.style=="bilal"){
            int bulbs=CeilToInt(half*4);
            for(int i=0;i<bulbs;i++)
                Box(beam-width+d*((i+.5f)*2*half/bulbs)+n*.845f-U*.061f,d*.042f,n*.031f,.08f,light);
        }
        float start=lintel+band+.09f;
        if(!special||mall){
            if(!mall&&(food||seed%4==0)&&half>2.5f){
                var eave=beam+n*.76f;
                int stripes=2*RoundToInt(half/.52f)+1;
                var stripe=d*(2*half/stripes);
                for(int j=0;j<stripes;j++){
                    var a=eave-width+stripe*j;
                    var b=a+n*.54f-U*.29f;
                    var cloth=C(j%2==0?back:food?0xffdca3:trim);
                    Quad(a,a+stripe,b+stripe,b,cloth);
                    Quad(b,b+stripe,b+stripe-U*.14f,b-U*.14f,cloth);
                }
            }
            ShopUpper(place,mid,d,n,half,start,height,back,trim,seed);
            return;
        }
        float rise=Min(height-start,place.style=="bilal"?4.1f:22);
        if(rise<1)return;
        var upper=mid+U*start;
        Box(upper,width,n*.115f,rise,C(place.style=="pothys"?0xf5ebd6:0x243039));
        int windows=Max(3,CeilToInt(half*(.63f+.12f*(seed%5))));
        float unit=half*2/windows;
        int floors=Max(1,RoundToInt(rise/3.4f));
        float step=rise/floors;
        for(int i=0;i<windows;i++){
            var strip=upper-width+d*(unit*(i+.5f));
            for(int j=0;j<floors;j++){
                var foot=strip+U*(step*j);
                bool panel=place.style=="saravana stores"&&(i+j+seed)%4==0;
                Box(foot+U*.21f+n*.15f,d*(unit*.45f),n*.03f,step*.8f,
                    place.style=="bilal"?C(i%3==0?0xcf8b43:0xffc975,4):panel?C(back):pane);
                if(panel)for(int k=1;k<=4;k++)
                    Box(foot+U*(step*k*.17f)+n*.22f,d*(unit*.36f),n*.025f,.065f,gold);
                if(place.style=="trends"||place.style=="pantaloons")
                    Box(foot+U*step*.54f+n*.23f,d*(unit*.5f),n*.09f,.15f,C(back));
                Box(foot+n*.22f,d*(unit*.5f),n*.1f,.17f,C(back));
            }
            Box(strip-d*(unit*.5f)+n*.23f,d*.053f,n*.13f,rise,gold);
        }
        for(int s=-1;s<=1;s+=2){
            var edge=upper+width*(s*.96f);
            Box(edge,d*(half*.045f),n*.38f,rise,C(back));
            Box(edge+n*.405f,d*.043f,n*.03f,rise,light);
        }
        Box(upper+U*rise,width,n*.48f,.18f,gold);
        if(rise>7&&half>4){
            var crown=upper+U*(rise-2.24f);
            Box(crown,width,n*.43f,2.24f,C(back));
            RaisedSign(crown+n*.46f+U*1.12f,n,half*1.91f,2.18f,text,ink,back);
        }
    }
    void DrawStops(Vector2Int key){
        if(!roadside.TryGetValue(key,out var list))return;
        foreach(var p in list){
            var mid=V(p.fx,p.fz);var n=Forward(p.facing);var d=Vector3.Cross(n,U);
            if(IsDealer(p)){DealerPavilion(p,mid,d,n);continue;}
            if(!p.group.StartsWith("Bus ")){RoadsideSign(p,mid,d,n);continue;}
            bool shelter=p.span>3;
            var w=d*(p.span*.5f);
            var teal=C(0x095554);var yellow=C(0xfbb742);
            solid=true;
            if(shelter){
                for(int side=-1;side<=1;side+=2){
                    var post=mid+w*(side*.92f)-n*.64f;
                    Box(post,d*.092f,n*.11f,2.84f,metal);
                    Box(post,d*.16f,n*.21f,.32f,cement);
                    Box(post+U*2.56f+n*.56f,d*.07f,n*.94f,.09f,teal);
                }
                Box(mid-n*.39f+U*.42f,d*1.83f,n*.245f,.09f,teal);
                Box(mid-n*.69f+U*.56f,d*1.83f,n*.05f,.37f,teal);
                for(int j=-1;j<=1;j++)Box(mid-n*.39f+d*(j*1.64f),d*.065f,n*.17f,.43f,metal);
            }else Box(mid,d*.066f,n*.066f,2.52f,metal);
            solid=false;
            if(shelter){
                Box(mid-n*.7f+U*1.09f,w*.89f,n*.05f,1.23f,pane);
                Box(mid+U*2.82f,w,n*.94f,.115f,teal);
                Box(mid+U*2.95f,w,n*.95f,.045f,yellow);
            }
            var face=mid+U*2.31f+n*(shelter?.82f:0);
            Box(face,w,n*.115f,.58f,teal);
            Box(face,w,n*.124f,.055f,yellow);
            Fascia(face+U*.32f+n*.13f,n,p.span*.98f,.49f,p.name.ToUpperInvariant(),0xffffff,0x095554,true);
            if(shelter)Fascia(mid-n*.62f+U*1.71f,n,2.03f,.53f,"BUS STOP",0x193338,0xffbd42,true,p.logo);
        }
    }
}
