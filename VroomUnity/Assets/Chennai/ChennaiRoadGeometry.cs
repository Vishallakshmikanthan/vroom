using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // The mapped footprints already reserve 65 cm beyond the original kerb.
    // Keep over half of that gap for shop fronts, pillars and other projections.
    const float RoadGrowth=.32f;

    // Read neighbours ahead of the renderer. A curb or a turn must have exactly
    // the same shape regardless of which side of a streaming seam loaded first.
    readonly Dictionary<Vector2Int,List<Span>> roadCache=new();
    readonly Dictionary<Vector2Int,List<Span>> roadCells=new();
    readonly Stack<List<Span>> freeCells=new();
    readonly List<Vector2Int> oldRoads=new();
    byte[] roadBytes=Array.Empty<byte>();

    List<Span> CachedRoads(Vector2Int key){
        if(roadCache.TryGetValue(key,out var list))return list;
        if(!index.TryGetValue(key,out var data))return null;
        roadCache[key]=list=new();
        int size=(int)(data.end-data.start);
        if(roadBytes.Length<size)roadBytes=new byte[NextPowerOfTwo(size)];
        source.BaseStream.Position=data.start;
        int at=0;
        while(at<size){
            int n=source.Read(roadBytes,at,size-at);
            if(n==0)throw new System.IO.EndOfStreamException();
            at+=n;
        }
        for(int i=0;i<size;){
            int kind=roadBytes[i],count=BitConverter.ToUInt16(roadBytes,i+5);
            int end=i+9+count*8;
            int next=end+BitConverter.ToUInt16(roadBytes,i+7)*2;
            if(kind>=11&&kind<=13){
                float radius=BitConverter.ToSingle(roadBytes,i+1)*.5f+RoadGrowth;
                Vector3 Point(int j)=>V(BitConverter.ToSingle(roadBytes,j),BitConverter.ToSingle(roadBytes,j+4));
                for(int j=i+17;j<end;j+=8){
                    var a=Point(j-8);var b=Point(j);
                    if((a-b).sqrMagnitude<.0016f||DeckCentre((a+b)*.5f,(b-a).normalized))continue;
                    list.Add(new Span{a=a,b=b,half=radius});
                }
            }
            i=next;
        }
        return list;
    }

    void IndexRoads(Vector2Int key){
        oldRoads.Clear();
        foreach(var k in roadCache.Keys)if((k-key).sqrMagnitude>144)oldRoads.Add(k);
        foreach(var k in oldRoads)roadCache.Remove(k);
        foreach(var list in roadCells.Values){list.Clear();freeCells.Push(list);}
        roadCells.Clear();
        var min=V(key.x*Step,key.y*Step)-Vector3.one*140;
        var max=min+Vector3.one*(Step+280);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            var roads=CachedRoads(key+new Vector2Int(i,j));
            if(roads==null)continue;
            foreach(var s in roads){
                var a=Vector3.Min(s.a,s.b);var b=Vector3.Max(s.a,s.b);
                if(b.x<min.x||b.z<min.z||a.x>max.x||a.z>max.z)continue;
                var first=Cell(a-Vector3.one*(s.half+3));var last=Cell(b+Vector3.one*(s.half+3));
                for(int x=first.x;x<=last.x;x++)for(int z=first.y;z<=last.y;z++){
                    var c=new Vector2Int(x,z);
                    if(!roadCells.TryGetValue(c,out var batch))
                        roadCells[c]=batch=freeCells.Count>0?freeCells.Pop():new List<Span>();
                    batch.Add(s);
                }
            }
        }
    }

    readonly List<Vector3> roadPath=new(),roadAxes=new();
    // Follow the same turn at a way boundary as at an interior sample.
    bool OtherArm(Vector3 p,Vector3 known,float half,out Vector3 other){
        other=default;
        if(!roadCells.TryGetValue(Cell(p),out var list))return false;
        bool found=false;
        foreach(var s in list){
            Vector3 q;
            if(s.a==p)q=s.b;else if(s.b==p)q=s.a;else continue;
            if(q==known)continue;
            if(Abs(s.half-half)>.01f||found&&q!=other)return false;
            found=true;other=q;
        }
        return found;
    }
    void PrepareRoad(float half){
        roadPath.Clear();roadAxes.Clear();
        for(int i=0;i<poly.Count;i++){
            var p=poly[i];bool start=i==0,end=i==poly.Count-1;
            var before=start?default:poly[i-1];var after=end?default:poly[i+1];
            if((junctions.TryGetValue(NodeKey(p),out var node)&&node.arms>2)||
               (start&&!OtherArm(p,after,half,out before))||(end&&!OtherArm(p,before,half,out after))||
               DeckCentre((before+p)*.5f,(p-before).normalized)||DeckCentre((p+after)*.5f,(after-p).normalized)){
                roadPath.Add(p);roadAxes.Add(default);continue;
            }
            float available=.42f*Min((p-before).magnitude,(after-p).magnitude);
            var a=(p-before).normalized;var b=(after-p).normalized;
            float dot=Clamp(Vector3.Dot(a,b),-1,1);
            float tan=Sqrt((1-dot)/Max(.001f,1+dot));
            // Fit a tangent arc. Limit the extra intrusion at the INSIDE edge
            // to 24 cm so a smoothed street stays inside its building reserve.
            if(dot<.9945f&&dot>-.55f){
                float angle=Acos(dot);
                float radius=Min(available/tan,Min(half+9,half+.24f/(1-Cos(angle*.5f))));
                if(radius>half+.18f){
                    int count=2*CeilToInt(angle*Rad2Deg/18);
                    float turn=Mathf.Sign(Vector3.Dot(Vector3.Cross(U,a),b));
                    var c=p-a*(radius*tan)+Vector3.Cross(U,a)*(radius*turn);
                    for(int k=start?count/2:0;k<=(end?count/2:count);k++){
                        float theta=angle*k/count;
                        var axis=Vector3.Cross(U,a)*Cos(theta)-a*(turn*Sin(theta));
                        roadPath.Add(c-axis*(radius*turn));roadAxes.Add(axis);
                    }
                    continue;
                }
            }
            // Reject a mitre whose inside endpoint would reverse either edge.
            // A round fan below the junction line fills a tight or short elbow.
            roadPath.Add(p);
            roadAxes.Add(dot>.9f&&tan*half<=available ? Vector3.Cross(U,a+b)/(1+dot) : default);
        }
    }

    // Keep raised pavements off intersecting, diverging and parallel roads,
    // even where the map lacks a shared junction node. Clip against each
    // neighbouring road's oriented rectangle with round ends.
    static bool RoadOverlap(Vector3 a,Vector3 b,Span s,float gap){
        var v=s.b-s.a;var dir=v.normalized;var n=Vector3.Cross(U,dir);
        float radius=s.half+gap;
        var delta=b-a;
        float begin=0,end=1;
        bool Clip(float at,float slope,float lo,float hi){
            if(Abs(slope)<.0001f)return at>=lo&&at<=hi;
            float x=(lo-at)/slope,y=(hi-at)/slope;
            begin=Max(begin,Min(x,y));end=Min(end,Max(x,y));
            return begin<=end;
        }
        if(!Clip(Vector3.Dot(a-s.a,n),Vector3.Dot(delta,n),-radius,radius))return false;
        if(Clip(Vector3.Dot(a-s.a,dir),Vector3.Dot(delta,dir),0,v.magnitude))return true;
        bool Close(Vector3 p){
            var q=p-a;
            float t=Clamp01(Vector3.Dot(delta,q)/Max(.0001f,delta.sqrMagnitude));
            return (q-delta*t).sqrMagnitude<radius*radius;
        }
        return Close(s.a)||Close(s.b);
    }
    bool BlockedWalk(Vector3 a,Vector3 b,float gap){
        var first=Cell(Vector3.Min(a,b));var last=Cell(Vector3.Max(a,b));
        for(int i=first.x;i<=last.x;i++)for(int j=first.y;j<=last.y;j++){
            if(!roadCells.TryGetValue(new Vector2Int(i,j),out var list))continue;
            foreach(var s in list)if(RoadOverlap(a,b,s,gap))return true;
        }
        return false;
    }
}
