using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    float PromenadeHeight(Vector3 point){
        if(!OnPromenade(point))return 0;
        int id=(point-spots[pillar].Pin).sqrMagnitude<121?pillar:(point-spots[gandhi].Pin).sqrMagnitude<64?gandhi:labour;
        var local=Quaternion.Euler(0,-spots[id].yaw,0)*Flat(point-spots[id].Pin);
        if(id==labour)local.x/=1.22f;
        float radius=id==pillar?7.6f:id==labour?6.45f:4.72f;
        return .072f*Clamp01((radius+.18f-local.magnitude)/.36f);
    }
    // Local landscaping is illustrative. Keep the street-facing approach and a
    // walking loop open. All static paving and planting share one draw per stop.
    void Promenade(Place s,Transform root){
        bool wide=s.model=="Labour",island=s.model=="Independence";
        float radius=island?7.6f:wide?6.45f:4.72f;
        float stretch=wide?1.22f:1;
        BeginBatch();
        var buff=C(0xd6b69a,14);var rose=C(0xb47960,39);
        var cream=C(0xe6c795,39);var warm=C(0xffca84,38);
        Vector3 Rim(int i,float r){
            var p=Forward(i*7.5f)*r;p.x*=stretch;
            return p+U*.072f;
        }
        for(int i=0;i<48;i++){
            void Band(float lo,float hi,Color32 ink){
                Quad(Rim(i,lo),Rim(i,hi),Rim(i+1,hi),Rim(i+1,lo),ink);
            }
            Band(.4f,radius-.8f,buff);
            Band(radius-.8f,radius-.69f,rose);
            Band(radius-.69f,radius-.57f,cream);
            Band(radius-.57f,radius-.11f,i%2==0?rose:C(0x965e4a,39));
            Band(radius-.11f,radius,i%4==0?warm:cream);
            var a=Rim(i,radius);var b=Rim(i+1,radius);
            Quad(a,b,b-U*.25f,a-U*.25f,rose);
        }
        void Block(Vector3 p,Vector3 size){
            var box=root.gameObject.AddComponent<BoxCollider>();
            box.center=p+U*size.y*.5f;box.size=size;
        }
        foreach(int side in new[]{-1,1}){
            var centre=E*(side*(radius*stretch-.58f));
            if(!island){
                Block(centre,new Vector3(.66f,.94f,2.37f));
                for(int i=-1;i<=1;i+=2){
                    Box(centre+N*(i*.89f)-U*.19f,E*.254f,N*.089f,.646f,cement);
                    Box(centre+N*(i*.89f)+E*(side*.285f),E*.037f,N*.044f,.93f,iron);
                }
                for(int j=0;j<5;j++){
                    var wood=C(j%2==0?0xa86741:0x8c5334,39);
                    Box(centre+E*((j-2)*.113f)+U*.45f,E*.05f,N*1.17f,.053f,wood);
                    if(j<3)Box(centre+E*(side*.24f)+U*(.61f+j*.115f),E*.038f,N*1.17f,.097f,wood);
                }
            }
            for(int j=-1;j<=1;j+=2){
                var p=centre+N*(j*2.42f);
                Planter(p,N,E,j+side+45);
                Block(p,new Vector3(.76f,.62f,1.7f));
                var post=p+N*(j*1.22f);
                Box(post-U*.19f,E*.135f,N*.135f,.88f,iron);
                Box(post+U*.69f,E*.12f,N*.12f,.17f,warm);
                Box(post+U*.86f,E*.15f,N*.15f,.055f,iron);
                Block(post,new Vector3(.29f,.94f,.29f));
            }
            if(island)continue;
            var palm=V(side*(radius*stretch-.35f),radius+.86f);
            var tree=Model("Palm",root.TransformPoint(palm),s.yaw+side*47,root);
            tree.localScale=Vector3.one*(side<0?.83f:1.08f);
            Block(palm,new Vector3(.48f,3,.48f));
            Planter(palm,E,N,35+side);
        }
        var court=EndBatch(s.model+" forecourt");
        court.transform.SetParent(root,false);
        var mesh=court.GetComponent<MeshFilter>().sharedMesh;
        mesh.UploadMeshData(true);
        var lod=court.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(lowDetail?.095f:.046f,new Renderer[]{court.GetComponent<Renderer>()})});
        lod.RecalculateBounds();
    }
}
