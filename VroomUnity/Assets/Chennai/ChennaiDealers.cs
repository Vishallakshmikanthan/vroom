using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Keep the IDs of the original guide entries, including route and tour targets.
    void ReadShopfronts(){
        var data=JsonUtility.FromJson<Destinations>(File.ReadAllText(FileAt("Shopfronts.json")));
        if(data.worldBytes!=source.BaseStream.Length||data.districtBytes!=districts.BaseStream.Length)
            throw new InvalidDataException("Rebuild Shopfronts.json after destinations.py");
        var overrides=new Dictionary<string,Place>();
        foreach(var p in data.places)overrides.Add(p.source,p);
        for(int i=0;i<spots.Length;i++){
            string id=spots[i].source;
            if(!string.IsNullOrEmpty(id)&&overrides.Remove(id,out var p))spots[i]=p;
        }
        int end=spots.Length;
        System.Array.Resize(ref spots,end+overrides.Count);
        foreach(var p in data.places)if(overrides.ContainsKey(p.source))spots[end++]=p;
    }

    // These OSM records contain only a trade. Do not promote them as proper names.
    static bool GenericShop(Place p)=>p.group is "Shop" or "Cafe & food" or "Showroom" or "Pharmacy" or "Restaurant"
        && p.name.ToLowerInvariant() is "coffee shop" or "tea shop" or "tea stall" or "grocery shop"
            or "bakery" or "electrical shop" or "pharmacy";
    static bool IsDealer(Place p)=>!string.IsNullOrEmpty(p.dealer);
    static bool SellsCars(Place p)=>SellsCars(p.dealer);
    static bool SellsCars(string brand)=>brand is "BMW" or "Audi" or "MINI" or "Skoda"
        or "Maruti Suzuki" or "Hyundai" or "Mercedes-Benz" or "Tata" or "Nissan";
    static (int back,int ink,int accent) DealerFinish(Place p)=>p.dealer switch {
        "BMW"=>(0xf3f4f6,0x202936,0x1672c4),
        "MINI"=>(0x15191b,0xf6f3ed,0xd69a26),
        "Audi"=>(0xcad0d1,0x26282b,0xc32131),
        "Skoda"=>(0x0b473e,0xe9fff6,0xa8ea75),
        "Royal Enfield"=>(0x332b28,0xffcf64,0xbf3529),
        "Yamaha"=>(0x12348d,0xf0f6ff,0x399bd6),
        "Honda"=>(0xf7f4ed,0xc22130,0xc22130),
        "BMW Motorrad"=>(0x20252e,0xf0f1f3,0x387ad1),
        "KTM"=>(0xeb5d12,0x13181c,0x191a1c),
        "Maruti Suzuki"=>(0x21498a,0xf7f9ff,0xe13e39),
        "Mercedes-Benz"=>(0x26343d,0xf3f4f5,0x8dabb5),
        "Hyundai"=>(0x675047,0xfff8ef,0x346b96),
        "Tata"=>(0x135ca2,0xf6f9ff,0x69d0ed),
        "Nissan"=>(0xf5f2ed,0x33383b,0xae1e36),
        "TVS"=>(0x1c4898,0xfff9ec,0xd83c34),
        _=>throw new InvalidDataException("Unknown dealer "+p.dealer)
    };

    // Recess vehicles behind the mapped street line, not on the carriageway.
    // The bake checks the depth against the footprint, including shared buildings.
    bool DealerWall(int record,int edge,Vector3 a,Vector3 b,float height){
        if(!tenancies.TryGetValue((record,edge),out var p)||!IsDealer(p))return false;
        var mid=V(p.fx,p.fz);
        var d=(b-a).normalized;var n=Vector3.Cross(U,d);
        var wing=d*(p.span*.48f);
        var h=U*height;
        var paint=C(0xdddcd7);
        solid=true;
        Quad(a-U*.24f,a+h,mid-wing+h,mid-wing-U*.24f,paint);
        Quad(mid+wing-U*.24f,mid+wing+h,b+h,b-U*.24f,paint);
        if(height>3.42f)Quad(mid-wing+U*3.42f,mid-wing+h,mid+wing+h,mid+wing+U*3.42f,paint);
        solid=false;
        float rise=height-4.74f;
        if(rise>1){
            int floors=Max(1,RoundToInt(rise/3.4f));
            var width=(b-a)*.5f;
            var top=(a+b)*.5f+U*4.74f;
            for(int i=0;i<floors;i++){
                var at=top+n*.052f+U*(i*rise/floors+.19f);
                Box(at,width,n*.04f,rise*.72f/floors,C(0x45616c,6));
                Box(at-U*.14f,width,n*.14f,.11f,metal);
            }
            int bays=CeilToInt(width.magnitude*.8f);
            for(int j=0;j<=bays;j++)
                Box(top+width*(2f*j/bays-1)+n*.102f,d*.056f,n*.086f,rise,metal);
        }
        DealerWindow(p,mid,d,n);
        return true;
    }

    void DealerPavilion(Place p,Vector3 mid,Vector3 d,Vector3 n){
        float half=p.span*.48f,depth=SellsCars(p)?8:5;
        var paint=C(DealerFinish(p).back);
        solid=true;
        for(int side=-1;side<=1;side+=2)
            Box(mid+d*(side*half)-n*(depth*.5f),d*.084f,n*(depth*.5f),4.72f,paint);
        Box(mid-n*depth,d*half,n*.1f,4.72f,paint);
        solid=false;
        Box(mid-n*(depth*.5f)+U*4.62f,d*half,n*(depth*.5f),.14f,paint);
        DealerWindow(p,mid,d,n);
    }

    void DealerWindow(Place p,Vector3 mid,Vector3 d,Vector3 n){
        var (back,ink,accent)=DealerFinish(p);
        bool cars=SellsCars(p);
        float half=p.span*.48f,depth=cars?5.8f:2.7f;
        var wing=d*half;var light=C(0xfff3da,4);var trim=C(accent);
        var dark=C(0x484f53);var finish=C(back);
        Vector3 At(float x,float y,float z)=>mid+d*x+U*y+n*z;
        // A clear shop window still blocks traffic. Leave the entire sight line
        // open between the aluminium posts. Only the handles and rails catch light.
        int first=pos.Count;
        foreach(var point in new[]{mid-wing,mid-wing+U*3.42f,mid+wing+U*3.42f,mid+wing})Vertex(point,pane);
        walls.Add(first);walls.Add(first+1);walls.Add(first+2);
        walls.Add(first);walls.Add(first+2);walls.Add(first+3);
        localDoors.Add(StoreDoor(p));
        DealerGlass(mid,wing,n);
        var rear=At(0,0,-depth);
        Box(rear,wing,n*.035f,3.45f,C(DealerLining(p)));
        Box(rear+n*.05f+U*.74f,wing,n*.025f,.12f,trim);
        for(int j=-2;j<=2;j++){
            Box(rear+n*.053f+d*(half*j*.4f)+U*.97f,d*.026f,n*.025f,2.38f,metal);
            Box(rear+n*.078f+d*(half*j*.4f)+U*3.15f,d*(half*.168f),n*.065f,.045f,light);
        }
        Box(At(0,.025f,-depth*.5f),wing,n*(depth*.5f),.085f,C(0xc9c7c2));
        Box(At(0,3.37f,-depth*.5f),wing,n*(depth*.5f),.1f,C(0xe8e8e2));
        for(int side=-1;side<=1;side+=2){
            Box(At(side*(half-.045f),0,-depth*.5f),d*.045f,n*(depth*.5f),3.45f,dark);
            Box(At(side*(half-.09f),0,.015f),d*.11f,n*.122f,3.48f,finish);
            Box(At(side*(half-.13f),.1f,.146f),d*.046f,n*.022f,3.24f,trim);
            Box(At(side*.91f,0,.03f),d*.045f,n*.053f,3.35f,dark);
            Box(At(side*.115f,.78f,.13f),d*.027f,n*.034f,.7f,metal);
            Box(At(side*.45f,1.48f,.03f),d*.425f,n*.013f,.045f,trim);
        }
        Box(At(0,0,.01f),d*.031f,n*.037f,3.35f,metal);
        Box(At(0,2.53f,.01f),wing,n*.043f,.066f,metal);
        Box(At(0,3.29f,.14f),wing,n*.23f,.11f,dark);
        Box(At(0,3.27f,.31f),wing,n*.034f,.025f,light);
        Box(At(0,3.4f,.02f),wing,n*.14f,1.23f,finish);
        Box(At(0,4.61f,.018f),wing,n*.159f,.099f,trim);
        float symbol=Min(1.07f,half*.2f);
        RaisedSign(At(symbol,4.005f,.164f),n,2*(half-symbol)-.24f,1.06f,
            p.name.ToUpperInvariant(),ink,back);
        DealerMark(p,At(-half+symbol,4.01f,.193f),d,n,symbol);
        int count=cars?1:Clamp(FloorToInt((half-1.08f)/1.72f),1,3);
        float bay=(half-1.08f)/count;
        for(int side=-1;side<=1;side+=2)for(int i=0;i<count;i++){
            float x=(1+(i+.5f)*bay)*side;
            if(i>0)Box(At((1+i*bay)*side,0,.01f),d*.025f,n*.05f,3.39f,metal);
            Box(At(x,3.315f,-depth*.44f),d*(bay*.39f),n*.09f,.05f,light);
            float yaw=cars?Min(24,Max(0,(bay-2.4f)*11)):Min(34,Max(0,(bay-1.09f)*18));
            int stand=i+(side>0?1:0);
            var bounds=models[ExhibitMesh(p.dealer,stand)].bounds.extents;
            while(yaw>0){
                float s=Sin(yaw*Deg2Rad),c=Cos(yaw*Deg2Rad);
                if(c*bounds.x+s*bounds.z<bay*.5f-.04f && s*bounds.x+c*bounds.z<depth*.5f-.1f)break;
                yaw=Max(0,yaw-1);
            }
            DisplayVehicle(sector,p.dealer,stand,At(x,.11f,-depth*.50f),
                Quaternion.LookRotation(n)*Quaternion.Euler(0,side*yaw,0));
        }
    }

    // Modelled rings, wings, enamel quadrants and folded brand stripes.
    void DealerMark(Place p,Vector3 center,Vector3 d,Vector3 n,float s){
        var (back,ink,accent)=DealerFinish(p);
        float stretch=p.dealer is "Hyundai" or "Tata"?1.75f:1;
        Vector3 Polar(float x,float radius,int j)=>center+s*(d*(x+stretch*radius*Cos(j*PI/16))+U*(radius*Sin(j*PI/16)));
        void Line(float x,float y,float endX,float endY,float width,int color){
            var a=center+(d*x+U*y)*s;
            var b=center+(d*endX+U*endY)*s;
            var edge=Vector3.Cross(n,b-a).normalized*(width*s*.5f);
            Quad(a+edge,a-edge,b-edge,b+edge,C(color,11));
            Quad(a+edge,b+edge,b+edge-n*.043f,a+edge-n*.043f,metal);
        }
        void Ring(float x,float radius,int rgb){
            for(int j=0;j<32;j++){
                var a=Polar(x,radius,j);var b=Polar(x,radius,j+1);
                var c=Polar(x,radius-.041f,j+1);var e=Polar(x,radius-.041f,j);
                Quad(a,e,c,b,C(rgb,11));Quad(a-n*.042f,b-n*.042f,b,a,metal);
            }
        }
        if(p.dealer=="Audi"){
            for(int j=0;j<4;j++)Ring((j-1.5f)*.36f,.235f,ink);
        }else if(p.dealer is "BMW" or "BMW Motorrad" or "MINI"){
            bool mini=p.dealer=="MINI";
            Ring(0,mini?.291f:.405f,ink);
            if(mini){
                for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++)
                    Box(center+d*side*(.51f-.03f*i)*s+U*(.126f-.081f*i)*s,
                        d*(.252f-.03f*i)*s,n*.019f,.04f*s,C(ink));
            }else for(int j=0;j<32;j++){
                int start=pos.Count;
                Vertex(center,C((j/8)%2==0?0xffffff:0x1786ce));
                Vertex(Polar(0,.328f,j),colors[start]);Vertex(Polar(0,.328f,j+1),colors[start]);
                Tri(start,start+2,start+1);
            }
        }else if(p.dealer is "Mercedes-Benz" or "Yamaha"){
            Ring(0,.41f,ink);
            for(int j=0;j<3;j++){
                float angle=2*PI*j/3;
                float x=Sin(angle),y=Cos(angle);
                Line(0,0,.377f*x,.377f*y,.055f,ink);
                if(p.dealer=="Yamaha")for(int k=-1;k<=1;k+=2){
                    float dx=k*.074f*y,dy=-k*.074f*x;
                    Line(0,0,.14f*x+dx,.14f*y+dy,.036f,ink);
                    Line(.14f*x+dx,.14f*y+dy,.29f*x+dx,.29f*y+dy,.036f,ink);
                }
            }
        }else if(p.dealer=="Tata"){
            Ring(0,.36f,ink);
            for(int side=-1;side<=1;side+=2){
                Line(side*.058f,-.325f,side*.081f,.083f,.082f,ink);
                Line(side*.081f,.083f,side*.52f,.144f,.088f,ink);
            }
        }else if(p.dealer=="Hyundai"){
            Ring(0,.36f,ink);
            Line(-.36f,-.23f,-.12f,.29f,.088f,ink);
            Line(.36f,.23f,.12f,-.29f,.088f,ink);
            Line(-.22f,-.071f,.22f,.071f,.09f,ink);
        }else if(p.dealer=="Honda"){
            for(int j=0;j<4;j++)Line(-.29f+.08f*j,-.21f+.12f*j,.49f-.12f*j,.17f+.058f*j,.089f,ink);
            Line(-.29f,-.21f,.1f,-.21f,.06f,ink);
        }else{
            string word=p.dealer switch {"Maruti Suzuki"=>"S","Royal Enfield"=>"RE","Skoda"=>"SKODA",_=>p.dealer.ToUpperInvariant()};
            if(p.dealer is "Nissan" or "Royal Enfield" or "Skoda")Ring(0,.44f,ink);
            if(p.dealer=="Royal Enfield")for(int side=-1;side<=1;side+=2)for(int j=-1;j<=1;j++)
                Line(.414f*side,j*.107f,(.718f+.073f*j)*side,j*.12f+.06f,.051f,ink);
            RaisedSign(center+n*.029f,n,word.Length>2?1.35f*s:.65f*s,
                (word.Length>3?.29f:.59f)*s,word,ink,back);
        }
    }

    static int DealerLining(Place p)=>p.dealer switch {
        "Royal Enfield" or "MINI" or "Hyundai"=>0xd4ba98,
        "Skoda" or "Nissan"=>0xacc7bd,
        "TVS" or "Yamaha" or "BMW Motorrad" or "Tata"=>0x9ebdd4,
        "KTM" or "Honda"=>0xe9ccc1,
        _=>0xc5cfd4
    };

    // Floor and obstacles share the same positions as the three paint samples.
    static Vector3 DealerStand(int i)=>i switch {
        0=>V(-4.4f,-6.45f),1=>V(4.35f,-6.45f),_=>V(-1.1f,8.5f,3.06f)
    };
    static readonly Vector3 deliveryBay=V(4.6f,8.5f,3.06f);
    void DealerRoom(Place p){
        var (_,_,accent)=DealerFinish(p);
        int back=DealerLining(p);
        bool cars=SellsCars(p);
        int rhythm=FrontSeed(p)%3;
        // Give each showroom a material sample wall along the first display.
        Box(V(-9.52f,-5.75f),E*.14f,N*6.4f,5.23f,C(back));
        for(int j=0;j<12;j++){
            float z=-11.47f+j*1.04f;
            float h=rhythm==0?4.81f:rhythm==1?3.32f+.46f*(j%4):3.1f+1.74f*Sin(j*PI/11);
            Box(V(-9.31f,z),E*.09f,N*(rhythm==1?.28f:.12f),h,C(j%4==0?accent:0xf1ebe1));
            Box(V(-9.19f,z,h-.12f),E*.042f,N*.19f,.093f,C(0xffefcf,4));
        }
        furniture.Add(new Rect(-10,-12.25f,1.05f,13));
        for(int i=0;i<3;i++){
            var at=DealerStand(i);
            float half=cars?2.19f:1.44f,deep=cars?2.91f:1.6f;
            Box(at,E*half,N*deep,.13f,C(accent));
            Box(at+U*.13f,E*(half-.04f),N*(deep-.04f),.052f,C(cars?0x858c93:0xa78b6a));
            furniture.Add(new Rect(at.x-half-.21f,at.z-deep-.21f,2*half+.42f,2*deep+.42f));
            Box(at+U*(i==2?4.43f:5.9f),E*half,N*deep,.13f,C(back));
            for(int j=-1;j<=1;j++)
                Box(at+U*(i==2?4.38f:5.85f)+N*j*deep*.66f,E*(half*.88f),N*.07f,.06f,C(0xfff7ec,4));
        }
        if(cars){
            Box(deliveryBay,E*1.65f,N*2.62f,.06f,C(back));
            Box(deliveryBay+U*.06f,E*1.58f,N*2.55f,.03f,C(0x555d67));
            furniture.Add(new Rect(deliveryBay.x-1.83f,deliveryBay.z-2.8f,3.66f,5.6f));
        }
        for(int j=-5;j<=5;j++){
            Box(V(j*1.26f,2.905f,.1f),E*.59f,N*.065f,2.84f,C(back));
            Box(V(j*1.26f,2.837f,.3f),E*.44f,N*.024f,.09f,C(accent));
        }
        Box(V(-5,.74f),E*1.88f,N*.49f,1.02f,C(back));
        Box(V(-5,.74f,1.02f),E*1.92f,N*.55f,.075f,C(accent));
        furniture.Add(new Rect(-7.1f,.03f,4.2f,1.41f));
    }
    void DealerExhibits(Transform root,Place p){
        bool cars=SellsCars(p);
        feet=cars?V(-1.13f,-12.53f):V(-1.67f,-9.36f);
        look=cars?-28:-42;
        tilt=cars?6:10;
        for(int i=0;i<3;i++){
            var at=DealerStand(i)+U*.182f;
            var t=DisplayVehicle(root,p.dealer,i,at,Quaternion.Euler(0,i==0?191:i==1?200:178,0));
            var board=Board(root,at-N*(SellsCars(p)?2.92f:1.61f)-U*.08f,0,2.38f,.185f,Color.white);
            board.text=t.name;
            if(i==0){
                var main=Board(root,V(0,2.79f,1.62f),0,8.5f,.84f,Enamel(DealerFinish(p).ink));
                main.transform.parent.GetComponent<UnityEngine.UI.Image>().color=Enamel(DealerFinish(p).back);
                main.text=t.name;
            }
        }
        if(cars){
            var delivery=Model("Dealer-Covered",default,0,root);
            delivery.SetLocalPositionAndRotation(deliveryBay+U*.09f,Quaternion.Euler(0,175,0));
            Board(root,deliveryBay-N*2.63f+U*.13f,0,2.6f,.17f,Color.white).text="Customer delivery";
        }
        Visitor(root,-5,2.04f,175);
    }
}
