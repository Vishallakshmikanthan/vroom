using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [System.Serializable] class Plaza {
        public Terminal[] slabs;
        public float[] benches;
    }
    void PondyBazaar(){
        var data=JsonUtility.FromJson<Plaza>(System.IO.File.ReadAllText(FileAt("Plaza.json")));
        BeginBatch();
        foreach(var slab in data.slabs){
            int first=pos.Count;
            for(int i=0;i<slab.Count;i++)Vertex(slab.Point(i)+U*.038f,C(0xcab59d,14));
            var tri=slab.indices;
            for(int j=0;j<tri.Length;j+=3)Tri(first+tri[j],first+tri[j+2],first+tri[j+1]);
        }
        for(int i=0;i<data.benches.Length;i+=4){
            var b=data.benches;
            var p=V(b[i],b[i+1],.04f);
            var n=V(b[i+2],b[i+3]).normalized;
            var d=Vector3.Cross(U,n);
            var colour=C((i/4)%3==0?0x9d5592:0xcc6486);
            solid=true;
            for(int s=-1;s<=1;s+=2){
                var arm=p+d*(s*.96f);
                Box(arm,d*.115f,n*.33f,.62f,colour);
                Box(arm-n*.27f,d*.099f,n*.075f,.96f,colour);
            }
            Box(p+U*.38f,d*.91f,n*.3f,.12f,colour);
            solid=false;
            for(int j=0;j<4;j++)Box(p+U*(.54f+j*.11f)-n*.27f,d*.92f,n*.053f,.088f,colour);
            for(int j=-2;j<=2;j++){
                var ring=p+d*(j*.49f)+n*1.05f;
                Box(ring,d*.17f,n*.12f,.018f,C(0xb48747,14));
                for(int k=-2;k<=2;k++)Box(ring+d*(k*.068f)+U*.02f,d*.015f,n*.1f,.008f,C(0xf3cc6b));
            }
        }
        EndBatch("Sir Thyagaraya Road pedestrian plaza");
    }
    enum Character { Local, Bazaar, Madras, TempleStreet, Tech, Works }
    static Character Neighbourhood(Vector3 p){
        if(p.x>3390&&p.x<4680&&p.z>3990&&p.z<5010)return Character.Bazaar;
        if(p.x>7710&&p.x<9970&&p.z>9080&&p.z<11200)return Character.Madras;
        if(p.x>6860&&p.x<8370&&p.z>3080&&p.z<4540)return Character.TempleStreet;
        if(p.x>4030&&p.x<6780&&p.z< -700)return Character.Tech;
        if(p.z>13650||p.x< -4200&&p.z>8000)return Character.Works;
        return Character.Local;
    }
    // A finer lookup than the map labels keeps frontage tests inexpensive.
    readonly Dictionary<Vector2Int,List<(Vector3 a,Vector3 b)>> frontageLines=new();
    void AddFrontage(Vector3 a,Vector3 b){
        int n=Max(1,CeilToInt((b-a).magnitude/24));
        for(int i=0;i<n;i++){
            var k=Cell(Vector3.Lerp(a,b,(i+.5f)/n));
            if(!frontageLines.TryGetValue(k,out var list))frontageLines[k]=list=new();
            list.Add((a,b));
        }
    }
    int StreetSide(int count){
        float best=0,longest=0;
        int chosen=-1,other=-1;
        for(int j=0;j<count;j++){
            var l=poly[j];var r=poly[(j+1)%count];var mid=(l+r)*.5f;
            float length=(r-l).magnitude;
            if(length<4)continue;
            if(length>longest){longest=length;other=j;}
            var normal=Vector3.Cross(U,(r-l)/length);
            var cell=Cell(mid);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                if(!frontageLines.TryGetValue(cell+new Vector2Int(x,z),out var lines))continue;
                foreach(var (a,b) in lines){
                    var d=b-a;
                    var diff=a+d*Clamp01(Vector3.Dot(mid-a,d)/Max(.01f,d.sqrMagnitude))-mid;
                    float sq=diff.sqrMagnitude;
                    if(sq>32*32||sq<1)continue;
                    float alignment=Vector3.Dot(normal,diff)/Sqrt(sq);
                    if(alignment<.65f)continue;
                    float score=alignment*Min(length,12)/(sq+65);
                    if(score>best){best=score;chosen=j;}
                }
            }
        }
        return chosen<0?other:chosen;
    }
    static readonly int[] heritage={0xf1d389,0xffefcd,0xc99473,0xdabf94,0xb4d3c9,0xe1ab85};
    static readonly int[] paintwork={0x26608c,0x345b54,0x583e34,0x80372b,0x485266};
    // Project only from a known street face. Leave the centre open to the door.
    void Verandah(Vector3 l,Vector3 r,float height,int seed){
        if(height>=3.04f&&(r-l).sqrMagnitude>=5.6f*5.6f)
            currentDetail.galleries.Add((l,r,height,seed));
    }
    void DrawVerandah(Vector3 l,Vector3 r,float height,int seed){
        float width=(r-l).magnitude;
        var d=(r-l)/width;var n=Vector3.Cross(U,d);
        var trim=C(paintwork[seed%paintwork.Length]);
        float side=seed%2==0?-1:1;
        var center=(l+r)*.5f;
        float span=Min(width*.39f,4.1f);
        var origin=center+d*side*(width*.46f-span);
        var lip=origin+U*Min(height,3.22f);
        Box(lip,d*span,n*.54f,.135f,cement);
        Box(lip+n*.53f,d*span,n*.04f,.16f,trim);
        if(height>5.7f){
            // Shaded upper gallery with a continuous coloured fascia and end returns.
            Box(lip+n*.46f,d*span,n*.075f,.91f,trim);
            for(int k=-1;k<=1;k+=2)Box(lip+k*d*(span-.08f)+n*.25f,d*.08f,n*.28f,.91f,cement);
            Box(lip+n*.46f+U*.91f,d*span,n*.096f,.08f,cement);
        }
        if(seed%3==0)Box(origin+U*(height+.4f),d*span*.7f,n*.22f,.45f,trim);
    }
    void StreetElevation(Vector3 l,Vector3 r,float height,int seed,Character area){
        float len=(r-l).magnitude;
        if(len<4.5f||height<3.05f)return;
        var d=(r-l)/len;var n=Vector3.Cross(U,d);var mid=(l+r)*.5f;
        var half=(r-l)*.5f;var top=mid+U*height;
        var trim=C(paintwork[seed%paintwork.Length]);
        if(area==Character.Local&&seed%3!=0)Verandah(l,r,height,seed);
        int rhythm=Clamp(RoundToInt(len/(3.1f+.36f*(seed%5))),1,14);
        float module=len/rhythm;
        var milk=C(0xffedca);
        if(area==Character.TempleStreet||area==Character.Madras||area==Character.Local&&seed%8==0){
            // Terracotta shade, projecting eaves and scalloped masonry parapet.
            var a=mid+U*Min(3.48f,height);
            var b=a+n*.88f-U*.36f;
            Quad(a-half,a+half,b+half,b-half,C(seed%3==0?0x88796b:0xaa472c));
            for(int i=0;i<Min(78,len/.21f);i++){
                var p=l+d*(i*.21f)+U*Min(3.48f,height)+U*.018f;
                Strip(p,p+n*.88f-U*.36f,d*.02f,C(0xe49e6f));
            }
            Box(b,half,n*.053f,.115f,trim);
            Box(top+U*.57f,half,n*.25f,.17f,milk);
            for(int i=0;i<rhythm;i++){
                var p=top+d*((i+.5f)*module-len*.5f)+U*.63f;
                Box(p,d*(module*.39f),n*.13f,.36f,trim);
                if(area==Character.Madras){
                    for(int k=0;k<12;k++){
                        Vector3 Arc(int q)=>p+d*(Cos(PI*q/12)*module*.39f)+U*(.36f+.65f*Sin(PI*q/12));
                        Quad(p,Arc(k),Arc(k+1),p+d*.002f,trim);
                        Quad(Arc(k),Arc(k)+U*.14f,Arc(k+1)+U*.14f,Arc(k+1),milk);
                    }
                }
            }
        }else if(area==Character.Tech||area==Character.Bazaar&&seed%3==0){
            if(height<5)return;
            for(int k=0;k<=rhythm*2;k++){
                var p=l+d*(module*k*.5f)+U*3.5f;
                Box(p+n*.48f,d*.058f,n*.32f,height-3.18f,k%4==0?trim:metal);
            }
            Box(top,half,n*.76f,.23f,cement);
        }else if(area==Character.Works||seed%5==1){
            var p=top-U*.33f;
            Box(p,half,n*.32f,.29f,trim);
            for(int i=0;i<=rhythm;i++)Box(p+d*(i*module-len*.5f),d*.17f,n*.19f,1.34f,cement);
        }else if(seed%3==2){
            var p=top-half*.61f+U*.51f;
            for(int k=0;k<3;k++)Box(p+U*.26f*k,d*(len*(.18f-.028f*k)),n*.24f,.31f,k==1?milk:trim);
        }
        if(seed%4!=0&&height>5){
            var post=r-d*.31f+n*.14f;
            Box(post,d*.035f,n*.04f,4.64f,iron);
            Box(post+U*1.21f,d*.2f,n*.16f,.55f,C(0x758078));
            for(int i=0;i<3;i++){
                Vector3 Wire(float t)=>post-d*(len-.66f)*t+U*(4.53f-.09f*i-Sin(t*PI)*(.23f+.1f*i));
                for(int k=0;k<6;k++)Strip(Wire(k/6f),Wire((k+1)/6f),U*.013f,iron);
            }
        }
    }
}
