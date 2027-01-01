using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Pivots measured on the baked meshes in metres. Dealer cars can have
    // asymmetric overhangs and staggered tyres. Bikes have one wheel per axle.
    readonly struct ExhibitAxle {
        public readonly float z, radius, track, halfWidth;
        public ExhibitAxle(float z,float radius,float track=0,float halfWidth=.113f){
            this.z=z;this.radius=radius;this.track=track;this.halfWidth=halfWidth;
        }
    }
    static (ExhibitAxle rear,ExhibitAxle front) ExhibitAxles(string name){
        (ExhibitAxle,ExhibitAxle) Pair(float half,float radius,float track=0)
            =>(new(-half,radius,track),new(half,radius,track));
        return name switch {
            "Show-BMW"=>Pair(1.4805f,.346f,.8045f),
            "Show-Audi"=>Pair(1.4095f,.329f,.8145f),
            "Show-MINI"=>Pair(1.2475f,.31f,.7545f),
            "Show-Skoda"=>Pair(1.3255f,.313f,.767f),
            "Show-Maruti Suzuki"=>Pair(1.225f,.305f,.7585f),
            "Show-Hyundai"=>Pair(1.29f,.304f,.7785f),
            "Show-Mercedes-Benz"=>Pair(1.4325f,.34f,.801f),
            "Show-Tata"=>Pair(1.249f,.334f,.793f),
            "Show-Nissan"=>Pair(1.25f,.325f,.770f),
            "Show-Royal Enfield"=>Pair(.695f,.333f),
            "Show-Honda"=>Pair(.63f,.236f),
            "Show-TVS"=>Pair(.637f,.243f),
            "Show-Yamaha"=>Pair(.663f,.297f),
            "Show-KTM"=>Pair(.679f,.303f),
            "Show-BMW Motorrad"=>Pair(.687f,.306f),
            "Dealer-M4"=>(new(-1.321f,.378f,.799f,.163f),new(1.543f,.378f,.799f,.163f)),
            "Dealer-M8"=>(new(-1.348f,.392f,.821f,.146f),new(1.485f,.389f,.821f,.146f)),
            "Dealer-AMG"=>(new(-1.302f,.384f,.908f,.179f),new(1.378f,.375f,.909f,.177f)),
            "Dealer-e-tron"=>(new(-1.429f,.377f,.817f,.176f),new(1.471f,.372f,.808f,.175f)),
            "Dealer-Q3"=>(new(-1.325f,.372f,.803f,.142f),new(1.336f,.372f,.803f,.142f)),
            "Dealer-Veloster"=>(new(-1.372f,.336f,.794f,.125f),new(1.263f,.336f,.794f,.125f)),
            "Dealer-Nexon"=>(new(-1.299f,.329f,.742f,.142f),new(1.227f,.329f,.742f,.142f)),
            "Dealer-Alto"=>(new(-1.303f,.316f,.677f,.144f),new(1.254f,.316f,.634f,.144f)),
            "Dealer-R34"=>(new(-1.332f,.365f,.761f,.14f),new(1.339f,.366f,.761f,.14f)),
            // Split treads and faceted low-poly rims lack a single circular
            // component. Pivots measured from the contact patches and rim rings.
            "Import-79"=>(new(-1.276f,.349f,.816f,.224f),new(1.44f,.349f,.787f,.224f)),
            "Import-106"=>(new(-1.347f,.358f,.827f,.198f),new(1.25f,.358f,.827f,.198f)),
            "Import-122"=>(new(-1.44f,.344f,.788f,.15f),new(1.492f,.344f,.788f,.15f)),
            "Import-143"=>(new(-1.151f,.224f,0,.075f),new(.949f,.224f,.585f,.075f)),
            "Import-144"=>(new(-1.365f,.388f,.85f,.23f),new(1.584f,.388f,.85f,.23f)),
            "Import-161"=>(new(-1.353f,.38f,.786f,.222f),new(1.487f,.364f,.786f,.214f)),
            "Import-168"=>(new(-1.442f,.365f,.853f,.187f),new(1.835f,.365f,.853f,.187f)),
            "Import-217"=>(new(-1.539f,.395f,.803f,.241f),new(1.312f,.338f,1.066f,.208f)),
            "Import-220" or "Import-224" or "Import-230"=>(new(-1.162f,.622f,.921f,.323f),new(1.424f,.622f,.921f,.323f)),
            "Import-221"=>(new(-1.31f,.294f,.595f,.187f),new(1.384f,.294f,.595f,.187f)),
            "Import-226"=>(new(-1.797f,.486f,1.05f,.228f),new(2.144f,.486f,1.05f,.228f)),
            "Import-235"=>(new(-1.168f,.286f,.669f,.163f),new(.981f,.286f,.773f,.163f)),
            "Import-237"=>(new(-1.174f,.34f,.915f,.176f),new(1.315f,.34f,.915f,.176f)),
            "Import-240"=>(new(-1.559f,.36f,.717f,.166f),new(1.277f,.366f,.717f,.165f)),
            "Import-241"=>(new(-1.31f,.366f,.967f,.214f),new(1.643f,.366f,.957f,.214f)),
            "Import-243"=>(new(-1.184f,.35f,.881f,.24f),new(1.302f,.35f,.876f,.235f)),
            _=>default
        };
    }
    sealed class ExhibitParts {
        public Mesh body,stand;
        public Mesh[] wheels;
        public Vector3[] hubs;
    }
    sealed class ExhibitRig {
        public Mesh source;
        public bool imported;
        public Transform[] wheels;
        public Transform pilot,stand;
    }
    readonly Dictionary<Mesh,ExhibitParts> exhibitParts=new();
    readonly Dictionary<Transform,ExhibitRig> exhibitRigs=new();
    readonly Dictionary<int,Mesh> exhibitRiders=new();

    // A round component reaching the floor anchors each axle. This works for
    // ribbed tires and split rims without cutting a club fender off the body.
    static ExhibitAxle InferAxle(Vector3[] lo,Vector3[] hi,float side,int sign){
        float best=0;
        ExhibitAxle axle=default;
        for(int i=0;i<lo.Length;i++){
            if(lo[i].y>.17f)continue;
            var center=(hi[i]+lo[i])*.5f;
            var size=hi[i]-lo[i];
            if(sign*center.z<.36f||Abs(center.x)<side*.42f||size.x>side*.68f)continue;
            if(size.z<.22f||size.z>1.95f||Abs(size.y-size.z)>size.z*.16f)continue;
            if(center.y<=.1f||center.y>1.04f||size.z<best)continue;
            best=size.z;
            axle=new(center.z,center.y,Abs(center.x),Max(size.x*.5f+.049f,center.y*.48f));
        }
        return axle;
    }

    // Move complete connected pieces into wheel space. A chassis triangle
    // crossing a wheel well must never drag the sill along with the tread.
    static ExhibitParts SeparateExhibit(string name,Mesh source,bool bike){
        var (rear,front)=ExhibitAxles(name);
        var result=new ExhibitParts{body=source,wheels=System.Array.Empty<Mesh>()};
        if(!source.isReadable)return result;
        var p=source.vertices;
        var normals=source.normals;var colours=source.colors32;
        var uv=source.uv;
        var tris=source.triangles;
        var parent=new int[p.Length];
        int Root(int i){
            while(i!=parent[i]){parent[i]=parent[parent[i]];i=parent[i];}
            return i;
        }
        // The procedural meshes export independent face corners. Weld positions
        // for classification only, preserving split normals and paint boundaries.
        var weld=name.StartsWith("Show-",System.StringComparison.Ordinal)?new Dictionary<Vector3,int>():null;
        for(int i=0;i<p.Length;i++){
            parent[i]=i;
            if(weld==null)continue;
            if(weld.TryGetValue(p[i],out var j))parent[i]=j;
            else weld.Add(p[i],i);
        }
        for(int i=0;i<tris.Length;i+=3){
            int a=Root(tris[i]);
            parent[Root(tris[i+1])]=a;
            parent[Root(tris[i+2])]=a;
        }
        bool inferred=rear.radius<=0;
        if(inferred){
            var lo=new Vector3[p.Length];var hi=new Vector3[p.Length];
            for(int i=0;i<p.Length;i++){
                int id=Root(i);
                if(id==i)lo[i]=hi[i]=p[i];
            }
            for(int i=0;i<p.Length;i++){
                int id=Root(i);
                lo[id]=Vector3.Min(lo[id],p[i]);hi[id]=Vector3.Max(hi[id],p[i]);
            }
            rear=InferAxle(lo,hi,source.bounds.extents.x,-1);
            front=InferAxle(lo,hi,source.bounds.extents.x,1);
            if(rear.radius<=0||front.radius<=0)return result;
        }
        int n=bike?2:rear.track==0?3:4;
        var hubs=new Vector3[n];
        for(int i=0;i<n;i++){
            var a=i<n/2?rear:front;
            hubs[i]=new Vector3((i<n/2?i==0:i==n/2)?-a.track:a.track,a.radius,a.z);
        }
        var group=new int[p.Length];
        for(int i=0;i<p.Length;i++){
            var v=p[i];
            int id=Root(i);
            if(group[id]<0)continue;
            var axle=v.z>0?front:rear;
            int slot=(v.z>0?n/2:0)+(axle.track==0||v.x<0?0:1);
            var d=v-hubs[slot];
            float r=axle.radius+(bike?.002f:inferred?.032f:.012f);
            int part=Abs(d.x)<axle.halfWidth && d.y*d.y+d.z*d.z<=r*r?slot+1:-1;
            // Two short legs of the centre stand disappear under the footrests.
            if(bike&&v.z>-.29f&&v.z<-.19f&&v.y<.28f&&Abs(v.x)<.15f)part=n+1;
            group[id]=group[id]==0||group[id]==part?part:-1;
        }
        var pieces=new List<int>[n+2];
        for(int i=0;i<pieces.Length;i++)pieces[i]=new List<int>();
        for(int i=0;i<tris.Length;i+=3){
            var piece=pieces[Max(0,group[Root(tris[i])])];
            piece.Add(tris[i]);piece.Add(tris[i+1]);piece.Add(tris[i+2]);
        }
        for(int i=1;i<=n;i++)if(pieces[i].Count<30)return result;
        var remap=new int[p.Length];
        Mesh Bake(List<int> faces,Vector3 origin,string label){
            var vertices=new List<Vector3>();var ns=new List<Vector3>();var cs=new List<Color32>();
            var coords=uv.Length==p.Length?new List<Vector2>():null;
            for(int j=0;j<faces.Count;j++){
                int i=faces[j];
                if(remap[i]==0){
                    vertices.Add(p[i]-origin);ns.Add(normals[i]);cs.Add(colours[i]);coords?.Add(uv[i]);
                    remap[i]=vertices.Count;
                }
                faces[j]=remap[i]-1;
            }
            var mesh=new Mesh{name=name+" "+label,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);mesh.SetNormals(ns);mesh.SetColors(cs);
            if(coords!=null)mesh.SetUVs(0,coords);
            mesh.SetTriangles(faces,0);mesh.UploadMeshData(true);
            return mesh;
        }
        result.body=Bake(pieces[0],default,"body");
        result.hubs=hubs;result.wheels=new Mesh[n];
        for(int i=0;i<n;i++)result.wheels[i]=Bake(pieces[i+1],hubs[i],"wheel "+i);
        if(pieces[n+1].Count>0)result.stand=Bake(pieces[n+1],default,"stand");
        return result;
    }

    Transform MakeShowroomRig(string meshName,string displayName,Color32 paint,bool bike){
        var source=models[meshName];
        if(!exhibitParts.TryGetValue(source,out var parts))
            exhibitParts[source]=parts=SeparateExhibit(meshName,source,bike);
        Transform Part(string label,Mesh mesh,Transform container,Vector3 origin){
            var child=new GameObject(label).transform;
            child.SetParent(container,false);child.localPosition=origin;
            child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            child.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
            return child;
        }
        var root=Part(displayName,parts.body,null,default);
        var block=new MaterialPropertyBlock();block.SetColor("_Paint",paint);
        if(!bike)block.SetVector("_CarState",new Vector4(0,0,0,2));
        var shell=root.GetComponent<Renderer>();
        shell.SetPropertyBlock(block);
        ApplyBodyTexture(shell,meshName);
        var rig=new ExhibitRig{
            source=source,
            imported=!meshName.StartsWith("Dealer-",System.StringComparison.Ordinal)
                &&!meshName.StartsWith("Show-",System.StringComparison.Ordinal),
            wheels=new Transform[parts.wheels.Length]
        };
        for(int i=0;i<rig.wheels.Length;i++){
            rig.wheels[i]=Part("Wheel "+i,parts.wheels[i],root,parts.hubs[i]);
            ApplyBodyTexture(rig.wheels[i].GetComponent<Renderer>(),meshName);
        }
        if(bike){
            int pose=meshName is "Show-Honda" or "Show-TVS"?0:meshName=="Show-Royal Enfield"?1:2;
            if(!exhibitRiders.TryGetValue(pose,out var rider))
                exhibitRiders[pose]=rider=MakeExhibitRider(pose);
            rig.pilot=Part("Helmeted rider",rider,root,default);
            if(parts.stand)rig.stand=Part("Centre stand",parts.stand,root,default);
        }
        exhibitRigs[root]=rig;
        UpdateShowroomRig(root,0,0,false);
        return root;
    }

    void UpdateShowroomRig(Transform t,float steer,float roll,bool riding){
        if(!exhibitRigs.TryGetValue(t,out var rig))return;
        if(rig.pilot){
            if(rig.pilot.gameObject.activeSelf!=riding)rig.pilot.gameObject.SetActive(riding);
            if(rig.stand&&rig.stand.gameObject.activeSelf==riding)rig.stand.gameObject.SetActive(!riding);
        }
        float angle=riding?Clamp(steer,-1,1)*(rig.pilot?17:26):0;
        foreach(var wheel in rig.wheels){
            var hub=wheel.localPosition;
            wheel.localRotation=Quaternion.AngleAxis(hub.z>0?angle:0,U)*Quaternion.AngleAxis(roll*Rad2Deg/hub.y,E);
        }
    }

    void DestroyExhibitParts(Mesh source,ExhibitParts parts){
        if(parts.body!=source)Destroy(parts.body);
        if(parts.stand)Destroy(parts.stand);
        foreach(var wheel in parts.wheels)Destroy(wheel);
    }

    void ForgetShowroomRig(Transform t){
        if(!exhibitRigs.Remove(t,out var rig)||!rig.imported)return;
        foreach(var other in exhibitRigs.Values)if(other.source==rig.source)return;
        if(exhibitParts.Remove(rig.source,out var parts))DestroyExhibitParts(rig.source,parts);
    }

    void ReleaseShowroomRigs(){
        foreach(var pair in exhibitParts)DestroyExhibitParts(pair.Key,pair.Value);
        foreach(var rider in exhibitRiders.Values)Destroy(rider);
        exhibitParts.Clear();exhibitRiders.Clear();exhibitRigs.Clear();
    }

    // One mesh and one draw per rider. Pose the limbs around each style of
    // frame, with boot soles on the footboards or pegs and gloves at the grips.
    static Mesh MakeExhibitRider(int pose){
        var points=new List<Vector3>();var shades=new List<Color32>();var triangles=new List<int>();
        void Sweep(Vector3 a,Vector3 b,float width,float depth,Color32 shade,
                   params (float h,float r)[] sections){
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,N);
            if(x.sqrMagnitude<.02f)x=Vector3.Cross(U,axis);
            x.Normalize();var y=Vector3.Cross(axis,x);
            const int sides=16;
            for(int j=0;j<sections.Length;j++){
                var (h,r)=sections[j];var center=Vector3.Lerp(a,b,h);
                int start=points.Count;
                for(int i=0;i<sides;i++){
                    float theta=2*PI*i/sides;
                    points.Add(center+r*(x*(width*Cos(theta))+y*(depth*Sin(theta))));
                    shades.Add(shade);
                    if(j==0)continue;
                    int from=start+i,to=start+(i+1)%sides;
                    triangles.Add(from-sides);triangles.Add(to-sides);triangles.Add(to);
                    triangles.Add(from-sides);triangles.Add(to);triangles.Add(from);
                }
            }
        }
        void Limb(Vector3 a,Vector3 b,float size,Color32 colour){
            Sweep(a,b,size,size,colour,(0,.04f),(.09f,.87f),(.28f,1),(.84f,.76f),(.96f,.58f),(1,.02f));
        }
        var jacket=C(0x243444);var stripe=C(0xe0833c);var boot=C(0x211e1e);
        var jeans=C(0x374758);var helmet=C(0xe9e7dd,10);var visor=C(0x15202d,10);
        bool scooter=pose==0;
        float seat=scooter?.784f:.795f;
        float hip=scooter?-.193f:-.284f;
        float shoulder=pose==2?-.046f:hip+.109f;
        var waist=V(0,hip,seat+.069f);var neck=V(0,shoulder,seat+.569f);
        Sweep(waist-U*.094f,waist+U*.133f,.181f,.163f,jeans,
              (0,.02f),(.19f,.88f),(.54f,1),(.91f,.85f),(1,.02f));
        Sweep(waist,neck,.211f,.145f,jacket,(0,.05f),(.05f,.827f),(.239f,.78f),
              (.612f,.924f),(.821f,1),(.928f,.91f),(1,.24f));
        Sweep(Vector3.Lerp(waist,neck,.673f),Vector3.Lerp(waist,neck,.742f),
              .211f,.145f,stripe,(0,.963f),(1,.99f));
        Limb(neck-U*.08f,neck+U*.124f,.081f,boot);
        var chin=neck+N*.033f;
        Sweep(chin,chin+U*.314f,.148f,.174f,helmet,
              (0,.047f),(.09f,.812f),(.351f,.989f),(.558f,1),(.779f,.891f),(.924f,.624f),(1,.02f));
        Sweep(chin+N*.064f+U*.094f,chin+N*.071f+U*.237f,.144f,.129f,visor,
              (0,.36f),(.125f,.921f),(.52f,1),(.89f,.913f),(1,.38f));
        for(int s=-1;s<=1;s+=2){
            var knee=V(s*(scooter?.159f:.226f),scooter?.216f:.079f,scooter?.683f:.664f);
            var ankle=V(s*(scooter?.153f:.198f),scooter?.062f:-.179f,scooter?.325f:.384f);
            var elbow=V(s*.254f,.033f,1.062f);
            var glove=V(s*.316f,.306f,1.031f);
            Limb(waist+s*E*.098f-N*.058f,knee+N*.078f,.115f,jeans);
            Limb(knee+U*.059f,ankle-U*.031f,.086f,jeans);
            Limb(ankle-N*.083f-U*.017f,ankle+N*.187f-U*.031f,.076f,boot);
            Limb(neck+s*E*.151f-U*.032f,elbow-U*.057f,.089f,jacket);
            Limb(elbow-N*.052f,glove,.074f,jacket);
            Limb(glove-N*.083f,glove+N*.067f,.059f,boot);
        }
        var mesh=new Mesh{name="Seated rider "+pose};
        mesh.SetVertices(points);mesh.SetColors(shades);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();mesh.UploadMeshData(true);return mesh;
    }
}
