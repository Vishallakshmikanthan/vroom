using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    Texture2D atlas;
    readonly Texture2D[] icons=new Texture2D[6];
    static readonly int[] ordered={3,0,1,5,4,2};
    static readonly string[] captions={"Central","Lighthouse","Schmidt","Ripon","San Thome","Kapaleeshwarar"};
    float zoom=1;
    Vector2 mapCenter=new(.5f,.5f);
    bool dragging;
    int pinID,selection=-1;
    void SelectPlace(int id){selection=id;}
    void ChooseTrip(bool drive){
        int id=selection;if(id<0)return;
        if(southSites.TryGetValue(id,out var preview)){PreviewSouth(preview);return;}
        selection=-1;map=false;tour=false;EndFare(false);
        if(drive){if(mode!=Mode.Drive)ReturnCar();Directions(id);}
        else Arrive(id,true);
    }
    void DestinationCard(float w,float h){
        Panel(new Rect(0,0,w,h),new Color(.014f,.054f,.07f,.91f));
        float x=w*.5f-284,y=h*.5f-154;
        if(southSites.TryGetValue(selection,out var preview)){
            Panel(new Rect(x,y+46,568,216),dark);
            Text(x+29,y+62,507,15,preview.area.ToUpperInvariant()+"    /    SOUTH CHENNAI",mint);
            Text(x+29,y+89,507,25,preview.name,paper,true);
            Text(x+29,y+132,507,16,"Outside the driving map. Explore the surrounding buildings in 3D.",paper);
            Text(x+29,y+158,507,14,$"{13+preview.z/110631.0:F5}° N     {80.2+preview.x/108484.0:F5}° E",mint);
            if(TouchButton(new Rect(x+29,y+200,211,38),"Open 3D preview")){
                PreviewSouth(preview);GUIUtility.ExitGUI();
            }
            if(TouchButton(new Rect(x+451,y+200,85,38),"Back")){selection=-1;GUIUtility.ExitGUI();}
            return;
        }
        var workplace=Workplace(spots[selection]);
        if(workplace!=null)y-=22;
        Panel(new Rect(x,y,568,workplace==null?308:352),new Color(.045f,.129f,.151f));
        Panel(new Rect(x,y,568,4),mint);
        var dest=spots[selection];
        bool branded=!string.IsNullOrEmpty(dest.logo);
        if(branded)LogoCard(dest,new Rect(x+426,y+28,114,63));
        float space=branded?389:507;
        Text(x+29,y+24,space,15,dest.Description.ToUpperInvariant(),mint);
        var title=Style(Min(31,Max(15,(branded?660:870)/Max(1,dest.name.Length))),paper,true);
        title.wordWrap=true;
        GUI.Label(new Rect(x+29,y+49,space,57),dest.name,title);
        if(!string.IsNullOrEmpty(dest.street))Text(x+29,y+130,507,13,dest.street,mint);
        Text(x+29,y+107,515,16,"Road access    "+Metres(Vector3.Distance(dest.Road,dest.Pin))+" from pin     /     "+(network.shortest?"Shortest":"Fastest")+" route",paper);
        for(int i=0;i<2;i++){
            var r=new Rect(x+29+i*262,y+155,248,93);
            var highlight=r.Contains(Event.current.mousePosition);
            Panel(r,highlight?new Color(.12f,.39f,.39f):new Color(.083f,.214f,.246f));
            Text(r.x+15,r.y+11,219,23,i==0?"Drive there":"Spawn there",i==0?mint:new Color(1,.74f,.32f),true);
            Text(r.x+15,r.y+51,220,15,i==0?"Follow directions from your car":"Start at nearby road access",paper);
            if(TouchMode?Hit(r):GUI.Button(r,"",GUIStyle.none)){ChooseTrip(i==0);GUIUtility.ExitGUI();}
        }
        if(!string.IsNullOrEmpty(dest.model)){
            if(TouchButton(new Rect(x+29,y+260,165,32),"View landmark")){
                Arrive(selection);GUIUtility.ExitGUI();
            }
        }
        var entrance=Entrance(dest);
        bool campus=collegeViews.TryGetValue(dest.source,out var site);
        if(campus){
            if(TouchButton(new Rect(x+29,y+260,165,32),dest.group=="Bus stop"?"View circle":site.overview?"View area":"View campus")){
                VisitCollege(selection,site);GUIUtility.ExitGUI();
            }
            if(site.gate!=null&&TouchButton(new Rect(x+210,y+260,126,32),site.gate.overview?"Aerial view":"Main gate")){
                VisitCollege(selection,site.gate);GUIUtility.ExitGUI();
            }
            if(dest.group!="Bus stop"&&!site.overview&&TouchButton(new Rect(x+345,y+260,128,32),"Walk here")){
                WalkCollege(selection,site);GUIUtility.ExitGUI();
            }
        }else if(entrance.span>0&&TouchButton(new Rect(x+29,y+260,165,32),IsDealer(dest)?"View showroom":entrance==dest?"View street":"View mall")){
            StreetView(selection);GUIUtility.ExitGUI();
        }
        if(OutdoorStop(dest)&&TouchButton(new Rect(x+210,y+260,179,32),"Explore on foot")){
            WalkToStop(selection);GUIUtility.ExitGUI();
        }
        if((!campus||site.gate==null)&&PlaceEntry(selection,out var entry)){
            if(TouchButton(new Rect(x+210,y+260,campus?126:179,32),"Explore inside")){
                Arrive(selection,true);OpenInterior(entry);GUIUtility.ExitGUI();
            }
        }else if(!campus&&dest.span<=0&&string.IsNullOrEmpty(dest.model))Text(x+30,y+265,420,15,"Enter    Drive       /       Esc    Back to map",paper);
        if(workplace!=null)WorkplaceActions(workplace,x,y+302);
        if(TouchButton(new Rect(x+483,y+262,56,28),"Back")){selection=-1;GUIUtility.ExitGUI();}
    }
    void DropPin(Vector3 p){
        if(AtSea(p)){Notify("Choose a point on land");return;}
        var node=network.node[network.Nearest(p)];
        spots[pinID]=new Place{name="Map pin",source="local",group="Pin",model="",x=p.x,z=p.z,sx=node.x,sz=node.z};
        SelectPlace(pinID);
    }
    void ZoomMap(Vector2 pos,float factor){
        var next=Clamp(zoom*factor,1,24);
        mapCenter+=pos*(1/zoom-1/next);zoom=next;
    }
    void Link(Vector2 a,Vector2 b,Color c){
        var d=b-a;
        GUIUtility.RotateAroundPivot(Atan2(d.y,d.x)*Rad2Deg,a);
        Panel(new Rect(a.x,a.y,d.magnitude,1.3f),c);GUI.matrix=baseMatrix;
    }
    Font display,label;
    string query="";
    readonly List<int> found=new(),tenantResults=new();
    Vector2 scroll;
    static readonly Color paper=new(.97f,.95f,.87f),mint=new(.14f,1,.82f),dark=new(.022f,.065f,.095f,.94f);
    void SetupGuide(){
        atlas=new Texture2D(2,2);atlas.LoadImage(System.IO.File.ReadAllBytes(FileAt("City.png")));
        display=Resources.Load<Font>("Rajdhani-Bold");label=Resources.Load<Font>("Rajdhani-SemiBold");emblem=Resources.Load<Texture2D>("Vroom");
        for(int i=0;i<6;i++){
            icons[i]=new Texture2D(2,2);
            icons[i].LoadImage(System.IO.File.ReadAllBytes(FileAt("Icons/"+spots[i].model+".png")));
        }
        pinID=spots.Length;System.Array.Resize(ref spots,pinID+1);
        searchText=new string[pinID];
        for(int i=0;i<pinID;i++){
            var p=spots[i];
            // Retain legacy route IDs but show the entry with street access in search.
            if(GenericShop(p))continue;
            if(p.source is "r10230998" or "r10230999" or "w102655671")continue;
            if(p.source is "Q56064045" or "Q3493024" or "Q2844086" or "w393560243" or "w198258763" or "w1542982524")continue;
            string terms=p.group switch {
                "Office" or "Commercial complex"=>" company companies business offices",
                "Industry"=>" factory industrial industries", "Apartment"=>" flats residential apartments",
                "Mall"=>" shopping malls", "Cinema" or "Theatre"=>" movies theatres cinemas",
                "Restaurant" or "Cafe & food"=>" food restaurants", "Shop"=>" shops",_=>""
            };
            if(IsDealer(p)){
                terms+=" "+p.dealer+" vehicle dealership dealers "+(SellsCars(p)?"cars":"bikes motorcycles two wheelers");
                for(int j=0;j<2;j++)terms+=" "+Catalogue(p.dealer,j).label;
            }
            if(p.group=="Pharmacy")terms+=" medical store chemist medicines";
            if(p.logo=="mch")terms+=" coffee shop cafe";
            if(collegeViews.TryGetValue(p.source,out var college))terms+=" campus "+college.terms;
            if(workSites.TryGetValue(p.source,out var office))terms+=" "+office.terms;
            if(employerTerms.TryGetValue(p.source,out var business))terms+=" "+business;
            if(southSites.ContainsKey(i)){
                terms+=" south chennai regional workplaces companies";
                if(p.area!="Potheri"&&p.name!="FLSmidth"&&!p.name.Contains("Valeo")&&!p.name.Contains("Data Patterns"))
                    terms+=" software it";
                if(p.name.Contains("Park")||p.name.Contains("SIPCOT")||p.name.Contains("TCS")||p.name=="Zoho Corporation")
                    terms+=" it parks employment hubs";
            }
            searchText[i]=NormalizeQuery(p.name+" "+p.Description+" "+p.street+terms+(p.logo=="a2b"?" A2B Adyar Ananda Bhavan":""));
        }
        Search();
    }
    string[] searchText;
    static string NormalizeQuery(string value)=>value.ToLowerInvariant().Replace("š","s").Replace(".","").Replace("chrompet","chromepet").Replace("tnagar","t nagar");
    void Search(){
        found.Clear();scroll=Vector2.zero;
        if(query=="regional workplaces"){
            for(int i=0;i<pinID;i++)if(southSites.ContainsKey(i))found.Add(i);
            return;
        }
        if(string.IsNullOrWhiteSpace(query)){
            found.AddRange(tourStops);
            for(int i=0;i<pinID;i++)if(searchText[i]!=null&&string.IsNullOrEmpty(spots[i].model))found.Add(i);
            return;
        }
        var words=NormalizeQuery(query).Split(' ',System.StringSplitOptions.RemoveEmptyEntries);
        tenantResults.Clear();
        for(int i=0;i<pinID;i++){
            if(searchText[i]==null)continue;
            bool match=true;
            foreach(var term in words)if(!searchText[i].Contains(term)){match=false;break;}
            if(!match)continue;
            // Mall and branch names take precedence over matches in a tenant's address.
            (string.IsNullOrEmpty(spots[i].mall)&&!employers.ContainsKey(spots[i].source)&&!southSites.ContainsKey(i)?found:tenantResults).Add(i);
        }
        found.AddRange(tenantResults);
        int sec=found.FindIndex(i=>spots[i].source=="w740106806");
        if(sec>0&&query.ToLowerInvariant().Replace(" ","").Contains("sairam")){
            int id=found[sec];found.RemoveAt(sec);found.Insert(0,id);
        }
    }
    void OpenGuide(){menuOpen=false;selection=-1;map=true;query="";Search();SetCursor();}
    static void Panel(Rect rect,Color c){
        GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    GUIStyle Style(int size,Color color,bool large=false){
        var style=new GUIStyle(GUI.skin.label){font=large?display:label,fontSize=size,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,wordWrap=false};
        style.normal.textColor=color;return style;
    }
    void Text(float x,float y,float w,int size,string value,Color color,bool large=false){
        GUI.Label(new Rect(x,y,w,size+9),value,Style(size,color,large));
    }
    Vector2 UV(Vector3 p)=>new((p.x-west)/(east-west),(p.z-south)/(north-south));
    Rect MapArea(float w,float h){
        float mh=Min(h-115,(w-607)*1.195f),mw=mh*(east-west)/(north-south);
        return new Rect((w+534-mw)/2,63,mw,mh);
    }
    void DrawMap(Rect area,Vector2 center,float span,bool overview,Vector2? hitTest=null){
        var range=new Vector2(span/(east-west)*area.width/area.height,span/(north-south));
        center.x=Clamp(center.x,range.x/2,1-range.x/2);center.y=Clamp(center.y,range.y/2,1-range.y/2);
        var start=center-range/2;

        Vector2 Pixel(Vector3 pt){
            var uv=(UV(pt)-start)/range;
            return new Vector2(area.x+area.width*uv.x,area.y+area.height*(1-uv.y));
        }
        if(hitTest!=null){
            MapControls(area,center,Pixel,hitTest);
            return;
        }
        GUI.DrawTextureWithTexCoords(area,atlas,new Rect(start,range));
        int count=overview&&zoom>5?firstDestination:Min(21,firstDestination);
        for(int i=0;i<count;i++){
            var v=Pixel(spots[i].Pin);if(!area.Contains(v))continue;
            Panel(new Rect(v.x-3,v.y-3,6,6),i==target?Color.yellow:paper);
        }
        if(target>=count&&target<pinID){
            var point=Pixel(spots[target].Pin);
            if(area.Contains(point))Panel(new Rect(point.x-4,point.y-4,8,8),Color.yellow);
        }
        MapRoute(area,Pixel,false);
        if(overview){
            if(TouchMode){
                if(Hit(area)){dragging=false;MapControls(area,center,Pixel,touchPoint);}
                else if(Event.current.type==EventType.Repaint)MapControls(area,center,Pixel);
            }else MapControls(area,center,Pixel);
        }
        if(target==pinID || routing){
            var dest=Pixel(spots[target].Pin);
            if(area.Contains(dest))Panel(new Rect(dest.x-5,dest.y-5,10,10),new Color(1,.63f,.12f));
        }
        var here=Pixel(player);
        if(!area.Contains(here))return;
        GUIUtility.RotateAroundPivot(yaw,here);
        Panel(new Rect(here.x-4,here.y-6,8,13),mint);Panel(new Rect(here.x-2,here.y-10,4,4),paper);
        GUI.matrix=baseMatrix;
    }
    // Reuse the projection and hit regions without depending on a window repaint.
    void TestMapClick(float x,float y){
        DrawMap(MapArea(1280,720),mapCenter,(north-south)/zoom,true,new Vector2(x,y));
        Debug.Log($"CHENNAI map click {x},{y} selected {selection} of {pinID}");
    }
    void MapControls(Rect area,Vector2 center,System.Func<Vector3,Vector2> pixel,Vector2? hitTest=null){
        var e=Event.current;
        var pointer=hitTest??(TouchMode?new Vector2(-500,-500):e.mousePosition);
        mapCenter=center;
        Vector2 frac=new((pointer.x-area.center.x)/area.width,(area.center.y-pointer.y)/area.height);
        bool inside=area.Contains(pointer);
        int hover=-1;
        var visible=new List<int>();
        foreach(int id in ordered)if(area.Contains(pixel(spots[id].Pin)))visible.Add(id);
        float gap=Min(91,(area.height-12)/Max(1,visible.Count));
        float yStart=Clamp(pixel(spots[0].Pin).y-gap*1.6f,area.y+6,area.yMax-gap*visible.Count-6);
        for(int j=0;j<visible.Count;j++){
            int id=visible[j];var pt=pixel(spots[id].Pin);
            var card=new Rect(area.xMax-91,yStart+j*gap,86,gap-4);
            if(zoom>1.4f && pt.x>card.x-30)card.x=area.x+5;
            bool hit=card.Contains(pointer)||(pt-pointer).sqrMagnitude<38;
            if(hit)hover=id;
            if(hitTest!=null)continue;
            var accent=hit||id==target?new Color(1,.72f,.34f):mint;
            Link(pt,new Vector2(card.x>pt.x?card.x:card.xMax,card.center.y),new Color(accent.r,accent.g,accent.b,.69f));
            Panel(new Rect(pt.x-3,pt.y-3,6,6),accent);
            Panel(card,hit?new Color(.11f,.31f,.36f):new Color(.025f,.106f,.138f,.92f));
            var thumb=new Rect(card.x+2,card.y+1,82,card.height-18);
            GUI.color=new Color(1.3f,1.3f,1.3f);GUI.DrawTexture(thumb,icons[id],ScaleMode.ScaleToFit);GUI.color=Color.white;
            GUI.Label(new Rect(card.x,card.yMax-20,card.width,20),captions[id],new GUIStyle(Style(id==5?11:13,accent)){alignment=TextAnchor.MiddleCenter});
        }
        int venue=-1;
        if(query.Length>0 || zoom>=8){
            float best=64;
            foreach(int id in found){
                if(id<firstDestination&&query.Length==0&&spots[id].span<=0&&!OutdoorStop(spots[id]))continue;
                var pt=pixel(spots[id].Pin);
                if(!area.Contains(pt))continue;
                var p=spots[id];
                float size=string.IsNullOrEmpty(p.style)?5:9;
                var tint=workSites.ContainsKey(p.source)||employers.ContainsKey(p.source)?new Color(.76f,.62f,1):p.group switch {
                    "Bus stop" or "Bus terminus"=>mint,"Cinema" or "Theatre"=>new Color(1,.54f,.66f),
                    "Apartment"=>new Color(.56f,.8f,1),"Industry" or "Office"=>new Color(.81f,.64f,1),
                    _=>new Color(1,.75f,.3f)
                };
                if(hitTest==null)Panel(new Rect(pt.x-size/2,pt.y-size/2,size,size),tint);
                float d=(pointer-pt).sqrMagnitude;
                if(d<best){best=d;venue=id;}
            }
        }
        if(hitTest==null && query.Length>0 && found.Count>0){
            var pt=pixel(spots[found[0]].Pin);
            if(area.Contains(pt))Panel(new Rect(pt.x-6,pt.y-6,12,12),mint);
        }
        if(hitTest==null&&inside&&e.type==EventType.ScrollWheel){
            ZoomMap(frac,e.delta.y<0?1.42f:1/1.42f);e.Use();
        }
        if(hitTest==null&&inside&&e.type==EventType.MouseDown&&e.button==0){dragging=false;e.Use();}
        if(hitTest==null&&inside&&e.type==EventType.MouseDrag&&e.button==0){
            dragging=true;mapCenter+=new Vector2(-e.delta.x/area.width,e.delta.y/area.height)/zoom;e.Use();
        }
        if(inside&&(hitTest.HasValue||e.type==EventType.MouseUp&&e.button==0)){
            if(!hitTest.HasValue)e.Use();
            if(dragging){dragging=false;return;}
            if(hover>=0)SelectPlace(hover);
            else if(venue>=0)SelectPlace(venue);
            else{
                var u=center+frac/zoom;
                DropPin(V(Lerp(west,east,u.x),Lerp(south,north,u.y)));
            }
            if(!review)GUIUtility.ExitGUI();
        }
        if(hitTest!=null)return;
        if(inside&&venue>=0&&hover<0){
            var p=spots[venue];float y=pointer.y<area.center.y?area.yMax-67:area.y+5;
            Panel(new Rect(area.x+5,y,area.width-10,61),dark);
            Text(area.x+15,y+3,area.width-25,17,p.name,paper,true);
            Text(area.x+15,y+29,area.width-25,13,p.Description,mint);
        }
        if(hover>=0){
            var preview=new Rect(area.x+8,area.y+8,212,176);
            Panel(preview,dark);
            GUI.DrawTexture(new Rect(preview.x+5,preview.y+2,202,142),icons[hover],ScaleMode.ScaleToFit);
            GUI.Label(new Rect(preview.x,preview.yMax-30,212,24),spots[hover].name,new GUIStyle(Style(14,mint)){alignment=TextAnchor.MiddleCenter});
        }
        if(inside && AtSea(V(Lerp(west,east,center.x+frac.x/zoom),Lerp(south,north,center.y+frac.y/zoom))) && hover<0)
            Text(area.x+8,area.yMax-30,245,15,"Choose a destination on land",paper);
    }
    int displayedMinute=-1;
    string clockText;
    void LightingHUD(float w,float h){
        int minute=(int)(lightHour*60);
        if(displayedMinute!=minute){
            displayedMinute=minute;
            clockText=$"{minute/60:00}:{minute%60:00}";
        }
        Panel(new Rect(w-796,h-60,772,35),dark);
        string weather=weatherMode==WeatherMode.Auto ? "J   Auto weather" :
            weatherMode==WeatherMode.Rain ? "J   Rain" : "J   Clear";
        Text(w-781,h-58,150,16,weather,mint);
        Text(w-625,h-58,345,16,"M   Map      T   Tour      L   Light      H   Hide",mint);
        Text(w-254,h-58,134,16,cycling?"K   Pause time":"K   Cycle time",mint);
        Text(w-105,h-58,76,16,clockText,paper,true);
    }
    Matrix4x4 baseMatrix;
    void OnGUI(){
        if(!ready){LaunchScreen();return;}
        if(spots==null||hidden&&!map&&!dealerBrowsing)return;
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=baseMatrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        if(previewSite!=null){SouthHUD(w);return;}
        if(TouchMode&&!map&&!dealerBrowsing){TouchOverlay(w,h);return;}
        if(TouchMode&&map&&selection<0){
            Panel(new Rect(0,0,w,h),dark);
            if(TouchButton(new Rect(w-164-SafeRight,24,144,62),"CLOSE")){
                map=false;SetCursor();
                GUIUtility.ExitGUI();
            }
        }
        if(room){
            if(DealerUI())return;
            Panel(new Rect(26,25,558,78),dark);
            Text(43,34,530,20,visiting.title,mint,true);
            Text(43,66,530,15,"WASD    Walk       /       Mouse    Look       /       E or Esc    Return outside",paper);
            return;
        }
        if(!map){
            GuideArrows(scale);DriverHUD(w,h);TransitHUD(w,h);PassengerHUD(w,h);WaterHUD(w,h);
            if(routing||tour){
                string name=spots[target].name;
                float d=Vector3.Distance(player,spots[target].Pin);
                Panel(new Rect(26,25,340,84),dark);Panel(new Rect(26,25,4,84),mint);
                Text(45,35,307,14,routing?"ROUTE    /    "+Metres(remaining):"CHENNAI    /    "+Metres(d),mint);
                Text(44,58,307,Min(28,Max(15,610/Max(1,name.Length))),name,paper,true);
            }
            if(routing){
                Panel(new Rect(26,109,392,58),dark);
                Text(44,113,364,17,instruction,mint);
                Text(44,139,340,13,"X   End directions",paper);
            }
            if(!tour)LocationHUD(routing?h-366:25);
            Compass(h);
            Dashboard(w,h);
            if(emblem)GUI.DrawTexture(new Rect(w*.5f-35,15,70,70),emblem);
            string keys=tour?"Left / Right   Change stop     T   Stop tour     F   Drive     M   Search":mode==Mode.Fly?"WASD   Move     Q / E   Height     Shift   Fast     F   Return to car":mode==Mode.Drive?"WASD   Drive     Space   Brake     F   Walk     C   Fly":"WASD   Walk     Shift   Run     F   Enter nearby car     C   Fly";
            if(helpTime>0){Panel(new Rect(w-640,h-98,616,36),dark);Text(w-625,h-95,595,17,keys,paper);}
            LightingHUD(w,h);
            return;
        }
        if(selection>=0){DestinationCard(w,h);return;}
        if(!TouchMode)Panel(new Rect(0,0,w,h),dark);
        const float x=68;
        Text(x,38,470,17,"VROOM     /     CITY GUIDE",mint);
        Text(x,66,490,52,"CHENNAI",paper,true);
        if(workSites.Count>0&&TouchButton(new Rect(x+237,83,117,36),"Workplaces")){
            query="employment hubs";Search();GUI.FocusControl(null);GUIUtility.ExitGUI();
        }
        if(TouchButton(new Rect(x+362,83,117,36),"Marina walk")){
            query=MarinaTrail;Search();GUI.FocusControl(null);GUIUtility.ExitGUI();
        }
        GUI.SetNextControlName("search");
        var input=SearchBox(new Rect(x,142,480,43),query,new GUIStyle(GUI.skin.textField){font=label,fontSize=22,alignment=TextAnchor.MiddleLeft});
        if(!TouchMode)GUI.FocusControl("search");
        if(input!=query){query=input;Search();}
        if(query.Length==0)Text(x+10,148,458,18,"Search companies, areas, shops or stops",new Color(.63f,.72f,.74f));
        float listTop=203;
        if(query=="employment hubs"||query=="regional workplaces"||query=="software companies"||query=="industries"){
            void Filter(int slot,string caption,string search){
                if(TouchButton(new Rect(x+slot*122,194,114,30),caption)){
                    query=search;Search();GUI.FocusControl(null);GUIUtility.ExitGUI();
                }
            }
            Filter(0,"Hubs","employment hubs");Filter(1,"Software","software companies");
            Filter(2,"Industry","industries");Filter(3,"South · 3D","regional workplaces");
            listTop=233;
        }
        float height=h-90-listTop;
        scroll=GUI.BeginScrollView(new Rect(x,listTop,485,height),scroll,new Rect(0,0,458,found.Count*53));
        for(int j=Max(0,FloorToInt(scroll.y/53));j<Min(found.Count,CeilToInt((scroll.y+height)/53)+1);j++){
            int id=found[j];var item=spots[id];var r=new Rect(0,j*53,458,50);
            bool hover=r.Contains(Event.current.mousePosition);
            Panel(r,hover?new Color(.16f,.32f,.35f):new Color(.09f,.17f,.19f));
            bool branded=!string.IsNullOrEmpty(item.logo);
            if(branded)LogoCard(item,new Rect(7,r.y+6,62,38));
            float start=branded?78:13;
            Text(start,r.y+1,370-start,Clamp((branded?510:620)/Max(1,item.name.Length),13,18),item.name,id==target?mint:paper);
            string detail=employers.TryGetValue(item.source,out var host)?host.place.name+"   /   "+host.area:item.Description;
            Text(start,r.y+25,370-start,12,detail.ToUpperInvariant(),mint);
            Text(380,r.y+12,74,15,southSites.ContainsKey(id)?"View 3D":"Select  >",mint);
            if(TouchMode?Hit(new Rect(x,listTop+r.y-scroll.y,458,50))&&touchPoint.y>=listTop&&touchPoint.y<listTop+height:GUI.Button(r,"",GUIStyle.none)){SelectPlace(id);GUIUtility.ExitGUI();}
        }
        GUI.EndScrollView();
        Text(x,h-76,520,16,found.Count+(TouchMode?" places    /    Tap a name for travel options":" places     /     Select a name for travel options     /     Esc to close"),paper);
        if(!TouchMode&&TouchButton(new Rect(x,h-40,90,27),"Quit"))Application.Quit();
        Text(x+112,h-42,145,15,"ROUTE MODE",mint);
        if(TouchButton(new Rect(x+222,h-42,123,29),network.shortest?"Fastest":"●  Fastest"))network.shortest=false;
        if(TouchButton(new Rect(x+352,h-42,123,29),network.shortest?"●  Shortest":"Shortest"))network.shortest=true;
        var area=MapArea(w,h);float mw=area.width;
        Text(area.x,24,mw-138,15,TouchMode?"Tap to pin   /   Drag to pan":"Click to select    /    Scroll to zoom    /    Drag",paper);
        if(TouchButton(new Rect(area.xMax-126,23,34,28),"–"))ZoomMap(Vector2.zero,.62f);
        if(TouchButton(new Rect(area.xMax-90,23,34,28),"+"))ZoomMap(Vector2.zero,1.6f);
        if(TouchButton(new Rect(area.xMax-54,23,54,28),"Reset")){zoom=1;mapCenter=new(.5f,.5f);}
        DrawMap(area,mapCenter,(north-south)/zoom,true);
        Text(area.x,area.yMax+10,mw,14,"© OpenStreetMap contributors   •   openstreetmap.org/copyright",paper);
        Text(area.x,area.yMax+30,mw,13,"Google Open Buildings (ODbL)   •   ESA WorldCover 2021 (CC BY 4.0)",paper);
    }
}
