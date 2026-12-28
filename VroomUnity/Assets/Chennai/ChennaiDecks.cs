using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] public class Mark {public float m; public string area;}
    [Serializable] public class BusRoute { public string number,origin,destination; public Mark[] marks,calls; }
    [Serializable] public class StorePoint { public float x,z; public string id,name; public int trade; }
    [Serializable] public class Services {public BusRoute[] routes; public Place[] extra;public StorePoint[] shops;}
    Services services;
    struct Span {public Vector3 a,b;public float half;public bool column;}
    readonly Dictionary<Vector2Int,List<Span>> deckGrid=new(),deckTiles=new();
    readonly Dictionary<Vector2Int,List<StorePoint>> retailGrid=new();
    readonly HashSet<string> assigned=new();
    static Vector2Int Cell(Vector3 p)=>new(FloorToInt(p.x/32),FloorToInt(p.z/32));
    static Vector3 Flat(Vector3 p){p.y=0;return p;}
    void ReadServices(){
        services=JsonUtility.FromJson<Services>(File.ReadAllText(FileAt("Services.json")));
        var list=new List<Place>(spots);list.AddRange(services.extra);
        spots=list.ToArray();
        foreach(var shop in services.shops){
            var c=Cell(V(shop.x,shop.z));
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                var cell=c+new Vector2Int(x,z);
                if(!retailGrid.TryGetValue(cell,out var ls))retailGrid[cell]=ls=new();
                ls.Add(shop);
            }
        }
        using var file=new BinaryReader(File.OpenRead(FileAt("Decks.bin")));
        Vector3 Read()=>V(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
        int count=file.ReadInt32();
        for(int i=0;i<count;i++){
            var s=new Span{a=Read(),b=Read(),half=file.ReadSingle()*.5f,column=file.ReadByte()!=0};
            var mid=(s.a+s.b)*.5f;
            var k=Key(mid);
            if(!deckTiles.TryGetValue(k,out var ls))deckTiles[k]=ls=new();
            ls.Add(s);
            var a=Cell(Vector3.Min(s.a,s.b)-Vector3.one*(s.half+1));
            var b=Cell(Vector3.Max(s.a,s.b)+Vector3.one*(s.half+1));
            for(int x=a.x;x<=b.x;x++)for(int z=a.y;z<=b.y;z++){
                var c=new Vector2Int(x,z);
                if(!deckGrid.TryGetValue(c,out var ss))deckGrid[c]=ss=new();
                ss.Add(s);
            }
        }
    }
    StorePoint MatchShop(Vector3 p,Vector3 normal){
        if(!retailGrid.TryGetValue(Cell(p),out var stores))return null;
        StorePoint best=null;float min=13*13;
        foreach(var shop in stores){
            var d=V(shop.x,shop.z)-p;
            float score=d.sqrMagnitude+2*Max(0,Vector3.Dot(d,normal));
            if(score>=min||assigned.Contains(shop.id)||namedShops.Contains(shop.id))continue;
            min=score;best=shop;
        }
        if(best!=null)assigned.Add(best.id);
        return best;
    }
    // Only board at a ramp or spawn on a matching span. A crossing below
    // an elevated alignment must stay at its previous height.
    float DeckHeight(Vector3 p,Vector3 travel,bool spawn=false,bool actor=false){
        if(!deckGrid.TryGetValue(Cell(p),out var spans))return 0;
        float best=1e6f,y=0;
        Vector3 heading=Flat(travel).normalized;
        foreach(var s in spans){
            var dir=Flat(s.b-s.a);
            float t=Clamp01(Vector3.Dot(Flat(p-s.a),dir)/Max(.00001f,dir.sqrMagnitude));
            Vector3 v=Vector3.Lerp(s.a,s.b,t);
            float rise=Abs(v.y-p.y),distance=Flat(v-p).sqrMagnitude;
            float alignment=Abs(Vector3.Dot(heading,dir.normalized));
            if(distance>Pow(s.half+(actor?.08f:.28f),2))continue;
            if(!spawn && rise>.83f)continue;
            if((spawn||p.y<.18f)&&alignment<.76f)continue;
            float score=distance+4*(1-alignment)+(spawn?0:rise*rise);
            if(score<best){best=score;y=v.y;}
        }
        return y;
    }
    bool DeckCentre(Vector3 p,Vector3 heading){
        if(!deckGrid.TryGetValue(Cell(p),out var list))return false;
        foreach(var s in list){
            var dir=Flat(s.b-s.a);
            if(Abs(Vector3.Dot(dir.normalized,heading))<.996f)continue;
            var t=Clamp01(Vector3.Dot(p-s.a,dir)/Max(.00001f,dir.sqrMagnitude));
            if(Flat(p-s.a-dir*t).sqrMagnitude<.008f)return true;
        }
        return false;
    }
    void DrawDecks(Vector2Int key){
        if(!deckTiles.TryGetValue(key,out var list))return;
        foreach(var s in list){
            var f=(s.b-s.a).normalized;var r=Vector3.Cross(U,f).normalized;
            var a=s.a-f*.13f+U*.042f;var b=s.b+f*.13f+U*.042f;
            currentDetail.roads.Add(s);
            var half=s.half;var side=r*half;
            Strip(a,b,side,C(0,26));
            for(int j=0;j<4;j++)colors[pos.Count-4+j]=new((byte)(j<2?0:255),(byte)RoundToInt(20*half),0,26);
            var offset=U*1.01f;
            Strip(a-offset,b-offset,side,C(0x766f65));
            for(int j=-1;j<=1;j+=2){
                var e=side*j;
                Quad(a+e-offset,b+e-offset,b+e,a+e,C(0xbab2a3));
                var trim=e*.93f+U*.02f;
                Strip(a+trim,b+trim,r*.064f,C(0xe3d7ab,0));
                if(half<1.8f)continue;
                // Short gaps at merges allow vehicles to change branches.
                var high=U*.76f;
                Quad(a+e,b+e,b+e+high,a+e+high,cement);
                Strip(a+e+high,b+e+high,r*.13f,iron);
                float len=Vector3.Distance(a,b);
                for(float at=0;at<len;at+=2){
                    var u=a+e+f*at+U*.09f;var v=a+e+f*Min(at+1,len)+U*.09f;
                    for(int face=-1;face<=1;face+=2){
                        var q=r*.033f*face;
                        Quad(u+q,v+q,v+q+U*.41f,u+q+U*.41f,C(0x282c2f));
                    }
                }
            }
            if(half>3)Strip(a+U*.021f,Vector3.Lerp(a,b,.49f)+U*.021f,r*.069f,C(0xf5eee4,0));
            if(s.column){
                Vector3 p=Flat(s.a);var d=Flat(f).normalized;
                solid=true;Box(p,r*.77f,d*.75f,s.a.y-1,cement);solid=false;
                Box(p+U*(s.a.y-1.71f),r*half*.82f,d, .79f,C(0x928d84));
                Box(p,r*.92f,d*.9f,.45f,iron);
            }
        }
    }
}
