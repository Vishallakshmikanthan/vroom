using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Linked interiors use a separate stage below the city. x/z stay at the last
// exterior door, so traffic, the parked car and the police search keep running.
public sealed partial class Drive {
    [Serializable] class Layout {public Room[] rooms;}
    [Serializable] class Room {public float clerkX,clerkZ,clerkYaw,actionX,actionZ;public Fixture[] boxes;}
    [Serializable] class Fixture {public float x,z,w,d,h;}
    sealed class Address {
        public Vector2 front,rear;
        public float roof;
        public int kind;
        public Transform shutter;
    }
    readonly Dictionary<string,Mesh> detail=new();
    readonly List<Address> locations=new();
    readonly string[] places={"SUNPIER MARKET","MOTEL 07","WATERFRONT GARAGE","TIDE HOTEL","CLINIC","POLICE STATION","RESIDENCES","SIERRA LODGE"};
    readonly Color32[] pins={new(255,174,68,255),new(183,147,255,255),new(78,241,188,255),new(242,208,130,255),new(255,101,113,255),new(112,178,255,255)};
    int inside=-1;
    Vector2 roomPos;
    Layout layout;
    Transform stage;
    Walker clerk;
    bool onRoof,suite;
    int CabinId=>locations.Count-1;
    Room ActiveRoom=>layout.rooms[onRoof?7:suite?8:Venue];
    int Venue=>inside<0?-1:suite?7:locations[inside].kind;
    Vector2 Front(int id)=>locations[id].front;
    Vector2 Rear(int id)=>locations[id].rear;
    Vector2 Here=>new((float)x,(float)z);
    Vector3 StageOrigin=>onRoof?land.Local(Front(inside).x,locations[inside].roof,(Front(inside).y+Rear(inside).y)/2):new Vector3(0,-85,0);
    Vector2 Counter=>new(ActiveRoom.actionX,ActiveRoom.actionZ);
    bool AtCounter=>inside>=0&&!onRoof&&Vector2.Distance(roomPos,Counter)<2.6f;
    bool AtExit=>inside>=0&&Abs(roomPos.x)<2.2f&&(roomPos.y< -5.7f||(!onRoof&&roomPos.y>5.7f));
    void LoadMeshes(string key){
        var bytes=Resources.Load<TextAsset>(key);
        using var r=new BinaryReader(new GZipStream(new MemoryStream(bytes.bytes),CompressionMode.Decompress));
        string Str()=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        Vector3 Vec()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        int count=r.ReadInt32();
        for(int i=0;i<count;i++){
            Str();var id=Str();Vec();
            int n=r.ReadInt32();
            var v=new Vector3[n];var normals=new Vector3[n];var colors=new Color32[n];
            for(int j=0;j<n;j++)v[j]=Vec();
            for(int j=0;j<n;j++)normals[j]=Vec();
            for(int j=0;j<n;j++)colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            int[] tris=new int[r.ReadInt32()];
            Buffer.BlockCopy(r.ReadBytes(tris.Length*4),0,tris,0,tris.Length*4);
            detail[id]=new Mesh{name=id,indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=normals,colors32=colors,triangles=tris};
        }
        Resources.UnloadAsset(bytes);
    }
    void LoadArt(){
        LoadMeshes("Customs");LoadMeshes("Venues");
        foreach(var root in new[]{rider,gt,sable,unit})
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                if(detail.TryGetValue(f.name,out var model))f.sharedMesh=model;
        layout=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("VenueLayout").text);
    }
    Transform LawMesh(string id){
        if(!detail.TryGetValue(id,out var mesh))return null;
        var o=new GameObject(id);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        o.AddComponent<MeshRenderer>().sharedMaterial=road;
        return o.transform;
    }
    void MeshVariant(Transform actor,string id){
        if(!detail.TryGetValue(id,out var mesh))return;
        foreach(var p in actor.GetComponentsInChildren<MeshFilter>(true))
            if(p.name=="Actor_Head")p.sharedMesh=Outfit(mesh,actor==clerk?.root?2:3,p.name);
    }
    void SetUpDistrict(){
        var solids=city.Find("Buildings and obstructions").GetComponents<BoxCollider>();
        void AddAddress(BoxCollider box,int kind){
            var c=box.center;
            var half=box.size.z*.5f+2.14f;
            var a=new Address{front=new(c.x,c.z-half),rear=new(c.x+5.75f,c.z+half),kind=kind,roof=box.size.y+4.16f};
            locations.Add(a);
            void Portal(Vector2 pt,bool rear){
                var t=LawMesh(rear?"BackDoor":"Door"+kind);
                t.SetParent(city,false);
                t.localPosition=new Vector3(pt.x,.215f,pt.y);
                t.localRotation=Quaternion.Euler(0,rear?180:0,0);
                var col=t.gameObject.AddComponent<BoxCollider>();
                col.center=new Vector3(0,2,.81f);col.size=new Vector3(5.72f,4,2.46f);
                if(kind==0&&!rear)a.shutter=t;
            }
            Portal(a.front,false);Portal(a.rear,true);
        }
        Vector2[] sites={new(32.55f,32.55f),new(67.45f,32.55f),new(-32.55f,32.55f),new(132.55f,32.55f),new(-67.45f,32.55f),new(32.55f,132.55f)};
        var chosen=new HashSet<BoxCollider>();
        for(int i=0;i<sites.Length;i++){
            var box=Array.Find(solids,b=>b.size.x>22&&b.size.z>22&&Vector2.Distance(new Vector2(b.center.x,b.center.z),sites[i])<.2f);
            chosen.Add(box);AddAddress(box,i);
        }
        if(detail.ContainsKey("Room6")&&detail.ContainsKey("Door6"))
            foreach(var b in solids)if(!chosen.Contains(b)&&b.size.x>22&&b.size.z>22&&b.size.y>=12)AddAddress(b,6);
        const float lodgeZ=1450;
        float lodgeX=(float)Highlands.Road(lodgeZ)+19;
        var cabin=LawMesh("Cabin");
        cabin.SetParent(city,false);cabin.localPosition=new Vector3(lodgeX,Ground(lodgeX,lodgeZ),lodgeZ);
        var solid=cabin.gameObject.AddComponent<BoxCollider>();
        solid.center=Vector3.up*2.5f;solid.size=new Vector3(12,5,16);
        locations.Add(new Address{front=new(lodgeX,lodgeZ-8),rear=new(lodgeX,lodgeZ+8),kind=7});
        stage=LawMesh("Room0");stage.gameObject.SetActive(false);
        clerk=Person(14);clerk.root.gameObject.SetActive(false);
        Debug.Log("DISTRICT "+locations.Count+" venues, "+detail.Count+" Blender meshes");
    }
    int Nearby(out bool rear){
        int id=-1;float range=3.85f;rear=false;
        for(int i=0;i<locations.Count;i++){
            float d=Vector2.Distance(Here,Front(i));
            if(d<range&&z<Front(i).y+.2){id=i;rear=false;range=d;}
            d=Vector2.Distance(Here,Rear(i));
            if(d<range&&z>Rear(i).y-.2){id=i;rear=true;range=d;}
        }
        return id;
    }
    void EnterRoom(int id,bool rear=false,bool roof=false,bool apartment=false){
        if(id==0&&profile.closure>0){Say("CLOSED   /   REOPENS IN "+CeilToInt(profile.closure)+" S");return;}
        inside=id;onRoof=roof;suite=apartment||id==CabinId;walking=true;
        stage.GetComponent<MeshFilter>().sharedMesh=detail[roof?"Roof":"Room"+Venue];
        stage.position=StageOrigin;
        stage.gameObject.SetActive(true);
        roomPos=new Vector2(0,rear?6.3f:-6.3f);
        facing=heading=rear?180:0;footPace=hop=vertical=pan=pitch=0;
        cam.farClipPlane=roof?1100:32;
        notice=keyTimer=0;
        if(Venue==5)MeshVariant(clerk.root,"Actor_HeadPatrol");
        else MeshVariant(clerk.root,Venue==0||Venue==3?"Actor_HeadLocal":"Actor_Head");
        Tone(710,.12f);
    }
    void ClearRoom(){
        stage.gameObject.SetActive(false);clerk.root.gameObject.SetActive(false);
        inside=-1;onRoof=suite=false;cam.farClipPlane=1100;pan=0;
    }
    void ExitRoom(bool back){
        int id=inside;
        var p=back?Rear(id):Front(id);
        ClearRoom();x=p.x;z=p.y+(back?1.47f:-1.47f);
        facing=heading=back?0:180;footPace=hop=vertical=0;pitch=7;boom=1;
        if(id==0&&profile.closure>0)Say("SHOP CLOSED   /   ALARM TRIGGERED");
        Tone(412,.12f);SaveCity();
    }
    bool Walkable(Vector2 p){
        if(Abs(p.x)>5.62f||Abs(p.y)>7.55f)return false;
        var r=ActiveRoom;
        if(!onRoof&&(p-new Vector2(r.clerkX,r.clerkZ)).sqrMagnitude<.37f)return false;
        foreach(var b in r.boxes)
            if(Abs(p.x-b.x)<b.w*.5f+.24f&&Abs(p.y-b.z)<b.d*.5f+.24f)return false;
        return true;
    }
    void InsideMove(float dt,float forward,float side,bool run){
        if(test==null&&Mouse.current!=null){var m=Mouse.current.delta.ReadValue();heading+=m.x*.105f;pitch=Clamp(pitch-m.y*.088f,-53,58);}
        var k=Controls;
        if(k!=null)heading+=((k.rightBracketKey.isPressed?1:0)-(k.qKey.isPressed?1:0))*dt*112;
        var d=Quaternion.Euler(0,heading,0)*Vector3.ClampMagnitude(new(side,0,forward),1);
        var step=new Vector2(d.x,d.z)*(run?4.7f:2.6f)*dt;
        var last=roomPos;
        if(Walkable(roomPos+Vector2.right*step.x))roomPos.x+=step.x;
        if(Walkable(roomPos+Vector2.up*step.y))roomPos.y+=step.y;
        footPace=MoveTowards(footPace,(roomPos-last).magnitude/Max(.001f,dt),dt*22);
    }
    void InsideCamera(float dt){
        motor.volume=0;rider.gameObject.SetActive(false);stage.position=StageOrigin;
        var r=ActiveRoom;
        if(!onRoof&&Venue<6){
            float crouch=Venue==0&&profile.closure>0?-.64f:0;
            clerk.Pose(StageOrigin+new Vector3(r.clerkX,crouch,r.clerkZ),r.clerkYaw,0,dt);
        }else clerk.root.gameObject.SetActive(false);
        var eye=StageOrigin+new Vector3(roomPos.x,1.61f+.021f*Sin(elapsed*11)*Clamp01(footPace),roomPos.y);
        cam.transform.SetPositionAndRotation(eye,Quaternion.Euler(pitch,heading,0));cam.fieldOfView=72;
    }
}
