using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly Dictionary<Vector2Int,(float radius,byte arms)> junctions=new();
    readonly HashSet<Vector2Int> surfaced=new();

    void ReadJunctions(){
        using var r=new BinaryReader(File.OpenRead(FileAt("Junctions.bin")));
        int n=r.ReadInt32();
        for(int i=0;i<n;i++)junctions.Add(new Vector2Int(r.ReadInt32(),r.ReadInt32()),(r.ReadSingle()+RoadGrowth,r.ReadByte()));
    }
    static Vector2Int NodeKey(Vector3 p)=>new(RoundToInt(p.x*10),RoundToInt(p.z*10));
    // A shared fan covers the corner between the two rectangular road ribbons.
    // Keep paint out of the intersection even when the next arm is in another tile.
    float Approach(Vector3 p,Vector3 dir,float width,float length){
        var key=NodeKey(p);
        bool joined=junctions.TryGetValue(key,out var node);
        if(!joined||surfaced.Add(key)){
            // End a cul-de-sac within its original longitudinal reserve instead
            // of extending a square block into the next parcel or side street.
            var centre=p+U*.004f;
            float radius=joined?node.radius:width*.5f;
            float reach=joined?radius:Min((width-2*RoadGrowth)*.4f,length*.32f);
            int count=joined?24:12;
            var right=Vector3.Cross(U,dir);
            var c=new Color32(128,(byte)Clamp(RoundToInt(radius*20),0,255),0,26);
            int i=pos.Count;
            Vertex(centre,c);
            for(int k=0;k<=count;k++){
                float angle=k*(PI/12);
                Vertex(centre+right*(Cos(angle)*radius)-dir*(Sin(angle)*reach),c);
                if(k>0)Tri(i,i+k,i+k+1);
            }
        }
        if(SignalApproach(p,dir,out float line))return line;
        if(!joined)return 0;
        if(node.arms==2)return .38f;
        float stop=node.radius+1.12f;
        if(width>=7.6f && length>stop*2+14 && node.arms>=3){
            Vector3 across=Vector3.Cross(U,dir);
            int count=FloorToInt((width-1)/.78f);
            var start=p+dir*stop+U*.031f;
            for(int j=0;j<count;j++){
                var pt=start+across*((j-(count-1)*.5f)*.78f);
                Strip(pt,pt+dir*2.68f,across*.204f,roadPaint);
            }
            start+=dir*3.58f;
            Strip(start+across*(width*.44f),start+across*.2f,dir*.15f,roadPaint);
            stop+=4.3f;
        }
        return stop;
    }
}
