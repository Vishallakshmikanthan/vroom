using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    static readonly int[] diningPaint={0x713321,0x8f1d2a,0x1e5040,0x35222a,0x78430e,0x164555};
    static int FrontSeed(Place p){
        // Stable across visits, including when the streaming order changes.
        uint hash=17;
        foreach(char c in p.source)hash=unchecked(hash*31+c);
        return (int)(hash%100003);
    }
    static bool IsBuilding(Place p)=>p.group is "Apartment" or "Industry" or "Workshop" or "Office"
        or "Public office" or "Commercial complex" or "Hospital" or "Clinic" or "School" or "College"
        or "University" or "Library" or "Post Office" or "Police" or "Fire Station" or "Museum" or "Hall"
        or "Sports & leisure" or "Courier" or "Hotel" or "Bank";

    void RoadsideSign(Place p,Vector3 mid,Vector3 d,Vector3 n){
        bool fuel=p.group=="Fuel";
        int seed=FrontSeed(p),paint=paintwork[seed%paintwork.Length];
        float h=fuel?3.7f:1.88f+.13f*(seed%4);
        float panel=fuel?1.8f:.86f;
        var face=mid+U*h;
        var w=d*1.05f;
        Box(mid,d*.35f,n*.21f,.29f,cement);
        Box(mid,d*(fuel?.24f:.078f),n*.1f,h,metal);
        Box(face,w,n*.11f,panel,C(paint));
        Box(face+U*panel,w,n*.13f,.075f,C(0xffc760));
        for(int s=-1;s<=1;s+=2)
            Fascia(face+U*(panel*.5f)+n*(s*.125f),n*s,2.02f,panel*.94f,p.name,0xfff6de,paint,true,p.logo);
    }

    void BuildingEntrance(Place p,Vector3 mid,Vector3 d,Vector3 n,float height){
        int seed=FrontSeed(p);
        bool home=p.group=="Apartment",works=p.group is "Workshop" or "Industry";
        bool glass=p.group is "Commercial complex" or "Office" or "Bank" or "Hotel";
        bool health=p.group is "Hospital" or "Clinic";
        int trim=health?0x11685e:works?0x405667:paintwork[seed%paintwork.Length];
        int face=home?palette[(seed/7)%palette.Length]:glass?0x526c7c:works?0xb2b9b7:heritage[seed%heritage.Length];
        float half=p.span*.49f;
        var wing=d*half;
        var edge=C(trim);
        float roof=Min(height,works?14:38);
        float ground=Min(roof*.73f,works?4.35f:3.04f);
        float band=Min(roof-ground,Clamp(half*.21f,.8f,1.68f));
        var sign=mid+U*ground;
        float door=Min(half*.75f,works?3.4f:home?1.12f:1.68f);
        localDoors.Add(StoreDoor(p));
        Box(mid+n*.045f,wing,n*.045f,roof,C(face));
        Box(mid+n*.15f,d*door,n*.06f,ground,works?C(0x74848c):home?C(0x574333):pane);
        if(works){
            for(float y=.19f;y<ground;y+=.28f)Box(mid+n*.23f+U*y,d*door,n*.025f,.03f,iron);
            for(int i=-1;i<=1;i+=2){
                var post=mid+d*(i*(door+.16f))+n*.24f;
                Box(post,d*.14f,n*.15f,ground,iron);
                for(int j=0;j<5;j++)Box(post+n*.16f+U*(j*.36f),d*.14f,n*.02f,.19f,C(0xffb629));
            }
        }else{
            Box(mid+n*.24f,d*.04f,n*.045f,ground,metal);
            for(int i=-1;i<=1;i+=2){
                var post=mid+d*(door*i)+n*.25f;
                Box(post,d*.11f,n*.15f,ground,edge);
                Box(mid+d*(i*.14f)+U*.86f+n*.26f,d*.024f,n*.04f,.57f,cement);
                if(half>door+1.3f){
                    var window=mid+d*(i*(door+half)*.5f)+n*.115f+U*.66f;
                    Box(window,d*((half-door)*.36f),n*.032f,ground-.92f,pane);
                    Box(window+n*.06f,d*.03f,n*.05f,ground-.92f,metal);
                }
            }
        }
        float cap=Min(half,works?5.6f:home?3.95f:6.85f);
        Box(sign-U*.15f,d*cap,n*.78f,.15f,edge);
        Box(sign-U*.14f+n*.8f,d*cap,n*.033f,.058f,C(0xffe4aa,4));
        Box(sign,d*cap,n*.33f,band,edge);
        Fascia(sign+U*(band*.5f)+n*.35f,n,cap*1.94f,band*.94f,p.name,0xfff9e8,trim,true,p.logo);
        float baseY=ground+band;
        if(roof<=baseY+.55f)return;
        int bays=Clamp(RoundToInt(half*2/(home?3.8f:2.2f+.37f*(seed%4))),2,9);
        float unit=2*half/bays;
        int floors=works?1:Max(1,RoundToInt((roof-baseY)/3.35f));
        float level=(roof-baseY)/floors;
        for(int i=0;i<bays;i++){
            var foot=mid-wing+d*((i+.5f)*unit);
            if(works){
                for(int rib=0;rib<4;rib++)
                    Box(foot+d*((rib-1.5f)*unit*.25f)+U*baseY+n*.125f,d*.033f,n*.037f,roof-baseY,metal);
                Box(foot+U*(roof-level*.42f)+n*.19f,d*(unit*.45f),n*.04f,level*.31f,pane);
                continue;
            }
            for(int k=0;k<floors;k++){
                var bay=foot+U*(baseY+k*level);
                if(home&&unit>2.6f&&level>2.5f){
                    Detail(bay+n*.11f,n,unit-.19f,level,(seed+i*3+k/3)%12,false);
                    if((i+seed)%3!=0){
                        Box(bay,d*(unit*.48f),n*.75f,.15f,cement);
                        Box(bay+n*.69f,d*(unit*.48f),n*.06f,.54f,edge);
                        Box(bay+n*.69f+U*.93f,d*(unit*.48f),n*.04f,.058f,metal);
                        for(int s=-1;s<=1;s+=2)Box(bay+n*.69f+d*(s*unit*.44f),d*.045f,n*.04f,.93f,metal);
                    }
                }else{
                    float ratio=glass?.48f:.34f;
                    Box(bay+n*.13f+U*(level*(glass?.07f:.24f)),d*(unit*ratio),n*.035f,level*(glass?.84f:.58f),pane);
                    if(!glass)Box(bay+n*.23f+U*(level*.83f),d*(unit*.39f),n*.32f,.088f,edge);
                }
            }
            if(glass||i%3==seed%3)
                Box(foot-d*(unit*.48f)+n*.22f+U*baseY,d*.064f,n*(glass?.22f:.11f),roof-baseY,edge);
        }
        Box(mid+U*roof,wing,n*.42f,.21f,edge);
    }

    void MallEntrance(Place p,Vector3 mid,Vector3 d,Vector3 n,float half,float height,int seed){
        bool vr=p.source=="w634144271",ea=p.source=="w154030370";
        bool phoenix=p.source=="r15321422",spencer=p.source=="w1128509238";
        int colour=vr?0x9a613b:ea?0xeee7df:phoenix?0x9d1d29:spencer?0xb8ac98:palette[seed%palette.Length];
        int back=spencer?0x27272a:phoenix?0xa5222c:vr||ea?0xffffff:paintwork[seed%paintwork.Length];
        int ink=spencer?0xff5243:phoenix?0xffde9a:ea||vr?0x28252b:0xfff5de;
        float roof=Min(28,height),lintel=Min(4.2f,roof*.42f);
        int count=2*Clamp(RoundToInt(half/(ea?2.3f:spencer?3.5f:2.9f)),2,9);
        float unit=half*2/count;
        var wing=d*half;
        var canopy=mid+U*lintel;
        var trim=C(colour);
        var warm=C(0xffdb91,4);
        localDoors.Add(StoreDoor(p));
        Box(mid,wing,n*.09f,roof,trim);
        // Floor-to-ceiling entrance lights and a pair of double sliding doors.
        for(int i=0;i<count;i++){
            var bay=mid-wing+d*(unit*(i+.5f));
            bool door=Abs(i+.5f-count*.5f)<1;
            Box(bay+n*.16f,d*(unit*.486f),n*.044f,lintel,door?C(0x253744,6):pane);
            Box(bay+n*.235f+U*1.29f,d*(unit*.49f),n*.02f,.085f,cement);
            Box(bay-d*(unit*.5f)+n*.24f,d*.057f,n*.1f,lintel,metal);
            if(door){
                Box(bay+n*.26f,d*.036f,n*.06f,lintel,metal);
                for(int s=-1;s<=1;s+=2)Box(bay+d*(s*.15f)+n*.31f+U*.84f,d*.026f,n*.05f,1.05f,warm);
            }
            if(!door&&i%3==0){
                Box(bay+n*.48f,d*.26f,n*.31f,lintel,trim);
                Box(bay+n*.82f+U*.31f,d*.038f,n*.023f,lintel-.56f,warm);
            }
            var upper=bay+U*lintel;
            if(vr){
                // Recessed colour panels either side of the stepped gateway.
                int[] colours={0x9d4531,0x168779,0xe1973e,0x4a618a,0x9e6138,0xe4c471};
                float course=(roof-lintel)/8;
                for(int k=0;k<8;k++){
                    var cell=upper+n*.16f+U*(k*course);
                    Box(cell,d*(unit*.465f),n*.085f,course*.92f,C(colours[(i*5+k*3+i*k)%6]));
                    Box(cell+n*.105f+U*(course*.31f),d*(unit*.16f),n*.04f,course*.32f,C(0xd4b78a));
                }
            }else if(spencer){
                int floors=Max(2,RoundToInt((roof-lintel)/3.24f));
                float course=(roof-lintel)/floors;
                for(int k=0;k<floors;k++){
                    var row=upper+U*(k*course);
                    Box(row+n*.16f,d*(unit*.47f),n*.08f,course*.65f,C(0x37545d,6));
                    Box(row+n*.3f+U*(course*.67f),d*(unit*.5f),n*.19f,course*.26f,trim);
                }
            }else{
                bool panes=phoenix?Abs(i+.5f-count*.5f)<2:ea?i%6<3:((seed+i)%4!=0);
                if(panes)Box(upper+n*.16f,d*(unit*.48f),n*.06f,roof-lintel,pane);
                else for(int k=0;k<6;k++)
                    Box(upper+n*.15f+U*(k*(roof-lintel)/6),d*(unit*.49f),n*.045f,.075f,metal);
                if(ea||!phoenix&&seed%2==0)
                    Box(upper-d*(unit*.5f)+n*.33f,d*(ea?.13f:.071f),n*.31f,roof-lintel,trim);
            }
        }
        Box(canopy-U*.24f,wing,n*1.04f,.24f,metal);
        Box(canopy-U*.14f+n*1.05f,wing,n*.06f,.08f,warm);
        Box(mid+U*roof,wing,n*.49f,.21f,trim);
        if(vr){
            float course=(roof-lintel)/8;
            for(int k=0;k<8;k++){
                var row=canopy+U*(k*course);
                var span=wing*(.55f-k*.044f);
                Box(row+n*.33f,span,n*.19f,course,C(0xc9965a));
                Box(row+n*.45f,span*1.04f,n*.2f,.18f,C(0xf0d89b));
                for(int j=-2;j<=2;j++)
                    Box(row+span*(j*.39f)+n*.54f+U*(course*.28f),span*.105f,n*.1f,course*.51f,C(0x765034));
            }
        }
        float signH=Min(roof-lintel-.15f,ea?3.55f:vr?2.74f:2.3f);
        float signHalf=half*(ea?.32f:vr?.46f:phoenix?.64f:.57f);
        var sign=canopy+n*.81f;
        Box(sign,d*signHalf,n*.15f,signH,C(back));
        Fascia(sign+n*.18f+U*(signH*.5f),n,signHalf*1.97f,signH*.96f,
               p.name.ToUpperInvariant(),ink,back,true,p.logo);
        if(!mallShops.TryGetValue(p.source,out var shops))return;
        int placed=0;
        foreach(var shop in shops){
            if(string.IsNullOrEmpty(shop.logo))continue;
            int side=placed%2==0?-1:1;
            float y=lintel+.38f+(placed/2)*2.54f;
            if(y+2.2f>roof)break;
            var board=mid+wing*(side*.82f)+n*.71f+U*y;
            Box(board,wing*.145f,n*.085f,2.18f,iron);
            Fascia(board+n*.105f+U*1.09f,n,half*.28f,2.04f,shop.name,ink,back,true,shop.logo);
            if(++placed==6)break;
        }
    }

    void ShopUpper(Place p,Vector3 mid,Vector3 d,Vector3 n,float half,float start,float height,int back,int trim,int seed){
        bool mall=p.group=="Mall";
        var wing=d*half;
        var basePoint=mid+U*start;
        float rise=Min(height-start,mall?26:15);
        if(rise<.65f)return;
        int bays=Clamp(RoundToInt(half*2/(2.25f+.42f*(seed%5))),2,13);
        float step=2*half/bays;
        int floors=Max(1,RoundToInt(rise/(mall?4.6f:3.32f)));
        float level=rise/floors;
        var colour=C(mall?back:palette[(seed/3)%palette.Length]);
        Box(basePoint,wing,n*.06f,rise,colour);
        for(int i=0;i<bays;i++){
            var foot=basePoint-wing+d*((i+.5f)*step);
            for(int j=0;j<floors;j++){
                var ledge=foot+U*(j*level);
                if(mall||seed%3==0)
                    Box(ledge+U*(level*.09f)+n*.12f,d*(step*.47f),n*.04f,level*.82f,pane);
                else if(level>2.3f)
                    Detail(ledge+n*.08f,n,step-.18f,level,(seed+2*i+j)%12,false);
                if(!mall&&seed%3==1)
                    Box(ledge+n*.23f,d*(step*.5f),n*.31f,.18f,cement);
            }
            if(mall||seed%3==0){
                float depth=mall?.24f+.14f*((i+seed)%3):.16f;
                Box(foot-d*(step*.49f)+n*.18f,d*(mall?.13f:.06f),n*depth,rise,C(trim));
            }
        }
        Box(basePoint+U*rise,wing,n*.58f,.18f,C(trim));
        if(mall&&rise>3.5f){
            float signH=Min(4.5f,rise*.55f);
            var plate=basePoint+U*(rise-signH-.3f)+n*.68f;
            Box(plate,wing*.74f,n*.16f,signH,C(back));
            Fascia(plate+U*(signH*.5f)+n*.18f,n,half*1.45f,signH*.94f,p.name.ToUpperInvariant(),0xffedbf,back,true,p.logo);
        }
    }
}
