using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    enum Campus : byte { None,School,College,Hospital,Depot,Offices }
    readonly Dictionary<int,Campus> campusUse=new();
    readonly Dictionary<Vector2Int,List<(Vector3 point,float value,bool tree)>> grounds=new();

    void ReadGrounds(){
        using var file=new BinaryReader(File.OpenRead(FileAt("Grounds.bin")));
        int count=file.ReadInt32();
        for(int i=0;i<count;i++)replaced.Add(file.ReadInt32());
        count=file.ReadInt32();
        for(int i=0;i<count;i++)campusUse.Add(file.ReadInt32(),(Campus)file.ReadByte());
        for(int type=0;type<2;type++){
            count=file.ReadInt32();
            for(int i=0;i<count;i++){
                var p=V(file.ReadSingle(),file.ReadSingle());
                var key=Key(p);
                if(!grounds.TryGetValue(key,out var list))grounds[key]=list=new();
                list.Add((p,file.ReadSingle(),type==1));
            }
        }
    }
    void DrawGrounds(Vector2Int key){
        if(!grounds.TryGetValue(key,out var features))return;
        foreach(var (p,value,tree) in features){
            if(!tree){Platform(p,value);continue;}
            if(ClearView(p)||ObscuresSign(p))continue;
            if(value>10.3f)Model("Palm",p,Repeat(p.x*32,360),sector);
            else Tree(p,value);
            solid=true;
            Box(p,E*.13f,N*.13f,2.3f,C(0x604431));
            solid=false;
            // Flush planting beds leave the nearby pavement unobstructed.
            Box(p-U*.155f,E*1.41f,N*1.41f,.12f,C(0,12));
        }
    }

    // Bays follow the long axis of a mapped surface platform.
    void Platform(Vector3 p,float angle){
        var along=Quaternion.Euler(0,angle,0)*E;
        var across=Vector3.Cross(along,U);
        var fascia=C(0x3d76a2);
        solid=true;
        Box(p,along*5,across*1.53f,.72f,cement);
        Box(p,along*.117f,across*.12f,4.77f,iron);
        solid=false;
        for(int side=-1;side<=1;side+=2){
            var outer=across*side;
            Box(p+outer*1.34f+U*.72f,along*5,outer*.087f,.032f,C(0xe7ae38));
            Box(p+outer*1.56f+U*4.16f,along*5,outer*.06f,.29f,fascia);
            var ridge=p+U*4.92f;
            var rim=p+outer*1.58f+U*4.41f;
            Quad(ridge-along*5,ridge+along*5,rim+along*5,rim-along*5,metal);
            Box(p+outer*.76f+U*4.12f,along*.088f,outer*.8f,.14f,iron);
        }
        for(float x=-3.7f;x<4;x+=7.4f){
            var seat=p+along*x+U*.72f;
            Box(seat+U*.39f,along*.97f,across*.38f,.083f,C(0x954b39));
            for(int s=-1;s<=1;s+=2)Box(seat+along*s*.65f,along*.07f,across*.34f,.4f,iron);
        }
    }

    // Keep the surveyed wall and roof outlines. No random retail modules
    // on these schools, teaching blocks, hospital wards or depot sheds.
    void CampusWall(Campus use,Vector3 a,Vector3 b,float height){
        var along=(b-a).normalized;
        var outside=Vector3.Cross(U,along);
        var middle=(a+b)*.5f;
        float width=(b-a).magnitude;
        var span=along*(width*.5f);
        int paint=use switch {
            Campus.School=>0xf1d8a3, Campus.College=>0xe4c3a4, Campus.Depot=>0xd2c9aa,
            Campus.Hospital=>0xeee8dc, _=>0xe2e5e2
        };
        var trim=use switch {
            Campus.School=>C(0x8c3d2e), Campus.College=>C(0x9d624c), Campus.Hospital=>C(0x408a87),
            Campus.Depot=>C(0x91363b), _=>metal
        };
        solid=true;
        Quad(a-U*.21f,a+U*height,b+U*height,b-U*.21f,C(paint));
        solid=false;
        if(width<1.2f)return;
        Box(middle+U*height,span,outside*.21f,.39f,trim);
        int levels=use==Campus.Depot?1:Max(1,RoundToInt(height/3.54f));
        int bays=Clamp(RoundToInt(width/(use==Campus.Depot?5.5f:3.67f)),1,32);
        float bay=width/bays,level=height/levels;
        for(int j=0;j<levels;j++){
            var floor=middle+U*(level*j);
            Box(floor+U*(level-.45f),span,outside*.39f,.135f,trim);
            for(int m=0;m<bays && bay>1.8f;m++){
                var p=floor+along*((m+.5f)*bay-width*.5f);
                bool door=j==0 && (use==Campus.Depot||m==bays/2);
                float bottom=door?0:level*.27f;
                var center=p+outside*.065f+U*bottom;
                float h=level*.79f-bottom;
                float half=bay*(use==Campus.Offices?.48f:.35f);
                Box(center,along*half,outside*.08f,h,door&&use==Campus.Depot?C(0x687875,29):pane);
                if(!door || use!=Campus.Depot){
                    Box(center+outside*.17f,along*.038f,outside*.04f,h,metal);
                    Box(center+outside*.17f+U*h*.74f,along*half,outside*.04f,.061f,metal);
                }
                if(door)Box(center+U*h,along*half,outside*.53f,.16f,trim);
                if(use is Campus.College or Campus.School)
                    Box(p-along*bay*.46f+outside*.26f,along*.11f,outside*.14f,level,cement);
            }
        }
    }
}
