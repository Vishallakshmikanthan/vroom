using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // The tile reader triangulates the original roof (including its courtyards).
    // Only the mapped exterior walls participate in the collision mesh.
    bool WorkBuilding(int record,int count,float height){
        if(!workBlocks.TryGetValue(record,out var site))return false;
        var key=site.source;
        bool wtc=key is "w1115505188" or "w1115505189";
        bool tidel=key=="w1539684773";
        bool dlf=key=="w28225303";
        bool iit=key=="w102580647";
        bool factory=(site.place.group is "Industry" or "Workshop")&&height<24;
        bool detailed=wtc||tidel||iit||dlf||key is "w1136406530" or "w102580578" or
            "w32014471" or "w1558781672" or "w363860550" or "w132459611" or "w131425307";
        var (clad,tint,trim)=key switch {
            "w1115505188" or "w1115505189"=>(0x425b60,0x266675,0xc05a39),
            "w1539684773"=>(0xe1d4be,0x183348,0xfff9ea),
            "w28225303"=>(0xe9dbcb,0x365466,0xf9eddf),
            "w102580647"=>(0xe9e7dc,0x37617b,0xb8b6ab),
            "w102580578"=>(0x84929a,0x244b62,0xe3e7de),
            "w1136406530"=>(0xf5eed9,0x366660,0x98aca6),
            "w32014471"=>(0xeae6df,0x2a5068,0xbe8063),
            "w1558781672"=>(0xdad6c8,0x275468,0xb54632),
            "w363860550"=>(0xc3ccd2,0x225071,0xf4f0df),
            "w131425307"=>(0xcdbfae,0x385059,0xefd8bc),
            "w132459611"=>(0xd9dad1,0x315970,0x7e8f9c),
            "w82874932" or "w154089806"=>(0xe6ebee,0x254974,0x5d879c),
            "w158850084"=>(0xf0e2cc,0x315574,0x9b533d),
            "w28348128" or "w28347365"=>(0xbd8a6f,0x3e4d54,0xede4d4),
            "r8321893" or "w53482205"=>(0xc8d1cf,0x2e4b5d,0x295984),
            _ when factory=>(0xd4d3c7,0x394b55,record%2==0?0x39758d:0x944432),
            _=>Abs(record%3) switch{
                0=>(0xd3d2c9,0x28536c,0x657984),1=>(0xeee2ce,0x354e57,0x987053),
                _=>(0xc0c8cc,0x284458,0xece6d9)}
        };
        int levels=wtc?(key=="w1115505188"?28:20):tidel?22:iit?12:key=="w1136406530"?10:
            Clamp(RoundToInt(height/3.75f),1,detailed?20:12);
        float level=height/levels;
        var wall=C(clad);var accent=C(trim);var glass=C(tint,42);
        int front=0;float longest=0;
        for(int j=0;j<count;j++){
            float size=(poly[(j+1)%count]-poly[j]).sqrMagnitude;
            if(size>longest){front=j;longest=size;}
        }
        for(int j=0;j<count;j++){
            var a=poly[j];var b=poly[(j+1)%count];var top=U*height;
            solid=true;Quad(a-U*.24f,a+top,b+top,b-U*.24f,wall);solid=false;
            float len=(b-a).magnitude;
            if(len<.1f)continue;
            var d=(b-a)/len;var n=Vector3.Cross(U,d);var mid=(a+b)*.5f;
            // All outward offsets are local to this segment, including short returns.
            void Beam(float x,float y,float z,float width,float h,float depth,Color32 colour){
                Box(a+d*x+U*y+n*z,d*(width*.5f),-n*(depth*.5f),h,colour);
            }
            void Pane(float x,float y,float z,float width,float h,Color32 colour){
                var l=a+d*x+n*z+U*y;var r=l+d*width;
                Quad(l,l+U*h,r+U*h,r,colour);
            }
            bool named=tenancies.TryGetValue((record,j),out var tenant);
            if(named)Storefront(tenant,a,b,detailed&&IsBuilding(tenant)?Min(height,4.8f):height);
            if(len<1.8f)continue;
            float half=len*.5f;
            if(factory){
                // Sheet cladding, clerestories, roof vents and roller shutter bays.
                Pane(0,height*.68f,.055f,len,Min(height*.2f,1.75f),glass);
                Beam(half,height-.4f,0,len,.58f,.4f,accent);
                int bays=Clamp(RoundToInt(len/6.2f),1,20);
                float step=len/bays;
                for(int k=0;k<bays;k++){
                    Beam((k+.5f)*step,0,.09f,.18f,height-.4f,.21f,wall);
                    if(j!=front||step<4||height<5||named)continue;
                    float x=(k+.5f)*step;
                    if(k%3==0){
                        Beam(x,height,-1.7f,1.8f,.9f,1.25f,iron);
                        Beam(x,height+.9f,-1.7f,2.2f,.15f,1.58f,cement);
                    }
                    if(k>2)continue;
                    Beam(x,0,.2f,3.7f,3.4f,.24f,iron);
                    for(int m=1;m<8;m++)Pane(x-1.7f,m*.4f,.34f,3.4f,.05f,cement);
                    Beam(x,3.5f,.49f,4.1f,.16f,1.14f,accent);
                    for(int s=-1;s<=1;s+=2)Beam(x+s*1.86f,0,.26f,.14f,1.38f,.22f,C(0xf2aa32));
                }
                continue;
            }
            bool large=detailed&&len>7;
            if(large&&j==front&&len>34&&!tidel&&!wtc){
                // Screened rooftop plant and parallel banks of louvres.
                float w=Min(len*.46f,25);
                Beam(half,height,-6,w,2.8f,7,accent);
                for(int i=0;i<7;i++)Beam(half,height+.36f+i*.33f,-2.48f,w-.56f,.16f,.19f,iron);
                for(int i=-1;i<=1;i++){
                    Beam(half+i*w*.3f,height+2.8f,-6,w*.22f,.6f,4.3f,metal);
                    Beam(half+i*w*.3f,height+3.4f,-6,w*.17f,.08f,3.6f,iron);
                }
            }
            int baysAcross=Clamp(RoundToInt(len/(wtc?3.15f:tidel?2.05f:dlf?4.7f:5.4f)),1,large?44:14);
            float bay=len/baysAcross;
            var cap=wtc?C(0x344d58):wall;
            Beam(half,height,0,len,large?.72f:.35f,.32f,cap);
            for(int k=0;k<levels;k++){
                float y=k*level;
                if(tidel&&k>=14&&k<18&&len>12)continue;
                float sill=k==0?.12f:level*(wtc?.065f:dlf?.28f:.2f);
                float win=level-sill-level*(wtc?.045f:dlf?.14f:.092f);
                Pane(.045f,y+sill,.028f,len-.09f,win,glass);
                if(large){
                    bool belt=key=="w102580578"&&k%4==3;
                    Beam(half,y+level-.15f,.07f,len,belt?.55f:.17f,belt?1.24f:wtc?.14f:.42f,belt?accent:cap);
                    if(iit&&k%3==2){
                        Beam(half,y+.12f,.55f,len,.45f,1.35f,wall);
                        Beam(half,y+.57f,.83f,len-.22f,.46f,.67f,C(0x567939));
                    }
                }else if(len>7&&j==front){
                    Beam(half,y+level-.15f,.12f,len,.14f,.36f,accent);
                }
            }
            if(len<3)continue;
            for(int k=0;k<=baysAcross;k++){
                float x=k*bay;
                if(wtc){
                    bool gap=len>55?Abs(x/len-.33f)<.04f||Abs(x/len-.67f)<.04f:Abs(x/len-.5f)<.115f;
                    Beam(x,0,.08f,.13f,height,.16f,C(0x233e47));
                    if(!gap)Beam(x,level*2,.32f,.54f,height-level*2+.88f,.72f,accent);
                    if(k<baysAcross)Pane(x+bay*.5f,0,.055f,.06f,height,C(0x20373f));
                }else if(tidel){
                    Beam(x,0,.12f,.09f,14*level,.14f,accent);
                    Beam(x,18*level,.12f,.09f,4*level,.14f,accent);
                }else if(large){
                    bool fin=k%4==0&&(key is "w32014471" or "w1558781672" or "w363860550");
                    Beam(x,0,fin?.33f:.13f,fin?.84f:dlf?1.29f:.23f,height+(fin?1.2f:0),fin?.97f:.42f,fin?accent:wall);
                    if(k<baysAcross)Pane(x+bay*.5f,0,.066f,.072f,height,C(0x364752));
                }else Pane(x-.08f,0,.056f,.16f,height,accent);
            }
            if(wtc&&len<55){
                Beam(half,0,.16f,len*.21f,height-5,.29f,glass);
                for(int k=4;k<levels-2;k+=4){
                    Beam(half,k*level,.31f,len*.175f,2.3f,.19f,cement);
                    Beam(half,k*level+.18f,.42f,len*.166f,1.94f,.15f,C(0x101f27));
                }
            }
            if(wtc&&len>55){
                // Three banks of fins with recessed strips and a rooftop sign truss.
                Beam(half,height,-6,len*.48f,3.25f,9,C(0x588684));
                for(int k=0;k<=12;k++)Beam(len*(.24f+k*.043f),height,-1,.14f,4.5f,.14f,cement);
                for(int k=0;k<3;k++)Beam(half,height+1+k*1.7f,-1,len*.52f,.12f,.14f,cement);
                Fascia(mid+U*(height+2.67f)-n*.86f,n,36,2.72f,"WORLD TRADE CENTER",0xeff5eb,0x244055,true);
            }
            if(tidel&&len>12){
                // Four-storey garden band with a projecting white Warren truss.
                float y=14*level,h=4*level;
                Pane(0,y,.06f,len,h,C(0x182c2f));
                Beam(half,y,.91f,len,.84f,2.05f,accent);
                Beam(half,y+h-.72f,.91f,len,.72f,2.05f,accent);
                Beam(half,y+.85f,1.06f,len-.32f,.84f,1.4f,C(0x56783b));
                Beam(half,y+5.7f,.58f,len,.36f,1.14f,C(0x98896c));
                for(float x=2.6f;x<len-1;x+=4.5f){
                    Tree(a+d*x+U*(y+1.44f)+n*1.17f,3.3f+x%1.76f);
                    Beam(x,y+h-.97f,.91f,.38f,.15f,.4f,C(0xffdea2,4));
                }
                int sections=len>50?4:2;
                for(int i=0;i<sections;i++){
                    float x0=i*len/sections,x1=(i+1)*len/sections;
                    var l=a+d*x0+n*1.79f+U*(y+(i%2==0?h:0));
                    var r=a+d*x1+n*1.79f+U*(y+(i%2==0?0:h));
                    var edge=U*.79f;var depth=n*.45f;
                    Quad(l-edge,l+edge,r+edge,r-edge,accent);
                    Quad(l+edge,l+edge-depth,r+edge-depth,r+edge,accent);
                    Quad(l-edge,r-edge,r-edge-depth,l-edge-depth,accent);
                    Beam(x0,y,.65f,.58f,h,1.2f,accent);
                    Beam(x0+.84f,y+.89f,.49f,1,h-1.9f,.67f,C(0x507430));
                }
                if(len>50){
                    Beam(half,height-.5f,.27f,len,1.75f,.62f,accent);
                    Fascia(mid+d*(len*.24f)+U*(height+.34f)+n*.62f,n,14,1.61f,"TIDEL PARK",0x134471,0xf7f4e9,true);
                }
            }
            if(record==35636948&&j==front){
                // The low entrance pavilion between the two WTC towers.
                Beam(half,height,-9,len*.8f,6.1f,14,C(0x295668,42));
                for(int i=0;i<12;i++)Beam(len*(.11f+i*.07f),height,-2,.21f,6.1f,.32f,cement);
                Beam(half,height+6.1f,-9,len*.87f,.55f,17,C(0x97b796));
                Beam(half,3,.18f,len,.85f,.58f,C(0xa05534));
                Fascia(mid+n*.5f+U*3.43f,n,15,.82f,"WORLD TRADE CENTER",0xfff4d9,0x88472d,true);
            }
            if(j!=front||len<8||named||height<5)continue;
            // Inset glass lobby behind paired columns. Signs belong only to a
            // mapped building, never to individual tenants of an industrial zone.
            float width=Min(len*.66f,large?17:8);
            Beam(half,0,.16f,width,3.68f,.46f,C(0x23404c,40));
            Beam(half,3.55f,.7f,width+.75f,.32f,1.52f,accent);
            for(int s=-1;s<=1;s+=2){
                Beam(half+s*(width*.44f),0,.69f,.32f,3.6f,.47f,wall);
                Beam(half+s*1.22f,0,.42f,.095f,3.55f,.12f,metal);
            }
            string label=key switch {
                "w102580647"=>"IIT MADRAS RESEARCH PARK","w1136406530"=>"OLYMPIA TECH PARK",
                "w1558781672"=>"AMBIT IT PARK","w363860550"=>"KOSMO ONE",
                _ when wtc=>"WORLD TRADE CENTER",_ when dlf=>"DLF CYBERCITY",_=>null
            };
            if(label!=null)Fascia(mid+n*1.5f+U*3.78f,n,width,1.02f,label,0xfff6de,0x213e4d,true);
        }
        return true;
    }
}
