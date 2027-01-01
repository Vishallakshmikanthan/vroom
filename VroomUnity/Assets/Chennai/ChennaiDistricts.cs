using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    BinaryReader districts;
    readonly Dictionary<Vector2Int,long> districtTiles=new();
    void OpenDistricts(){
        districts=new BinaryReader(File.OpenRead(FileAt("Districts.bin")));
        var f=districts;
        if(f.ReadUInt32()!=0x31305344 || f.ReadUInt32()!=source.BaseStream.Length)
            throw new InvalidDataException("Rebuild Districts.bin for this World.bin");
        int count=f.ReadInt32();
        for(int i=0;i<count;i++)replaced.Add(f.ReadInt32());
        count=f.ReadInt32();
        for(int i=0;i<count;i++){
            var key=new Vector2Int(f.ReadInt32(),f.ReadInt32());
            int size=f.ReadInt32();
            districtTiles.Add(key,f.BaseStream.Position);
            f.BaseStream.Position+=size;
        }
    }

    // Lightweight walls keep dense residential tiles within the streaming budget.
    // Do not invent shop identities for satellite detections.
    void DrawDistrict(Vector2Int key){
        if(!districtTiles.TryGetValue(key,out long start))return;
        var f=districts;
        f.BaseStream.Position=start;
        int blocks=f.ReadUInt16(),trees=f.ReadUInt16();
        for(int n=0;n<blocks;n++){
            int record=-(int)f.BaseStream.Position;
            float height=f.ReadUInt16()*.1f;
            int count=f.ReadByte(),indices=f.ReadByte();
            poly.Clear();
            for(int i=0;i<count;i++)poly.Add(V(f.ReadSingle(),f.ReadSingle()));
            if(retailSites.TryGetValue(record,out var site))height=site.height;
            var top=U*height;
            int seed=LotSeed(poly[0]);
            var finish=StreetFinish(Neighbourhood(poly[0]),seed);
            int colour=finish.wall;
            var face=C(colour,21);
            var trim=C(finish.accent);
            var roof=C(Pick(3)==0?0xb8ad9b:0xcac1ad);
            int offset=pos.Count;
            foreach(var v in poly)Vertex(v+top,roof);
            for(int i=0;i<indices;i+=3){
                int a=f.ReadByte(),b=f.ReadByte(),c=f.ReadByte();
                Tri(offset+a,offset+c,offset+b);
            }
            if(site!=null){RetailBuilding(site,count);continue;}
            if(TeachingBlock(record,count,height)||WorkBuilding(record,count,height))continue;
            float longest=0;
            int front=0;
            for(int j=0;j<count;j++){
                var a=poly[j];var b=poly[(j+1)%count];
                if(DealerWall(record,j,a,b,height))continue;
                solid=true;
                Quad(a-U*.24f,a+top,b+top,b-U*.24f,face);
                solid=false;
                Quad(a+top,a+top+U*.44f,b+top+U*.44f,b+top,trim);
                if(tenancies.TryGetValue((record,j),out var tenant))Storefront(tenant,a,b,height);
                float len=(b-a).sqrMagnitude;
                if(len>longest){longest=len;front=j;}
            }
            if(longest<25)continue;
            int facing=StreetSide(count);
            if(facing>=0)front=facing;
            if(tenancies.ContainsKey((record,front)))continue;
            var l=poly[front];var r=poly[(front+1)%count];
            var mid=(l+r)*.5f;
            var along=(r-l).normalized;
            var outward=Vector3.Cross(U,along);
            var area=Neighbourhood(mid);
            if(facing>=0&&height>3.3f&&seed%5==0)
                currentDetail.terraces.Add((l,r,height,LotSeed(mid)%997));
            if(area!=Character.Local||seed%4==0)StreetElevation(l,r,height,seed,area);
            else if(facing>=0&&height<6)Verandah(l,r,height,seed);
            if(height>=6&&longest>=36&&seed%3!=0)
                currentDetail.balconies.Add((l,r,height,seed));
            if(!nonRetail.Contains(record)&&area==Character.Bazaar && height>=3 && (r-l).magnitude<24){
                int bays=Max(1,RoundToInt((r-l).magnitude/5));
                float bay=(r-l).magnitude/bays;
                for(int j=0;j<bays;j++)Shop(l+along*(j+.5f)*bay,along,outward,bay*.48f,Min(height,3.37f));
            }else{
                localDoors.Add(new Entry(mid+outward*.59f,"Residence",Space.Home));
                Box(mid+outward*.07f,along*.72f,outward*.09f,2.35f,C(finish.trim,29));
                Box(mid+U*2.35f,along*1.05f,outward*.39f,.15f,trim);
                if((r-l).sqrMagnitude>68)for(int side=-1;side<=1;side+=2)
                    Detail(mid+along*2.48f*side,outward,2.97f,3.13f,(seed%12+side+12)%12,false);
            }
            if(height>6 && longest>60){
                var width=(r-l)*.46f;
                for(int k=1;k<Min(6,RoundToInt(height/3.35f));k++){
                    var p=mid+U*(k*3.35f);
                    Quad(p-width,p-width+outward*.35f,p+width+outward*.35f,p+width,cement);
                }
            }
        }
        for(int i=0;i<trees;i++){
            var p=V(f.ReadSingle(),f.ReadSingle());
            if(ClearView(p)||ObscuresSign(p))continue;
            float treeHeight=8.4f+Pick(84)*.1f;
            if(BlockedWalk(p,p,.62f))continue;
            Tree(p,treeHeight);
            TrunkCollider(p,treeHeight);
        }
    }
}
