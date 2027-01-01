using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Catalogue rows refer to the actual objects on the stands, or an import
    // index. Keep the list lightweight even for large local vehicle libraries.
    readonly struct DealerRow {
        public readonly string mesh,name;
        public readonly Color32 paint;
        public readonly bool bike;
        public readonly int import;
        public DealerRow(string mesh,string name,Color32 paint,bool bike,int import=-1){
            this.mesh=mesh;this.name=name;this.paint=paint;this.bike=bike;this.import=import;
        }
    }
    readonly List<DealerRow> dealerRows=new();
    readonly List<GameObject> dealerHidden=new();
    readonly Dictionary<(int size,Color ink,bool bold),GUIStyle> dealerFonts=new();
    readonly DealerRow[] dealerStock=new DealerRow[3];
    GameObject dealerStockRoom;
    GUIStyle dealerField;
    MaterialPropertyBlock dealerPaint;
    int activeImport=-1;
    string dealerCount="";
    static readonly string[] displayLines={"BMW","Audi","MINI","Skoda","Maruti Suzuki","Hyundai","Mercedes-Benz","Tata",
        "Nissan","TVS","Royal Enfield","Honda","Yamaha","KTM","BMW Motorrad"};
    bool dealerBrowsing,dealerImports;
    int dealerFilter,dealerChoice,openedCatalogue;
    string dealerQuery="";
    Vector2 dealerScroll;
    MeshFilter dealerPreview;
    float dealerAngle;
    static readonly Color dealerSlate=new(.045f,.107f,.126f,.98f);
    static readonly Color dealerMuted=new(.69f,.8f,.81f);

    Transform DealerObject(int i){
        var at=DealerStand(i)+U*.182f;
        foreach(Transform child in room.transform)
            if((child.localPosition-at).sqrMagnitude<.004f&&child.TryGetComponent<MeshFilter>(out _))return child;
        return null;
    }
    DealerRow DealerStock(int i){
        if(dealerStockRoom!=room){
            dealerStockRoom=room;
            var p=visiting.place;
            for(int j=0;j<3;j++){
                var obj=DealerObject(j);
                dealerStock[j]=new DealerRow(ExhibitMesh(p.dealer,j),obj?obj.name:p.dealer,DisplayPaint(p.dealer,j),!SellsCars(p));
            }
        }
        return dealerStock[i];
    }
    int NearestExhibit(){
        int best=-1;
        float gap=2.4f;
        bool car=SellsCars(visiting.place);
        for(int i=0;i<3;i++){
            var delta=feet-DealerStand(i);
            if(Abs(delta.y)>.55f)continue;
            float x=Max(0,Abs(delta.x)-(car?2.19f:1.44f));
            float z=Max(0,Abs(delta.z)-(car?2.91f:1.6f));
            float distance=Sqrt(x*x+z*z);
            if(distance<gap){gap=distance;best=i;}
        }
        return best;
    }
    void OpenDealerBrowser(int stand=0){
        if(!room||visiting.use!=Space.Dealer||dealerBrowsing)return;
        dealerBrowsing=true;
        openedCatalogue=Time.frameCount;
        Cursor.lockState=CursorLockMode.None;
        var first=DealerObject(0);
        if(first)dealerHidden.Add(first.gameObject);
        foreach(Transform child in room.transform){
            if(!child.TryGetComponent<Canvas>(out _))continue;
            if((child.localPosition-DealerStand(0)).sqrMagnitude<10 || child.localPosition.z>2&&child.localPosition.y<2)
                dealerHidden.Add(child.gameObject);
        }
        foreach(var go in dealerHidden)go.SetActive(false);
        var body=new GameObject("Showroom turntable");
        body.transform.SetParent(room.transform,false);
        dealerPreview=body.AddComponent<MeshFilter>();
        body.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        SetDealerTab(false,stand);
    }
    void ClearDealerPreview(){
        if(!dealerBrowsing)return;
        dealerBrowsing=false;
        if(dealerPreview){
            dealerPreview.gameObject.SetActive(false);
            dealerPreview.sharedMesh=null;
            Destroy(dealerPreview.gameObject);
        }
        activeImport=-1;
        dealerPaint?.Clear();
        dealerPreview=null;
        foreach(var go in dealerHidden)if(go)go.SetActive(true);
        dealerHidden.Clear();dealerRows.Clear();
        Cursor.lockState=review?CursorLockMode.None:CursorLockMode.Locked;
        if(room)IndoorView();
    }
    void SetDealerTab(bool special,int stand=0){
        dealerImports=special;dealerFilter=0;dealerQuery="";
        FilterDealerList(stand);
    }
    void FilterDealerList(int index=0){
        dealerRows.Clear();dealerScroll=Vector2.zero;
        var terms=NormalizeQuery(dealerQuery).Split(' ',System.StringSplitOptions.RemoveEmptyEntries);
        void Include(DealerRow row){
            if(dealerFilter==1&&row.bike||dealerFilter==2&&!row.bike)return;
            if(terms.Length>0){
                string name=NormalizeQuery(row.name);
                foreach(string term in terms)if(!name.Contains(term))return;
            }
            dealerRows.Add(row);
        }
        if(dealerImports){
            for(int i=0;i<imports.Count;i++){
                var item=imports[i];
                Include(new DealerRow(item.mesh,item.name,C(0xe4e8e9),item.bike,i));
            }
            foreach(var brand in displayLines)
                Include(new DealerRow("Show-"+brand,brand+" "+Stock(brand).model,DisplayPaint(brand,0),!SellsCars(brand)));
        }else for(int i=0;i<3;i++)Include(DealerStock(i));
        dealerCount=dealerRows.Count+(dealerRows.Count==1?" choice":" choices")+"     /     Up, down to select     /     Tab to switch";
        dealerChoice=-1;
        SelectExhibit(index);
    }
    void SelectExhibit(int i){
        if(!dealerPreview)return;
        if(dealerRows.Count==0){
            activeImport=-1;dealerChoice=-1;dealerPreview.sharedMesh=null;return;
        }
        i=Clamp(i,0,dealerRows.Count-1);
        if(dealerChoice==i)return;
        dealerChoice=i;
        var row=dealerRows[i];
        if(row.import>=0&&activeImport==row.import&&dealerPreview.sharedMesh)return;
        activeImport=row.import;
        var mesh=row.import>=0?ImportMesh(imports[row.import]):models[row.mesh];
        dealerPreview.sharedMesh=mesh;
        if(!mesh)return;
        dealerPaint??=new MaterialPropertyBlock();
        dealerPaint.Clear();
        dealerPaint.SetColor("_Paint",row.paint);
        if(!row.bike)dealerPaint.SetVector("_CarState",new Vector4(0,0,0,2));
        var target=dealerPreview.GetComponent<Renderer>();
        target.SetPropertyBlock(dealerPaint);
        ApplyBodyTexture(target,row.mesh);
        dealerAngle=row.bike?237:216;
        PoseExhibit();
    }
    void PoseExhibit(){
        if(!dealerPreview||!dealerPreview.sharedMesh)return;
        var bounds=dealerPreview.sharedMesh.bounds;
        var body=dealerPreview.transform;
        // Centre the bounding box on the display, even for off-origin imports.
        float length=Max(.01f,Max(bounds.size.x,bounds.size.z));
        float scale=Min(1,Min((SellsCars(visiting.place)?5.3f:2.75f)/length,3.3f/Max(.01f,bounds.size.y)));
        body.localScale=Vector3.one*scale;
        body.localRotation=Quaternion.Euler(0,dealerAngle,0);
        var center=DealerStand(0)+U*(.182f+scale*bounds.extents.y);
        body.localPosition=center-body.localRotation*(bounds.center*scale);
        var aim=room.transform.TransformPoint(center);
        float span=Clamp(scale*bounds.extents.magnitude,.72f,2.95f);
        float edge=Tan(cam.fieldOfView*Deg2Rad*.5f);
        float distance=Clamp(span*1.4f/edge,1.85f,6.9f);
        var eye=aim+(U*.24f-N)*distance;
        var pose=Quaternion.LookRotation(aim-eye);
        // The right column occupies 400 design pixels. Shift the sight line
        // so the vehicle is centred in the remaining viewport.
        var offset=Atan(400*Min(cam.aspect/1280f,1f/720f)*edge)*Rad2Deg;
        cam.transform.SetPositionAndRotation(eye,Quaternion.AngleAxis(offset,U)*pose);
    }
    void ChooseExhibit(){
        if(dealerChoice<0||!dealerPreview||!dealerPreview.sharedMesh)return;
        var row=dealerRows[dealerChoice];
        TakeVehicle(row.mesh,row.name,row.paint,row.bike);
    }
    bool DealerInput(Keyboard kb,Mouse mouse){
        if(visiting.use!=Space.Dealer)return false;
        if(!dealerBrowsing){
            int nearby=NearestExhibit();
            if(kb.fKey.wasPressedThisFrame&&nearby>=0){
                var stock=DealerStock(nearby);
                TakeVehicle(stock.mesh,stock.name,stock.paint,stock.bike);
                return true;
            }
            if(kb.eKey.wasPressedThisFrame){OpenDealerBrowser(Max(0,nearby));return true;}
            return false;
        }
        if(kb.escapeKey.wasPressedThisFrame){ClearDealerPreview();return true;}
        if(kb.tabKey.wasPressedThisFrame)SetDealerTab(!dealerImports);
        if(kb.enterKey.wasPressedThisFrame||kb.numpadEnterKey.wasPressedThisFrame){
            ChooseExhibit();return true;
        }
        int step=kb.downArrowKey.wasPressedThisFrame?1:kb.upArrowKey.wasPressedThisFrame?-1:0;
        if(step!=0&&dealerRows.Count>0){
            SelectExhibit((dealerChoice+step+dealerRows.Count)%dealerRows.Count);
            float height=Screen.height/baseMatrix.m00-348;
            dealerScroll.y=Clamp(dealerScroll.y,Max(0,51*(dealerChoice+1)-height),51*dealerChoice);
        }
        float spin=(kb.rightArrowKey.isPressed?1:0)-(kb.leftArrowKey.isPressed?1:0);
        dealerAngle+=spin*95*Time.unscaledDeltaTime;
        if(mouse!=null&&mouse.leftButton.isPressed&&mouse.position.ReadValue().x<Screen.width-400*baseMatrix.m00)
            dealerAngle-=mouse.delta.ReadValue().x*.36f;
        PoseExhibit();
        return true;
    }

    GUIStyle DealerFont(int size,Color ink,bool bold=false){
        var key=(size,ink,bold);
        if(!dealerFonts.TryGetValue(key,out var style))
            dealerFonts[key]=style=Style(size,ink,bold);
        return style;
    }
    bool DealerUI(){
        if(visiting.use!=Space.Dealer)return false;
        float w=Screen.width/baseMatrix.m00,h=Screen.height/baseMatrix.m00;
        void Caption(float px,float py,float width,int size,string title,Color ink,bool bold=false){
            GUI.Label(new Rect(px,py,width,size+9),title,DealerFont(size,ink,bold));
        }
        if(!dealerBrowsing){
            int i=NearestExhibit();
            Panel(new Rect(26,25,542,78),dealerSlate);
            Caption(43,34,507,20,visiting.title,mint,true);
            Caption(43,66,508,15,"WASD   Walk      Mouse   Look      E   Browse vehicles      Esc   Leave",paper);
            if(i>=0){
                var item=DealerStock(i);
                Panel(new Rect(26,h-94,512,66),dealerSlate);
                Panel(new Rect(26,h-94,5,66),mint);
                Caption(44,h-84,480,18,item.name,paper,true);
                Caption(44,h-58,480,14,item.bike?"F   Ride this bike":"F   Drive this car",mint);
            }
            return true;
        }
        bool Button(Rect area,string title,bool active=false){
            bool over=area.Contains(Event.current.mousePosition);
            Panel(area,active?mint:over?new Color(.17f,.35f,.37f):new Color(.10f,.21f,.23f));
            var style=DealerFont(15,active?dealerSlate:paper,true);
            style.alignment=TextAnchor.MiddleCenter;
            GUI.Label(area,title,style);
            return TouchMode?Hit(area):GUI.Button(area,"",GUIStyle.none);
        }
        float left=w-400,x=left+20;
        Panel(new Rect(left,0,400,h),dealerSlate);
        Panel(new Rect(left,0,400,4),mint);
        Caption(x,18,360,13,"VROOM    /    SHOWROOM",mint);
        Caption(x,43,360,Min(25,Max(14,580/Max(1,visiting.title.Length))),visiting.title,paper,true);
        if(Button(new Rect(x,90,167,39),"Dealer stock",!dealerImports)){SetDealerTab(false);GUIUtility.ExitGUI();}
        if(Button(new Rect(x+172,90,188,39),"Full collection",dealerImports)){SetDealerTab(true);GUIUtility.ExitGUI();}
        GUI.SetNextControlName("dealer-filter");
        var rect=new Rect(x,141,360,39);
        dealerField??=new GUIStyle(GUI.skin.textField){font=label,fontSize=18,alignment=TextAnchor.MiddleLeft};
        var input=SearchBox(rect,dealerQuery,dealerField);
        if(!TouchMode&&Time.frameCount>openedCatalogue)GUI.FocusControl("dealer-filter");
        if(string.IsNullOrEmpty(input))Caption(x+8,148,325,16,"Search by model or brand",dealerMuted);
        if(input!=dealerQuery){dealerQuery=input;FilterDealerList();}
        if(dealerImports){
            for(int j=0;j<3;j++){
                if(Button(new Rect(x+j*122,191,116,32),j==0?"All":j==1?"Cars":"Bikes",dealerFilter==j)){
                    dealerFilter=j;FilterDealerList();GUIUtility.ExitGUI();
                }
            }
        }else Caption(x,195,350,15,"Select a display model or paint colour",dealerMuted);
        float listHeight=h-348;
        dealerScroll=GUI.BeginScrollView(new Rect(x,238,360,listHeight),dealerScroll,new Rect(0,0,336,Max(listHeight,51*dealerRows.Count)));
        for(int j=Max(0,FloorToInt(dealerScroll.y/51));j<Min(dealerRows.Count,CeilToInt((dealerScroll.y+listHeight)/51)+1);j++){
            var item=dealerRows[j];
            var row=new Rect(0,51*j,336,48);
            bool selected=j==dealerChoice;
            Panel(row,selected?new Color(.11f,.33f,.33f):row.Contains(Event.current.mousePosition)?new Color(.11f,.25f,.27f):new Color(.076f,.16f,.18f));
            if(selected)Panel(new Rect(0,row.y,4,48),mint);
            if(dealerImports)Caption(12,row.y+13,43,12,item.bike?"BIKE":"CAR",dealerMuted,true);
            else{
                var paint=item.paint;paint.a=255;
                Panel(new Rect(14,row.y+12,24,24),paint);
            }
            Caption(54,row.y+10,275,Clamp(485/Max(1,item.name.Length),12,17),item.name,selected?mint:paper,true);
            if(TouchMode?touchPoint.y>=238&&touchPoint.y<238+listHeight&&Hit(new Rect(x,238+row.y-dealerScroll.y,336,48)):GUI.Button(row,"",GUIStyle.none))SelectExhibit(j);
        }
        GUI.EndScrollView();
        Caption(x,h-105,360,13,TouchMode?dealerRows.Count+" choices":dealerCount,dealerMuted);
        if(Button(new Rect(x,h-68,120,43),TouchMode?"Back":"Esc   Back")){ClearDealerPreview();GUIUtility.ExitGUI();}
        bool valid=dealerChoice>=0&&dealerPreview&&dealerPreview.sharedMesh;
        if(valid){
            var row=dealerRows[dealerChoice];
            if(Button(new Rect(x+126,h-68,234,43),row.bike?"Ride bike":"Drive car",true)){
                ChooseExhibit();GUIUtility.ExitGUI();
            }
            Panel(new Rect(24,h-101,left-48,77),dealerSlate);
            Caption(42,h-93,left-88,23,row.name,paper,true);
            Caption(42,h-59,left-88,14,TouchMode?"Swipe to rotate":"Drag to rotate     /     Left and right arrows",mint);
        }else Caption(x+134,h-60,226,15,dealerChoice<0?"No matching vehicles":"Preview unavailable",paper);
        return true;
    }

    bool CheckDealerBrowser(){
        if(!room||visiting.use!=Space.Dealer||dealerBrowsing)return false;
        var before=DealerObject(0);
        OpenDealerBrowser(1);
        try{
            if(dealerRows.Count!=3||dealerChoice!=1||!dealerPreview.sharedMesh)return false;
            if(dealerPreview.sharedMesh!=models[ExhibitMesh(visiting.place.dealer,1)])return false;
            dealerQuery="unmatched-query-983125";FilterDealerList();
            if(dealerChoice!=-1||dealerPreview.sharedMesh)return false;
            SetDealerTab(true);
            if(dealerRows.Count!=imports.Count+displayLines.Length||dealerRows.Count==0||!dealerPreview.sharedMesh)return false;
            var first=dealerPreview.sharedMesh;
            dealerQuery=dealerRows[0].name;FilterDealerList();
            if(dealerChoice!=0||dealerPreview.sharedMesh!=first)return false;
            SetDealerTab(false,2);
            if(dealerChoice!=2||dealerRows.Count!=3)return false;
        }finally{ClearDealerPreview();}
        return before&&before.gameObject.activeSelf&&!dealerBrowsing&&dealerRows.Count==0;
    }
}
