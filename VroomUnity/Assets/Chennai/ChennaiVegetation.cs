using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    enum PlantKind { RainTree, Neem, Ashoka, Gulmohar, Cassia, Trumpet, Coconut, Croton, Ixora, Blade }
    const int PlantKinds=10;
    readonly struct Plant {
        public readonly PlantKind kind;
        public readonly Vector3 point;
        public readonly Matrix4x4 matrix;
        public Plant(PlantKind type,Vector3 p,float angle,float size){
            kind=type;point=p;
            matrix=Matrix4x4.TRS(p,Quaternion.Euler(0,angle,0),Vector3.one*size);
        }
    }
    readonly List<Plant> southGarden=new(),landmarkGarden=new();
    List<Plant> garden;
    Material leafMaterial;
    Texture2D sprig;
    readonly Mesh[] plantMeshes=new Mesh[PlantKinds*2];
    readonly Matrix4x4[][] plantDraws=new Matrix4x4[PlantKinds*2][];
    readonly int[] plantCounts=new int[PlantKinds*2];
    Vector4 gardenHit;
    float gardenHitTime;
    int greeneryFrame=-1;

    void Tree(Vector3 center,float height,bool palm=false){
        if(ClearView(center))return;
        int seed=LotSeed(center);
        int choice=seed%24;
        var kind=palm?PlantKind.Coconut:choice switch {
            <8=>PlantKind.RainTree,<14=>PlantKind.Neem,<17=>PlantKind.Ashoka,
            <19=>PlantKind.Gulmohar,<21=>PlantKind.Cassia,<23=>PlantKind.Trumpet,_=>PlantKind.Coconut
        };
        (garden??landmarkGarden).Add(new Plant(kind,center,(seed/24)%360,Max(2.2f,height)*.1f));
    }
    // Collision-only ring in the tile collider. The trunk itself is drawn by
    // the instanced mesh, including the flare at its roots and the taper.
    void TrunkCollider(Vector3 p,float height){
        int start=pos.Count;
        float r=Clamp(height*.021f,.105f,.29f);
        for(int j=0;j<6;j++){
            var side=V(Cos(j*PI/3),Sin(j*PI/3))*r;
            Vertex(p+side-U*.17f,default);
            Vertex(p+side*.84f+U*2.6f,default);
            int a=start+2*j,b=start+2*((j+1)%6);
            walls.Add(a);walls.Add(a+1);walls.Add(b+1);
            walls.Add(a);walls.Add(b+1);walls.Add(b);
        }
    }
    void GardenBorder(Vector3 p,Vector3 d,int seed){
        var patch=garden??landmarkGarden;
        for(int j=-1;j<=1;j++){
            int key=seed%9876+5+j;
            var kind=key%3==0?PlantKind.Ixora:PlantKind.Croton;
            patch.Add(new Plant(kind,p+d*(j*.51f),key*137%360,.72f+.06f*(key%6)));
        }
    }
    void Meadow(Vector3 a,Vector3 b,Vector3 c){
        if(lowDetail||garden.Count>420)return;
        float area=Abs((a.x-b.x)*(c.z-b.z)-(a.z-b.z)*(c.x-b.x))*.5f;
        int count=Min(38,FloorToInt(area/12));
        if(count==0)return;
        int seed=LotSeed(a+b+c);
        for(int i=0;i<count;i++){
            float u=Repeat(i*.618034f+seed%71*.013f,1);
            float v=Repeat(i*.414214f+seed%23*.041f,1);
            if(u+v>1){u=1-u;v=1-v;}
            var point=a+u*(b-a)+v*(c-a)-U*.14f;
            if(BlockedWalk(point,point,1.6f)||ClearView(point))continue;
            garden.Add(new Plant(PlantKind.Blade,point,(seed%360+i*137)%360,.72f+.12f*(i%5)));
        }
    }
    void ShakePlanting(Vector3 point,Vector3 normal,float speed){
        gardenHit=new Vector4(point.x,point.y,point.z,Clamp01(speed/13));
        gardenHitTime=Time.time;
        if(leafMaterial)leafMaterial.SetVector("_Knock",new Vector4(-normal.x,-normal.z,0,0));
    }
    void DisposeVegetation(){
        foreach(var mesh in plantMeshes)if(mesh)Destroy(mesh);
        if(leafMaterial)Destroy(leafMaterial);
        if(sprig)Destroy(sprig);
    }
    // A small pinnate branch cutout, shared by all of the crown sprays.
    static Texture2D SprigMask(){
        const int size=128;
        var pixels=new Color32[size*size];
        void Blade(Vector2 a,Vector2 b,float width,int light){
            var axis=(b-a).normalized;
            float len=(b-a).magnitude;
            for(int j=Max(0,FloorToInt(Min(a.y,b.y)-width));j<Min(size,Max(a.y,b.y)+width);j++)
            for(int i=Max(0,FloorToInt(Min(a.x,b.x)-width));i<Min(size,Max(a.x,b.x)+width);i++){
                var v=new Vector2(i,j)-a;
                float t=Vector2.Dot(v,axis)/len;
                if(t<0||t>1)continue;
                float side=(v.x*axis.y-v.y*axis.x)/width;
                if(side*side>t*(1-t)*4)continue;
                byte c=(byte)Min(255,light+(Abs(side)<.09f?25:side<0?-17:8));
                pixels[j*size+i]=new Color32(c,c,c,255);
            }
        }
        Blade(new Vector2(64,0),new Vector2(64,111),2.4f,145);
        for(int j=0;j<6;j++)for(int sign=-1;sign<=1;sign+=2){
            var start=new Vector2(64,j*14+7+sign*3);
            var end=start+new Vector2(sign*(55-j*3.5f),16+j*3);
            Blade(start,end,8.8f,155+((j+9*sign)*47+600)%77);
        }
        Blade(new Vector2(64,91),new Vector2(65,126),9.8f,211);
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="Crown leaflets",wrapMode=TextureWrapMode.Clamp};
        texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
    }
    void DrawGreenery(){
        if(greeneryFrame==Time.frameCount)return;
        greeneryFrame=Time.frameCount;
        if(!leafMaterial){
            leafMaterial=new Material(Resources.Load<Material>("ChennaiFoliage")){enableInstancing=true};
            leafMaterial.SetTexture("_Sprig",sprig=SprigMask());
            var generator=new Nursery();
            for(int i=0;i<plantMeshes.Length;i++){
                plantMeshes[i]=generator.Build((PlantKind)(i%PlantKinds),i>=PlantKinds);
                plantDraws[i]=new Matrix4x4[500];
            }
        }
        bool active=previewSite==null&&mode!=Mode.Fly;
        bool drive=mode==Mode.Drive;
        float radius=drive?(drivingBike?.9f:1.6f):.7f;
        leafMaterial.SetVector("_Brush",new Vector4(player.x,player.y,player.z,active?radius:0));
        var heading=Forward(yaw);
        leafMaterial.SetVector("_Motion",new Vector4(heading.x,heading.z,drive?Clamp(velocity*.07f,-1,1):0,drive?driveBox.y*.64f:0));
        leafMaterial.SetVector("_Strike",gardenHit);
        leafMaterial.SetFloat("_HitTime",Time.time-gardenHitTime);
        var eye=cam.transform.position;var view=cam.transform.forward;
        var render=new RenderParams(leafMaterial){
            shadowCastingMode=ShadowCastingMode.On,receiveShadows=true,lightProbeUsage=LightProbeUsage.Off
        };
        bool instanced=SystemInfo.supportsInstancing;
        void Flush(int id){
            int count=plantCounts[id];if(count==0)return;
            var data=plantDraws[id];
            if(instanced)Graphics.RenderMeshInstanced(render,plantMeshes[id],0,data,count);
            else for(int i=0;i<count;i++)Graphics.RenderMesh(render,plantMeshes[id],0,data[i]);
            plantCounts[id]=0;
        }
        void Submit(List<Plant> plants){
            foreach(var plant in plants){
                var offset=plant.point-eye;
                float sq=offset.sqrMagnitude;
                bool small=(int)plant.kind>=(int)PlantKind.Croton;
                float limit=small?(lowDetail?48:92):lowDetail?440:760;
                if(sq>limit*limit)continue;
                float depth=Vector3.Dot(view,offset)+18;
                if(sq>90*90&&(depth<0||depth*depth*3.9f<sq))continue;
                float range=small?(lowDetail?16:38):lowDetail?49:103;
                int id=(int)plant.kind+(sq>range*range?PlantKinds:0);
                plantDraws[id][plantCounts[id]++]=plant.matrix;
                if(plantCounts[id]==plantDraws[id].Length)Flush(id);
            }
        }
        if(previewSite!=null)Submit(southGarden);
        else{
            foreach(var batch in details.Values)Submit(batch.plants);
            Submit(landmarkGarden);
        }
        for(int i=0;i<plantCounts.Length;i++)Flush(i);
    }

    System.Collections.IEnumerator ReviewPlanting(string folder){
        review=true;tour=false;hidden=true;SetCursor();
        System.IO.Directory.CreateDirectory(folder);
        Vector3 hub=V(-6374,-4926);
        mode=Mode.Fly;player=hub+U*12;yaw=46;pitch=20;
        Stream(player,true);CameraPose();Physics.SyncTransforms();
        for(int j=0;j<25;j++)yield return null;
        int trees=0,flowering=0,borders=0,grasses=0;
        float treeRange=float.MaxValue,bedRange=float.MaxValue,grassRange=float.MaxValue;
        Vector3 crown=default,bed=default,lawn=default;
        foreach(var batch in details.Values)foreach(var plant in batch.plants){
            float sq=(plant.point-hub).sqrMagnitude;
            if(plant.kind==PlantKind.Blade){
                grasses++;
                if(sq<grassRange){lawn=plant.point;grassRange=sq;}
            }else if(plant.kind is PlantKind.Croton or PlantKind.Ixora){
                borders++;
                if(plant.kind==PlantKind.Ixora&&sq<bedRange){bed=plant.point;bedRange=sq;}
            }else{
                trees++;
                if(plant.kind is not (PlantKind.Cassia or PlantKind.Gulmohar or PlantKind.Trumpet))continue;
                flowering++;
                if(sq<treeRange&&plant.point.y<1){crown=plant.point;treeRange=sq;}
            }
        }
        foreach(var (targetPoint,name,range,height,focus) in new[]{
            (crown,"Canopy",19f,5.1f,5.9f),(bed,"Ixora",3.2f,1.1f,.41f),(lawn,"Grass",2.6f,.94f,.22f)}){
            if(targetPoint==default)continue;
            var aim=targetPoint+U*focus;
            for(int j=0;j<16;j++){
                var eye=targetPoint+Forward(41+j*22.5f)*range+U*height;
                if(Physics.Linecast(eye,aim)||Physics.CheckSphere(eye,.36f))continue;
                player=eye;break;
            }
            var angles=Quaternion.LookRotation(aim-player).eulerAngles;
            yaw=angles.y;pitch=DeltaAngle(0,angles.x);
            Stream(player,true);CameraPose();
            for(int j=0;j<8;j++)yield return null;
            DrawGreenery();
            CaptureReviewFrame(folder,name);
        }
        bool ok=trees>0&&flowering>0&&borders>0&&grasses>0&&leafMaterial&&leafMaterial.shader.isSupported;
        Debug.Log($"CHENNAI PLANTING COMPLETE trees={trees} flowering={flowering} ornamentals={borders} grass={grasses} instancing={SystemInfo.supportsInstancing} ok={ok}");
        Application.Quit(ok?0:1);
    }

    // Reuse the same geometry at every planting of a species. Trunks and older
    // wood have almost no movement. The channel increases toward flexible tips.
    sealed class Nursery {
        readonly List<Vector3> vertices=new();
        readonly List<Color32> tones=new();
        readonly List<Vector2> uv=new();
        readonly List<int> indices=new();
        System.Random random;
        bool distant;
        float R(float low,float high)=>Lerp(low,high,(float)random.NextDouble());
        void Add(Vector3 p,int tone,int flex){
            vertices.Add(p);tones.Add(C(tone,flex));uv.Add(Vector2.left);
        }
        void Index(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        void Quad(int a,int b,int c,int d){Index(a,b,c);Index(a,c,d);}
        static Vector3 Rad(float a)=>new(Cos(a),0,Sin(a));
        void Stem(Vector3 a,Vector3 b,float lower,float upper,int tint,int start,int end){
            var direction=(b-a).normalized;
            var side=Vector3.Cross(direction,Abs(direction.y)>.93f?E:U).normalized;
            var across=Vector3.Cross(direction,side);
            int count=distant?4:lower>.15f?9:5;
            int first=vertices.Count;
            for(int j=0;j<count;j++){
                float t=2*PI*j/count;
                var radial=side*Sin(t)+across*Cos(t);
                Add(a+lower*radial,tint,start);
                Add(b+upper*radial,tint,end);
                int k=first+j*2,l=first+((j+1)%count)*2;
                Quad(k,l,l+1,k+1);
            }
        }
        // Folded lanceolate leaves with a ridge along the midrib.
        void Leaf(Vector3 a,Vector3 tip,float width,int dark,int light,int flex,int bend){
            var dir=tip-a;var cross=Vector3.Cross(U,dir).normalized*width;
            var mid=a+dir*.54f;
            int f=vertices.Count;
            Add(a,dark,flex);Add(mid-cross,light,bend);Add(mid+U*width*.58f,dark,bend);
            Add(mid+cross,light,bend);Add(tip,light,bend);
            Index(f,f+1,f+2);Index(f,f+2,f+3);Index(f+1,f+4,f+2);Index(f+2,f+4,f+3);
        }
        void Crown(Vector3 center,Vector3 extent,int lower,int upper,int flowers){
            int segments=distant?5:8;
            int rings=distant?3:5;
            int first=vertices.Count;
            for(int j=0;j<=rings;j++){
                float a=PI*j/rings;
                for(int k=0;k<segments;k++){
                    float theta=(k+.28f*(j%2))*2*PI/segments;
                    float spread=j==0||j==rings?.025f:Sin(a)*R(.82f,1.05f);
                    var delta=Rad(theta)*spread+U*(Cos(a)*R(.91f,1.04f));
                    int colour=(j*2>rings||k%4==1)?lower:distant&&flowers!=0&&j<=1&&k%3!=0?flowers:upper;
                    Add(center+Vector3.Scale(delta,extent)*(distant?1f:.86f),colour,96);
                    if(j==0)continue;
                    int m=first+j*segments+k,n=first+j*segments+(k+1)%segments;
                    Quad(m,m-segments,n-segments,n);
                }
            }
            if(distant)return;
            // Fringe sprays follow the ellipsoid. Fine leaf tips break the
            // canopy silhouette while the dense interior stays inexpensive.
            for(int k=0;k<139;k++){
                float h=Clamp(2f*k/139-1+R(-.08f,.08f),-.992f,.992f);
                var dir=Rad(k*2.39996f)*Sqrt(1-h*h)+U*h;
                var tangent=Vector3.Cross(dir,U).normalized;
                var anchor=center+Vector3.Scale(dir,extent)*.68f;
                var tip=center+Vector3.Scale(dir,extent)*R(.99f,1.14f)+U*R(-.38f,.07f)+tangent*R(-.33f,.33f);
                float angle=R(-1.17f,1.17f);
                var side=(tangent*Cos(angle)+Vector3.Cross(dir,tangent)*Sin(angle))*R(.26f,.56f);
                int c=h<-.37f&&k%2==0?lower:upper;
                int f=vertices.Count;
                Add(anchor-side*.83f,lower,96);Add(anchor+side*.83f,lower,96);
                Add(tip+side,c,126);Add(tip-side,c,126);
                uv[f]=Vector2.zero;uv[f+1]=Vector2.right;uv[f+2]=Vector2.one;uv[f+3]=Vector2.up;
                Quad(f,f+1,f+2,f+3);
                bool bloom=flowers!=0&&h>-.34f&&k%3==0;
                if(bloom){
                    tip=Vector3.Lerp(anchor,tip,.88f);
                    for(int petal=0;petal<5;petal++){
                        var v=Rad(petal*PI*.4f+k);
                        Leaf(tip,tip+v*.2f+U*R(.02f,.13f),.096f,0xffad4b,flowers,124,132);
                    }
                }
            }
        }
        void Broadleaf(PlantKind type){
            bool column=type==PlantKind.Ashoka;
            bool fan=type is PlantKind.RainTree or PlantKind.Gulmohar;
            var (shade,lit,bloom)=type switch {
                PlantKind.Gulmohar=>(0x456541,0x86a259,0xf04c24),
                PlantKind.Cassia=>(0x516946,0xa3a758,0xfad347),
                PlantKind.Trumpet=>(0x456550,0x91ae79,0xfa98b3),
                PlantKind.Ashoka=>(0x2e4a3d,0x688753,0),
                PlantKind.Neem=>(0x445b38,0x88a569,0),
                _=>(0x345442,0x749462,0)
            };
            var elbow=V(.08f,-.09f,2.63f);var fork=V(-.13f,.17f,fan?4.1f:4.86f);
            float girth=column?.16f:fan?.29f:.23f;
            Stem(-U*.17f,elbow,girth,girth*.78f,0x765338,0,6);
            Stem(elbow,fork,girth*.8f,girth*.62f,0x836141,6,22);
            if(!distant)for(int i=0;i<5;i++)Stem(elbow*.21f,Rad(i*1.257f)*girth*1.91f-U*.16f,girth*.7f,.045f,0x74533d,1,0);
            int lobes=column?7:fan?9:8;
            for(int i=0;i<lobes;i++){
                float t=(float)i/(lobes-1);
                var radial=Rad(i*2.4f);
                float width=(column?.52f:fan?3.02f:2.1f)*(1-t*t)*(1+.14f*Sin(i*17));
                float h=Lerp(column?3.58f:fan?6.28f:5.41f,8.61f,t);
                var crown=radial*width+U*h;
                var split=Vector3.Lerp(elbow,fork,.4f+t*.6f);
                var joint=Vector3.Lerp(split,crown,.56f)+radial*.32f+Vector3.Cross(U,radial)*(.37f*Sin(i+4));
                if(distant)Stem(split,crown,.125f,.049f,0x785538,15,85);
                else{
                    Stem(split,joint,.137f,.078f,0x705138,13,49);
                    Stem(joint,crown,.084f,.034f,0x785b3c,49,93);
                    Stem(joint,crown+Vector3.Cross(U,radial)*.72f-U*.31f,.05f,.021f,0x846449,49,91);
                }
                float r=column?.86f:fan?1.91f:1.66f;
                Crown(crown,new Vector3(r,column?1.47f:fan?1.37f:1.65f,r*.94f),shade,lit,bloom);
            }
        }
        void Palm(){
            var top=V(.42f,.13f,8.1f);
            Stem(-U*.2f,U*3.3f,.225f,.152f,0x8b6b4c,0,7);
            Stem(U*3.3f,top,.153f,.13f,0x96805c,7,38);
            for(int j=0;j<14;j++){
                var direction=Rad(j*2.4f);var across=Vector3.Cross(U,direction);
                float reach=3.28f-.26f*(j%4);
                float crown=2.41f-(j%5)*.77f;
                Vector3 Arc(float t)=>top+direction*(reach*t)+U*(t*(4.82f-t*(5.8f-crown)));
                int steps=distant?4:12;
                for(int k=0;k<steps;k++){
                    float t=(float)k/steps;
                    var a=Arc(t);var b=Arc(t+1f/steps);
                    float w=Sin(PI*(.053f+.87f*t))*.51f;
                    int f=vertices.Count;
                    int flex=39+(int)(92*t);
                    int green=j%3==0?0x86a64b:0x4f833d;
                    Add(a-across*w,a.y>9?0x97ab49:green,flex);Add(a+across*w,green,flex);
                    Add(b+across*w*.85f,green,flex+5);Add(b-across*w*.85f,green,flex+5);
                    Quad(f,f+1,f+2,f+3);
                    if(distant)continue;
                    for(int s=-1;s<=1;s+=2)Leaf(a,a+direction*.29f+across*s*w*1.76f-U*.36f,.109f,green,0x92ae53,flex,148);
                }
            }
        }
        void Shrub(bool flowers){
            for(int k=0;k<(distant?3:6);k++){
                var d=Rad(k*2.39996f);
                var top=d*.19f+U*R(.47f,.81f);
                Stem(default,top,.016f,.008f,0x74603c,0,204);
                for(int j=0;j<(distant?5:12);j++){
                    var direction=Rad(k+j*2.39f);
                    float h=(float)j/(distant?5:12);
                    var a=top*(.18f+.8f*h);
                    int baseColour=flowers?0x2d663d:j%3==0?0x942e39:0x487437;
                    int light=flowers?0x74a03c:j%3==0?0xe36238:j%3==1?0xe3bd37:0x93b047;
                    Leaf(a,a+direction*(.39f-.19f*h)+U*(.1f+.24f*h),.091f,baseColour,light,168,239);
                }
                if(flowers)for(int j=0;j<(distant?6:22);j++){
                    var d2=Rad(j*2.39996f)*(.05f+.028f*(j%5));
                    var a=top+d2+U*(.24f-d2.sqrMagnitude*3);
                    Leaf(top,a,.03f,0x53812e,0xc83019,201,227);
                    Leaf(a-d2*.36f,a+d2*.42f+U*.025f,.058f,0xffad48,0xff4426,227,241);
                }
            }
        }
        void Grass(){
            for(int j=0;j<(distant?32:215);j++){
                var basePoint=Rad(2.4f*j)*R(.04f,.86f);
                var side=Rad(R(0,6.28f));
                var lean=Vector3.Cross(U,side)*R(.025f,.19f);
                var h=U*R(.09f,.34f);
                int first=vertices.Count;
                Add(basePoint-side*.024f,0x416135,0);Add(basePoint+side*.024f,0x466a36,0);
                Add(basePoint+h+lean,j%3==0?0xb5b55c:0x8eaf4d,255);
                Index(first,first+1,first+2);
            }
        }
        public Mesh Build(PlantKind type,bool far){
            vertices.Clear();tones.Clear();indices.Clear();uv.Clear();
            distant=far;random=new System.Random(781+(int)type*137);
            switch(type){
                case PlantKind.Coconut:Palm();break;
                case PlantKind.Croton:case PlantKind.Ixora:Shrub(type==PlantKind.Ixora);break;
                case PlantKind.Blade:Grass();break;
                default:Broadleaf(type);break;
            }
            var mesh=new Mesh{name=type+(far?" canopy":" planting")};
            mesh.SetVertices(vertices);mesh.SetColors(tones);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            var bounds=mesh.bounds;bounds.Expand(1.1f);mesh.bounds=bounds;
            mesh.UploadMeshData(true);return mesh;
        }
    }
}
