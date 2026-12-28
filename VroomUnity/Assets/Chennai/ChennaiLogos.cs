using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] sealed class LogoIndex { public MarkImage[] marks; }
    [Serializable] sealed class MarkImage {
        public string key;
        public int x,y,w,h,back;
        public Rect UV=>new Rect(x/2048f,y/2048f,w/2048f,h/2048f);
        public float Ratio=>(float)w/h;
    }
    Texture2D logoSheet;
    readonly Dictionary<string,MarkImage> marks=new();
    void ReadLogos(){
        logoSheet=new Texture2D(2,2,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        if(!logoSheet.LoadImage(File.ReadAllBytes(FileAt("Logos.png")),true)||logoSheet.width!=2048||logoSheet.height!=2048)
            throw new InvalidDataException("Invalid Chennai logo atlas");
        var data=JsonUtility.FromJson<LogoIndex>(File.ReadAllText(FileAt("Logos.json")));
        foreach(var mark in data.marks)marks.Add(mark.key,mark);
        foreach(var pair in stations)spots[pair.Key].logo=pair.Value.mode==0?"ir":"metro";
        foreach(var id in terminals.Keys)spots[id].logo="aai";
        foreach(var p in spots){
            p.logo=p.model switch {
                "Central" or "Royapuram" or "Egmore" or "RailHQ"=>"ir",
                "Guindy"=>"anna","Tidel"=>"tidel","Ripon"=>"gcm","Books"=>"vrhigginbothams",
                "PostOffice"=>"ip",_=>p.logo
            };
            if(!string.IsNullOrEmpty(p.logo)&&!marks.ContainsKey(p.logo))
                Debug.LogError("Missing Chennai artwork "+p.logo);
        }
    }
    // Image and text share the board's local coordinates. Keep the artwork's aspect ratio.
    void AddLogo(UnityEngine.UI.Text text,string key,bool keepName=false){
        if(string.IsNullOrEmpty(key)||!marks.TryGetValue(key,out var mark))return;
        var panel=(RectTransform)text.transform.parent;
        var size=panel.sizeDelta;
        bool alongside=keepName || mark.Ratio<2.45f&&size.x>size.y*4;
        float width=alongside?Min(size.x*.33f,size.y*(mark.Ratio+.3f)):size.x;
        var plate=new GameObject("Sign "+key,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        var rt=plate.rectTransform;rt.SetParent(panel,false);
        rt.sizeDelta=new Vector2(width,size.y);
        rt.anchoredPosition=new Vector2((width-size.x)*.5f,0);
        plate.color=Enamel(mark.back);plate.raycastTarget=false;
        var ink=new GameObject("Logo",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        ink.rectTransform.SetParent(rt,false);
        float height=Min(width/mark.Ratio,size.y)*.91f;
        ink.rectTransform.sizeDelta=new Vector2(height*mark.Ratio,height);
        ink.texture=logoSheet;ink.uvRect=mark.UV;ink.raycastTarget=false;
        if(alongside)text.rectTransform.offsetMin+=Vector2.right*width;
        else text.enabled=false;
    }
    void LogoCard(Place p,Rect rect){
        if(string.IsNullOrEmpty(p.logo)||!marks.TryGetValue(p.logo,out var mark))return;
        Panel(rect,Enamel(mark.back));
        float h=Min(rect.width/mark.Ratio,rect.height)*.87f;
        var size=new Vector2(h*mark.Ratio,h);
        GUI.DrawTextureWithTexCoords(new Rect(rect.center-size*.5f,size),logoSheet,mark.UV);
    }
    void LandmarkSign(Place p,Transform model){
        // Local positions on the canopies in art/landmarks.py.
        if(p.model=="Tidel")AddLogo(Board(model,V(0,-70.78f,6.06f),0,10.9f,1.48f,Color.white),p.logo);
        if(p.model=="Books")AddLogo(Board(model,V(0,-8.58f,4.62f),0,7.96f,.89f,Color.white),p.logo);
    }
}
