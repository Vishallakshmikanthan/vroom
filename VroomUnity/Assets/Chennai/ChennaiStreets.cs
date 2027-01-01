using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly Dictionary<Vector2Int,List<(Vector3 a,Vector3 b,string name)>> roads=new();
    readonly List<Vector3> coast=new();
    string street="";
    float lastStreet;
    void ReadStreets(){
        using var r=new BinaryReader(File.OpenRead(FileAt("Streets.bin")));
        var names=new string[r.ReadInt32()];
        for(int j=0;j<names.Length;j++)names[j]=Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        Vector3 Pt()=>V(r.ReadSingle(),r.ReadSingle());
        int count=r.ReadInt32();
        for(int j=0;j<count;j++){
            var a=Pt();var b=Pt();var name=names[r.ReadInt32()];
            AddFrontage(a,b);
            int n=1+FloorToInt((b-a).magnitude/180);
            for(int k=0;k<n;k++){
                var key=Key(Vector3.Lerp(a,b,(k+.5f)/n));
                if(!roads.TryGetValue(key,out var list))list=roads[key]=new();
                list.Add((a,b,name));
            }
        }
        count=r.ReadInt32();
        for(int j=0;j<count;j++)coast.Add(Pt());
        MapShore();
    }
    // East-facing beach profile at approximately five metre intervals.
    // Sea collision still uses the full polygon.
    Texture2D shoreProfile;
    void MapShore(){
        const int rows=8192;
        var edge=new float[rows];
        for(int i=1;i<coast.Count;i++){
            var a=coast[i-1];var b=coast[i];
            if(a.z>b.z)(a,b)=(b,a);
            int start=Max(0,CeilToInt((a.z-south)*rows/(north-south)-.5f));
            for(int j=start;j<rows;j++){
                float z=Lerp(south,north,(j+.5f)/rows);
                if(z>b.z)break;
                float x=Lerp(a.x,b.x,InverseLerp(a.z,b.z,z));
                if(x>5000 && (edge[j]==0||x<edge[j]))edge[j]=x;
            }
        }
        shoreProfile=new Texture2D(rows,1,TextureFormat.RFloat,false,true){wrapMode=TextureWrapMode.Clamp};
        shoreProfile.SetPixelData(edge,0);shoreProfile.Apply(false,true);
        cityMaterial.SetTexture("_ShoreProfile",shoreProfile);
        cityMaterial.SetVector("_ShoreRange",new Vector4(south,1/(north-south),0,0));

        // Adjacent strips share their cross section exactly, including bends.
        // Both edges overlap existing surfaces. Skip large jumps at inlets.
        pos.Clear();colors.Clear();tris.Clear();solid=false;
        Vector3 Row(int j)=>V(edge[j],Lerp(south,north,(j+.5f)/rows),-.079f);
        for(int j=1;j<rows;j++){
            if(edge[j]==0||edge[j-1]==0||Abs(edge[j]-edge[j-1])>14)continue;
            var a=Row(j-1);var b=Row(j);
            Quad(a-E*3.4f,b-E*3.4f,b+E*1.65f,a+E*1.65f,C(0x19657c,25));
        }
        var swash=new GameObject("Bay of Bengal swash");
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        swash.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=swash.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=cityMaterial;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    bool AtSea(Vector3 p){
        if(p.x<5000)return false;
        bool sea=false;
        for(int i=1;i<coast.Count;i++){
            var a=coast[i-1];var b=coast[i];
            if((a.z>p.z)!=(b.z>p.z) && p.x>a.x+(b.x-a.x)*(p.z-a.z)/(b.z-a.z))sea=!sea;
        }
        return sea;
    }
    void ReadStreetName(){
        var center=Key(player);
        street="";float minDist=32*32;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            if(!roads.TryGetValue(center+new Vector2Int(i,j),out var lines))continue;
            foreach(var (a,b,name) in lines){
                var d=b-a;
                Vector3 offset=player-a;offset.y=0;
                float dist=(offset-d*Clamp01(Vector3.Dot(offset,d)/Max(.01f,d.sqrMagnitude))).sqrMagnitude;
                if(dist<minDist){street=name;minDist=dist;}
            }
        }
        LocatePlayer();NearbySigns();NearbyLettering();lastStreet=Time.time;
    }
    // The guided camera stays clear of the temple street and adjacent rooftops.
    bool tour;
    float shotTime;
    void LandmarkView(int i,float time){
        var s=spots[i];
        if(OutdoorStop(s)){MarinaView(s,time);return;}
        float distance=i switch{0=>83,1=>68,2=>18,3=>77,4=>85,_=>53};
        float height=i switch{0=>11,1=>12,2=>3,3=>13,4=>25,_=>17};
        float side=i switch{0=>36,1=>28,2=>6,3=>-18,4=>22,_=>5};
        float aim=i==2?2.6f:i==4?20:17;
        if(s.distance>0){
            distance=s.distance;height=s.height;side=s.side;aim=s.aim;
        }
        var front=-Forward(s.yaw);
        var view=s.Pin+front*(distance-time*.53f)+Vector3.Cross(U,front)*(side-time*1.18f);
        player=view+U*(height+time*.21f);
        yaw=Quaternion.LookRotation(s.Pin-view).eulerAngles.y;
        pitch=-Atan2(aim-player.y,(view-s.Pin).magnitude)*Rad2Deg;
    }
}
