using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    sealed class Network {
        public readonly Vector3[] node;
        readonly Dictionary<Vector2Int,List<int>> grid=new();
        readonly float[][] bounds;
        public float[] suffix;
        public bool shortest;
        float Estimate(int v,int end){
            float h=Vector3.Distance(node[v],node[end]);
            if(shortest)return h;
            // Directed triangle inequalities. A tiny margin absorbs float rounding.
            for(int i=0;i<bounds.Length;i+=2){
                h=Max(h,bounds[i][end]-bounds[i][v]-.25f);
                h=Max(h,bounds[i+1][v]-bounds[i+1][end]-.25f);
            }
            return h;
        }
        readonly int[] first,neighbour,road,previous,incoming;
        readonly float[] weight,cost;
        readonly string[] names;
        readonly List<(int id,float score)> heap=new();
        public readonly List<Vector3> path=new();
        public readonly List<string> labels=new();
        public Network(){
            using var r=new BinaryReader(new MemoryStream(File.ReadAllBytes(FileAt("Routes.bin"))));
            int n=r.ReadInt32(),m=r.ReadInt32();
            names=new string[r.ReadInt32()];
            for(int i=0;i<names.Length;i++)names[i]=Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            node=new Vector3[n];first=new int[n+1];
            previous=new int[n];incoming=new int[n];cost=new float[n];
            for(int i=0;i<n;i++)node[i]=V(r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<n;i++)first[i+1]=first[i]+r.ReadInt32();
            neighbour=new int[m];road=new int[m];weight=new float[m];
            for(int i=0;i<m;i++){neighbour[i]=r.ReadInt32();road[i]=r.ReadInt32();weight[i]=r.ReadSingle();}
            using var stream=new BinaryReader(File.OpenRead(FileAt("Bounds.bin")));
            if(stream.ReadInt32()!=n)throw new InvalidDataException("Route index mismatch");
            bounds=new float[stream.ReadInt32()*2][];
            for(int i=0;i<bounds.Length;i++){
                bounds[i]=new float[n];Buffer.BlockCopy(stream.ReadBytes(n*4),0,bounds[i],0,n*4);
            }
            for(int i=0;i<n;i++){
                var key=Key(node[i]);
                if(!grid.TryGetValue(key,out var ids))grid[key]=ids=new();
                ids.Add(i);
            }
        }
        public int Nearest(Vector3 p,Vector3 heading=default){
            float best=float.PositiveInfinity;int id=0;
            var center=Key(p);
            for(int radius=0;radius<256;radius++){
                for(int dx=-radius;dx<=radius;dx++)for(int dz=-radius;dz<=radius;dz++){
                    if(Max(Abs(dx),Abs(dz))!=radius || !grid.TryGetValue(center+new Vector2Int(dx,dz),out var ids))continue;
                    foreach(int i in ids){
                        float d=(node[i]-p).sqrMagnitude;
                        if(d>=best)continue;
                        if(heading!=default){
                            float alignment=-1;
                            for(int j=first[i];j<first[i+1];j++)
                                alignment=Max(alignment,Vector3.Dot(heading,(node[neighbour[j]]-node[i]).normalized));
                            d+=36*Max(0,-alignment);
                        }
                        if(d<best){best=d;id=i;}
                    }
                }
                if(best<=radius*radius*Step*Step)return id;
            }
            return id;
        }
        public float Departure(int v){
            if(first[v]==first[v+1])return 0;
            var d=node[neighbour[first[v]]]-node[v];
            return Atan2(d.x,d.z)*Rad2Deg;
        }
        public void Nearby(Vector3 origin,List<int> ids){
            ids.Clear();var center=Key(origin);
            for(int dx=-2;dx<=2;dx++)for(int dz=-2;dz<=2;dz++){
                if(!grid.TryGetValue(center+new Vector2Int(dx,dz),out var list))continue;
                foreach(int v in list){
                    if((node[v]-origin).sqrMagnitude>390*390)continue;
                    for(int j=first[v];j<first[v+1];j++)if(weight[j]<=2.9f){ids.Add(v);break;}
                }
            }
        }
        public int Next(int prev,int at,System.Random rng,out float speed,out float offset){
            float best=float.NegativeInfinity;int next=-1;
            var forward=prev<0?default:(node[at]-node[prev]).normalized;
            speed=0;offset=0;
            for(int j=first[at];j<first[at+1];j++){
                int v=neighbour[j];var delta=node[v]-node[at];
                if(v==prev||delta.sqrMagnitude<.0025f||weight[j]>3.6f)continue;
                float score=Vector3.Dot(forward,delta.normalized)+1.12f*(float)rng.NextDouble()-.11f*weight[j];
                if(score<best)continue;
                best=score;next=v;speed=Min(15,18/weight[j]);
            }
            if(next>=0){
                offset=1.13f;
                for(int j=first[next];j<first[next+1];j++)if(neighbour[j]==at){offset=speed>8?1.88f:1.29f;break;}
            }
            return next;
        }
        void Push(int id,float score){
            int i=heap.Count;heap.Add(default);
            while(i>0 && heap[(i-1)/2].score>score){heap[i]=heap[(i-1)/2];i=(i-1)/2;}
            heap[i]=(id,score);
        }
        (int id,float score) Pop(){
            var result=heap[0];var tail=heap[^1];heap.RemoveAt(heap.Count-1);
            if(heap.Count==0)return result;
            int i=0;
            while(i*2+1<heap.Count){
                int child=2*i+1;
                if(child+1<heap.Count && heap[child+1].score<heap[child].score)child++;
                if(heap[child].score>=tail.score)break;
                heap[i]=heap[child];i=child;
            }
            heap[i]=tail;return result;
        }
        public bool Find(Vector3 here,Vector3 destination,Vector3 heading){
            path.Clear();labels.Clear();heap.Clear();
            int start=Nearest(here,heading),end=Nearest(destination);
            Array.Fill(cost,float.PositiveInfinity);
            cost[start]=0;Push(start,0);
            while(heap.Count>0){
                var (u,score)=Pop();
                if(u==end){
                    for(int v=u;;v=previous[v]){
                        path.Add(node[v]);labels.Add(v==start?"":names[incoming[v]]);
                        if(v==start)break;
                    }
                    path.Reverse();labels.Reverse();
                    suffix=new float[path.Count];
                    for(int i=path.Count-2;i>=0;i--)suffix[i]=suffix[i+1]+Vector3.Distance(path[i],path[i+1]);
                    return true;
                }
                if(score>cost[u]+Estimate(u,end)+.1f)continue;
                for(int j=first[u];j<first[u+1];j++){
                    int v=neighbour[j];
                    float g=cost[u]+Vector3.Distance(node[u],node[v])*(shortest?1:weight[j]);
                    if(u==start&&!shortest && Vector3.Dot((node[v]-node[u]).normalized,heading)<-.45f)g+=152;
                    if(g>=cost[v])continue;
                    cost[v]=g;previous[v]=u;incoming[v]=road[j];Push(v,g+Estimate(v,end));
                }
            }
            return false;
        }
    }
    Network network;
    bool routing;
    int segment;
    float remaining,lastRoute;
    string instruction="";
    Vector3 projection,rerouteFrom;
    static string Metres(float m)=>m>999?(m/1000).ToString("0.0")+" km":RoundToInt(m)+" m";
    void Directions(int id){
        if(extraGoal!=id)extraGoal=-1;
        if(mode==Mode.Fly)ReturnCar();
        tour=false;map=false;target=id;
        network??=new Network();
        var watch=System.Diagnostics.Stopwatch.StartNew();
        routing=network.Find(Flat(player),spots[id].Road,mode==Mode.Drive?Forward(yaw):default);
        if(review)Debug.Log("ROUTE search "+watch.ElapsedMilliseconds+" ms");
        lastRoute=Time.time;rerouteFrom=player;segment=0;SetCursor();
        if(!routing){Notify("No connected street found");return;}
        Progress();
    }
    void Progress(){
        if(!routing||mode==Mode.Fly)return;
        var path=network.path;
        float min=float.PositiveInfinity;
        int start=segment;
        for(int i=Max(start-1,0);i<Min(start+12,path.Count-1);i++){
            var d=path[i+1]-path[i];
            Vector3 p=path[i]+d*Clamp01(Vector3.Dot(player-path[i],d)/Max(.001f,d.sqrMagnitude));
            float dist=Flat(player-p).sqrMagnitude;
            if(dist<min || (Abs(dist-min)<.001f && i==segment+1)){projection=p;min=dist;segment=i;}
        }
        if(path.Count<2 || ((player-path[^1]).sqrMagnitude<12*12 && segment>=path.Count-5)){
            routing=false;float walk=(player-spots[target].Pin).magnitude;
            Notify(walk>30?"End of road   /   "+Metres(walk)+" to pin":"Arrived   /   "+spots[target].name);return;
        }
        if(min>18*18 && Time.time-lastRoute>1.45f && (segment>0||Vector3.Distance(player,rerouteFrom)>23)){Directions(target);return;}
        remaining=Sqrt(min);instruction=min>18*18?"Join the highlighted road":"Continue to destination";
        var a=projection;bool decided=min>18*18;
        if(!decided && mode==Mode.Drive){
            int ahead=segment+1;
            while(ahead<path.Count-1&&(path[ahead]-projection).sqrMagnitude<16)ahead++;
            var angle=Vector3.SignedAngle(Forward(yaw),path[ahead]-projection,U);
            if(Abs(angle)>108){instruction="Turn around when safe";decided=true;}
            else if(Abs(angle)>52){instruction=angle>0?"Head right onto the route":"Head left onto the route";decided=true;}
        }
        for(int i=segment+1;i<path.Count;i++){
            if(decided){remaining+=Vector3.Distance(a,path[i])+network.suffix[i];break;}
            remaining+=Vector3.Distance(a,path[i]);a=path[i];
            if(decided||i==path.Count-1)continue;
            float turn=Vector3.SignedAngle(a-path[i-1],path[i+1]-a,U);
            if(Abs(turn)<33)continue;
            string streetName=network.labels[i+1];
            instruction=(Abs(turn)>145?"U-turn":turn>0?"Right":"Left")+(remaining<5?" now":" in "+Metres(remaining));
            if(streetName.Length>0)instruction+="   /   "+streetName;
            decided=true;
        }
    }
    void MapRoute(Rect area,Func<Vector3,Vector2> pixel,bool overview){
        if(!routing)return;
        var path=network.path;var old=GUI.matrix;Vector2 a=pixel(projection);
        for(int i=segment+1;i<path.Count;i++){
            Vector2 b=pixel(path[i]);
            if(i+1<path.Count && (a-b).sqrMagnitude<2)continue;
            Vector2 d=b-a;
            if(overview||area.Contains(a)||area.Contains(b)){
                if(!overview){
                    float enter=0,exit=1;
                    for(int axis=0;axis<2;axis++){
                        if(Abs(d[axis])<.0001f)continue;
                        float t0=(area.min[axis]-a[axis])/d[axis],t1=(area.max[axis]-a[axis])/d[axis];
                        enter=Max(enter,Min(t0,t1));exit=Min(exit,Max(t0,t1));
                    }
                    a+=enter*d;d*=Max(0,exit-enter);
                }
                GUIUtility.RotateAroundPivot(Atan2(d.y,d.x)*Rad2Deg,a);
                Panel(new Rect(a.x-1,a.y-2,d.magnitude+2,4),new Color(1,.66f,.18f));
                GUI.matrix=old;
            }
            a=b;
        }
    }
    void GuideArrows(float scale){
        if(!routing||mode==Mode.Fly)return;
        var path=network.path;var a=projection;
        float next=9,total=0;
        for(int i=segment+1;i<path.Count&&total<105;i++){
            var d=path[i]-a;float length=d.magnitude;
            while(next<total+length&&next<105){
                var p=a+d.normalized*(next-total)+U*.34f;
                p.y+=DeckHeight(p,d,true);
                var v=cam.WorldToScreenPoint(p);
                if(v.z>1 && v.x>0 && v.x<Screen.width && v.y>0 && v.y<Screen.height){
                    var side=Vector3.Cross(U,d.normalized);
                    var tip=cam.WorldToScreenPoint(p+d.normalized*.85f);
                    foreach(int sign in new[]{-1,1}){
                        var leg=cam.WorldToScreenPoint(p+side*.78f*sign-d.normalized*.57f);
                        Vector2 origin=new(leg.x/scale,(Screen.height-leg.y)/scale);
                        Vector2 diff=new((tip.x-leg.x)/scale,(leg.y-tip.y)/scale);
                        GUIUtility.RotateAroundPivot(Atan2(diff.y,diff.x)*Rad2Deg,origin);
                        Panel(new Rect(origin.x,origin.y-2,diff.magnitude+1,4),new Color(1,.69f,.18f,.89f));
                        GUI.matrix=baseMatrix;
                    }
                }
                next+=14;
            }
            total+=length;a=path[i];
        }
    }
}
