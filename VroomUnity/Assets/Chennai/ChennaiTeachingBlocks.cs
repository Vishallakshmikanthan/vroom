using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Courtyard buildings keep their own surveyed outlines, including the
    // satellite layer. Only use a doorway name when that exact wall is mapped.
    bool TeachingBlock(int record,int count,float height){
        if(!teachingBlocks.TryGetValue(record,out var campus))return false;
        bool brick=campus is "r14377740" or "w23895842" or "w24831558" or "w33622823" or "r12135513" or "w30246473";
        bool cloister=brick||campus is "w24375417" or "w28260605" or "w1019657132" or "w28152150"
            or "w95639900" or "w23954873" or "w1067160183";
        bool concrete=campus=="w24730814";
        bool pointed=campus=="w158851236";
        bool glazing=campus=="w1067904862";
        bool stripes=campus is "w354248394" or "w1409953860";
        bool classical=campus is "r14030682" or "w28120384" or "w23929908" or "w24261542";
        // Use a palette per campus, including the accent on return walls.
        var (paint,band,glass)=campus switch {
            "w95639900" or "w540117491" or "w1067160183"=>(0xfffcf3,0xdfcfaf,0x2d3943),
            "w158851236"=>(0xfcfbf0,0xb2baad,0x214851),
            "w32945542"=>(0xffedcc,0xeee7d6,0x313a4b),
            "w1067904862"=>(0xe4ddd4,0x586776,0x244963),
            "w1409953860"=>(0xf9f8ee,0xac513c,0x203947),
            "w354248394"=>(0xf6f3e4,0xac3c30,0x28394b),
            "w30749075" or "w540171893"=>(0xf0b559,0xffffff,0x384041),
            "w24261542"=>(0xfbf9ed,0xc5b18b,0x344e51),
            "w23954873"=>(0xfffdf2,0x98a797,0x20594e),
            "w23929908"=>(0xf4c496,0xffe1b9,0x20537c),
            "r14030682" or "w28120384"=>(0xfffcf3,0x745343,0x2c3843),
            "w102655671" or "w740106806" or "w740619001"=>(buff,honey,slate),
            _ when brick=>(0xb7513a,0xf0d8a8,0x243b42),
            _ when cloister=>(0xeac793,0x93422d,0x243b42),
            _ when concrete=>(0xd5d1c4,0x767b77,0x243b42),
            _=>(0xebe3d2,0x855040,0x243b42)
        };
        var wall=C(paint,brick?24:17);var accent=C(band);
        var trim=C(0xfaf2df);
        int floors=Clamp(RoundToInt(height/(cloister?4.12f:3.48f)),1,12);
        float level=height/floors;
        int front=StreetSide(count);
        float longest=0;
        int wide=0;
        for(int j=0;j<count;j++){
            float span=(poly[(j+1)%count]-poly[j]).sqrMagnitude;
            if(span>longest){longest=span;wide=j;}
            if(tenancies.ContainsKey((record,j))){front=j;break;}
        }
        if(front<0)front=wide;
        if(collegeFronts.TryGetValue(record,out int selected))front=selected;
        for(int j=0;j<count;j++){
            var a=poly[j];var b=poly[(j+1)%count];
            var top=U*height;
            solid=true;
            Quad(a-U*.23f,a+top,b+top,b-U*.23f,wall);
            solid=false;
            float len=(b-a).magnitude;
            if(len<.36f)continue;
            var mid=(a+b)*.5f;
            var d=(b-a)/len;var n=Vector3.Cross(U,d);
            var half=(b-a)*.5f;
            bool entry=tenancies.TryGetValue((record,j),out var tenant);
            if(entry&&tenant.group is not ("University" or "College" or "School" or "Library")){
                Storefront(tenant,a,b,height);continue;
            }
            Box(mid+top,half,n*.21f,.42f,wall);
            if(len<2.1f)continue;
            bool gallery=(j==front||len>17)&&len>=7;
            float depth=gallery?(cloister?.97f:glazing?.22f:.73f):.26f;
            int bays=Clamp(RoundToInt(len/(concrete?3.28f:4.08f)),1,40);
            float bay=len/bays;
            int door=entry?Clamp(FloorToInt(Vector3.Dot(V(tenant.fx,tenant.fz)-a,d)/bay),0,bays-1):bays/2;
            var light=gallery?trim:accent;
            if(gallery)Box(mid+top+U*.41f,half,n*.32f,.11f,accent);
            for(int k=0;k<floors;k++){
                var basePt=a+U*(k*level);
                Box(basePt+half+U*(level-.23f),half,n*depth,.21f,light);
                bool ribbon=glazing||pointed&&k<floors-1;
                if(gallery&&k>0&&!ribbon){
                    Box(basePt+half+n*(depth-.09f),half,n*.09f,.67f,wall);
                    Box(basePt+half+n*depth+U*.69f,half,n*.1f,.09f,accent);
                }
                for(int i=0;i<bays;i++){
                    bool open=k==0&&(entry||j==front)&&i==door;
                    var pt=basePt+d*((i+.5f)*bay);
                    float sill=open?0:level*(ribbon?.1f:.25f);
                    var centre=pt+U*sill+n*.045f;
                    var edge=d*(bay*(open?.34f:ribbon?.486f:concrete?.44f:.325f));
                    var rise=U*(level*(ribbon?.91f:.8f)-sill);
                    Quad(centre-edge,centre-edge+rise,centre+edge+rise,centre+edge,C(glass,40));
                    if(!gallery)continue;
                    Box(centre+n*.042f,d*.044f,n*.045f,rise.y,accent);
                    if(pointed&&!ribbon){
                        var spring=pt+U*(level*.48f)+n*depth;
                        var peak=spring+U*(level*.4f);
                        for(int s=-1;s<=1;s+=2){
                            var foot=spring+d*(bay*s*.5f);
                            Quad(foot,foot+U*(level*.5f),peak+U*(level*.1f),peak,wall);
                            Quad(foot,peak,peak-n*.24f,foot-n*.24f,accent);
                        }
                    }else if(cloister){
                        var spring=pt+U*(level*.62f)+n*depth;
                        float radius=bay*.45f;
                        Vector3 Curve(float t)=>spring-d*(Cos(t)*radius)+U*(Sin(t)*level*.29f);
                        var prev=Curve(0);
                        for(int segment=1;segment<=8;segment++){
                            var next=Curve(PI*segment/8);
                            var up=basePt.y+level-.22f;
                            Quad(prev,prev+U*(up-prev.y),next+U*(up-next.y),next,wall);
                            Quad(prev,next,next-n*.23f,prev-n*.23f,accent);
                            prev=next;
                        }
                    }
                }
            }
            if(!gallery)continue;
            for(int i=0;i<=bays;i++){
                var pier=a+d*(bay*i)+n*(depth-.13f);
                bool section=stripes&&i%4==0;
                Box(pier,d*(section?.54f:cloister?bay*.055f:glazing?.055f:.115f),
                    n*(section?.29f:.16f),height,section?C(band,campus=="w1409953860"?24:17):light);
            }
            if(j!=front&&!entry)continue;
            var lobby=a+d*((door+.5f)*bay);
            float span=Min(3.6f,bay*.76f);
            var awning=lobby+U*(level*.79f);
            if(classical&&len>=15&&height>6){
                // A second order of columns frames the main entrance.
                float cornice=Min(height,12);
                for(int s=-1;s<=1;s+=2)for(int k=0;k<2;k++){
                    var shaft=lobby+d*(s*(2.31f+1.45f*k))+n*2.25f;
                    Box(shaft,d*.38f,n*.39f,.67f,trim);
                    Box(shaft+U*.67f,d*.26f,n*.26f,cornice-.99f,trim);
                    Box(shaft+U*(cornice-.32f),d*.41f,n*.4f,.32f,trim);
                }
                Box(lobby+n*1.35f+U*cornice,d*4.54f,n*1.48f,.48f,wall);
                Box(lobby+n*1.35f+U*(cornice+.48f),d*4.7f,n*1.56f,.18f,trim);
            }
            Box(awning,d*span,n*1.55f,.19f,accent);
            Box(awning+n*1.53f,d*span,n*.09f,.12f,trim);
            for(int side=-1;side<=1;side+=2)
                Box(lobby+d*((span-.18f)*side)+n*1.28f,d*.13f,n*.13f,level*.79f,light);
            if(entry){
                localDoors.Add(new Entry(lobby+n*1.71f,tenant.name,Venue(tenant),Trade(tenant),tenant));
                Box(awning+U*.18f+n*1.41f,d*span,n*.12f,.76f,C(0x59312b));
                Fascia(awning+U*.56f+n*1.55f,n,span*1.95f,.7f,tenant.name,0xffedc9,0x59312b,true,tenant.logo);
            }
        }
        return true;
    }
}
