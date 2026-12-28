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

    // Adjacent ribbons share a mitre at gentle bends. The existing fan handles
    // hard elbows and junctions, where an unbounded mitre would cross the street.
    Vector3 RoadSide(int index,Vector3 right){
        if(index<=0 || index+1>=poly.Count || junctions.ContainsKey(NodeKey(poly[index])))return right;
        var a=(poly[index]-poly[index-1]).normalized;
        var b=(poly[index+1]-poly[index]).normalized;
        if(Vector3.Dot(a,b)<.9f)return right;
        var m=Vector3.Cross(U,a+b);
        return m/Max(1,Vector3.Dot(m,right));
    }

    void StreetMargins(int kind,float width,Vector3 a,Vector3 b,Vector3 d,Vector3 r,
                       Vector3 first,Vector3 last,float len,float cutA,float cutB){
        if(len<1 || width<2.7f)return;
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
        if(begin+finish>len-.36f)return;
        int seed=LotSeed((a+b)*.5f);
        float length=len-begin-finish;
        var start=a+d*begin;var end=b-d*finish;
        if(begin>0)first=r;
        if(finish>0)last=r;
        for(int side=-1;side<=1;side+=2){
            Vector3 A(float x,float h)=>start+first*(side*(half+x))+U*h;
            Vector3 B(float x,float h)=>end+last*(side*(half+x))+U*h;
            void Band(float x,float y,float h0,float h1,Color32 colour){
                if(side==1)Quad(A(x,h0),B(x,h0),B(y,h1),A(y,h1),colour);
                else Quad(A(y,h1),B(y,h1),B(x,h0),A(x,h0),colour);
            }
            // The apron sits below the carriageway, with a flush parking edge
            // on residential roads. Narrow service alleys keep a loose shoulder.
            Band(-.065f,apron,-.008f,-.022f,C(narrow?0x958774:0x857f75,34));
            if(narrow){Band(apron,apron+.42f,-.022f,-.179f,C(0xac9370,34));continue;}
            float lip=apron+.085f,back=lip+.155f;
            Band(apron-.21f,lip,-.006f,-.013f,C(0x736f63,32));
            Band(lip,lip+.018f,-.014f,.105f,C(0x958e7e,32));
            Band(lip+.018f,back,.105f,.114f,C(0xcec6b2,32));
            Band(back,back+walk,.108f,.081f,C(local?0xbba78d:0xc7b49e,31));
            Band(back+walk,back+walk+.38f,.081f,-.179f,C(0xa08c71,34));
            if(!local || width>=5.3f)
                Band(-.24f,-.136f,.012f,.012f,local?C(0xc2b99b,33):roadPaint);
            if(length>9){
                float at=Min(4+(seed%9)*.66f,length*.6f);
                for(;at<length-1;at+=23){
                    var p=start+d*at+r*(side*(half+apron-.066f))+U*.003f;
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
