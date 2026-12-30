using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Coordinates are metres east and north of 80.2 E, 13 N.
    static readonly Vector3 U=Vector3.up, E=Vector3.right, N=Vector3.forward;
    static Vector3 V(float x,float z,float y=0)=>new(x,y,z);
    static Color32 C(int rgb,int kind=17)=>new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)kind);
    static readonly Color32 cement=C(0xd4cec1), iron=C(0x555655), metal=C(0x817f77,11), pane=C(0x27434b,6);
    static readonly int[] palette={0xe1d1a6,0xc3d6cf,0xffebca,0xd6a692,0xead2bd,0xc2c7c6,0xebdfca,0xf1dba3,0xaacacf,0xc4c69d};
    const int Step=256;
    BinaryReader source;
    // Sorted world record offsets and heights in decimetres.
    int[] heightRecords;
    ushort[] roofHeights;
    void ReadHeights(){
        using var r=new BinaryReader(File.OpenRead(FileAt("Heights.bin")));
        if(r.ReadUInt32()!=0x31305448 || r.ReadUInt32()!=source.BaseStream.Length)
            throw new InvalidDataException("Rebuild Heights.bin for this World.bin");
        int n=r.ReadInt32();
        heightRecords=new int[n];roofHeights=new ushort[n];
        for(int i=0;i<n;i++){
            heightRecords[i]=r.ReadInt32();
            roofHeights[i]=r.ReadUInt16();
        }
    }
    float west,south,east,north;
    readonly Dictionary<Vector2Int,(long start,long end)> index=new();
    readonly Dictionary<Vector2Int,GameObject> live=new();
    readonly List<Vector2Int> expired=new();
    readonly List<Vector3[]> trainPaths=new();
    readonly Dictionary<Vector2Int,List<Vector3[]>> lanes=new();
    readonly List<Vector3> pos=new(60000);
    readonly List<Color32> colors=new(60000);
    readonly List<int> tris=new(90000);
    readonly List<int> walls=new();
    readonly List<Vector3> poly=new();
    System.Random rand;
    Transform sector;
    bool solid;
    int Pick(int n)=>rand.Next(n);
    void Vertex(Vector3 v,Color32 color){pos.Add(v);colors.Add(color);}
    void Tri(int a,int b,int c){
        tris.Add(a);tris.Add(b);tris.Add(c);
        if(solid){walls.Add(a);walls.Add(b);walls.Add(c);}
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
        int j=pos.Count;
        Vertex(a,col);Vertex(b,col);Vertex(c,col);Vertex(d,col);
        Tri(j,j+1,j+2);Tri(j,j+2,j+3);
    }
    void Box(Vector3 p,Vector3 right,Vector3 back,float h,Color32 c){
        var a=p-right-back;var b=p-right+back;var d=p+right-back;var e=p+right+back;var y=U*h;
        Quad(a,a+y,d+y,d,c);Quad(d,d+y,e+y,e,c);Quad(e,e+y,b+y,b,c);
        Quad(b,b+y,a+y,a,c);Quad(a+y,b+y,e+y,d+y,c);Quad(d,e,b,a,c);
    }
    void Sign(Vector3 mid,Vector3 side,int row,float maxHalf=10){
        int j=pos.Count;var h=Min(maxHalf,side.magnitude*.245f)*U;
        Quad(mid-side-h,mid-side+h,mid+side+h,mid+side-h,C(row,22));
        colors[j]=new(0,251,(byte)row,22);colors[j+1]=new(0,5,(byte)row,22);
        colors[j+2]=new(255,5,(byte)row,22);colors[j+3]=new(255,251,(byte)row,22);
    }
    bool ClearView(Vector3 point){
        if(OnPromenade(point)||ObscuresVenue(point)||ObscuresCollege(point))return true;
        // Keep the near side of the Independence Pillar orbit clear of generated tree crowns.
        var offset=point-spots[pillar].Pin;
        if(offset.sqrMagnitude<29*29 && offset.x>0 && Abs(offset.z)<5+offset.x*.69f)return true;
        if(stationForecourts.TryGetValue(Cell(point),out var entries))
            foreach(var entrance in entries)if((point-entrance).sqrMagnitude<49)return true;
        for(int i=0;i<6;i++){
            var delta=Quaternion.Euler(0,-spots[i].yaw,0)*(point-spots[i].Pin);
            if(delta.z<0 && delta.z>-95 && Abs(delta.x)<(i==0?55:30))return true;
        }
        return false;
    }
    void Tree(Vector3 center,float height){
        if(ClearView(center))return;
        int seed=LotSeed(center);
        var branch=Forward(seed%90);
        for(int k=0;k<2;k++){
            var axis=k==0?branch:Vector3.Cross(U,branch);
            var spread=axis*height*(.41f+.014f*(seed%10));
            var l=center-spread;var r=center+spread;
            int j=pos.Count;Quad(l,l+U*height,r+U*height,r,C(0,19));
            byte tint=(byte)(110+seed%76);
            colors[j]=new(0,0,tint,19);colors[j+1]=new(0,255,tint,19);
            colors[j+2]=new(255,255,tint,19);colors[j+3]=new(255,0,tint,19);
        }
    }
    struct Bay {
        public Vector3 bottom,scale,center,normal;
        public Mesh mesh;
        public bool retail;
    }
    readonly Dictionary<Vector2Int,List<Bay>> facades=new();
    List<Bay> buildingBays;
    void Detail(Vector3 bottom,Vector3 normal,float width,float h,int id,bool shop){
        buildingBays.Add(new Bay{
            bottom=bottom,scale=new Vector3(width/5,h/(shop?2.64f:3.35f),1),
            center=bottom+U*(h*.5f),normal=normal,retail=shop,
            mesh=models[(shop?"Shop":"Home")+id]
        });
    }
    // Shared meshes with persistent renderers also appear in reflections
    // and in a manual Camera.Render pass on the next frame.
    readonly List<MeshFilter> bayPool=new();
    int visibleBays;
    void LateUpdate(){
        if(rainRenderer)rainRenderer.enabled=rain>.001f && !room && !map;
        if(room||previewSite!=null)return;
        UpdateStreetDetails();
        if(review){VehicleLights();LightStreets();}
        int used=0;
        var eye=cam.transform.position;var forward=cam.transform.forward;
        var origin=Key(eye);
        foreach(var pair in facades){
            if((pair.Key-origin).sqrMagnitude>2)continue;
            foreach(var bay in pair.Value){
                var v=bay.center-eye;
                if(v.sqrMagnitude>(lowDetail?78*78:120*120) || Vector3.Dot(v,bay.normal)>1.1f)continue;
                float depth=Vector3.Dot(v,forward)+6;
                if(depth<0||depth*depth*3.4f<v.sqrMagnitude)continue;
                if(used==bayPool.Count){
                    var go=new GameObject("Street facade");
                    bayPool.Add(go.AddComponent<MeshFilter>());
                    go.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
                }
                var filter=bayPool[used++];
                if(!filter.gameObject.activeSelf)filter.gameObject.SetActive(true);
                if(filter.sharedMesh!=bay.mesh)filter.sharedMesh=bay.mesh;
                var t=filter.transform;
                if(t.position!=bay.bottom){
                    t.SetPositionAndRotation(bay.bottom,Quaternion.LookRotation(-bay.normal));
                    t.localScale=bay.scale;
                }
            }
        }
        while(visibleBays>used)bayPool[--visibleBays].gameObject.SetActive(false);
        visibleBays=used;
    }
    static readonly int[] boards={5,1,4,2,6,7};
    static readonly int[] fabrics={0xb7472d,0x246961,0xb47f3c,0x234073,0xa92a39,0xede5c9};
    int lastShop;
    void Shop(Vector3 bottom,Vector3 dir,Vector3 normal,float half,float floor,bool upper){
        var width=dir*half;
        int cell=Pick(6);var actual=MatchShop(bottom,normal);
        if(lastShop==cell)cell=(cell+3)%6;
        if(actual!=null)cell=actual.trade;
        lastShop=cell;
        float top=floor*.744f;
        var basePoint=bottom+normal*.07f;
        bool closed=Pick(8)==0 && actual==null;
        var district=Neighbourhood(bottom);
        if(closed){
            var shutter=C(district==Character.TempleStreet?0x296da3:paintwork[Pick(paintwork.Length)],29);
            Box(bottom,width,normal*.064f,top,shutter);
            if(district==Character.TempleStreet){
                for(int i=-4;i<=4;i++)Box(bottom+normal*.083f+width*(i*.21f),dir*.023f,normal*.031f,top,metal);
                Box(bottom+normal*.126f+U*.95f,dir*.24f,normal*.046f,.082f,iron);
            }
        }
        else{
            Quad(bottom-width+.01f*normal,bottom-width+U*top+.01f*normal,bottom+width+U*top+.01f*normal,bottom+width+.01f*normal,C(0x352e27));
            Detail(bottom,normal,half*2,top,cell+6*Pick(2),true);
            localDoors.Add(new Entry(bottom+normal*.71f,actual?.name??trades[cell],Space.Shop,cell));
        }
        for(int side=-1;side<=1;side+=2){
            Box(bottom+width*side,dir*.076f,normal*.16f,floor,iron);
            Box(bottom+width*side+U*.07f,dir*.125f,normal*.239f,.27f,cement);
        }
        Box(bottom+normal*.23f-U*.095f,width,normal*.34f,.19f,C(0x88837a));
        Box(bottom+U*top,width,normal*.18f,floor-top,iron);
        if(actual==null)Sign(bottom+normal*.259f+U*((top+floor)*.5f+.025f),dir*Min(half,2.3f),boards[cell],(floor-top)*.43f);
        else{
            var board=Board(sector,bottom+normal*.28f+U*((top+floor)*.5f),Quaternion.LookRotation(-normal).eulerAngles.y,half*1.87f,(floor-top)*.86f,new Color(1,.84f,.54f));
            board.text=actual.name.ToUpperInvariant();
        }
        if(upper && half>2.24f && cell%3==1){
            var post=bottom+dir*(half-.27f)+normal*.335f+U*(floor+1.21f);
            Box(post-U*1.22f,dir*.083f,normal*.29f,2.44f,iron);
            for(int side=-1;side<=1;side+=2){
                var center=post+dir*(side*.09f);
                var margin=normal*(side*.28f);var up=U*1.16f;
                int j=pos.Count;
                byte row=(byte)boards[cell];
                Quad(center+up-margin,center+up+margin,center-up+margin,center-up-margin,C(0,22));
                colors[j]=new(0,255,row,22);colors[j+1]=new(0,0,row,22);
                colors[j+2]=new(255,0,row,22);colors[j+3]=new(255,255,row,22);
            }
        }
        if(half>2.4f){
            Box(bottom+U*.11f+width*.89f,dir*.19f,normal*.14f,top*.9f,metal);
        }
        Color32 awning=C(fabrics[Pick(fabrics.Length)]);
        int cover=Pick(5);
        if(cover==0)return;
        Vector3 start=basePoint+U*top-.05f*U,edge=start+normal*(.41f+.105f*cover)-U*(cover==4?.07f:.23f);
        Quad(start-width,start+width,edge+width,edge-width,awning);
        Quad(edge-width,edge+width,edge+width-U*.13f,edge-width-U*.13f,awning);
        if(cover==2){
            for(int k=-5;k<=5;k++){
                var off=width*(k*.18f)+U*.009f;
                Strip(start+off,edge+off,width*.04f,C(0xffe7bf));
            }
        }
        for(int sign=-1;sign<=1;sign+=2)
            Box(start+width*.96f*sign-U*.27f+normal*.2f,dir*.024f,normal*.29f,.049f,metal);
    }
    void Structure(int kind,float height,int count,int record){
        if(TeachingBlock(record,count,height)||WorkBuilding(record,count,height))return;
        if(campusUse.TryGetValue(record,out var use)){
            for(int j=0;j<count;j++){
                var a0=poly[j];var b0=poly[(j+1)%count];
                if(tenancies.TryGetValue((record,j),out var entrance)){
                    solid=true;Quad(a0-U*.24f,a0+U*height,b0+U*height,b0-U*.24f,cement);solid=false;
                    Storefront(entrance,a0,b0,height);
                }else CampusWall(use,a0,b0,height);
            }
            return;
        }
        var district=Neighbourhood(poly[0]);
        int front=StreetSide(count);
        int rgb=district is Character.TempleStreet or Character.Madras?heritage[Pick(heritage.Length)]:palette[Pick(palette.Length)];
        int style=Pick(11);
        int family=Pick(12);
        float module=4.1f+Pick(7)*.38f;
        bool modern=kind==2||height>22||district==Character.Tech&&height>12&&style%2==0;
        bool retail=district==Character.Bazaar || kind==4&&style!=10 || modern || style<=3 ||
            district is Character.TempleStreet or Character.Madras && style<8;
        Color32 face=modern?C(0x95b6bd,1):kind==3?C(0xa95238,24):C(rgb,21);
        float longest=0;
        Vector3 a=default,b=default;
        int floors=Max(1,RoundToInt(height/3.35f));float level=height/floors;
        for(int j=0;j<count;j++){
            var l=poly[j];var r=poly[(j+1)%count];var h=U*height;
            float len=(l-r).magnitude;
            // Plain render behind actual window assemblies. Use distant shader windows beyond mesh range.
            var cladding=!modern && kind!=3 && len>=4 ? C(rgb,30) : face;
            solid=true;Quad(l-U*.24f,l+h,r+h,r-U*.24f,cladding);solid=false;
            if(len>longest){longest=len;a=l;b=r;}
            if(len<1.5f)continue;
            var dir=(r-l).normalized;var norm=Vector3.Cross(U,dir);
            var mid=(l+r)*.5f;var wing=dir*len*.5f;
            float parapet=modern?.34f:.32f+.115f*(style%6);
            Quad(l+h,l+h+U*parapet,r+h+U*parapet,r+h,C(rgb));
            if(len<4)continue;
            if(tenancies.TryGetValue((record,j),out var tenant)){
                Storefront(tenant,l,r,height);
                continue;
            }
            if(j==front){
                StreetElevation(l,r,height,record%997,district);
                if(!modern&&len>6&&height>3.3f)currentDetail.terraces.Add((l,r,height,record%997));
            }
            Box(mid+h+U*parapet,wing,norm*.16f,.13f,cement);
            int bays=Clamp(RoundToInt(len/module),1,16);
            float width=len/bays;
            bool shops=!nonRetail.Contains(record)&&(j==front&&retail||retailGrid.ContainsKey(Cell(mid))&&retailGrid[Cell(mid)].Exists(business=>(mid-V(business.x,business.z)).sqrMagnitude<145)) && level>=2.87f && width<9;
            if(shops){
                for(int bay=0;bay<bays;bay++){
                    var bottom=l+dir*((bay+.5f)*width);
                    Shop(bottom,dir,norm,width*.5f-.14f,Min(3.6f,level),floors>1);
                }
            }else if(j==front){
                var door=mid+norm*.085f;
                localDoors.Add(new Entry(door+norm*.45f,modern?"Office lobby":"Residence",modern?Space.Office:Space.Home));
                Box(door,dir*.84f,norm*.095f,2.5f,C(district==Character.TempleStreet?0x20598c:paintwork[family%paintwork.Length],29));
                Box(door+U*2.5f,dir*1.14f,norm*.41f,.17f,cement);
            }
            if(!shops && !modern && level>2.64f){
                for(int m=0;m<bays;m++){
                    if(j==front && Abs((m+.5f)*width-len*.5f)<width*.5f+.85f)continue;
                    Detail(l+dir*((m+.5f)*width),norm,width-.18f,level,(family+m)%12,false);
                }
            }
            if(style==0||style==6){
                for(int edge=0;edge<2;edge++){
                    var pipe=(edge==0?l+dir*.56f:r-dir*.56f)+norm*.31f;
                    Box(pipe,dir*.045f,norm*.042f,height,C(0x756d5a));
                    for(int k=0;k<floors;k++)Box(pipe+U*(k*level+.76f),dir*.074f,norm*.059f,.062f,metal);
                }
            }
            if(style==9 || style==7){
                for(int m=0;m<=bays;m++){
                    var p=l+dir*m*width;
                    Box(p,dir*.136f,norm*.29f,height+parapet,C(style==7?0x955334:0xf1dfbc));
                }
            }
            if(len>=7){
                Box(l+dir*.32f,dir*.076f,norm*.12f,height,iron);
                Box(l+dir*.32f,dir*.16f,norm*.19f,.6f,C(0x777568));
            }
            if(modern && len>20){
                for(int k=0;k<=bays;k++)
                    Box(l+dir*(k*width),dir*.21f,norm*.32f,height,cement);
                for(int k=1;k<floors;k++)
                    Box(mid+U*(k*level),wing,norm*.35f,.24f,cement);
            }else if(!modern){
                for(int k=1;k<Min(5,floors);k++){
                    var p=mid+U*(level*k);
                    var deck=style==2||style==5||style==3||style==8||style==10&&k%2==1;
                    if(width<8){
                        for(int m=0;m<bays;m++){
                            var bay=p+dir*((m+.5f)*width-len*.5f);
                            Detail(bay,norm,width-.24f,level,(family+(m%2)*3+(style%2)*k)%12,false);
                        }
                    }
                    Box(p,wing,norm*(deck?.59f:.195f),.16f,cement);
                    if(deck){
                        Box(p+norm*.52f,wing,norm*.05f,.46f,C(rgb));
                        for(int bar=0;bar<2;bar++)
                            Box(p+norm*.52f+U*(.67f+.29f*bar),wing,norm*.042f,.052f,iron);
                        for(int bar=0;bar<=bays;bar++)
                            Box(p+dir*(bar*width-len*.5f)+norm*.52f,dir*.066f,norm*.067f,.99f,iron);
                    }
                    if(width<8&&Pick(4)==1){
                        var ac=p+norm*.26f-wing*.68f+U*.57f;
                        Box(ac,dir*.48f,norm*.19f,.61f,cement);
                        Box(ac+norm*.21f,dir*.35f,norm*.02f,.52f,C(0x474f4d,29));
                    }
                }
            }
        }
        if(longest<5)return;
        Vector3 along=(b-a).normalized,normal=Vector3.Cross(U,along),m0=(a+b)*.5f;
        var tank=m0-normal*1.85f+U*(height+.04f);
        if(Pick(2)==0 && longest>7){
            for(int j=0;j<12;j++){
                Vector3 v=Quaternion.Euler(0,30*j,0)*E*.84f,w=Quaternion.Euler(0,30*(j+1),0)*E*.84f;
                Quad(tank+v,tank+v+U*1.6f,tank+w+U*1.6f,tank+w,C(0x363734,29));
                int k=pos.Count;
                Vertex(tank+v+U*1.6f,iron);Vertex(tank+U*1.6f,iron);Vertex(tank+w+U*1.6f,iron);
                Tri(k,k+1,k+2);
            }
        }
        if(style%2==1 && longest>10){
            var stairwell=tank-normal*2.78f;
            Box(stairwell,along*1.95f,normal*1.42f,2.66f,C(rgb));
            Box(stairwell+U*2.66f,along*2.13f,normal*1.59f,.19f,cement);
        }
    }
    void Strip(Vector3 a,Vector3 b,Vector3 off,Color32 c)=>Quad(a-off,b-off,b+off,a+off,c);
    void Route(int kind,float w,List<Vector3[]> paths){
        float run=0;
        for(int j=1;j<poly.Count;j++){
            Vector3 a=poly[j-1],b=poly[j],d=(b-a).normalized,r=Vector3.Cross(U,d);
            float len=(b-a).magnitude,unpainted=0;
            if(len<.04f)continue;
            if(kind==14){
                a+=U*10;b+=U*10;
                Box((a+b)*.5f-U*1.4f,r*(w*.5f),d*(len*.5f+.31f),1.4f,C(0xb2ada0));
                for(int s=-1;s<=1;s+=2){
                    var side=r*s*1.7f;
                    Box((a+b)*.5f+side,r*.14f,d*(len*.5f+.24f),.6f,cement);
                    Strip(a+r*s*.73f+U*.06f,b+r*s*.73f+U*.06f,r*.09f,metal);
                }

            }else if(kind==15){
                Strip(a-U*.04f,b-U*.04f,r*1.47f,C(0x72685d));
                for(float tie=.37f;tie<len;tie+=.73f){
                    var center=a+d*tie+U*.008f;
                    Strip(center-d*.107f,center+d*.107f,r*1.21f,C(0x928d80));
                }
                for(int s=-1;s<=1;s+=2)Strip(a+r*s*.83f+U*.026f,b+r*s*.83f+U*.026f,r*.076f,metal);
            }else if(kind==16){
                Strip(a-U*.074f,b-U*.074f,r*(w*.5f),C(0x2b5965,3));
            }else{
                if(kind>10 && DeckCentre((a+b)*.5f,d)){run+=len;continue;}
                var level=kind==10?-.039f:0;
                float pad=Min(w*.4f,len*.32f);
                Vector3 startSide=RoadSide(j-1,r),endSide=RoadSide(j,r);
                Vector3 start=a+U*level-(j==1?d*pad:default);
                Vector3 end=b+U*level+(j==poly.Count-1?d*pad:default);
                var left=startSide*(w*.5f);var right=endSide*(w*.5f);
                Quad(start-left,end-right,end+right,start+left,kind==10?C(0xd2c3b0,14):C(0,26));
                if(kind>10){
                    currentDetail.roads.Add(new Span{a=a,b=b,half=w*.5f});
                    byte width=(byte)Clamp(RoundToInt(w*10),0,255);
                    for(int k=0;k<4;k++)colors[pos.Count-4+k]=new((byte)(k<2?0:255),width,0,26);
                    float cutA=Approach(a,d,w,len),cutB=Approach(b,-d,w,len);
                    StreetMargins(kind,w,a,b,d,r,startSide,endSide,len,cutA,cutB);
                    a+=d*cutA;b-=d*cutB;
                    len-=cutA+cutB;
                    run+=cutA;
                    if(len<=.08f){run+=cutB+len;continue;}
                    // Advance the dash phase by the unpainted end as well.
                    unpainted=cutB;
                }
                if(kind>=12 && w>=5.8f){
                    int lanesAcross=Clamp(RoundToInt(w/3.4f),2,6);
                    for(int lane=1;lane<lanesAcross;lane++){
                        // Use the same mitres as the asphalt instead of offsetting
                        // the centreline by an unrelated perpendicular at bends.
                        float shift=w*((float)lane/lanesAcross-.5f);
                        Vector3 PaintAt(float t,float side){
                            var axis=Vector3.Lerp(startSide,endSide,t/len);
                            return a+d*t+axis*(shift+side)+U*.018f;
                        }
                        // Include the carry-over part of a dash across short map segments.
                        for(float k=Floor(run/8)*8-run;k<len;k+=8){
                            float from=Max(k,0),to=Min(len,k+3.4f);
                            if(to>from+.01f)Quad(PaintAt(from,-.071f),PaintAt(to,-.071f),PaintAt(to,.071f),PaintAt(from,.071f),roadPaint);
                        }
                    }
                }
            }
            run+=len+unpainted;
        }
        if(kind>=12 && kind<=13 && run>24 && !DeckCentre((poly[0]+poly[1])*.5f,(poly[1]-poly[0]).normalized)){
            var path=poly.ToArray();
            for(int j=0;j<path.Length;j++){
                Vector3 dir=poly[Min(j+1,path.Length-1)]-poly[Max(j-1,0)];
                path[j]-=Vector3.Cross(U,dir.normalized)*w*.21f;
            }
            paths.Add(path);
        }
    }

    BinaryReader verge;
    readonly Dictionary<Vector2Int,(long start,int count)> vergeIndex=new();
    void OpenVerges(){
        verge=new BinaryReader(File.OpenRead(FileAt("Verges.bin")));
        int tiles=verge.ReadInt32();
        for(int i=0;i<tiles;i++){
            var key=new Vector2Int(verge.ReadInt32(),verge.ReadInt32());
            int count=verge.ReadInt32();
            vergeIndex[key]=(verge.BaseStream.Position,count);
            verge.BaseStream.Position+=count*17L;
        }
    }
    void Verges(Vector2Int key){
        if(!vergeIndex.TryGetValue(key,out var slot))return;
        verge.BaseStream.Position=slot.start;
        for(int i=0;i<slot.count;i++){
            int kind=verge.ReadByte();
            var a=V(verge.ReadSingle(),verge.ReadSingle());
            var b=V(verge.ReadSingle(),verge.ReadSingle());
            if(kind==2){
                var across=Vector3.Cross(U,b);
                solid=true;
                Box(a,across*.82f,b*.86f,8.7f,cement);
                solid=false;
                Box(a+U*7.6f,across*1.53f,b*1.1f,1,cement);
                continue;
            }
            var span=(b-a)*.5f;var mid=(b+a)*.5f;
            if(junctions.TryGetValue(NodeKey(mid),out var junction) && junction.arms>2)continue;
            var right=Vector3.Cross(U,span.normalized);
            Box(mid-U*.055f,right*.43f,span,.19f,C(0xa89c8b,14));
            // Modular kerbstones with recessed joints.
            int count=Max(1,RoundToInt(span.magnitude));
            for(int j=0;j<count;j++){
                var pt=a+span*((2*j+1f)/count);
                var trim=(span-span.normalized*.014f)/count;
                var col=C(((j+i)%7==0)?0x938e82:0xbcb6a9);
                for(int side=-1;side<=1;side+=2)
                    Box(pt+side*right*.35f-U*.05f,right*.087f,trim,.21f,col);
            }
            if(i%5==0){
                Box(mid+U*.134f,right*.24f,span.normalized*.43f,.018f,C(0x30322e));
                for(int j=-4;j<=4;j++)
                    Box(mid+U*.152f+span.normalized*j*.088f,right*.24f,span.normalized*.019f,.009f,iron);
            }
        }
    }
    // Collider topology is independent of decoration. Remap only referenced
    // vertices, preserving triangle order, winding and exact world positions.
    readonly List<Vector3> collisionPoints=new();
    int[] collisionIndex=Array.Empty<int>();
    Mesh CollisionMesh(){
        if(collisionIndex.Length<pos.Count)collisionIndex=new int[NextPowerOfTwo(pos.Count)];
        collisionPoints.Clear();
        for(int i=0;i<walls.Count;i++){
            int sourceIndex=walls[i];
            int mapped=collisionIndex[sourceIndex];
            if(mapped==0){
                collisionPoints.Add(pos[sourceIndex]);
                mapped=collisionIndex[sourceIndex]=collisionPoints.Count;
            }
            walls[i]=mapped-1;
        }
        Array.Clear(collisionIndex,0,pos.Count);
        var mesh=new Mesh{name="Chennai collision",indexFormat=collisionPoints.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
        mesh.SetVertices(collisionPoints);mesh.SetTriangles(walls,0);
        return mesh;
    }

    void LoadTile(Vector2Int key){
        live[key]=null;
        if(!index.TryGetValue(key,out var slot)&&!vergeIndex.ContainsKey(key)&&!deckTiles.ContainsKey(key)&&!districtTiles.ContainsKey(key)&&!roadside.ContainsKey(key))return;
        localLetters=lettering[key]=new();
        sector=new GameObject("Chennai "+key).transform;live[key]=sector.gameObject;
        buildingBays=facades[key]=new();
        localDoors=doorways[key]=new();
        assigned.Clear();surfaced.Clear();lastShop=-1;
        rand=new System.Random(key.x*34591+key.y);
        var paths=lanes[key]=new();
        currentDetail=details[key]=new();
        pos.Clear();colors.Clear();tris.Clear();walls.Clear();
        var f=source;f.BaseStream.Position=slot.start;
        while(f.BaseStream.Position<slot.end){
            int record=(int)f.BaseStream.Position;
            int kind=f.ReadByte();float h=f.ReadSingle();int n=f.ReadUInt16(),size=f.ReadUInt16();
            if((kind<5||kind>=30) && replaced.Contains(record)){
                f.BaseStream.Position+=8*n+2*size;
                continue;
            }
            poly.Clear();
            for(int j=0;j<n;j++)poly.Add(V(f.ReadSingle(),f.ReadSingle()));
            if(kind>=30){
                Vector3 p=poly[0],d=poly[1],r=Vector3.Cross(U,d);
                if(ClearView(p)||ObscuresSign(p))continue;
                if(kind==32){
                    currentDetail.lamps.Add(p+U*7.4f-r*1.83f);
                    solid=true;Box(p,r*.09f,d*.09f,7.7f,metal);solid=false;
                    Box(p+U*7.5f-r*.93f,r*1.02f,d*.09f,.12f,metal);
                    Box(p+U*7.39f-r*1.83f,r*.49f,d*.22f,.13f,C(0xffebb2,4));
                }else{
                    if(kind==31&&sector.childCount<4)Model("Palm",p,Pick(360),sector);
                    else Tree(p,h);
                    solid=true;Box(p,r*.12f,d*.12f,2.35f,C(0x604431));solid=false;
                    Box(p-U*.14f,r*.66f,d*.93f,.21f,cement);
                    Box(p+U*.07f,r*.57f,d*.85f,.03f,C(0,12));
                }
                continue;
            }
            if(kind>=10){Route(kind,h,paths);continue;}
            int exterior=n;
            if(kind<5){
                int sample=Array.BinarySearch(heightRecords,record);
                if(sample>=0)h=roofHeights[sample]*.1f;
                exterior=f.ReadUInt16();size--;
                if(retailSites.TryGetValue(record,out var site)){
                    h=site.height;
                    RetailBuilding(site,exterior);
                }else Structure(kind,h,exterior,record);
            }
            // Only courtyard roofs have inner boundary edges.
            var inner=exterior<n ? new HashSet<(int,int)>() : null;
            void Edge(int a,int b){
                if(a>=exterior && b>=exterior && !inner.Remove((b,a)))inner.Add((a,b));
            }
            float y=kind<5?h:kind==5||kind==8?-.084f:kind==6?-.116f:-.137f;
            Color32 col=kind<5?C(0xb3a99a):kind==6?C(0xe7cb98,23):kind==7?C(0,12):kind==5?C(0x295560,3):C(0x19657c,3);
            int offset=pos.Count;
            foreach(var p in poly)Vertex(p+y*U,col);
            for(int j=0;j<size;j+=3){
                int a=f.ReadUInt16(),b=f.ReadUInt16(),c=f.ReadUInt16();
                Tri(offset+a,offset+c,offset+b);
                if(inner!=null){Edge(a,b);Edge(b,c);Edge(c,a);}
            }
            if(inner!=null){
                solid=true;
                foreach(var (a,b) in inner)
                    Quad(poly[a],poly[a]+U*h,poly[b]+U*h,poly[b],C(0xcebda7,21));
                solid=false;
            }

        }
        DrawGrounds(key);
        DrawColleges(key);
        DrawDecks(key);
        Verges(key);
        DrawDistrict(key);DrawRoadSigns(key);DrawStops(key);
        var mesh=new Mesh{name="Chennai streets",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        // Attach collision before the MeshFilter so Unity never tries to cook the render mesh.
        if(walls.Count>0)sector.gameObject.AddComponent<MeshCollider>().sharedMesh=CollisionMesh();
        sector.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        sector.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cityMaterial;
        mesh.UploadMeshData(true);
    }
    void OpenWorld(){
        ReadJunctions();
        OpenVerges();
        source=new BinaryReader(File.OpenRead(FileAt("World.bin")));
        ReadHeights();
        var r=source;
        west=r.ReadSingle();south=r.ReadSingle();east=r.ReadSingle();north=r.ReadSingle();
        int count=r.ReadInt32();
        for(int i=0;i<count;i++){
            var key=new Vector2Int(r.ReadInt32(),r.ReadInt32());int size=r.ReadInt32();
            long start=r.BaseStream.Position;index.Add(key,(start,start+size));r.BaseStream.Position+=size;
        }
        count=r.ReadInt32();
        for(int i=0;i<count;i++){
            var path=new Vector3[r.ReadInt32()];
            for(int j=0;j<path.Length;j++)path[j]=V(r.ReadSingle(),r.ReadSingle(),10.11f);
            trainPaths.Add(path);
        }
    }
    static Vector2Int Key(Vector3 p)=>new(FloorToInt(p.x/Step),FloorToInt(p.z/Step));
    void Stream(Vector3 p,bool immediate){
        var center=Key(p);
        expired.Clear();
        foreach(var key in live.Keys)if((key-center).sqrMagnitude>20)expired.Add(key);
        foreach(var key in expired){
            if(live[key] is GameObject go){
                Destroy(go.GetComponent<MeshFilter>().sharedMesh);
                if(go.TryGetComponent<MeshCollider>(out var wall))Destroy(wall.sharedMesh);
                go.SetActive(false);Destroy(go);
            }
            if(details.Remove(key,out var detail) && detail.mesh)Destroy(detail.mesh);
            live.Remove(key);lanes.Remove(key);facades.Remove(key);doorways.Remove(key);lettering.Remove(key);
        }
        // A dense tile can occupy a frame by itself. During movement fill the
        // outer ring one tile at a time, keeping teleports synchronous.
        int budget=1;
        for(int radius=0;radius<=4;radius++)
            for(int i=-radius;i<=radius;i++)for(int j=-radius;j<=radius;j++){
                if(Max(Abs(i),Abs(j))!=radius || i*i+j*j>18)continue;
                var key=center+new Vector2Int(i,j);
                if(live.ContainsKey(key))continue;
                LoadTile(key);
                if(!immediate && --budget==0)return;
            }
    }
}
