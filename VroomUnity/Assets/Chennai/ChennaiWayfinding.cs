using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] sealed class SignRow { public string name; public int metres,turn; }
    [Serializable] sealed class RoadBoard {
        public float x,z,yaw,half;
        public SignRow[] rows;
        [NonSerialized] public GameObject face;
        public Vector3 Point=>V(x,z);
        public float Height=>rows.Length==2?2.48f:1.36f;
        public Vector3 Center=>Point+U*(5.16f+Height*.5f)-Forward(yaw+90)*Max(0,half-3.65f);
    }
    [Serializable] sealed class SignFile { public RoadBoard[] boards; }
    readonly Dictionary<Vector2Int,List<RoadBoard>> signTiles=new();
    readonly Dictionary<Vector2Int,List<RoadBoard>> signApproaches=new();
    readonly List<Place> localities=new();
    Place locality;
    float enteredAt;
    void ReadRoadSigns(){
        foreach(var place in spots)if(place.group=="Neighbourhood")localities.Add(place);
        var data=JsonUtility.FromJson<SignFile>(File.ReadAllText(FileAt("RoadSigns.json")));
        foreach(var board in data.boards){
            if(ClearView(board.Point)||deckGrid.ContainsKey(Cell(board.Point)))continue;
            var key=Key(board.Point);
            if(!signTiles.TryGetValue(key,out var list))signTiles[key]=list=new();
            list.Add(board);
            var mid=Cell(board.Center-Forward(board.yaw)*9);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var cell=mid+new Vector2Int(i,j);
                if(!signApproaches.TryGetValue(cell,out var approach))signApproaches[cell]=approach=new();
                approach.Add(board);
            }
        }
    }
    bool ObscuresSign(Vector3 point){
        if(!signApproaches.TryGetValue(Cell(point),out var boards))return false;
        foreach(var b in boards){
            var local=Quaternion.Euler(0,-b.yaw,0)*(point-b.Center);
            if(local.z>-22 && local.z<3 && Abs(local.x)<7.5f)return true;
        }
        return false;
    }
    void NearbySigns(){
        // Faces belong to their streaming tile and expire with it.
        foreach(var pair in live){
            if(!pair.Value||!signTiles.TryGetValue(pair.Key,out var boards))continue;
            foreach(var b in boards){
                bool near=(player-b.Point).sqrMagnitude<180*180;
                if(near && !b.face)b.face=SignFace(b,pair.Value.transform);
                else if(b.face && b.face.activeSelf!=near)b.face.SetActive(near);
            }
        }
    }
    void LocatePlayer(){
        var p=Flat(player);
        Place nearest=null;
        float best=float.PositiveInfinity;
        foreach(var area in localities){
            float d=(area.Pin-p).sqrMagnitude;
            if(d<best){best=d;nearest=area;}
        }
        // Wait until the new centre is clearly closer to avoid flicker along a boundary.
        if(locality!=null && Vector3.Distance(locality.Pin,p)<=Sqrt(best)+36)return;
        locality=nearest;
        enteredAt=Time.time;
    }
    void LocationHUD(float y){
        bool arriving=Time.time-enteredAt<4;
        float height=street.Length>0?109:82;
        Panel(new Rect(26,y,340,height),dark);
        Panel(new Rect(26,y,4,height),mint);
        string compass=headings[RoundToInt(Repeat(yaw,360)/45)%8];
        Text(44,y+9,300,14,arriving?"NOW IN":"CHENNAI    /    "+compass,mint);
        var name=locality.name;
        Text(44,y+31,310,Min(29,Max(14,555/name.Length)),name,paper,true);
        if(street.Length>0)Text(44,y+72,310,Min(16,Max(12,570/street.Length)),street,paper);
        if(arriving)Panel(new Rect(30,y+height-3,336*Clamp01(1-(Time.time-enteredAt)/4),3),mint);
    }
    static readonly string[] headings={"N","NE","E","SE","S","SW","W","NW"};

    // Supports and backing plates are batched into the street tile. The canvas faces
    // approaching traffic, with a physical back to hide reversed text from behind.
    void DrawRoadSigns(Vector2Int key){
        if(!signTiles.TryGetValue(key,out var signsHere))return;
        foreach(var b in signsHere){
            var f=Forward(b.yaw);var r=Vector3.Cross(U,f);
            var post=b.Point-r*(b.half+.84f);
            var center=b.Center;
            Box(post,r*.23f,f*.23f,.42f,cement);
            Box(post,r*.126f,f*.126f,center.y+.47f,metal);
            for(int i=0;i<4;i++)Box(post+U*(.48f+i*.26f),r*.133f,f*.133f,.25f,i%2==0?iron:C(0xffba32));
            var end=center+r*2.92f;
            var start=post+U*center.y;
            for(int i=-1;i<=1;i+=2)
                Box((start+end)*.5f+U*(i*.34f-.068f),(end-start)*.5f,f*.092f,.136f,metal);
            Box(center-f*.2f-U*(b.Height*.5f),r*3.55f,f*.075f,b.Height,C(0x516067));
            var front=center-f*.28f;
            var h=U*b.Height*.5f;
            Quad(front-r*3.55f-h,front-r*3.55f+h,front+r*3.55f+h,front+r*3.55f-h,C(0x08543e));
        }
    }
    GameObject SignFace(RoadBoard board,Transform parent){
        var go=new GameObject("Road directions",typeof(RectTransform),typeof(Canvas));
        var root=go.GetComponent<RectTransform>();root.SetParent(parent,false);
        root.SetPositionAndRotation(board.Center-Forward(board.yaw)*.305f,Quaternion.Euler(0,board.yaw,0));
        root.sizeDelta=new Vector2(710,board.Height*100);
        root.localScale=Vector3.one*.01f;
        go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        RectTransform Part(string name,float x,float y,float w,float h){
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(root,false);rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(w,h);
            return rect;
        }
        void Bar(float x,float y,float w,float h,Color color,float angle=0){
            var rect=Part("Enamel",x,y,w,h);
            rect.localRotation=Quaternion.Euler(0,0,angle);
            var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;
        }
        void Words(string value,float x,float y,float w,int size,TextAnchor align){
            var text=Part("Legend",x,y,w,100).gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font=label;text.fontSize=size;text.alignment=align;text.raycastTarget=false;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=26;text.resizeTextMaxSize=size;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.text=value.Replace(' ','\u00a0');
        }
        var green=new Color(.015f,.31f,.235f);
        float height=root.sizeDelta.y;
        Bar(0,0,710,height,green);
        Bar(0,0,700,height-10,Color.white);
        Bar(0,0,692,height-18,green);
        if(board.rows.Length==2)Bar(0,0,666,2,Color.white);
        for(int i=0;i<board.rows.Length;i++){
            var row=board.rows[i];float y=board.rows.Length==1?0:56-112*i;
            float angle=-90*row.turn;
            void Arrow(float x,float h,float length,float rotation){
                var offset=Quaternion.Euler(0,0,angle)*new Vector3(x,h);
                Bar(-295+offset.x,y+offset.y,10,length,Color.white,angle+rotation);
            }
            Arrow(0,-2,66,0);Arrow(-12,18,37,-45);Arrow(12,18,37,45);
            Words(row.name,-44,y,406,59,TextAnchor.MiddleLeft);
            Words((row.metres/1000f).ToString("0.0")+" km",250,y,163,43,TextAnchor.MiddleRight);
        }
        return go;
    }
}
