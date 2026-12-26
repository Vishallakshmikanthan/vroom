using System;
using System.Collections.Generic;
using UnityEngine;

// Coordinates in metres. Shift the render origin in whole tiles. The simulation
// retains doubles so the same edge always samples the same Terrain3D data.
public sealed class Highlands {
    const int Size=320, Step=5, N=Size/Step, Radius=3;
    readonly ushort[] data=new ushort[1024*1024];
    readonly Material mat;
    readonly Dictionary<Vector2Int,MeshFilter> loaded=new();
    readonly Stack<MeshFilter> pool=new();
    Vector2Int center=new(int.MinValue,int.MinValue);
    public double ox,oz;
    public int Count=>loaded.Count;
    public Highlands(Material m) {
        mat=m;
        var src=Resources.Load<TextAsset>("Relief").bytes;
        Buffer.BlockCopy(src,0,data,0,src.Length);
    }
    static double Smooth(double n) { n=Math.Clamp(n,0,1);return n*n*(3-2*n); }
    double Sample(double x,double z) {
        double a=Math.Floor(x), b=Math.Floor(z);
        int i=(int)(a%1024)&1023,j=(int)(b%1024)&1023;
        int r=(i+1)&1023, t=((j+1)&1023)*1024;
        j*=1024;
        double l=(data[i+j]*(1-x+a)+data[r+j]*(x-a));
        double h=(data[i+t]*(1-x+a)+data[r+t]*(x-a));
        return (l+(h-l)*(z-b))/511.0;
    }
    static double FromPort(double z)=>Math.Max(z-535,-z-355);
    static double Curve(double z)=>Smooth(FromPort(z)/280)*(103*Math.Sin(z*.00473)+47*Math.Sin(z*.00815+2)+162*Math.Sin(z*.00213));
    public static double Road(double z) {
        double a=Math.Floor(z/Step)*Step;
        return Curve(a)+(Curve(a+Step)-Curve(a))*(z-a)/Step;
    }
    static double Grade(double z)=>Smooth((FromPort(z)-95)/680)*(25+11*Math.Sin(z*.0037)+6*Math.Sin(z*.0071));
    double Vertex(double x,double z) {
        if(Math.Abs(z-1450)<17&&Math.Abs(x-Road(1450)-19)<15)
            return Grade(1450)-.15;
        double coast=Math.Max(Math.Abs(x)-435,FromPort(z)-20);
        if(coast<=0)return -12;
        double d=Math.Abs(x-Curve(z));
        double valley=Grade(z)-.15;
        double h=Sample(.48*x+z*.13,.48*z-x*.13)*1.42+Sample(.83*z+17,-.83*x)*.33-39;
        h=valley+(Math.Max(1,h)-valley)*Smooth((d-20)/170);
        return -12+(h+12)*Smooth(coast/70);
    }
    readonly Dictionary<Vector2Int,List<Vector2>> trunks=new();
    public bool TrunkAt(double x,double z){
        return TrunkAt(x,z,.3f);
    }
    public bool TrunkAt(double x,double z,float radius){
        if(Math.Abs(x-Road(z))<12||Math.Abs(x)<410&&z> -350&&z<525)return false;
        Vector2Int key=new((int)Math.Floor(x/Size),(int)Math.Floor(z/Size));
        if(!trunks.TryGetValue(key,out var list))return false;
        var local=new Vector2((float)(x-(double)key.x*Size),(float)(z-(double)key.y*Size));
        foreach(var p in list)if((p-local).sqrMagnitude<(radius+.155f)*(radius+.155f))return true;
        return false;
    }
    public float CoastHeight(double x,double z)=> (float)Vertex(x,z);
    public float Height(double x,double z) {
        double a=Math.Floor(x/Step)*Step,b=Math.Floor(z/Step)*Step;
        double u=(x-a)/Step,v=(z-b)/Step;
        if(Math.Abs(x-Road(z))<=9.5)
            return (float)(Grade(b)*(1-v)+Grade(b+Step)*v);
        double y=u+v<1?Vertex(a,b)*(1-u-v)+Vertex(a+Step,b)*u+Vertex(a,b+Step)*v:
            Vertex(a+Step,b+Step)*(u+v-1)+Vertex(a+Step,b)*(1-v)+Vertex(a,b+Step)*(1-u);
        return (float)Math.Max(-3,y);
    }
    public Vector3 Local(double x,float y,double z)=>new((float)(x-ox),y,(float)(z-oz));
    public Vector3 Stream(double x,double z) {
        var next=new Vector2Int((int)Math.Floor(x/Size),(int)Math.Floor(z/Size));
        if(next==center)return Vector3.zero;
        center=next;
        double oldX=ox,oldZ=oz;
        if(Math.Abs(x)<640&&Math.Abs(z)<640){ox=oz=0;}
        else if(Math.Abs(x-ox)>960||Math.Abs(z-oz)>960){ox=(double)next.x*Size;oz=(double)next.y*Size;}
        foreach(var key in new List<Vector2Int>(loaded.Keys)){
            var f=loaded[key];
            if(Math.Abs(key.x-next.x)>Radius||Math.Abs(key.y-next.y)>Radius){
                f.gameObject.SetActive(false);pool.Push(f);loaded.Remove(key);trunks.Remove(key);
            }else f.transform.position=Local((double)key.x*Size,0,(double)key.y*Size);
        }
        for(int i=-Radius;i<=Radius;i++)for(int j=-Radius;j<=Radius;j++){
            var key=next+new Vector2Int(i,j);
            if(loaded.ContainsKey(key))continue;
            MeshFilter f;
            if(pool.Count>0)f=pool.Pop();
            else{
                var g=new GameObject("Highlands");
                f=g.AddComponent<MeshFilter>();f.sharedMesh=new Mesh();
                var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            }
            f.name="Pass "+key;f.transform.position=Local((double)key.x*Size,0,(double)key.y*Size);
            Fill(f.sharedMesh,key);
            f.gameObject.SetActive(true);loaded.Add(key,f);
        }
        return Local(oldX,0,oldZ);
    }
    readonly List<Vector3> pts=new(10000),norm=new(10000);
    readonly List<int> tris=new(30000);
    readonly List<Color32> col=new(10000);
    void Point(Vector3 v,Color32 c,Vector3 n){pts.Add(v);col.Add(c);norm.Add(n);}
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint){
        int i=pts.Count;var n=Vector3.Cross(b-a,c-a).normalized;
        Point(a,tint,n);Point(b,tint,n);Point(c,tint,n);Point(d,tint,n);
        tris.Add(i);tris.Add(i+1);tris.Add(i+2);tris.Add(i);tris.Add(i+2);tris.Add(i+3);
    }
    readonly float[,] h=new float[N+3,N+3];
    void Fill(Mesh m,Vector2Int key){
        double X=(double)key.x*Size,Z=(double)key.y*Size;
        pts.Clear();norm.Clear();tris.Clear();col.Clear();
        for(int j=0;j<=N+2;j++)for(int i=0;i<=N+2;i++)
            h[i,j]=(float)Vertex(X+(i-1)*Step,Z+(j-1)*Step);
        for(int j=1;j<=N+1;j++)for(int i=1;i<=N+1;i++){
            float y=h[i,j];var n=new Vector3(h[i-1,j]-h[i+1,j],Step*2,h[i,j-1]-h[i,j+1]).normalized;
            Color32 c=Color32.Lerp(new(193,160,107,12),new(103,120,72,12),Mathf.InverseLerp(0,38,y));
            c=Color32.Lerp(c,new(140,133,121,12),Mathf.Clamp01((1-n.y)*3+(y-80)*.018f));
            int a=pts.Count;
            Point(new((i-1)*Step,y,(j-1)*Step),c,n);
            if(i>N||j>N)continue;
            tris.Add(a);tris.Add(a+N+1);tris.Add(a+1);
            tris.Add(a+1);tris.Add(a+N+1);tris.Add(a+N+2);
        }
        // One strip per latitude, owned by the centre column even on bends.
        if(key.x==0)for(int j=0;j<N;j++){
            double z=Z+j*Step;
            if(z>=-355&&z<510)continue;
            Vector3 a=new((float)Curve(z),(float)Grade(z),j*Step);
            Vector3 b=new((float)Curve(z+Step),(float)Grade(z+Step),(j+1)*Step);
            void Stripe(float l,float r,float y,Color32 c){
                var u=new Vector3(l,y,0);var v=new Vector3(r,y,0);
                Quad(a+u,b+u,b+v,a+v,c);
            }
            Stripe(-9.5f,9.5f,z==510?.005f:0,new(67,67,68,2));
            foreach(int s in new[]{-1,1}){
                float w=s*9.5f;
                Stripe(w-.97f,w+.97f,-.045f,new(163,150,125,0));
                Stripe(s*8.83f-.09f,s*8.83f+.09f,.02f,new(244,234,211,0));
                Stripe(s*.17f-.07f,s*.17f+.07f,.02f,new(246,179,49,0));
                if(j%2==0)Stripe(s*4.5f-.08f,s*4.5f+.08f,.02f,new(236,230,207,0));
                var u=new Vector3(w,0,0);
                Quad(a+u,b+u,b+u-Vector3.up*7,a+u-Vector3.up*7,new(128,119,111,0));
                if(FromPort(z)<120){
                    Stripe(w-.23f,w+.23f,.8f,new(218,206,184,0));
                    u.x-=s*.23f;
                    Quad(a+u,b+u,b+u+Vector3.up*.8f,a+u+Vector3.up*.8f,new(172,164,153,0));
                }
            }
        }
        var rng=new System.Random(unchecked(key.x*57179^key.y*192847));
        var woods=new List<Vector2>();
        trunks[key]=woods;
        for(int i=0;i<390;i++){
            float x=rng.Next(Size),z=rng.Next(Size);
            if(Math.Abs(X+x-Road(Z+z))<14||Math.Abs(Z+z-1450)<13&&Math.Abs(X+x-Road(1450)-19)<10)continue;
            float y=Height(X+x,Z+z);if(y<4||y>82)continue;
            woods.Add(new Vector2(x,z));
            var p=new Vector3(x,y-.19f,z);
            float ht=5+rng.Next(11);
            float w=ht*(.24f+.13f*(float)rng.NextDouble());
            float angle=(float)rng.NextDouble()*6;
            byte tone=(byte)rng.Next(130,248);
            for(int k=0;k<3;k++){
                float a=angle+k*1.04719755f;
                var side=new Vector3(Mathf.Sin(a)*w,0,Mathf.Cos(a)*w);
                var top=p+Vector3.up*ht;
                int t=pts.Count;
                Point(p-side,new(0,0,tone,13),Vector3.up);
                Point(p+side,new(255,0,tone,13),Vector3.up);
                Point(top+side,new(255,255,tone,13),Vector3.up);
                Point(top-side,new(0,255,tone,13),Vector3.up);
                tris.Add(t);tris.Add(t+1);tris.Add(t+2);
                tris.Add(t);tris.Add(t+2);tris.Add(t+3);
            }
        }
        m.Clear();m.SetVertices(pts);m.SetNormals(norm);m.SetColors(col);m.SetTriangles(tris,0);
    }
}
