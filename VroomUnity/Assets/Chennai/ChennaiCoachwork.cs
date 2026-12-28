using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    Mesh gtBody;
    // Blender exports separate vertices at every material seam. Blend only
    // paint and glass on gently curving panels, keeping the crisp swage lines.
    static void SmoothPanels(Mesh mesh){
        var vertices=mesh.vertices;var shades=mesh.colors32;var normals=mesh.normals;
        var sums=new Dictionary<(Vector3,int),Vector3>();
        for(int i=0;i<vertices.Length;i++){
            int kind=shades[i].a;
            if(kind!=5&&kind!=6)continue;
            var key=(vertices[i],kind);
            sums.TryGetValue(key,out var sum);sums[key]=sum+normals[i];
        }
        for(int i=0;i<vertices.Length;i++){
            int kind=shades[i].a;
            if(kind!=5&&kind!=6)continue;
            var average=sums[(vertices[i],kind)].normalized;
            if(Vector3.Dot(average,normals[i])>.85f)normals[i]=average;
        }
        mesh.normals=normals;
    }

    // Merge once per design. Pooled traffic shares each finished mesh.
    Mesh FinishBody(Mesh original){
        var trim=new Mesh();
        trim.SetVertices(pos);trim.SetColors(colors);trim.SetTriangles(tris,0);trim.RecalculateNormals();
        var mesh=new Mesh{name=original.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.CombineMeshes(new[]{new CombineInstance{mesh=original},new CombineInstance{mesh=trim}},true,false);
        Destroy(trim);SmoothPanels(mesh);mesh.UploadMeshData(true);
        return mesh;
    }
    void Coachwork(){
        var trim=C(0x1e252b,10);var bright=C(0xacb5b7,11);var satin=C(0x545960,11);
        void Blade(Vector3 a,Vector3 b,Vector3 width,Color32 shade)=>Quad(a-width,a+width,b+width,b-width,shade);
        var gt=car.GetComponent<MeshFilter>();
        BeginBatch();
        for(int side=-1;side<=1;side+=2){
            // Rear wheel outlet, skirt, side repeaters and projector surrounds.
            var s=E*side;
            Box(s*1.005f+U*.142f,s*.039f,N*1.034f,.058f,trim);
            Blade(s*1.045f+V(0,-1,.18f),s*1.045f+V(0,1,.18f),U*.008f,satin);
            for(int i=0;i<4;i++){
                var basePoint=s*1.006f+V(0,-.78f-i*.055f,.39f);
                Blade(basePoint,basePoint+U*.279f-N*.104f,N*.017f,trim);
            }
            Box(s*1.144f+V(0,.765f,1.02f),E*.01f,N*.058f,.017f,C(0xffa836,10));
            for(int k=0;k<2;k++){
                var centre=s*(.604f+k*.164f)+V(0,2.226f,.59f);
                for(int i=0;i<16;i++){
                    Vector3 Arc(int j)=>E*Cos(j*PI/8)+U*Sin(j*PI/8);
                    Quad(centre+Arc(i)*.039f,centre+Arc(i+1)*.039f,centre+Arc(i+1)*.026f,centre+Arc(i)*.026f,bright);
                    Quad(centre,centre+Arc(i)*.025f,centre+Arc(i+1)*.025f,centre,C(0xd0edff,4));
                }
            }
        }
        Box(V(0,-2.204f,.634f),E*.34f,N*.009f,.018f,C(0xae191d,7));
        for(int i=0;i<5;i++)Box(V(0,2.262f,.305f+i*.034f),E*.45f,N*.012f,.011f,satin);
        gt.sharedMesh=gtBody=FinishBody(gt.sharedMesh);

        foreach(var (id,w,len,axle,r,sill) in new[]{
            ("Hatch",.853f,1.91f,1.24f,.303f,.96f),("SUV",.944f,2.248f,1.46f,.358f,1.063f),
            ("Compact",.79f,1.72f,1.09f,.285f,.96f),("Estate",.894f,2.19f,1.39f,.325f,.96f),
            ("Taxi",.88f,2.19f,1.39f,.318f,.96f),("Saloon",.929f,2.236f,1.43f,.335f,.908f)}){
            BeginBatch();
            bool suv=id=="SUV",saloon=id=="Saloon";
            float rocker=axle-r-.06f;
            for(int side=-1;side<=1;side+=2){
                var s=E*side;
                // Curved front undertray lip, bright belt rail and lower door press.
                var foot=s*(w+.012f)+U*(suv?.276f:.202f);
                Blade(foot-N*rocker,foot+N*rocker,U*(suv?.054f:.028f),trim);
                Blade(foot-N*rocker+U*.049f,foot+N*rocker+U*.069f,U*.008f,bright);
                var lip=V(0,len+.099f,suv?.257f:.214f);
                Blade(lip,lip+s*(w-.34f),U*.034f,trim);
                Blade(lip+s*(w-.34f),lip+s*(w-.095f)-N*.201f,U*.033f,trim);
                Blade(s*.28f+V(0,-len-.066f,.59f),s*(w-.23f)+V(0,-len-.059f,.603f),U*.011f,bright);
                // Windscreen wiper resting on the sloping scuttle.
                var blade=s*.31f+V(0,(saloon?1.22f:suv?1.07f:id=="Taxi"?1.15f:id=="Compact"?1.09f:id=="Estate"?1.19f:1.13f)-.113f,sill+.086f);
                Blade(blade-E*.248f,blade+E*.24f+U*.014f-N*.028f,U*.009f,trim);
                if(saloon)continue; // This version already has four independent alloy wheels.
                for(int end=-1;end<=1;end+=2){
                    var hub=s*(w+.046f)+V(0,end*axle,r);
                    Vector3 Radial(float a)=>U*Cos(a)+N*Sin(a);
                    for(int i=0;i<24;i++){
                        var a=Radial(i*PI/12);var b=Radial((i+1)*PI/12);
                        Quad(hub+a*r*.69f,hub+b*r*.69f,hub+b*r*.626f,hub+a*r*.626f,satin);
                        if(i%3!=0)continue;
                        var tip=Radial(i*PI/12+.22f);
                        Quad(hub+a*r*.13f,hub+a*r*.54f,hub+tip*r*.62f,hub+tip*r*.26f,bright);
                    }
                }
            }
            var nose=V(0,len+.081f,.31f);
            for(int i=-4;i<=4;i++)Box(nose+E*(i*.084f),E*.014f,N*.016f,.124f,trim);
            var old=models[id];models[id]=FinishBody(old);Destroy(old);
        }
    }
}
