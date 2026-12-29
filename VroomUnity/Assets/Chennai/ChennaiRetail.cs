using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Only take over a whole building for identified sites. A shop in a mall must
    // never choose the architecture for all its neighbours.
    enum RetailStyle { None, Checks, Avenue, MarketCity, Palladium, Spencer, Citi, Nexus,
                       Skywalk, Pothys, Legend, Saravana, Silks, Nalli, Max, Trends, Pantaloons }
    sealed class RetailSite {
        public Place store;
        public RetailStyle style;
        public float height,half;
        public int finish;
        public int lastEdge;
    }
    readonly Dictionary<int,RetailSite> retailSites=new();

    bool RegisterRetail(Place p){
        if(p.record==0 || !string.IsNullOrEmpty(p.mall))return false;
        // The two SR Builders elevations have published heights. Elsewhere the
        // roofline follows visible storeys in the reference and the mapped mass.
        var (style,height,finish)=p.source switch {
            "w634144271"=>(RetailStyle.Checks,22f,0xf1ede3),
            "w154030370"=>(RetailStyle.Avenue,20f,0xe5dfd4),
            "r15321422"=>(RetailStyle.MarketCity,19f,0x875842),
            "w1132414645"=>(RetailStyle.Palladium,22f,0x82543a),
            "w1128509238"=>(RetailStyle.Spencer,26f,0xc4b49e),
            "w29267290"=>(RetailStyle.Citi,22f,0xebdbb9),
            "w355637768"=>(RetailStyle.Nexus,20f,0xe9eaeb),
            "w355458015"=>(RetailStyle.Skywalk,20f,0xe5d4b1),
            "w1127416926"=>(RetailStyle.Pothys,23.8f,0xf3eee1),
            "n4688947790"=>(RetailStyle.Pothys,12f,0xf6efdc),
            "w1534023217"=>(RetailStyle.Pothys,22f,0xf5f0e8),
            "w635188365"=>(RetailStyle.Legend,41f,0xf4f1ec),
            "w369389652"=>(RetailStyle.Saravana,32.92f,0xefdcb4),
            "w1127413858"=>(RetailStyle.Legend,24f,0xf4f1ec),
            "w1126048185"=>(RetailStyle.Silks,36f,0xb79056),
            "n12104489940"=>(RetailStyle.Silks,22f,0xb59868),
            "n10296863774"=>(RetailStyle.Nalli,18f,0xebdfcb),
            "w819428970"=>(RetailStyle.Max,8f,0xf7f7f2),
            "w199149149"=>(RetailStyle.Trends,9.4f,0x30384a),
            "w356192719"=>(RetailStyle.Pantaloons,8.3f,0x076868),
            _=>(RetailStyle.None,0f,0)
        };
        if(style==RetailStyle.None)return false;

        // The directory caps the width of an ordinary sign. Read the actual
        // edge from the same footprint used for the collision mesh instead.
        var f=p.record<0?districts:source;
        long save=f.BaseStream.Position;
        int end=p.edge;
        Vector3 a,b;
        try{
            f.BaseStream.Position=Abs(p.record)+(p.record<0?2:5);
            int points=p.record<0?f.ReadByte():f.ReadUInt16();
            long start=f.BaseStream.Position+(p.record<0?1:2);
            if(p.record>0){
                // World roofs can include internal courtyards. The closing
                // exterior edge goes to point zero, never to the first hole.
                f.BaseStream.Position=start+8*points;
                points=f.ReadUInt16();
            }
            Vector3 Point(int i){
                f.BaseStream.Position=start+(i%points)*8;
                return V(f.ReadSingle(),f.ReadSingle());
            }
            // Pothys' north side faces the back of Prince Jewellery across a
            // two-metre gap. Use the longer south entrance instead of the service
            // return. In Padi join both flush sections of the same elevation.
            if(p.source=="w1127416926"&&p.edge==3&&points==21)p.edge=end=1;
            if(p.source=="w635188365"&&p.edge==8&&points==14)p.edge=7;
            a=Point(p.edge);b=Point(end+1);
        }finally{ f.BaseStream.Position=save; }

        // Place the VR gateway on the open end of the wall, clear of the
        // neighbouring tower. The remaining glazed arcade continues to the corner.
        var centre=(a+b)*.5f;
        if(style==RetailStyle.Checks)centre+=(b-a).normalized*Min(31,Max(0,(b-a).magnitude*.5f-39));
        var outward=Vector3.Cross(U,b-a);
        p.fx=centre.x;p.fz=centre.z;p.facing=Atan2(outward.x,outward.z)*Rad2Deg;
        p.span=Min(2*(p.group=="Mall"?39:35),outward.magnitude);
        retailSites.Add(p.record,new RetailSite{store=p,style=style,height=height,half=p.span*.5f,
                                                finish=finish,lastEdge=end});
        return true;
    }

    void RetailBuilding(RetailSite site,int count){
        var p=site.store;
        float h=site.height;
        var finish=C(site.finish);
        for(int i=0;i<count;i++){
            var a=poly[i];var b=poly[(i+1)%count];
            var side=b-a;
            float width=side.magnitude;
            solid=true;
            Quad(a-U*.24f,a+U*h,b+U*h,b-U*.24f,finish);
            solid=false;
            if(i>p.edge&&i<=site.lastEdge)continue;
            if(i==p.edge){
                b=poly[(site.lastEdge+1)%count];
                var elevation=new RetailElevation(this,site,a,b);
                elevation.Front();
                localDoors.Add(StoreDoor(p));
                continue;
            }
            if(width<.35f)continue;
            var along=side/width;var normal=Vector3.Cross(U,along);
            var mid=(a+b)*.5f;
            Box(mid+U*h,side*.5f,normal*.23f,.31f,finish);
            if(tenancies.TryGetValue((p.record,i),out var tenant)){
                // The entrance and room stay accessible at the original pin.
                // Keep its fit-out below the continuous upper cladding.
                Storefront(tenant,a,b,Min(5.25f,h));
            }
            if(width<3.6f||h<8.7f)continue;
            bool spencer=site.style==RetailStyle.Spencer;
            int floors=spencer?6:Max(1,RoundToInt((h-5.6f)/4.2f));
            float level=(h-5.6f)/floors;
            for(int j=0;j<floors;j++){
                var ledge=mid+U*(5.6f+j*level);
                Box(ledge,side*.5f,normal*.22f,.22f,finish);
                float glass=spencer?.72f:.41f;
                var corner=a+normal*.041f+U*(5.6f+(j+.23f)*level);
                Quad(corner,corner+U*(level*glass),corner+side+U*(level*glass),corner+side,C(0x325064,6));
            }
            int bays=Clamp(RoundToInt(width/(spencer?3.4f:6.2f)),1,32);
            for(int j=0;j<=bays;j++)
                Box(a+side*((float)j/bays)+U*5.55f,along*(spencer?.09f:.34f),normal*.14f,h-5.55f,finish);
        }
    }

    // Local x follows the street from left to right. z is projection out of
    // the footprint. All elements batch into the streamed city mesh.
    sealed class RetailElevation {
        readonly Chennai city;
        readonly RetailSite site;
        readonly Place p;
        readonly Vector3 mid,d,n;
        readonly float w,h,edge,offset;
        readonly int stone;
        const int glass=0x244553, bronze=0xb98845, light=0xffe4a7, dark=0x25272a;
        public RetailElevation(Chennai city,RetailSite site,Vector3 a,Vector3 b){
            this.city=city;this.site=site;p=site.store;w=site.half;h=site.height;
            stone=site.finish;edge=(b-a).magnitude*.5f;
            mid=V(p.fx,p.fz);d=(b-a).normalized;n=Vector3.Cross(U,d);
            offset=Vector3.Dot(mid-(a+b)*.5f,d);
        }
        Vector3 At(float x,float y,float z)=>mid+d*x+U*y+n*z;
        // Full width, full height, outward face and thickness in metres.
        void Block(float x,float y,float z,float width,float height,float depth,int colour,int material=17){
            city.Box(At(x,y,z-depth*.5f),d*(width*.5f),n*(depth*.5f),height,C(colour,material));
        }
        void Panel(float x,float y,float z,float width,float height,int colour,int material=17){
            var a=At(x-width*.5f,y,z);var b=a+d*width;
            city.Quad(a,a+U*height,b+U*height,b,C(colour,material));
        }
        void Banner(float x,float y,float z,float width,float height,string text,int ink,int paint,string logo=null){
            Block(x,y,z,width,height,.22f,paint);
            city.Fascia(At(x,y+height*.5f,z+.034f),n,width*.99f,height*.97f,text,ink,paint,true,logo);
        }
        void Glazing(float x,float y,float z,float span,float rise,int bays,int floors,int frame,int tint=glass){
            Panel(x,y,z,span,rise,tint,6);
            for(int j=0;j<=bays;j++)
                Block(x+span*((float)j/bays-.5f),y,z+.088f,.085f,rise,.12f,frame,11);
            for(int i=0;i<=floors;i++)
                Block(x,y+rise*i/floors,z+.067f,span,.105f,.088f,frame,11);
        }
        // A circular or elliptical moulding in the facade plane, with returns.
        void Rim(float x,float y,float z,float rx,float ry,float trim,int colour,float angle=2*PI){
            int count=CeilToInt(angle*6);
            Vector3 Vtx(int i,float inset,float depth){
                float t=angle*i/count;
                return At(x+(rx-inset)*Cos(t),y+(ry-inset)*Sin(t),depth);
            }
            for(int j=0;j<count;j++){
                var a=Vtx(j,0,z);var b=Vtx(j+1,0,z);
                city.Quad(a,b,Vtx(j+1,trim,z),Vtx(j,trim,z),C(colour));
                city.Quad(a,a-n*.16f,b-n*.16f,b,C(colour));
            }
        }
        void Disc(float x,float y,float z,float r,int colour){
            var center=At(x,y,z);
            int start=city.pos.Count;
            city.Vertex(center,C(colour));
            for(int j=0;j<=32;j++){
                float t=PI*j/16;
                city.Vertex(center+(d*Cos(t)+U*Sin(t))*r,C(colour));
                if(j!=0)city.Tri(start,start+j+1,start+j);
            }
        }
        void Clock(float y,float z,float r){
            Disc(0,y,z,r,0xfff2cb);
            Rim(0,y,z+.035f,r,r,.13f,bronze);
            Disc(0,y,z+.055f,r*.095f,dark);
            for(int j=0;j<12;j++){
                float t=PI*j/6;
                var delta=d*Sin(t)+U*Cos(t);
                var a=At(0,y,z+.045f);
                city.Strip(a+delta*(r*.66f),a+delta*(r*.8f),(d*Cos(t)-U*Sin(t))*.045f,C(dark));
            }
            city.Strip(At(0,y,z+.05f),At(-r*.43f,y+r*.29f,z+.05f),U*.054f,C(dark));
            city.Strip(At(0,y,z+.05f),At(r*.48f,y+r*.47f,z+.05f),U*.046f,C(dark));
        }
        // A cantilevered barrel canopy, with radial rafters and a lit fascia.
        void Canopy(float y,float half,float projection,float rise,int trim,int soffit){
            const int panels=24;
            Vector3 Curve(int i,float depth){
                float t=(float)i/panels*2-1;
                return At(t*half,y+rise*(1-t*t),depth);
            }
            for(int i=0;i<panels;i++){
                var a=Curve(i,projection);var b=Curve(i+1,projection);
                var r=Curve(i,0);var s=Curve(i+1,0);
                city.Quad(a,b,s,r,C(soffit,11));
                city.Quad(a,a+U*.31f,b+U*.31f,b,C(trim));
                city.Quad(a+U*.31f,b+U*.31f,s+U*.31f,r+U*.31f,C(soffit));
                city.Strip(a+n*.021f+U*.065f,b+n*.021f+U*.065f,U*.028f,C(light,4));
                if(i%2==0)city.Strip(a-U*.024f,r-U*.024f,d*.06f,C(trim));
            }
        }
        void Entry(float half,float y,int trim,bool silk=false){
            int pairs=Clamp(RoundToInt(half/2.45f),2,6);
            float bay=2*half/(2*pairs+1);
            Block(0,0,.14f,2*half,y,.28f,0x172327);
            for(int j=-pairs;j<=pairs;j++){
                float x=j*bay;
                bool door=j==0||pairs>=4&&Abs(j)==1;
                if(!door&&silk&&bay>1.7f){
                    city.Detail(At(x,.12f,.17f),n,bay-.2f,y-.35f,4+6*(Abs(j)%2),true);
                }else{
                    Glazing(x,.13f,.28f,bay-.08f,y-.18f,2,1,trim,door?0x142f38:glass);
                    Block(x,1.38f,.398f,bay*.95f,.062f,.055f,0xc1c3bc);
                    if(door)for(int s=-1;s<=1;s+=2)
                        Block(x+s*.14f,.74f,.47f,.042f,1.06f,.081f,bronze,11);
                }
                Block(x-bay*.5f,0,.59f,.15f,y,.47f,trim);
                Block(x,y-.14f,.85f,bay*.75f,.076f,.11f,light,4);
            }
            Block(half,0,.59f,.15f,y,.47f,trim);
            Block(0,y-.08f,1.02f,half*2,.18f,1.07f,trim);
            for(int j=0;j<3;j++)
                Block(0,.055f*j,1.3f-.33f*j,Min(18,half*1.87f)-.12f*j,.064f,1.35f-.33f*j,0xd4cdbf);
        }
        void Wings(float outside,float inside,float y,int trim){
            float width=outside-inside;
            if(width<1)return;
            for(int s=-1;s<=1;s+=2){
                float x=s*(inside+width*.5f);
                Glazing(x,.12f,.14f,width,y,CeilToInt(width/2.45f),2,trim);
                Block(x,y,.96f,width,.24f,1.02f,trim);
                Block(x,y+.03f,.98f,width,.07f,.05f,light,4);
            }
        }
        void Tenant(float x,float y,float z,float width,float height,int index){
            if(city.mallShops.TryGetValue(p.source,out var shops))foreach(var shop in shops){
                if(string.IsNullOrEmpty(shop.logo)||index-->0)continue;
                Banner(x,y,z,width,height,shop.name,dark,0xffffff,shop.logo);
                return;
            }
            // A perforated bronze sun screen where there is no tenant artwork.
            Block(x,y,z,width,height,.24f,0x654833);
            for(int i=-5;i<=5;i++){
                float xx=x+i*width/11;
                Block(xx,y,z+.13f,width*.042f,height,.15f,bronze,11);
                for(int j=0;j<6;j++)
                    Panel(xx,y+(j+.23f)*height/6,z+.15f,width*.028f,height*.08f,0x56341e);
            }
        }

        public void Front(){
            // A long side can extend well beyond the main entrance volume.
            for(int s=-1;s<=1;s+=2){
                float length=edge-w-s*offset;
                if(length<1)continue;
                float x=s*(w+length*.5f);
                Glazing(x,.12f,.14f,length,4.1f,CeilToInt(length/2.45f),2,stone);
                Block(x,4.1f,.96f,length,.24f,1.02f,stone);
                Glazing(x,5,.12f,length,h-6,CeilToInt(length/3f),3,stone);
                for(int j=0;j<length/6;j++)
                    Block(s*(w+j*6),4.3f,.58f,.65f,h-4.2f,.6f,stone);
            }
            switch(site.style){
                case RetailStyle.Checks: VRChennai();break;
                case RetailStyle.Avenue: ExpressAvenue();break;
                case RetailStyle.MarketCity: case RetailStyle.Palladium: Phoenix();break;
                case RetailStyle.Spencer: Spencer();break;
                case RetailStyle.Citi: CitiCentre();break;
                case RetailStyle.Nexus: case RetailStyle.Skywalk: Gallery();break;
                case RetailStyle.Pothys: Pothys();break;
                case RetailStyle.Legend: Legend();break;
                case RetailStyle.Saravana: Chromepet();break;
                case RetailStyle.Silks: Silks();break;
                case RetailStyle.Nalli: Nalli();break;
                default: Fashion();break;
            }
        }
        void VRChennai(){
            // Two stepped, woven glass towers on a white relief plinth.
            Entry(9,4.1f,dark);
            Wings(w,9,4.1f,dark);
            Glazing(0,4.2f,.18f,w*2,h-4.2f,32,5,0x887d69);
            int[] tile={0xb42937,0xec7f32,0xf6be45,0x17816d,0x2a5993,0x98274b};
            for(int s=-1;s<=1;s+=2){
                float x=s*w*.59f;
                Block(x,3.92f,1.45f,23.4f,3.6f,1.56f,stone);
                for(int i=-7;i<=7;i++){
                    float cx=x+i*1.5f;
                    Rim(cx,5.68f,1.63f,.61f,1.13f,.16f,0xd5caba);
                    Disc(cx,5.68f,1.67f,.22f,0xe5d8c4);
                }
                for(int j=0;j<9;j++){
                    int count=14-2*(j/3);
                    float unit=1.55f,y=7.5f+j*1.92f,z=2.42f-.1f*j;
                    Block(x,y,z,count*unit,1.92f,z+.01f,0x45413c);
                    for(int i=0;i<count;i++){
                        int ix=i+j/3;
                        int rgb=tile[(ix+(j/2)*3+j%2)%6];
                        float cx=x+(i-(count-1)*.5f)*unit;
                        Panel(cx,y+.05f,z+.04f,unit-.08f,1.83f,rgb);
                        Panel(cx,y+.89f,z+.052f,unit-.08f,.12f,0xffc177);
                        Block(cx,y+.05f,z+.09f,.056f,1.83f,.07f,0x753b33);
                    }
                }
                Block(x,h+.4f,-1f,14,1.62f,7.5f,stone);
                Tenant(s*34,6,.9f,7.9f,3.2f,s>0?0:1);
            }
            Canopy(4.36f,10.75f,3.3f,.22f,stone,dark);
            Banner(0,5.2f,1.41f,17,2.95f,p.name,dark,0xffffff,p.logo);
            for(int j=0;j<7;j++)Block(0,h-2.8f+j*.59f,1.18f,21-1.75f*j,.27f,1.38f,stone);
        }
        void ExpressAvenue(){
            Entry(10,4.05f,0x302626);
            Wings(w,10,4.05f,0x403937);
            Glazing(0,4.25f,.16f,2*w,h-4.25f,34,4,0x4b4843,0x345060);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<4;i++){
                    float x=s*(10.8f+i*8.55f);
                    Block(x,0,1.28f,1.42f,h+.87f,1.46f,0x895a40);
                    Block(x,.4f,1.34f,.94f,h+.27f,.18f,0xb58463);
                    Block(x+s*.49f,.46f,1.36f,.063f,h+.21f,.05f,light,4);
                }
                Block(s*23.6f,4.53f,.57f,6.7f,15.4f,.64f,0x2f3436);
                Tenant(s*23.6f,10,.85f,6.64f,4.8f,s>0?0:1);
            }
            Block(0,h,1.87f,w*2,.57f,2.26f,stone);
            Canopy(4.47f,15.5f,4.27f,2.3f,stone,0x958880);
            for(int j=0;j<20;j++){
                float t=(j-9.5f)/10;
                Block(t*15.5f,4.48f+2.3f*(1-t*t),4.29f,.97f,.12f,.04f,j%2==0?0xbc4078:0xec9668,4);
            }
            Banner(0,8.1f,.98f,9,5.2f,"EA",0xc52f49,0xffffff,p.logo);
        }
        void Phoenix(){
            bool luxury=site.style==RetailStyle.Palladium;
            float half=Min(10,w*.51f);
            Entry(half,4.22f,0x443830);
            Wings(w,half,4.22f,0x49382d);
            // Folded zinc plate, with a bowed corner and a wavy coping.
            int cols=CeilToInt(w*.91f),rows=7;
            Vector3 Fold(float i,float j){
                float t=i/cols*2-1;
                float top=h+(luxury?1.7f*Cos(t*4-.85f):.45f*Cos(PI*t));
                return At(t*w,4.45f+j*(top-4.45f)/rows,.46f+2.24f*(1-t*t));
            }
            for(int i=0;i<cols;i++){
                for(int j=0;j<rows;j++){
                    var a=Fold(i,j);var b=Fold(i+1,j);
                    var c=Fold(i+1,j+1);var e=Fold(i,j+1);
                    var point=Fold(i+.5f,j+.5f)+n*.51f;
                    int start=city.pos.Count;
                    void Facet(Vector3 x,Vector3 y,int colour){
                        var col=C(colour,11);
                        city.Vertex(x,col);city.Vertex(y,col);city.Vertex(point,col);
                        city.Tri(start,start+1,start+2);start+=3;
                    }
                    Facet(a,b,0x68402e);Facet(b,c,0xa77353);
                    Facet(c,e,0xd2a376);Facet(e,a,0x916048);
                }
                var u=Fold(i,rows);var v=Fold(i+1,rows);
                city.Quad(u,v,v-n*3.7f,u-n*3.7f,C(stone));
                city.Quad(u-n*3.7f,v-n*3.7f,v-n*3.7f-U*2,u-n*3.7f-U*2,C(stone));
                city.Strip(u+n*.02f,v+n*.02f,U*.07f,C(bronze,11));
            }
            Canopy(4.35f,half,3.78f,.34f,bronze,dark);
            if(luxury){
                Banner(0,6.66f,3.48f,17,2.36f,"P A L L A D I U M",0xffedcb,0x654334);
                for(int s=-1;s<=1;s+=2){
                    Block(s*20,6,2.99f,9.5f,11.8f,1.34f,0x352d29);
                    Tenant(s*20,8.5f,3.13f,9.22f,6.9f,s>0?0:1);
                }
            }else Banner(0,6.38f,3.42f,w*1.67f,2.06f,"PHOENIX MARKETCITY",0xffe9b7,0x6e2027);
        }
        void Spencer(){
            Entry(8,3.43f,0x333538);
            Wings(w,8,3.43f,stone);
            Glazing(0,3.6f,.22f,2*w,h-3.6f,19,7,dark,0x254751);
            for(int j=0;j<7;j++){
                float y=3.62f+j*(h-3.62f)/7;
                Block(0,y,.81f,2*w,.91f,.84f,stone);
                Block(0,y+.85f,.87f,2*w,.09f,.17f,0x866c58);
            }
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<3;j++)Block(s*(w-.37f-j*.41f),0,1.06f-j*.14f,.34f,h+.8f,1.06f,stone);
                Tenant(s*w*.78f,4.74f,1.52f,w*.32f,2.22f,s>0?0:1);
            }
            Block(0,h,1.23f,w*2,.79f,1.52f,stone);
            Block(0,h-.71f,1.48f,5.2f,3.48f,3.02f,stone);
            Clock(h+1.1f,1.56f,1.5f);
            Banner(0,5.1f,1.36f,w*1.16f,2.7f,"SPENCER PLAZA",0xff4837,dark);
            Canopy(3.66f,10,2.93f,.48f,0x4a4b48,dark);
        }
        void CitiCentre(){
            const int ivory=0xfff3d8;
            Entry(6.5f,4.1f,bronze);
            Wings(w,6.5f,4.1f,stone);
            Glazing(0,4.25f,.18f,13.02f,10.6f,7,4,dark);
            Rim(0,8.44f,1.53f,7.38f,7.46f,.94f,ivory,PI);
            Rim(0,8.44f,1.63f,7.68f,7.76f,.21f,bronze,PI);
            for(int s=-1;s<=1;s+=2){
                Block(s*7.1f,0,1.5f,1.29f,8.45f,1.52f,ivory);
                float width=(w-8)/5;
                for(int i=0;i<=5;i++){
                    float x=s*(8+width*i);
                    if(i<5){
                        float xm=x+s*width*.5f;
                        Glazing(xm,6,.35f,width-.64f,10.45f,3,3,bronze);
                        Rim(xm,16.4f,.73f,width*.42f,1.82f,.26f,ivory,PI);
                    }
                    Block(x,0,1.1f,1.04f,19.48f,1.27f,ivory);
                    for(int k=0;k<3;k++){
                        Block(x,18.64f+k*.23f,1.28f+k*.09f,1.2f+k*.37f,.26f,.79f,ivory);
                        Block(x,.3f+k*.3f,1.32f-k*.09f,1.6f-k*.14f,.31f,.86f,ivory);
                    }
                }
                Tenant(s*19.9f,10.6f,1.36f,8.86f,3.06f,s>0?0:1);
                Block(s*(w-2.34f),h,1.46f,5.4f,2.24f,5.7f,stone);
            }
            for(int j=0;j<3;j++)Block(0,19.27f+j*.4f,1.28f+j*.22f,2*w+.4f,.41f,1.81f,ivory);
            Block(0,18.8f,1.93f,8.51f,5.59f,5.31f,stone);
            Rim(0,24.32f,2.05f,4.42f,2.42f,.38f,ivory,PI);
            Clock(22.46f,2.19f,2.27f);
            Banner(0,16.85f,1.83f,17.59f,2.22f,"CHENNAI CITI CENTRE",0x784a2f,ivory);
        }
        void Gallery(){
            bool nexus=site.style==RetailStyle.Nexus;
            Entry(10,4.52f,0x354356);
            Wings(w,10,4.52f,stone);
            Glazing(0,4.63f,.21f,2*w,h-4.63f,32,6,0x7a8d96,0x3b7290);
            for(int s=-1;s<=1;s+=2){
                Block(s*23.5f,4.55f,1.09f,15.48f,h-3.6f,1.33f,stone);
                Tenant(s*23.5f,8.35f,1.43f,12.62f,6.61f,s>0?1:0);
                for(int i=0;i<2;i++){
                    float x=s*(10.31f+i*4.15f);
                    Block(x,0,2.24f,.73f,h,1.26f,stone);
                    Block(x,.26f,2.31f,.08f,h-.32f,.12f,light,4);
                }
            }
            Canopy(h-.5f,19,4.49f,nexus?3:1.3f,nexus?stone:0x346f9d,dark);
            Canopy(4.57f,10,2.78f,.59f,stone,0x555857);
            Banner(0,7,.9f,15.7f,2.44f,nexus?"nexus VIJAYA":"AMPA SKYWALK",nexus?0xfff3de:0xffdd45,nexus?0x423535:0xbb1b22);
        }
        void Pothys(){
            const int green=0x096442,red=0xb61f29;
            bool twins=p.source=="w1127416926";
            const int trim=green;
            Entry(Min(w,16),3.49f,trim,true);
            Wings(w,16,3.49f,trim);
            Block(0,3.62f,.53f,w*2,h-3.55f,.76f,stone);
            for(int j=0;j<2*w/1.5f;j++)Panel(j*1.5f-w,3.76f,.56f,.023f,h-3.76f,0xb8b6ae);
            for(float y=4;y<h;y+=1.47f)Panel(0,y,.56f,w*2,.026f,0xb8b6ae);
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<3;j++){
                    float x=s*(w-.38f-.65f*j);
                    Block(x,0,1.25f-j*.12f,.56f,h+.54f,1.41f,j==0?trim:stone);
                    Block(x,.23f,1.28f-j*.12f,.049f,h-.11f,.076f,light,4);
                }
                if(w>19)Glazing(s*w*.72f,6,.68f,w*.21f,h-7,3,4,trim);
            }
            Block(0,h,1.46f,w*2,.39f,1.56f,trim);
            Block(0,h+.44f,.87f,w*2,.22f,1.08f,stone);
            float r=Min((h-6.1f)*.385f,w*.26f);
            for(int i=twins?-1:0;i<=1;i+=2){
                float x=i*w*.46f,y=(h+6.1f)*.5f;
                Disc(x,y,.87f,r,green);
                Rim(x,y,1.01f,r,r,.15f,bronze);
                Rim(x,y,1.03f,r*.89f,r*.89f,.069f,0xf5dc8d);
                // Green roundels and projecting gilded monogram.
                Block(x-r*.24f,y-r*.6f,1.13f,r*.13f,r*1.17f,.17f,0xffe295,11);
                Rim(x+r*.05f,y+r*.22f,1.17f,r*.36f,r*.35f,r*.13f,0xffe295);
                Block(x-r*.27f,y-r*.61f,1.13f,r*.42f,r*.068f,.16f,0xffe295);
            }
            Canopy(3.54f,Min(w,14),2.4f,.22f,trim,bronze);
            Banner(0,twins?9.29f:4.05f,1.23f,Min(w*1.49f,19),2.44f,"POTHYS",red,0xfffbf0);
            if(twins){
                // Set the paired medallions above a projecting ledge. The flags
                // and lights sit outside the glazed entry, below the main sign.
                Block(0,8.91f,1.42f,w*1.64f,.26f,1.35f,trim);
                for(int i=-2;i<=2;i++){
                    var foot=At(i*2.93f,4.01f,1.27f);
                    Block(i*2.93f,4.01f,1.31f,.065f,3.54f,.081f,bronze,11);
                    var top=foot+U*3.43f;
                    var tip=top+d*1.16f+n*.38f-U*.19f;
                    city.Quad(top,tip,tip-U*.79f,top-U*.79f,C(i%2==0?trim:red));
                    Block(i*2.93f,4.02f,1.38f,.28f,.14f,.28f,light,4);
                }
            }
        }
        void Legend(){
            int levels=p.source=="w635188365"?9:5;
            float floor=(h-4.13f)/levels;
            float tower=w*.275f;
            Entry(tower,4.03f,bronze,true);
            Wings(w,tower,4.03f,stone);
            for(int s=-1;s<=1;s+=2){
                float width=w-tower,x=s*(w+tower)*.5f;
                Glazing(x,4.15f,.14f,width,h-4.15f,RoundToInt(width/3),levels,0x7c776b);
                for(int i=0;i<levels;i++){
                    float y=4.13f+floor*i;
                    Block(x,y,1.41f,width,.57f,1.62f,stone);
                    Panel(x,y+.58f,1.28f,width,.88f,0x497078,6);
                    Block(x,y+1.44f,1.34f,width,.07f,.11f,bronze,11);
                    Block(x,y+.09f,1.43f,width,.06f,.05f,light,4);
                    for(int j=0;j<width/3.2f;j++)
                        Block(x-width*.5f+j*3.2f,y+.53f,1.34f,.081f,.91f,.096f,metalColour,11);
                }
                Block(s*(w-.37f),0,1.72f,.76f,h+.4f,1.8f,stone);
                Block(s*tower,0,1.86f,.63f,h+1,1.86f,stone);
            }
            Block(0,4.11f,.98f,tower*2,h-3,1.13f,0x493628);
            // Interlaced metal screen in front of the full-height central recess.
            int rows=Max(4,RoundToInt((h-6)/2));
            float dx=tower/5,dy=(h-6)/rows;
            for(int i=-5;i<5;i++)for(int j=0;j<rows;j++){
                var a=At(i*dx,6+j*dy,1.14f);
                city.Strip(a,a+d*dx+U*dy,d*.068f,C(bronze,11));
                city.Strip(a+U*dy,a+d*dx,d*.068f,C(0xe3bb7b,11));
            }
            Rim(0,4.61f,2.13f,tower,tower*.72f,.42f,0xe9bc68,PI);
            Canopy(4.03f,tower,2.82f,.6f,bronze,dark);
            Banner(0,5.1f,1.91f,tower*1.68f,1.56f,"THE LEGEND",0xffd085,0x55221d);
            Block(0,h,1.52f,w*2,.54f,1.69f,stone);
            Banner(0,h-2.12f,1.95f,Min(30,w*1.5f),3.19f,"SARAVANA STORES",0xffdd80,0x684328);
        }
        const int metalColour=0x7b766b;
        void Chromepet(){
            Entry(11,3.96f,bronze,true);
            Wings(w,11,3.96f,stone);
            int bays=11;
            float unit=2*w/bays;
            for(int i=0;i<bays;i++){
                float x=(i-5)*unit;
                float top=h-6-.19f*Abs(i-5);
                Glazing(x,6.42f,.26f,unit*.66f,top-6.42f,2,6,0x7c6751,0x294452);
                Rim(x,top,.94f,unit*.43f,unit*.52f,.35f,0xffefcf,PI);
                for(int s=-1;s<=1;s+=2){
                    Block(x+s*unit*.397f,4,.91f,.42f,top-4,.97f,0xffefcf);
                    Block(x+s*unit*.397f,top-.42f,1.08f,.71f,.46f,.67f,bronze);
                }
            }
            for(int j=0;j<3;j++)Block(0,h-3.46f+j*.26f,1.12f+j*.11f,w*2,.26f,1.47f,0xffedc6);
            Canopy(4.02f,11.2f,3.21f,.29f,0xdabb7a,bronze);
            Banner(0,h-2.6f,1.28f,24,3.5f,"SARAVANA STORES",0xb82a28,0xfff4df,p.logo);
            Banner(0,4.59f,1.1f,16,1.78f,"SARAVANA STORES",0xb32228,0xffedce);
        }
        void Silks(){
            Entry(Min(13,w),3.89f,bronze,true);
            Wings(w,13,3.89f,bronze);
            int cols=CeilToInt(w*.93f),rows=CeilToInt((h-4)/2.3f);
            float dx=2*w/cols,dy=(h-4)/rows;
            Block(0,4,.32f,2*w,h-4,.35f,0x1c344c);
            for(int i=0;i<cols;i++)for(int j=0;j<rows;j++){
                var centre=At(-w+(i+.5f)*dx,4+(j+.5f)*dy,.46f);
                var a=centre-d*dx*.5f;var b=centre+d*dx*.5f;
                var top=centre+U*dy*.5f;var bottom=centre-U*dy*.5f;
                var ridge=n*.42f;
                city.Quad(a,top+ridge,b,bottom+ridge,C((i+j)%2==0?0xb9843a:0xe8c586,11));
                city.Quad(a,top+ridge,top,a-ridge*.2f,C(0xc8a565));
                city.Quad(b,bottom+ridge,bottom,b-ridge*.2f,C(0x826233));
            }
            for(int s=-1;s<=1;s+=2)Block(s*(w-.45f),0,1.19f,.84f,h+.51f,1.34f,bronze,11);
            Block(0,h,1.36f,w*2,.48f,1.6f,bronze,11);
            Clock(h-2.11f,1.14f,1.91f);
            Canopy(4.1f,Min(w,12),2.62f,.28f,bronze,dark);
            Banner(0,4.67f,1.35f,Min(23,w*1.59f),2.57f,"THE CHENNAI SILKS",0xf9d185,0x172e45);
        }
        void Nalli(){
            Entry(9.1f,3.67f,bronze,true);
            Wings(w,9.1f,3.67f,stone);
            Glazing(0,4.09f,.24f,2*w,h-4.09f,16,4,0xd2b490);
            for(int s=-1;s<=1;s+=2){
                Block(s*9,3.8f,.64f,6.8f,h-3.7f,.66f,stone);
                for(int j=0;j<4;j++){
                    float y=5.75f+3.19f*j;
                    for(int k=0;k<8;k++){
                        float a=k*PI/4;
                        var q=At(s*9,y,.65f);
                        city.Strip(q,q+1.37f*(U*Cos(a)+d*Sin(a)),.16f*(d*Cos(a)-U*Sin(a)),C(j%2==0?0xbd7866:0x509091));
                    }
                    Disc(s*9,y,.7f,.48f,bronze);
                }
            }
            Block(0,h,1.22f,w*2,.47f,1.37f,stone);
            Canopy(3.89f,8.84f,2.34f,1.12f,0x953434,0x97664c);
            Banner(0,5.63f,1.03f,12.67f,1.92f,"NALLI SILK SAREES",0x972b2b,0xfff5e0);
            Banner(0,h-.43f,1.37f,7.48f,2.36f,"NALLI",0xbe2230,0xfff5dc);
        }
        void Fashion(){
            bool max=site.style==RetailStyle.Max,trends=site.style==RetailStyle.Trends;
            int tone=max?0x0b396a:trends?0x19213c:0x008481;
            int accent=max?0xde2923:trends?0xe33f5d:0xb1e7cf;
            Entry(w,3.45f,tone,true);
            Glazing(0,3.6f,.23f,w*2,h-3.6f,CeilToInt(w),2,0x424b55);
            float badge=max?w*.8f:trends?w*.68f:w*1.68f;
            float x=max?-w*.43f:trends?w*.44f:0;
            Block(x,3.58f,.81f,badge,h-3.53f,.89f,tone);
            Banner(x,h-3.51f,.92f,badge*.96f,2.4f,p.name,0xffffff,tone,p.logo);
            for(int j=0;j<5;j++)
                Block((max?1:-1)*(w-.19f-j*.39f),0,.94f,.17f,h+.19f,1.09f,j==1?accent:tone);
            Block(0,h,1.1f,2*w,.39f,1.2f,tone);
            Block(0,3.59f,1.44f,2*w,.13f,1.51f,accent);
        }
    }
}
