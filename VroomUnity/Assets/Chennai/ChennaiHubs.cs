using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] class StationSite {
        public int index,mode;
        public float x,z,angle,ex,ez;
        public bool kiosk;
    }
    [Serializable] class AirPath {
        public float width;
        public float[] points;
        public Vector3 Point(int i)=>V(points[2*i],points[2*i+1]);
        public int Count=>points.Length/2;
    }
    [Serializable] class Terminal : AirPath {
        public int number;
        public string source;
        public float x,z,front;
        public int[] indices;
    }
    [Serializable] class TransportSites {
        public StationSite[] sites;
        public Terminal[] air;
        public AirPath[] paths;
        public int[] remove;
    }
    readonly Dictionary<int,StationSite> stations=new();
    readonly Dictionary<int,Terminal> terminals=new();
    readonly Dictionary<Vector2Int,List<Vector3>> stationForecourts=new();
    void ReadHubs(){
        var hubs=JsonUtility.FromJson<TransportSites>(File.ReadAllText(FileAt("Hubs.json")));
        replaced.UnionWith(hubs.remove);
        spots[17].name="Chennai Airport Metro";
        foreach(var s in hubs.sites){
            stations.Add(s.index,s);
            var p=V(s.ex,s.ez)-Forward(s.angle)*3.4f;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                var cell=Cell(p)+new Vector2Int(x,z);
                if(!stationForecourts.TryGetValue(cell,out var list2))stationForecourts[cell]=list2=new();
                list2.Add(p);
            }
        }
        var list=new List<Place>(spots);
        BeginBatch();
        foreach(var path in hubs.paths){
            bool runway=path.width>30;
            for(int i=1;i<path.Count;i++){
                var a=path.Point(i-1)+U*(runway?-.014f:-.024f);
                var b=path.Point(i)+U*a.y;
                var d=(b-a).normalized;var r=Vector3.Cross(U,d);
                Strip(a-d*2,b+d*2,r*path.width*.5f,C(runway?0x585a57:0x797973));
                if(!runway)Strip(a+U*.01f,b+U*.01f,r*.13f,C(0xd7ae49));
                else{
                    for(float t=0;t<(b-a).magnitude-1;t+=32){
                        var p=a+d*t+U*.015f;
                        Strip(p,p+d*Min(17,(b-a).magnitude-t),r*.49f,C(0xeee8d8));
                    }
                    for(int j=-1;j<=1;j+=2){
                        var edge=r*(path.width*.5f-.6f)*j+U*.01f;
                        Strip(a+edge,b+edge,r*.22f,C(0xece7db));
                    }
                }
            }
        }
        foreach(var t in hubs.air){
            terminals.Add(list.Count,t);
            var front=Forward(159);
            var road=network.node[network.Nearest(V(t.x,t.z)+front*112)];
            list.Add(new Place{name="Chennai International Airport - Terminal "+t.number,
                model="",group="Airport",source=t.source,x=t.x,z=t.z,sx=road.x,sz=road.z,angle=69});
            TerminalShell(t);
            for(int i=-1;i<=1;i++){
                var p=V(t.x,t.z)-front*(t.number==4?183:157)+Forward(69)*i*54;
                Model("Airliner",p,159);
                var right=Forward(69);
                Strip(p-front*43-U*.042f,p+front*36-U*.042f,right*26.98f,C(0x9f9a8b));
                Strip(p-front*42-U*.019f,p+front*14-U*.019f,right*.17f,C(0xe8ab26));
                for(int j=-1;j<=1;j+=2){
                    var side=p+j*right*23-U*.018f;
                    Strip(side-front*25,side+front*21,right*.14f,C(0xf7f0db));
                    Strip(side+front*21,side+front*21-right*j*13,front*.16f,C(0xd1c4ab));
                }
            }
        }
        spots=list.ToArray();
        EndBatch("Meenambakkam airfield");
    }
    void BeginBatch(){
        solid=false;pos.Clear();colors.Clear();tris.Clear();walls.Clear();
    }
    GameObject EndBatch(string title){
        var go=new GameObject(title);
        var m=new Mesh{name=title,indexFormat=IndexFormat.UInt32};
        m.SetVertices(pos);m.SetColors(colors);m.SetTriangles(tris,0);m.RecalculateNormals();
        if(walls.Count>0)go.AddComponent<MeshCollider>().sharedMesh=CollisionMesh();
        go.AddComponent<MeshFilter>().sharedMesh=m;
        go.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        return go;
    }
    void TerminalShell(Terminal t){
        bool gold=t.number==2;
        var trim=gold?C(0xe0ac55,11):C(0xe4e7e1,11);
        float Roof(Vector3 p)=>gold?23:17;
        int start=pos.Count;
        for(int j=0;j<t.Count;j++){
            var p=t.Point(j);Vertex(p+U*Roof(p),cement);
        }
        for(int j=0;j<t.indices.Length;j+=3)
            Tri(start+t.indices[j],start+t.indices[j+2],start+t.indices[j+1]);
        for(int j=0;j<t.Count;j++){
            var a=t.Point(j);var b=t.Point((j+1)%t.Count);
            var d=(b-a).normalized;var n=Vector3.Cross(U,d);
            float h=Roof(a),k=Roof(b);
            solid=true;
            Quad(a,a+U*h,b+U*k,b,C(gold?0x49717c:0x36515c,42));
            solid=false;
            int bays=Max(1,RoundToInt((b-a).magnitude/3.7f));
            for(int i=0;i<bays;i++){
                float f=i/(float)bays;
                var p=Vector3.Lerp(a,b,f);
                Box(p+n*.04f,d*(i%4==0?.22f:.065f),n*.23f,Lerp(h,k,f),trim);
            }
            foreach(float y in new[]{.1f,4,8,12})
                Box((a+b)*.5f+n*.21f+U*y,(b-a)*.5f,n*(y==8?1.8f:.12f),y==8?.65f:.21f,cement);
            var l=a+U*h;var r=b+U*k;
            Quad(l,l+n*3+U,r+n*3+U,r,trim);
            Quad(l+n*3,l+n*3+U,r+n*3+U,r+n*3,trim);
        }
        // Separate roof runs on the landside halls and the offset airside piers.
        var along=Forward(69);var front=Forward(159);
        var centre=V(t.x,t.z);
        void Vault(float startX,float endX,float from,float to,int waves){
            float width=(endX-startX)/waves;
            for(int bay=0;bay<waves;bay++){
                Vector3 Arch(int i,float depth){
                    float u=i/16f;
                    float rise=(gold?4.6f:3.9f)*Sin(PI*u);
                    return centre+along*(startX+(bay+u)*width)+front*depth+U*(Roof(centre)+.34f+rise);
                }
                for(int j=0;j<16;j++){
                    var a=Arch(j,from);var b=Arch(j,to);
                    var d=Arch(j+1,from);var e=Arch(j+1,to);
                    var sky=j==7||j==8;
                    Quad(a,b,e,d,sky?pane:C(gold?0xe4d6bb:0xe8ebed,11));
                    Quad(a,b,b+U*.19f,a+U*.19f,trim);
                    Quad(b,b-U*1.07f,e-U*1.07f,e,trim);
                    Quad(a,a-U*1.07f,d-U*1.07f,d,trim);
                    for(float z=from+4;sky&&z<to;z+=5)Strip(Arch(j,z)+U*.05f,Arch(j+1,z)+U*.05f,front*.09f,metal);
                }
            }
        }
        switch(t.number){
            case 1: Vault(-109,106,5,t.front+3,6);Vault(-133,140,-66,-14,8);break;
            case 4: Vault(-87,138,3,t.front+3,6);Vault(-134,51,-72,-13,5);break;
            case 2: Vault(-137,54,-78,t.front+3,6);Vault(54,147,-78,43,4);break;
        }
        float setback=t.front;
        for(int i=-5;i<=(gold?1:5);i++){
            var p=centre+along*(i*15)+front*setback;
            Box(p+front*1.13f,along*.42f,front*.42f,16.1f,trim);
            Box(p+front*1.22f+U*5.2f,along*7.5f,front*2.7f,.46f,trim);
            if(i%2==0){
                Box(p+front*.36f,along*3.4f,front*.15f,4.35f,iron);
                for(int j=-2;j<=2;j++)Box(p+front*.54f+along*(j*1.29f),along*.58f,front*.05f,3.8f,pane);
            }
        }
        var board=centre+front*(setback+1.91f)+U*(gold?17.5f:13.06f);
        var title="CHENNAI    /    TERMINAL  "+t.number;
        float length=0;
        foreach(char ch in title)length+=castLetters[ch].advance+.035f;
        float half=length*1.21f;
        Box(board,along*(half+1.36f),front*.29f,3.55f,C(0x152e42));
        Box(board-U*.21f,along*(half+1.36f),front*.34f,.21f,trim);
        CastName(board-along*half+U*.55f+front*.295f,front,2.42f,title,0xfff7e2);
    }
    void StationBuildings(){
        foreach(var pair in stations){
            var s=pair.Value;var name=spots[pair.Key].name;
            bool metro=s.mode!=0;
            if(s.kiosk){
                var door=Model(metro?"MetroDoor":"RailDoor",V(s.ex,s.ez),s.angle);
                foreach(float side in new[]{-1f,1f}){
                    var edge=door.gameObject.AddComponent<BoxCollider>();
                    edge.center=V(side*2.65f,0,1.81f);edge.size=V(.34f,4.34f,3.62f);
                }
                var station=Board(door,V(0,-2.65f,3.91f),0,5.92f,.51f,Color.white);
                station.text=name;
                AddLogo(station,spots[pair.Key].logo,true);
            }
            if(s.mode==1)continue;
            int half=metro?5:4;
            for(int i=-half;i<=half;i++){
                var p=V(s.x,s.z,metro?10:0)+Forward(s.angle)*(10*i);
                var span=Model(metro?"MetroVault":"RailVault",p,s.angle);
                if(i==0)for(int sign=-1;sign<=1;sign+=2){
                    var station=Board(span,V(sign*(metro?9.78f:7.58f),0,6.29f),-sign*90,9,.64f,Color.white);
                    station.text=name;
                    AddLogo(station,spots[pair.Key].logo,true);
                }
            }
        }
    }
}
