using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    public Transform walker;
    readonly List<Drive.Walker> crowd=new();
    readonly List<Fleet> buses=new();
    readonly List<Vector3[]> footpaths=new();
    readonly Dictionary<(Mesh,int),Mesh> residentOutfits=new();
    void Populate(){
        string[] coats={"ba4331","faf3cf","326480","15655c","805b80","926538","495362","efad5c","426273","e6ddbe","a64e74","518965","9b583a","359c99","685673","d58732","ece7dc"};
        for(int i=0;i<40;i++){
            var rig=Instantiate(walker);
            foreach(var piece in rig.GetComponentsInChildren<MeshFilter>(true)){
                var mesh=piece.sharedMesh;
                if(piece.name=="Actor_Head" && i%5<2 && models.TryGetValue("Actor_HeadLocal",out var alternate))
                    mesh=alternate;
                if(mesh && mesh.isReadable)
                    piece.sharedMesh=Drive.Outfit(mesh,(i*7+i/3)%4,piece.name,residentOutfits);
            }
            var person=new Drive.Walker(rig,coats[i%coats.Length],.86f+.024f*(i%8)){phase=i*2.36f};
            rig.localScale=Vector3.Scale(rig.localScale,V(.88f+.063f*(i%5),.91f+.054f*(i%4),1));
            crowd.Add(person);people.Add(new Resident());
        }
        using var f=new BinaryReader(File.OpenRead(FileAt("Bus.bin")));
        int n=f.ReadInt32();
        for(int i=0;i<n;i++){
            int id=f.ReadInt32(),len=f.ReadInt32();
            var path=new Vector3[f.ReadInt32()];
            for(int j=0;j<path.Length;j++)path[j]=V(f.ReadSingle(),f.ReadSingle());
            for(int j=path.Length-1;j>0;j--){
                var left=Vector3.Cross((path[j]-path[j-1]).normalized,U);
                path[j]+=left*1.22f;
            }
            var body=Model("Bus",path[0],0);
            body.name="MTC / OSM "+id;
            for(int j=0;j<path.Length;j++){
                var d=path[Min(j+1,path.Length-1)]-path[Max(0,j-1)];
                path[j].y=DeckHeight(path[j],d,true);
            }
            var run=new LineRun(path);
            var bus=new Fleet{body=body,run=run,route=services.routes[i],metres=Repeat(i*517.3f,run.Length),speed=8+i%4};
            while(bus.call<bus.route.calls.Length&&bus.route.calls[bus.call].m<bus.metres)bus.call++;
            body.position=run.Sample(bus.metres);
            buses.Add(bus);
        }
        for(int j=0;j<6;j++){
            var s=spots[j];
            var forward=Forward(s.yaw);
            var right=Vector3.Cross(U,forward);
            Vector3 Local(float x,float y)=>s.Pin+right*x-forward*y;
            if(j==0){
                for(int k=-4;k<=4;k++){
                    if(k==0)continue;
                    Model("Auto",Local(k*8,25),s.yaw+78+k%3*6);
                }

            }

        }
    }
    void WalkingRoutes(){
        footpaths.Clear();
        int landmarkPaths=0;
        for(int j=0;j<6;j++){
            var s=spots[j];
            if((s.Pin-player).sqrMagnitude>180*180)continue;
            float length=j switch {0=>48,1=>14,2=>23,3=>35,4=>8,_=>9};
            float front=j switch {0=>16,1=>10,2=>7,3=>22,4=>32,_=>10};
            for(int k=0;k<6;k++){
                var depth=Forward(s.yaw);
                var p=s.Pin-depth*(front+k*(j==2?1.86f:1.06f));
                if(j==2)p.y=-.056f;
                var dir=Forward(s.yaw+90)*(length*(.71f+.07f*k))+depth*(k%3-1)*1.25f;
                if(k%2==1)dir=-dir;
                footpaths.Add(new[]{p-dir,p+dir});landmarkPaths++;
            }
        }
        foreach(int id in new[]{gandhi,labour}){
            var s=spots[id];
            if((s.Pin-player).sqrMagnitude>130*130)continue;
            var axis=Forward(s.yaw);var along=Vector3.Cross(U,axis);
            for(int i=0;i<3;i++){
                var mid=s.Pin+axis*((id==gandhi?4.3f:5.2f)+.78f*i);
                var span=along*(i==1?-8:7);
                footpaths.Add(new[]{mid-span,mid+span});landmarkPaths++;
            }
        }
        foreach(var pair in lanes)if((pair.Key-Key(player)).sqrMagnitude<=2){
            foreach(var path in pair.Value)for(int i=1;i<path.Length;i++){
                Vector3 d=path[i]-path[i-1];
                if(d.sqrMagnitude<16*16 || (path[i]-player).sqrMagnitude>135*135)continue;
                if(DeckHeight(path[i],d,true)>1)continue;
                var displacement=Vector3.Cross(d.normalized,U)*3.8f;
                footpaths.Add(new[]{path[i-1]+displacement,path[i]+displacement});
            }
        }
        // Short landmark promenades should not host the entire city pool.
        residentLimit=landmarkPaths>0?Min(crowd.Count,12+2*(footpaths.Count-landmarkPaths)):crowd.Count;
    }
    int residentLimit;
    int crowdTick;
    void AnimateCity(float dt){
        BusStep(dt);
        Residents(dt);
    }
}
