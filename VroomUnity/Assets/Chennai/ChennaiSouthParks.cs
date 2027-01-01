using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // These survey sites lie south of the last drivable tile. Keep the car,
    // player, street graph and city streamer in place during the orbit.
    [Serializable] sealed class SouthAtlas {
        public SouthSite[] sites;
        public SouthSurface[] layers;
        public float[] trees;
    }
    [Serializable] sealed class SouthSite {
        public string name,area,source;
        public float x,z,radius;
    }
    [Serializable] sealed class SouthSurface {
        public int kind,edges;
        public string source;
        public float height;
        public float[] points;
        public int[] triangles;
        public Vector3 P(int i)=>V(points[i*2],points[i*2+1]);
    }
    readonly Dictionary<int,SouthSite> southSites=new();
    SouthSurface[] southGeometry;
    float[] southTrees;
    SouthSite previewSite;
    GameObject southModel;
    Vector3 savedEye;
    Quaternion savedRotation;
    float bearing,elevation,range;

    void ReadSouthParks(){
        var path=FileAt("SouthParks.json");
        if(!File.Exists(path))return;
        SouthAtlas atlas;
        try{atlas=JsonUtility.FromJson<SouthAtlas>(File.ReadAllText(path));}
        catch(Exception e) when(e is IOException or ArgumentException){
            Debug.LogWarning("South parks unavailable: "+e.Message);return;
        }
        if(atlas?.sites==null||atlas.layers==null)return;
        southGeometry=atlas.layers;
        southTrees=atlas.trees;
        var extra=new List<Place>();
        foreach(var site in atlas.sites){
            if(site==null||string.IsNullOrEmpty(site.source)||site.z>=south||!(site.radius>0))continue;
            southSites[spots.Length+extra.Count]=site;
            extra.Add(new Place{name=site.name,group="3D preview",area=site.area,source=site.source,
                x=site.x,z=site.z,style="",model=""});
        }
        int start=spots.Length;
        Array.Resize(ref spots,start+extra.Count);
        extra.CopyTo(spots,start);
    }

    void BuildSouthParks(){
        // Reuse the city's mesh writer between tile loads. Mesh.SetVertices
        // copies its inputs, so clearing these scratch lists cannot alter live tiles.
        solid=false;pos.Clear();colors.Clear();tris.Clear();walls.Clear();
        foreach(float x in new[]{-16400f,2300f}){
            Box(V(x,-18500,-1),E*2600,N*2500,.9f,C(0x8b956d));
        }
        foreach(var s in southGeometry){
            if(s?.points==null||s.triangles==null||s.points.Length<6||s.points.Length%2!=0||
                s.edges<3||s.edges*2>s.points.Length||s.triangles.Length%3!=0)continue;
            int offset=pos.Count;
            var colour=s.kind switch {
                1=>C(0x96a975),2=>C(0xb0b894),3=>C(0x646362),4=>C(0x356577,3),
                6=>C(0xd9ded9),7=>C(0xb4bec3),8=>C(0x73979f),_=>C(0xcac3b4)
            };
            float rise=s.kind<5?s.kind*.026f:s.height;
            for(int i=0;i<s.points.Length/2;i++)Vertex(s.P(i)+U*rise,colour);
            for(int i=0;i<s.triangles.Length;i+=3){
                int a=s.triangles[i],b=s.triangles[i+1],c=s.triangles[i+2];
                if((uint)a>=s.points.Length/2||(uint)b>=s.points.Length/2||(uint)c>=s.points.Length/2)continue;
                Tri(offset+a,offset+c,offset+b);
            }
            if(s.kind<5)continue;
            bool wing=s.kind==6,zoho=s.kind==7;
            int levels=Clamp(RoundToInt(rise/3.65f),1,25);
            float floor=rise/levels;
            for(int j=0;j<s.edges;j++){
                var a=s.P(j);var b=s.P((j+1)%s.edges);var h=U*rise;
                var d=(b-a).normalized;var n=Vector3.Cross(U,d);
                var wall=wing?C(0xf2f1e5):zoho?C(0x3c5264):C(0xd5d0c1,21);
                Quad(a,a+h,b+h,b,wall);
                if((b-a).sqrMagnitude<.1f)continue;
                if(!wing&&!zoho&&s.kind!=8&&rise<14)continue;
                for(int level=0;level<levels;level++){
                    var start=U*(level+.16f)*floor+n*.048f;
                    var end=start+U*(floor*.72f);
                    Quad(a+start,a+end,b+end,b+start,C(zoho?0x346989:0x306371,40));
                    if(wing||zoho)Box((a+b)*.5f+end,(b-a)*.5f,-n*.38f,.14f,wall);
                }
                if(wing||zoho){
                    int bays=Clamp(RoundToInt((b-a).magnitude/3.15f),1,38);
                    for(int i=0;i<bays;i++)Box(Vector3.Lerp(a,b,(float)i/bays)+n*.1f,
                        d*(wing?.24f:.065f),-n*(wing?.58f:.16f),rise,wall);
                }
            }
            if(s.kind==8)SiruseriSpine();
            if(wing&&s.source.StartsWith("w556",StringComparison.Ordinal)){
                var bounds=new Bounds(s.P(0),Vector3.zero);
                for(int i=1;i<s.edges;i++)bounds.Encapsulate(s.P(i));
                SiruseriWings(bounds.center+U*rise);
            }
        }
        garden=southGarden;
        for(int j=0;southTrees!=null&&j+1<southTrees.Length;j+=2){
            var p=V(southTrees[j],southTrees[j+1]);
            Tree(p,5+LotSeed(p)%6);
        }
        garden=null;
        var mesh=new Mesh{name="Southern employment parks",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        southModel=new GameObject(mesh.name);
        southModel.AddComponent<MeshFilter>().sharedMesh=mesh;
        southModel.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        pos.Clear();tris.Clear();colors.Clear();southGeometry=null;southTrees=null;
    }
    // The mapped atrium tapers towards both ends. Spring a translucent-looking
    // barrel vault above it, with paired upturned canopies on the office wings.
    void SiruseriSpine(){
        Vector3 P(int row,int bay){
            float t=row/40f,angle=bay*PI/14;
            float span=6+13*Sin(t*PI);
            return V(1934-3*t+Cos(angle)*span,-19040+360*t,25+Sin(angle)*17);
        }
        for(int row=0;row<40;row++)for(int k=0;k<14;k++){
            var a=P(row,k);var b=P(row,k+1);var c=P(row+1,k+1);var d=P(row+1,k);
            var tint=k is 6 or 7?C(0x92bdc7,42):C(row%4==0?0xe4ded2:0xc6cad0);
            Quad(a,b,c,d,tint);
            Quad(a+U*.14f,b+U*.14f,b+U*.14f+N*.52f,a+U*.14f+N*.52f,C(0x686868));
        }
    }
    void SiruseriWings(Vector3 center){
        for(int side=-1;side<=1;side+=2){
            var axis=Forward(side*(center.x>1933?12:-12));
            var across=Vector3.Cross(U,axis);
            var hub=center+axis*(side*22);
            Vector3 P(int i,int j){
                float u=i/7f,v=j/4f;
                return hub+across*(u*44)+axis*(v*23)+U*(3.4f+2.7f*(1-u*u)+2*v*v);
            }
            for(int i=-7;i<7;i++)for(int j=-4;j<4;j++){
                var a=P(i,j);var b=P(i,j+1);var c=P(i+1,j+1);var d=P(i+1,j);
                Quad(a,b,c,d,C(j is -1 or 0?0xc3cacf:0xebe7df));
                if(j==-4)Quad(a-U,a,d,d-U,iron);
                if(j==3)Quad(c-U,c,b,b-U,iron);
                if(i==-7)Quad(b-U,b,a,a-U,iron);
                if(i==6)Quad(d-U,d,c,c-U,iron);
            }
            for(int i=-1;i<=1;i++)Box(hub+across*(26*i),across*.77f,axis*1.26f,i==0?6.2f:5.4f,cement);
        }
    }
    void PreviewSouth(SouthSite site){
        savedEye=cam.transform.position;savedRotation=cam.transform.rotation;
        if(!southModel)BuildSouthParks();
        southModel.SetActive(true);previewSite=site;
        bearing=127;elevation=42;range=site.radius;
        if(site.source=="w98357336"){bearing=43;elevation=48;range=435;}
        if(site.source=="w263483403"){bearing=44;elevation=22;range=186;}
        OrbitSouth();
    }
    void OrbitSouth(){
        var focus=V(previewSite.x,previewSite.z,10);
        if(previewSite.source=="w263483403")focus=V(-16334,-18728,18);
        var eye=focus+Quaternion.Euler(elevation,bearing,0)*Vector3.back*range;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
    }
    void LeaveSouth(){
        previewSite=null;southModel.SetActive(false);
        cam.transform.SetPositionAndRotation(savedEye,savedRotation);
    }
    void SouthControls(Keyboard kb,Mouse mouse){
        if(kb?.escapeKey.wasPressedThisFrame==true||kb?.mKey.wasPressedThisFrame==true){
            LeaveSouth();return;
        }
        if(mouse==null)return;
        if(mouse.leftButton.isPressed){
            var delta=mouse.delta.ReadValue();
            bearing+=delta.x*.27f;elevation=Clamp(elevation-delta.y*.18f,12,86);
        }
        range=Clamp(range*Exp(-mouse.scroll.ReadValue().y*.0013f),55,490);
        OrbitSouth();
    }
    void SouthHUD(float w){
        Panel(new Rect(22,22,508,96),dark);
        Text(39,29,465,15,"SOUTH CHENNAI     /     "+previewSite.area.ToUpperInvariant(),mint);
        Text(39,50,470,23,previewSite.name,paper,true);
        Text(39,86,472,14,"Beyond road coverage     /     Drag to orbit     /     Scroll to zoom",paper);
        if(TouchButton(new Rect(w-180,28,147,39),"Back to map")){
            LeaveSouth();GUIUtility.ExitGUI();
        }
    }
}
