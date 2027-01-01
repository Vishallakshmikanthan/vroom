using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    Texture2D emblem;
    bool menuOpen;
    Vector2 lookDrag,stick,touchPoint,touchOrigin;
    bool tapPending;
    TouchScreenKeyboard searchKeyboard;
    bool testingTouch;
    bool TouchMode=>testingTouch||Application.isMobilePlatform||Touchscreen.current!=null&&Keyboard.current==null;
    float PadScale=>Min(Screen.width/1280f,Screen.height/720f);
    float SafeLeft=>Screen.safeArea.xMin/PadScale;
    float SafeRight=>(Screen.width-Screen.safeArea.xMax)/PadScale;
    static readonly Color glass=new(.025f,.067f,.095f,.82f),hudRim=new(.72f,.93f,1,.52f);
    Vector2 StickCenter(float h)=>new(SafeLeft+164,h-162);
    Rect ThumbPad(int i,float w,float h){
        float l=SafeLeft+46,r=w-SafeRight-46;
        return i switch{
            Left=>new(l,h-213,119,119),Right=>new(l+133,h-213,119,119),
            Gas=>new(r-117,h-259,117,175),Stop=>new(r-245,h-213,113,129),
            Back=>new(r-356,h-181,94,97),Horn=>new(r-232,h-306,96,74),
            Door=>new(r-123,154,119,66),LightPad=>new(r-251,154,118,66),
            _=>default
        };
    }
    bool ReadTouchActions(){
        heldPads=pressedPads=0;stick=lookDrag=Vector2.zero;tapPending=false;
        var screen=Touchscreen.current;
        if(screen==null)return false;
        float scale=PadScale,w=Screen.width/scale,h=Screen.height/scale;
        var primary=screen.primaryTouch;
        Vector2 Local(Vector2 v)=>new(v.x/scale,h-v.y/scale);
        touchPoint=Local(primary.position.ReadValue());
        if(primary.press.wasPressedThisFrame)touchOrigin=touchPoint;
        if(primary.press.wasReleasedThisFrame&&(touchPoint-touchOrigin).sqrMagnitude<22*22)tapPending=true;
        if(previewSite!=null){
            if(primary.press.isPressed){
                Vector2 delta=primary.delta.ReadValue()/scale;
                bearing+=delta.x*.24f;elevation=Clamp(elevation-delta.y*.18f,12,86);OrbitSouth();
            }
            return true;
        }
        if(map||dealerBrowsing){
            if(primary.press.isPressed){
                var delta=primary.delta.ReadValue()/scale;
                if(map&&selection<0){
                    var area=MapArea(w,h);
                    if(area.Contains(touchOrigin))mapCenter-=delta/new Vector2(area.width,area.height)/zoom;
                    else if(touchOrigin.x<570&&touchOrigin.y>195)scroll.y=Max(0,scroll.y+delta.y);
                }else if(dealerBrowsing){
                    if(touchOrigin.x>w-400)dealerScroll.y=Max(0,dealerScroll.y+delta.y);
                    else {dealerAngle+=delta.x*.29f;PoseExhibit();}
                }
            }
            return true;
        }
        if(menuOpen){SoundHorn(false,Time.unscaledDeltaTime);return true;}
        foreach(var finger in screen.touches){
            if(!finger.press.isPressed&&!finger.press.wasPressedThisFrame)continue;
            var p=Local(finger.position.ReadValue());
            var origin=Local(finger.startPosition.ReadValue());
            bool onPad=false;
            if(!room&&!tour){
                for(int i=0;i<8;i++){
                    if(!PadVisible(i)||!ThumbPad(i,w,h).Contains(p))continue;
                    heldPads|=1<<i;
                    if(finger.press.wasPressedThisFrame)pressedPads|=1<<i;
                    onPad=true;
                }
            }
            if(onPad)continue;
            if((room||mode!=Mode.Drive)&&origin.x<SafeLeft+350&&origin.y>h-320){
                var d=p-StickCenter(h);
                stick=Vector2.ClampMagnitude(new Vector2(d.x,-d.y)/72,1);
            }else if(origin.y>130&&origin.x>SafeLeft+260&&origin.x<w-SafeRight-220)
                lookDrag+=finger.delta.ReadValue()*.14f;
        }
        return false;
    }
    bool Hit(Rect r){
        if(!tapPending||Event.current.type!=EventType.Repaint||!r.Contains(touchPoint))return false;
        tapPending=false;return true;
    }
    void Glass(Rect r,Color color,float radius=16){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    void CenterText(Rect r,string text,int size,Color color){
        GUI.Label(r,text,new GUIStyle(Style(size,color,true)){alignment=TextAnchor.MiddleCenter});
    }
    bool TouchButton(Rect r,string title,bool accent=false){
        if(!TouchMode)return GUI.Button(r,title);
        Glass(r,accent?mint:hudRim,Min(15,r.height/3));
        if(!accent)Glass(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),dark,Min(14,r.height/3));
        CenterText(r,title,Min(24,Min((int)(r.height*.65f),(int)(r.width*1.8f/Max(1,title.Length)))),accent?dark:paper);
        return Hit(r);
    }
    string SearchBox(Rect r,string value,GUIStyle style){
        if(!TouchMode)return GUI.TextField(r,value,64,style);
        Glass(r,new Color(.08f,.17f,.22f));
        Text(r.x+12,r.y+5,r.width-22,22,value,paper);
        if(Hit(r))searchKeyboard=TouchScreenKeyboard.Open(value,TouchScreenKeyboardType.Default,false,false,false,false,"Search",64);
        if(searchKeyboard!=null){
            if(searchKeyboard.status!=TouchScreenKeyboard.Status.Canceled)value=searchKeyboard.text;
            if(searchKeyboard.status!=TouchScreenKeyboard.Status.Visible)searchKeyboard=null;
        }
        return value;
    }
    void TouchOverlay(float w,float h){
        float l=SafeLeft+32,r=w-SafeRight-32;
        if(room){
            Glass(new Rect(l,26,520,70),dark);
            Text(l+19,41,482,28,visiting.title,paper,true);
            if(TouchButton(new Rect(r-146,26,146,70),"LEAVE")){CloseInterior();return;}
            if(visiting.use==Space.Dealer){
                if(TouchButton(new Rect(r-370,26,210,70),"SHOWROOM",true)){OpenDealerBrowser(Max(0,NearestExhibit()));return;}
            }
        }else{
            GuideArrows(PadScale);
            Compass(h);
            if(Hit(new Rect(l-24,20,202,212))||TouchButton(new Rect(l+3,206,147,53),"MAP",true)){
                OpenGuide();return;
            }
            Glass(new Rect(l+176,32,329,82),glass);
            string place=routing||tour?spots[target].name:locality.name;
            Text(l+194,40,292,Min(29,Max(16,555/Max(1,place.Length))),place,paper,true);
            Text(l+194,76,292,19,routing?Metres(remaining):street.Length>0?street:"CHENNAI",mint);
            if(routing) {Glass(new Rect(l+176,119,329,47),glass);Text(l+190,129,304,18,instruction,paper);}
            if(emblem)GUI.DrawTexture(new Rect(w*.5f-39,22,78,78),emblem);
            if(TouchButton(new Rect(r-121,32,121,80),"MENU"))menuOpen=!menuOpen;
            if(menuOpen){TouchMenu(w,h);return;}
            if(tour){
                if(TouchButton(new Rect(w/2-253,h-123,140,82),"PREV")){ChangeStop(-1);return;}
                if(TouchButton(new Rect(w/2-101,h-123,202,82),"DRIVE",true)){tour=false;ReturnCar();return;}
                if(TouchButton(new Rect(w/2+113,h-123,140,82),"NEXT")){ChangeStop(1);return;}
                return;
            }
            if(mode==Mode.Drive){
                var dial=new Rect(r-397,32,262,105);
                Glass(dial,glass);
                int speed=RoundToInt(Abs(velocity)*3.6f);
                Text(dial.x+17,41,122,58,speed.ToString("000"),paper,true);
                Text(dial.x+132,66,65,20,"KM/H",mint,true);
                var gear=new Rect(dial.x+194,48,51,51);
                Glass(gear,mint,12);CenterText(gear,velocity<-.2f?"R":speed==0?"N":"D"+DriveGear,28,dark);
                float rev=Clamp01(Abs(velocity)/powertrain.ShiftSpeed(DriveGear));
                for(int j=0;j<18;j++)Glass(new Rect(dial.x+16+13*j,116,10,7),j<=rev*17?(j>=15?new Color(1,.35f,.22f):mint):hudRim,2);
                if(passenger>=0||routing){
                    if(TouchButton(new Rect(w/2-127,h-112,254,67),passenger>=0?"END FARE":"END ROUTE")){routing=false;EndFare(false);}
                }else if(nearPerson>=0&&Abs(velocity)<1){
                    if(TouchButton(new Rect(w/2-138,h-112,276,67),"PICK UP PASSENGER",true))OfferRide();
                }
                if(stranded||waterDepth>.05f){
                    if(TouchButton(new Rect(w/2-117,h-199,234,65),"RECOVER",true))RecoverVehicle();
                }
            }else if(mode==Mode.Walk&&NearbyEntrance(out var entry)){
                if(TouchButton(new Rect(r-328,h-197,312,89),"ENTER  "+entry.title,true)){OpenInterior(entry);return;}
            }
            for(int i=0;i<8;i++){
                if(!PadVisible(i))continue;
                var box=ThumbPad(i,w,h);
                bool active=Down(i)||i==LightPad&&beams;
                Color ink=active?dark:i==Gas?mint:paper;
                float radius=i==Left||i==Right?62:22;
                Glass(box,active||i==Gas?mint:hudRim,radius);
                Glass(new Rect(box.x+2,box.y+2,box.width-4,box.height-4),active?mint:glass,radius-2);
                string caption=i switch{
                    Door=>mode==Mode.Drive?"EXIT":mode==Mode.Fly?"DRIVE":"ENTER",
                    LightPad=>beams?"LIGHTS ON":"LIGHTS",Horn=>"HORN",
                    Gas=>"GO",Back=>"REV",Stop=>"BRAKE",Left=>"<",_=>">"};
                CenterText(box,caption,i==Left||i==Right?69:i==Gas?42:i==Stop?27:22,ink);
                if(i==Gas||i==Stop)Glass(new Rect(box.x+24,box.yMax-29,box.width-48,5),active?dark:i==Gas?mint:new Color(1,.42f,.27f),2);
            }
            if(Time.time<noticeUntil){Glass(new Rect(w/2-220,h-245,440,52),glass);CenterText(new Rect(w/2-220,h-245,440,52),notice,20,paper);}
        }
        if(room||mode!=Mode.Drive){
            var center=StickCenter(h);
            Glass(new Rect(center.x-95,center.y-95,190,190),glass,95);
            center+=new Vector2(stick.x,-stick.y)*56;
            Glass(new Rect(center.x-38,center.y-38,76,76),mint,38);
            CenterText(new Rect(w/2-170,h-88,340,52),"DRAG TO LOOK",22,paper);
        }
    }
    void ChangeStop(int delta){
        Arrive(tourStops[(tourStops.IndexOf(target)+delta+tourStops.Count)%tourStops.Count]);
        tour=true;shotTime=0;SetCursor();
    }
    void TouchMenu(float w,float h){
        float x=w/2-356,y=h/2-208;
        Glass(new Rect(x,y,712,416),dark,28);
        Text(x+30,y+19,530,34,"QUICK CONTROLS",paper,true);
        string[] items={"MAP","TOUR","DRIVE","WEATHER","LIGHTING",cycling?"PAUSE TIME":"RUN CLOCK","RESET","FLY","CLOSE"};
        for(int i=0;i<items.Length;i++){
            if(!TouchButton(new Rect(x+28+(i%3)*224,y+78+(i/3)*108,208,90),items[i],i==0))continue;
            menuOpen=false;
            switch(i){
                case 0:OpenGuide();break;
                case 1:Arrive(0);tour=true;shotTime=0;break;
                case 2:tour=false;ReturnCar();break;
                case 3:ChangeWeather();break;
                case 4:SwitchLight();break;
                case 5:cycling=!cycling;break;
                case 6:Arrive(target,true);break;
                case 7:tour=false;player=cam.transform.position;mode=Mode.Fly;pitch=8;velocity=0;break;
            }
            SetCursor();return;
        }
    }
}
