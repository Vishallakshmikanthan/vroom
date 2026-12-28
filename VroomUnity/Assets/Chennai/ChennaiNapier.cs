using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Projected centre lines from OSM ways 28295242 and 24888589, south to north.
    // Sample the playable deck rather than giving the arches a second road surface.
    static readonly Vector3 westEnd=V(9137.47f,7534.44f),eastEnd=V(9152.10f,7530.97f);
    static readonly Vector3 bridgeRun=V(36.22f,150.39f);
    int napier;
    void BuildNapier(){
        napier=spots.Length;Array.Resize(ref spots,napier+1);
        var mid=(westEnd+eastEnd+bridgeRun)*.5f;
        float angle=Atan2(bridgeRun.x,bridgeRun.z)*Rad2Deg;
        var access=westEnd+bridgeRun*.13f;
        spots[napier]=new Place{name="Napier Bridge",source="w1080629434",model="Napier",
            group="Bridge",area=MarinaTrail,street="Six bowstring spans over the Cooum River",
            x=mid.x,z=mid.z,sx=access.x,sz=access.z,angle=angle,yaw=angle};
        BeginBatch();
        var white=C(0xf7efdc,17);var trim=C(0xbcb39d,17);
        var beam=C(0xffcc80,38);var rail=C(0x485056,11);
        var toLocal=Quaternion.Euler(0,-angle,0);
        foreach(var start in new[]{westEnd,eastEnd}){
            Vector3 Deck(float metres){
                var p=start+bridgeRun*.5f+bridgeRun.normalized*metres;
                return toLocal*(p-mid)+U*(DeckHeight(p,bridgeRun,true)+.048f);
            }
            foreach(int side in new[]{-1,1}){
                var edge=E*side*3.47f;
                for(int span=0;span<6;span++){
                    float at=(span-3)*23;
                    Vector3 Bow(float t)=>Deck(at+t*23)+edge+U*(.56f+4*t*(1-t)*4.85f);
                    void Girder(Vector3 a,Vector3 b,float width,float h,Color32 c){
                        var r=E*width;var up=U*h;
                        Quad(a-r,b-r,b+r,a+r,c);Quad(a+r+up,b+r+up,b-r+up,a-r+up,c);
                        Quad(a-r+up,b-r+up,b-r,a-r,c);Quad(a+r,b+r,b+r+up,a+r+up,c);
                    }
                    for(int j=0;j<24;j++){
                        var a=Bow(j/24f);var b=Bow((j+1)/24f);
                        Girder(a,b,.29f,.64f,white);
                        Girder(a+U*.64f,b+U*.64f,.328f,.085f,trim);
                        Girder(a-U*.045f,b-U*.045f,.232f,.046f,beam);
                    }
                    for(int j=0;j<8;j++){
                        float t=j/8f;
                        var p=Deck(at+t*23)+edge;
                        var q=Deck(at+(j+1)*23/8f)+edge;
                        Girder(p,q,.22f,.87f,white);
                        Girder(p+U*.87f,q+U*.87f,.258f,.1f,trim);
                        Girder(p+U*1.17f,q+U*1.17f,.058f,.07f,rail);
                        if(j==0)continue;
                        Box(p+U*.88f,E*.131f,N*.125f,Bow(t).y-p.y-.84f,white);
                        Box(p+U*.95f,E*.194f,N*.16f,.29f,trim);
                    }
                }
                for(int j=-3;j<=3;j++){
                    var p=Deck(j*23)+edge;
                    Box(p,E*.38f,N*.78f,1.64f,white);
                    Box(p+U*1.64f,E*.45f,N*.83f,.16f,trim);
                    Box(p+U*1.8f,E*.087f,N*.087f,4.12f,rail);
                    Box(p+U*5.92f,E*.29f,N*.29f,.13f,rail);
                    Box(p+U*6.05f,E*.207f,N*.207f,.56f,beam);
                    Box(p+U*6.61f,E*.31f,N*.31f,.154f,rail);
                    if(Abs(j)<3){
                        Box(p-U*(p.y+2),E*.82f,N*1.125f,p.y+1.4f,trim);
                        Box(p-U*1.23f,E*1.15f,N*1.42f,.66f,white);
                    }
                }
            }
        }
        var mesh=new Mesh{name="Napier",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        mesh.UploadMeshData(true);models.Add("Napier",mesh);
    }
    void BridgeRails(Transform root){
        // Continuous shoulder guards on each ramp, well clear of the lane centre.
        foreach(var start in new[]{westEnd,eastEnd})foreach(int sign in new[]{-1,1}){
            var centre=start+bridgeRun*.5f;
            var high=centre+U*DeckHeight(centre,bridgeRun,true);
            var end=centre+bridgeRun*(sign*.5f);
            var ramp=end-high;
            foreach(int side in new[]{-1,1}){
                var go=new GameObject("Parapet");
                go.transform.SetParent(root,false);
                go.transform.SetPositionAndRotation((high+end)*.5f+root.right*side*3.46f+U*.68f,Quaternion.LookRotation(ramp));
                go.AddComponent<BoxCollider>().size=new Vector3(.43f,1.46f,ramp.magnitude+.12f);
            }
        }
    }
    void BridgeView(Place s,float phase){
        var eye=s.Pin+Forward(s.yaw-54+phase*47)*92+U*Lerp(25,10,phase);
        var look=Quaternion.LookRotation(s.Pin+U*4-eye).eulerAngles;
        player=eye;yaw=look.y;pitch=DeltaAngle(0,look.x);
    }
}
