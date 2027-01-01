using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    static readonly Color32 roadPaint=C(0xe5dfc8,33);
    static int LotSeed(Vector3 p){
        unchecked{
            uint h=(uint)(RoundToInt(p.x*10)*73856093 ^ RoundToInt(p.z*10)*19349663);
            h=(h^(h>>16))*0x7feb352du;
            return (int)((h^(h>>15))&0x7fffffff);
        }
    }

    void StreetMargins(int kind,float width,Vector3 a,Vector3 b,Vector3 d,Vector3 r,
                       Vector3 first,Vector3 last,float len,float cutA,float cutB){
        if(width<2.7f)return;
        float half=width*.5f;
        bool local=kind==11, narrow=width<5.1f;
        float apron=local && !narrow ? 2.22f : narrow ? .64f : .32f;
        float walk=narrow?0:local?1.12f:1.56f;
        float Trim(Vector3 p,float cut){
            if(cut==0)return 0;
            if(!junctions.TryGetValue(NodeKey(p),out var node))return cut;
            return node.arms==2 ? Min(node.radius,len*.23f) : Max(cut,node.radius+apron+walk);
        }
        float begin=Trim(a,cutA),finish=Trim(b,cutB);
        if(begin+finish>len-.04f)return;
        int seed=LotSeed((a+b)*.5f);
        float length=len-begin-finish;
        var start=a+d*begin;var end=b-d*finish;
        var axisA=first;
        first=Vector3.Lerp(axisA,last,begin/len);
        last=Vector3.Lerp(last,axisA,finish/len);
        for(int side=-1;side<=1;side+=2){
            Vector3 A(float x,float h)=>start+first*(side*(half+x))+U*h;
            Vector3 B(float x,float h)=>end+last*(side*(half+x))+U*h;
            void Band(float x,float y,float h0,float h1,Color32 colour){
                if(side==1)Quad(A(x,h0),B(x,h0),B(y,h1),A(y,h1),colour);
                else Quad(A(y,h1),B(y,h1),B(x,h0),A(x,h0),colour);
            }
            // The apron sits below the carriageway, with a flush parking edge
            // on residential roads. Narrow service alleys keep a loose shoulder.
            float extent=apron+(narrow?.42f:walk+.62f);
            // Do not fold the inside walk back over a tight-radius curve.
            if(Vector3.Dot(B(extent,0)-A(extent,0),d)<.012f)continue;
            Band(-.065f,apron,-.008f,-.022f,C(narrow?0x958774:0x857f75,34));
            if(narrow){Band(apron,apron+.42f,-.022f,-.179f,C(0xac9370,34));continue;}
            float lip=apron+.085f,back=lip+.155f;
            if(!local || width>=5.3f)
                Band(-.24f,-.136f,.012f,.012f,local?C(0xc2b99b,33):roadPaint);
            // Split long walks so a nearby crossing only drops the local kerb.
            float mid=(extent+lip)*.5f,clearance=(extent-lip)*.5f+.055f;
            var lineA=A(mid,0);var lineB=B(mid,0);
            void Pavement(float from,float to){
                var p=Vector3.Lerp(lineA,lineB,from);var q=Vector3.Lerp(lineA,lineB,to);
                if(BlockedWalk(p,q,clearance)){
                    if((to-from)*length>2.4f){
                        float t=(from+to)*.5f;
                        Pavement(from,t);Pavement(t,to);
                    }
                    return;
                }
                void Kerb(float x,float y,float h0,float h1,Color32 colour){
                    var u=A(x,h0);var v=B(x,h0);var w=B(y,h1);var z=A(y,h1);
                    var aa=Vector3.Lerp(u,v,from);var bb=Vector3.Lerp(u,v,to);
                    var cc=Vector3.Lerp(z,w,to);var dd=Vector3.Lerp(z,w,from);
                    if(side==1)Quad(aa,bb,cc,dd,colour);else Quad(dd,cc,bb,aa,colour);
                }
                Kerb(apron-.21f,lip,-.006f,-.013f,C(0x736f63,32));
                Kerb(lip,lip+.018f,-.014f,.105f,C(0x958e7e,32));
                Kerb(lip+.018f,back,.105f,.114f,C(0xcec6b2,32));
                Kerb(back,back+walk,.108f,.081f,C(local?0xbba78d:0xc7b49e,31));
                Kerb(back+walk,extent,.081f,-.179f,C(0xa08c71,34));
            }
            Pavement(0,1);
            if(length>9){
                float at=Min(4+(seed%9)*.66f,length*.6f);
                for(;at<length-1;at+=23){
                    var p=start+d*at+r*(side*(half+apron-.066f))+U*.003f;
                    if(BlockedWalk(p-d*.4f,p+d*.4f,.14f))continue;
                    Strip(p-d*.39f,p+d*.39f,r*.128f,C(0,35));
                    colors[^4]=new(0,0,0,35);colors[^3]=new(255,0,0,35);
                    colors[^2]=new(255,255,0,35);colors[^1]=new(0,255,0,35);
                }
            }
            // Keep new furniture clear of junction mouths and the parking strip.
            if(length>13){
                int parcel=LotSeed(start+side*r*half);
                for(float t=4+parcel%6;t<length-3;t+=14+parcel%11){
                    var p=start+d*t+r*side*(half+back+walk*.78f);
                    currentDetail.sites.Add(new Site(p,d,r*side,LotSeed(p)));
                }
            }
            if(local && length>20 && (side<0?finish:begin)>1){
                var stop=side<0?end-d*.35f:start+d*.35f;
                Strip(stop+U*.016f+r*(side*.1f),stop+U*.016f+r*(side*(half-.32f)),d*.105f,roadPaint);
            }
        }
    }
}
