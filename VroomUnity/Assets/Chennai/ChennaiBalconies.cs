using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Main plaster, joinery and relief. Warm limewash / oxides, coastal
    // complements and a quieter blue-grey family for commercial corridors.
    readonly struct Finish {
        public readonly int wall,trim,accent;
        public Finish(int wall,int trim,int accent){
            this.wall=wall;this.trim=trim;this.accent=accent;
        }
    }
    static readonly Finish[] finishes={
        new(0xf6c363,0x753630,0xfff0cd),new(0xd67554,0x305856,0xffe2bd),
        new(0xffdfa1,0x14586a,0xb95536),new(0xf2ae91,0x704139,0xffedca),
        new(0x9bd2bd,0x29566a,0xfff1d3),new(0xf4beae,0x804459,0xffedcd),
        new(0x8dbcd0,0x2c4366,0xffda8d),new(0xf1dec9,0x665047,0x539083),
        new(0xdae0ce,0x31586b,0xac6548),new(0xb1c8cf,0x294a5b,0xf3cf94),
        new(0xe1be9e,0x624839,0x96c1c7),new(0x99b2b0,0x334858,0xffe5ba)
    };
    static Finish StreetFinish(Character area,int seed){
        int first=area switch{
            Character.TempleStreet or Character.Madras=>0,
            Character.Tech or Character.Works=>8,
            Character.Bazaar=>2,
            _=>((seed/31)%3)*3
        };
        return finishes[first+seed%4];
    }

    // Near-tile only. Keep these projections above shop canopies and align
    // their floor slabs with the real frontage height, even on narrow lots.
    void Balcony(Vector3 l,Vector3 r,float height,int seed){
        float len=(r-l).magnitude;
        var d=(r-l)/len;var n=Vector3.Cross(U,d);var mid=(l+r)*.5f;
        var finish=StreetFinish(Neighbourhood(mid),seed);
        var rail=C(finish.trim);var rim=C(finish.accent);
        int floors=Max(2,RoundToInt(height/3.35f));
        float step=height/floors;
        int design=seed%5;
        float span=Min(4.7f,len*(.25f+.046f*(seed%4)));
        float offset=(len*.45f-span)*(seed%2==0?-1:1);
        var center=mid+d*offset;
        if(design==0){
            // Narrow stair tower with inset, staggered concrete breeze blocks.
            var basePoint=center+U*step+n*.7f;
            float rise=height-step+1.06f;
            Box(basePoint,d*.83f,n*.09f,rise,rail);
            for(int j=-1;j<=1;j++)Box(basePoint+d*(j*.77f)+n*.16f,d*.059f,n*.18f,rise,rim);
            for(int j=0;j<rise/.48f-1;j++){
                var row=basePoint+n*.18f+U*(.48f*j);
                Box(row,d*.78f,n*.15f,.067f,rim);
                Box(row+d*(j%2==0?.38f:-.38f),d*.058f,n*.15f,.48f,rim);
            }
            Box(basePoint+U*rise,d*1.03f,n*.48f,.17f,rim);
            return;
        }
        if(design==1){
            // Deep vertical terracotta sunbreakers behind a folded cornice.
            int bays=Clamp(FloorToInt(len/1.2f),4,16);
            for(int i=0;i<=bays;i++){
                var p=l+d*(len*(.045f+.91f*i/bays))+U*step+n*.66f;
                Box(p,d*.062f,(n+d*.48f)*.32f,height-step+.62f,i%3==0?rail:rim);
            }
            Box(mid+U*(height+.62f)+n*.48f,d*(len*.48f),n*.57f,.16f,rail);
            return;
        }
        for(int floor=1;floor<Min(floors,5);floor++){
            var basePoint=center+U*(step*floor);
            if(design==2){
                // Streamlined balcony with rolled ends and two thin stripes.
                Vector3 Curve(int i){
                    int side=i<=5?-1:1;
                    float angle=(i<=5?i:11-i)*PI/10;
                    return basePoint+d*(side*(span-.85f+.85f*Cos(angle)))+n*(.12f+.85f*Sin(angle));
                }
                for(int i=0;i<=10;i++){
                    var a=Curve(i);var b=Curve(i+1);
                    int start=pos.Count;
                    Vertex(basePoint,cement);Vertex(a,cement);Vertex(b,cement);
                    Tri(start,start+1,start+2);
                    Quad(a,a+U*.76f,b+U*.76f,b,rim);
                    for(int k=0;k<2;k++){
                        var y=U*(.18f+k*.51f)+n*.012f;
                        Quad(a+y,a+y+U*.055f,b+y+U*.055f,b+y,rail);
                    }
                    var edge=(b-a)*.5f;
                    Box((a+b)*.5f+U*.78f,edge,Vector3.Cross(U,edge.normalized)*.063f,.067f,rail);
                }
            }else{
                var p=basePoint+n*.52f;
                Box(p,d*span,n*.47f,.16f,rim);
                var edge=p+n*.44f;
                Box(edge+U*.93f,d*span,n*.053f,.065f,rail);
                if(design==3){
                    for(int k=-1;k<=1;k++){
                        var box=edge+d*(k*span*.62f);
                        Box(box+U*.16f,d*(span*.27f),n*.15f,.37f,rail);
                        for(int leaf=-2;leaf<=2;leaf++){
                            var v=box+d*(leaf*span*.096f)+U*.49f;
                            var t=v+U*(.28f+.05f*((seed+leaf+4)%4))+n*.15f+d*(leaf*.11f);
                            Strip(v,t,d*.1f,C(leaf%2==0?0x437950:0x819953));
                        }
                    }
                }
                for(int s=-1;s<=1;s+=2)Box(edge+d*(s*span),d*.063f,n*.062f,1,rail);
                if(design==4){
                    for(float x=-span+.2f;x<span;x+=.32f)
                        Box(edge+d*x+U*.16f,d*.036f,n*.033f,.77f,rail);
                    Box(p+U*(step-.22f),d*span,n*.53f,.17f,rim);
                }
            }
        }
    }

    // Unidentified bays get only a sculpted trade emblem. Do not attach a
    // business name where the source map contains no such listing.
    void TradeEmblem(Vector3 p,Vector3 d,Vector3 n,float h,int trade){
        var enamel=C(0xffedc4,43);
        void Stroke(float x,float y,float w,float rise,float angle=0){
            var a=(d*Cos(angle)+U*Sin(angle))*(w*h*.5f);
            var b=(U*Cos(angle)-d*Sin(angle))*(rise*h*.5f);
            var c=p+(d*x+U*y)*h;
            Quad(c-a-b,c-a+b,c+a+b,c+a-b,enamel);
            Quad(c-a-b,c+a-b,c+a-b-n*.056f,c-a-b-n*.056f,metal);
            Quad(c+a-b,c+a+b,c+a+b-n*.056f,c+a-b-n*.056f,metal);
        }
        if(trade==3){
            Stroke(0,0,.24f,.74f);Stroke(0,0,.74f,.24f);
        }else if(trade==0||trade==1){
            Stroke(0,-.31f,.87f,.057f);Stroke(0,-.07f,.56f,.34f);
            Stroke(.38f,.045f,.22f,.058f);Stroke(.46f,-.048f,.06f,.21f);Stroke(.38f,-.15f,.2f,.05f);
            for(int i=-1;i<=1;i++)Stroke(i*.153f,.265f,.05f,.19f,-.27f);
        }else if(trade==4){
            Stroke(0,-.24f,.97f,.069f);Stroke(0,.235f,.065f,.21f);
            for(int s=-1;s<=1;s+=2)Stroke(s*.237f,-.05f,.624f,.067f,-s*.67f);
        }else{
            Stroke(0,0,.065f,.74f);
            for(int i=-1;i<=1;i++)for(int s=-1;s<=1;s+=2)
                Stroke(s*.167f,i*.21f,.31f,.105f,s*.62f);
        }
    }
}
