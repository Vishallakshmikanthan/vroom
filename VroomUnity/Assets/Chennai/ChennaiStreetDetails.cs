using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly struct Site {
        public readonly Vector3 p,d,n;
        public readonly int seed;
        public Site(Vector3 p,Vector3 along,Vector3 outward,int seed){
            this.p=p;d=along;n=outward;this.seed=seed;
        }
    }
    sealed class StreetDetail {
        public readonly List<Plant> plants=new();
        public readonly List<Site> sites=new();
        public readonly List<(Vector3 l,Vector3 r,float height,int seed)> balconies=new();
        public readonly List<(Vector3 p,Vector3 d,Vector3 n,float h,int trade)> emblems=new();
        public readonly List<(Vector3 p,Vector3 n,float scale,string text,int ink)> letters=new();
        public readonly List<Span> roads=new();
        public readonly List<Vector3> lamps=new();
        public readonly List<(Vector3 a,Vector3 b,float height,int seed)> terraces=new();
        public readonly List<Vector3> cones=new();
        public readonly List<(Vector3 l,Vector3 r,float height,int seed)> galleries=new();
        public Mesh mesh;
        public MeshRenderer renderer;
        public bool built;
    }
    readonly Dictionary<Vector2Int,StreetDetail> details=new();
    StreetDetail currentDetail;

    // One cached batch per near tile, no per-prop renderer or collider. Create
    // at most one per frame and retain until the parent streaming tile expires.
    void UpdateStreetDetails(){
        var eye=cam.transform.position;
        var origin=Key(eye);
        // Disable a whole batch at distance, with a wider exit radius.
        foreach(var batch in details.Values)if(batch.renderer){
            float distance=batch.renderer.bounds.SqrDistance(eye);
            bool visible=distance<(batch.renderer.enabled?390*390:330*330);
            if(visible!=batch.renderer.enabled)batch.renderer.enabled=visible;
        }
        float nearest=310*310;
        StreetDetail selected=null;
        GameObject parent=null;
        Vector2Int selectedKey=default;
        for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
            var key=origin+new Vector2Int(x,z);
            if(!details.TryGetValue(key,out var batch)||batch.built)continue;
            float dx=Max(0,Abs(eye.x-(key.x+.5f)*Step)-Step*.5f);
            float dz=Max(0,Abs(eye.z-(key.y+.5f)*Step)-Step*.5f);
            float range=dx*dx+dz*dz;
            if(range>=nearest)continue;
            nearest=range;selected=batch;selectedKey=key;parent=live[key];
        }
        if(selected==null)return;
        selected.built=true;lastCones=Vector3.positiveInfinity;
        garden=selected.plants;
        BeginBatch();
        foreach(var e in selected.emblems)TradeEmblem(e.p,e.d,e.n,e.h,e.trade);
        if(!lowDetail)foreach(var b in selected.balconies)Balcony(b.l,b.r,b.height,b.seed);
        foreach(var name in selected.letters)CastName(name.p,name.n,name.scale,name.text,name.ink);
        foreach(var (l,r,height,seed) in selected.galleries)DrawVerandah(l,r,height,seed);
        if(!lowDetail)foreach(var t in selected.terraces)Terrace(t.a,t.b,t.height,t.seed);
        Forecourts(selectedKey);
        foreach(var s in selected.sites){
            if(ClearView(s.p)||ObscuresSign(s.p)||Depth(s.p)>.01f||RoadBuffer(s.p,.65f))continue;
            // Reject walls crossing the setback, nearby tree trunks, platforms,
            // building entrances and adjacent streets. Never use player position as a seed.
            if(Physics.Linecast(s.p+U-s.n*3,s.p+U+s.n*.8f) ||
               Physics.CheckCapsule(s.p+U,s.p+U*3,.91f) || NearCarriageway(s.p,3.8f))continue;
            int type=s.seed%12;
            if(!lowDetail&&(type<5||type==9))Borders(s);
            if(type==10||type==11){
                var verge=s.p-s.n*1.14f;
                if(!RoadBuffer(verge,.23f)&&!NearCarriageway(verge,2.55f)&&!Physics.CheckSphere(verge+U*.4f,.35f))
                    selected.cones.Add(verge+U*.45f);
            }
            if(!lowDetail&&type<5&&(s.seed&1)==0){
                var group=s.p+s.n*3.4f+s.d*((s.seed%5)-2);
                if(!ClearView(group)&&!ObscuresSign(group)&&!NearCarriageway(group,4.4f)&&!RoadBuffer(group,1.5f)&&Depth(group)<.01f&&
                    !Physics.CheckCapsule(group+U,group+U*5,1.62f)&&!Physics.Linecast(s.p+U,group+U)){
                    Tree(group,7.7f+.18f*(s.seed%17));
                    var soil=group+U*.028f;
                    for(int k=0;k<14;k++){
                        var a=Forward(k*360f/14);var b=Forward((k+1)*360f/14);
                        Quad(soil+a*1.11f,soil+b*1.11f,soil+b*1.05f,soil+a*1.05f,cement);
                        Quad(soil+a*1.11f-U*.23f,soil+b*1.11f-U*.23f,soil+b*1.11f,soil+a*1.11f,cement);
                        Quad(soil+a*1.051f,soil+b*1.051f,soil+b*.025f,soil+a*.025f,C(0x534528,34));
                    }
                    garden.Add(new Plant(PlantKind.Blade,soil,s.seed%360,1.03f));
                }
            }
            if(type<5){
                float height=5.6f+s.seed%41*.09f;
                Tree(s.p,height);
                Planter(s.p,s.d,s.n,s.seed);
            }
            bool needsLamp=type>=5&&type<8;
            if(!needsLamp&&type!=8&&s.seed%3!=1){
                needsLamp=true;
                foreach(var lamp in selected.lamps)
                    if(Flat(lamp-s.p).sqrMagnitude<21*21){needsLamp=false;break;}
            }
            if(needsLamp){
                var post=s.p-U*.15f;
                if(type<5){
                    post+=s.d*3.35f;
                    if(ClearView(post)||RoadBuffer(post,.65f)||NearCarriageway(post,3.8f)||ObscuresSign(post)||
                        Physics.CheckCapsule(post+U,post+U*6,.38f)||Depth(post)>.01f)continue;
                }
                Box(post,s.d*.076f,s.n*.076f,6.35f,C(0x575e57));
                Box(post,s.d*.165f,s.n*.165f,.76f,C(0x8d9185));
                var arm=post+U*6.24f;
                Box(arm-s.n*.71f,s.d*.041f,s.n*.78f,.091f,iron);
                Box(arm-s.n*1.55f,s.d*.175f,s.n*.41f,.113f,metal);
                selected.lamps.Add(arm-s.n*1.55f);
                Box(arm-s.n*1.55f-U*.032f,s.d*.134f,s.n*.34f,.031f,C(0xe8c895,4));
            }else if(type==8)Seat(s.p,s.d,s.n);
            else if(type>=5)Planter(s.p,s.d,s.n,s.seed);
        }
        garden=null;
        if(pos.Count==0)return;
        var go=EndBatch("Neighbourhood detail");
        go.transform.SetParent(parent.transform,false);
        selected.renderer=go.GetComponent<MeshRenderer>();
        selected.mesh=go.GetComponent<MeshFilter>().sharedMesh;
        selected.mesh.UploadMeshData(true);
    }
    // Keep the axis and steps free. The planting is scenery, never part of a landmark.
    void Forecourts(Vector2Int key){
        for(int i=0;i<5;i++){
            var s=spots[i];
            var n=Forward(s.yaw);var d=Vector3.Cross(U,n);
            float front=i switch {0=>19,1=>13,2=>4,3=>24,_=>34};
            float offset=i switch {0=>23,1=>9,2=>10,3=>12,_=>10};
            for(int side=-1;side<=1;side+=2)for(int k=0;k<3;k++){
                var p=s.Pin+d*side*(offset+k*(i==0?12:6))+n*(k%2-front);
                if(Key(p)!=key||NearCarriageway(p,4.1f)||Depth(p)>.01f||
                    Physics.CheckBox(p+U,V(1.55f,1.55f,.86f)))continue;
                int seed=LotSeed(p);
                if(i==2){
                    // Low beach grass in small windblown groups.
                    for(int j=0;j<43;j++){
                        var root=p+Forward(j*137)*(.074f*(j%23))-U*.136f;
                        var tip=root+Forward(seed%360+j*71)*.24f+U*(.26f+.065f*(j%5));
                        Quad(root-d*.04f,tip,tip+n*.03f,root+d*.04f,C(j%2==0?0x888545:0xada665));
                    }
                }else if(k==1)Seat(p,d,n);
                else{
                    Planter(p,d,n,seed);
                    if(i==1||i==4||k==2){
                        // Arching palm fronds batched with the tile.
                        float h=4.5f+.22f*(seed%11);
                        Box(p,d*.135f,n*.135f,h,C(0x786246));
                        for(int j=0;j<13;j++){
                            var dir=Forward(j*137+seed%360);var cross=Vector3.Cross(U,dir);
                            var a=p+U*h;
                            for(int t=1;t<=7;t++){
                                float f=t/7f;
                                var b=p+U*(h+f*(3.4f-f*(3.4f+.52f*(j%4))))+dir*(2.78f*f);
                                var w=cross*(.02f+.34f*Sin(PI*(f-.06f)));
                                Quad(a-w,a+w,b+w*.83f,b-w*.83f,C(j%3==1?0x607839:0x405f2b));
                                a=b;
                            }
                        }
                    }
                }
            }
        }
    }
    bool NearCarriageway(Vector3 p,float radius){
        var cell=Cell(p);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            if(!frontageLines.TryGetValue(cell+new Vector2Int(i,j),out var lines))continue;
            foreach(var (a,b) in lines){
                var v=b-a;
                float t=Clamp01(Vector3.Dot(p-a,v)/Max(.01f,v.sqrMagnitude));
                if((p-a-v*t).sqrMagnitude<radius*radius)return true;
            }
        }
        return false;
    }
    void Seat(Vector3 p,Vector3 d,Vector3 n){
        for(int side=-1;side<=1;side+=2)
            Box(p+d*(side*.68f)-U*.19f,d*.09f,n*.27f,.67f,cement);
        for(int k=-1;k<=1;k++)
            Box(p+n*(k*.176f)+U*.48f,d*.94f,n*.078f,.067f,C(0x925739));
        Box(p+n*.24f+U*.54f,d*.91f,n*.046f,.36f,C(0x835233));
    }
    void Planter(Vector3 p,Vector3 d,Vector3 n,int seed){
        Box(p-U*.19f,d*.85f,n*.39f,.46f,C(seed%2==0?0xa36749:0x9c9485));
        Box(p+U*.27f,d*.794f,n*.34f,.015f,C(0x423c2d));
        GardenBorder(p+U*.284f,d,seed);
    }
}
