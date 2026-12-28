using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly Vector4[] lampSites=new Vector4[8];
    readonly float[] lampDistance=new float[8];
    void LightStreets(){
        if(lightHour>=8&&lightHour<=16)return;
        var eye=cam.transform.position;var origin=Key(eye);
        int limit=lowDetail?4:lampSites.Length;
        for(int j=0;j<lampSites.Length;j++){lampDistance[j]=44*44;lampSites[j]=default;}
        foreach(var pair in details){
            if((pair.Key-origin).sqrMagnitude>2)continue;
            foreach(var p in pair.Value.lamps){
                float d=Flat(eye-p).sqrMagnitude;
                if(d>=lampDistance[limit-1])continue;
                int i=limit-1;
                while(i>0&&d<lampDistance[i-1]){
                    lampSites[i]=lampSites[i-1];lampDistance[i]=lampDistance[i-1];i--;
                }
                lampSites[i]=new Vector4(p.x,p.z,p.y,1-SmoothStep(0,1,InverseLerp(24*24,44*44,d)));
                lampDistance[i]=d;
            }
        }
        Shader.SetGlobalVectorArray("_ChennaiLamps",lampSites);
    }

    // Name-based frontage lines omit some parallel carriageways. Test actual
    // ribbon widths before growing a cluster behind another road's kerb.
    bool RoadBuffer(Vector3 p,float clearance){
        var centre=Key(p);
        for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
            var key=centre+new Vector2Int(dx,dz);
            if(!details.TryGetValue(key,out var batch))continue;
            foreach(var road in batch.roads){
                float gap=road.half+clearance;
                if(p.x<Min(road.a.x,road.b.x)-gap||p.x>Max(road.a.x,road.b.x)+gap||
                   p.z<Min(road.a.z,road.b.z)-gap||p.z>Max(road.a.z,road.b.z)+gap)continue;
                var v=Flat(road.b-road.a);var delta=Flat(p-road.a);
                float t=Clamp01(Vector3.Dot(v,delta)/Max(.01f,v.sqrMagnitude));
                if((delta-v*t).sqrMagnitude<gap*gap)return true;
            }
        }
        return false;
    }

    // Clusters along the back of a pavement, with smaller plants at the edges.
    void Borders(Site s){
        var bed=s.p+s.n*1.23f;
        if(RoadBuffer(bed,1.65f)||NearCarriageway(bed,4.4f)||ClearView(bed)||Depth(bed)>.01f||
            Physics.CheckCapsule(bed-s.d*1.3f+U*.46f,bed+s.d*1.3f+U*.46f,.57f))return;
        var soil=C(0x685441,34);
        Box(bed-U*.18f,s.d*1.52f,s.n*.51f,.21f,soil);
        Box(bed-s.n*.5f-U*.16f,s.d*1.54f,s.n*.053f,.33f,cement);
        for(int i=0;i<19;i++){
            float offset=1.4f*Sin(i*12.91f+s.seed%63);
            var root=bed+s.d*offset+s.n*(.29f*Cos(i*9.7f))+U*.026f;
            float h=.19f+.32f*(1-Abs(offset)*.61f)+.12f*(i%4);
            for(int j=0;j<6;j++){
                var dir=Forward(i*39+j*137+s.seed%360);
                var spread=Vector3.Cross(U,dir)*(.035f+.014f*(j%3));
                var mid=root+dir*.13f+U*h*.75f;
                var tip=root+dir*(.097f+.067f*j)+U*h*(1.17f-.087f*j);
                Quad(root,mid-spread,tip,mid+spread,C(j%3==0?0x9caa50:i%3==0?0x426835:0x6e893e));
            }
        }
    }
    // Shaded openings and terrace screens are part of the existing near-tile batch.
    void Terrace(Vector3 l,Vector3 r,float height,int seed){
        var dir=(r-l).normalized;var n=Vector3.Cross(U,dir);
        float length=(r-l).magnitude;
        if(length<6||height<3.3f||seed%3==0)return;
        float width=Min(3.8f,length*.35f);
        var centre=(l+r)*.5f+U*height-n*1.16f;
        if(seed%3==1){
            for(int k=-1;k<=1;k++){
                foreach(int s in new[]{-1,1})Box(centre+dir*(width*k)+n*(s*.9f),dir*.048f,n*.048f,2.43f,iron);
                Box(centre+dir*(width*k)+U*2.4f,dir*.061f,n*1.21f,.11f,metal);
            }
            for(int k=-4;k<=4;k++)
                Box(centre+n*(k*.29f)+U*2.51f,dir*(width+.17f),n*.085f,.082f,C(seed%2==0?0x964935:0x568384));
        }else{
            for(int k=-4;k<=4;k++){
                var pt=centre+dir*(width*.23f*k)+n*1.24f;
                Box(pt,dir*(width*.087f),n*.143f,1.39f,C(k%3==0?0xb66c47:0xeac79a));
            }
            Box(centre+n*1.24f+U*1.39f,dir*(width+.08f),n*.23f,.12f,cement);
        }
    }
}
