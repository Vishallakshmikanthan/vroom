using System;
using UnityEngine;
using UnityEngine.InputSystem;
using LivingCity;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    string incoming="";
    int extraGoal=-1,ledgerPage,messagePage;

    void CaptionBar(float w,float h,string name,string text,float bottom){
        float width=Min(800,w-468),left=(w-width)*.5f,top=h-bottom;
        Panel(new Rect(left,top,width,82),new Color(.018f,.049f,.064f,.93f));
        Panel(new Rect(left,top,4,82),saffron);
        Text(left+15,top+4,width-24,15,name,mint,true);
        GUI.Label(new Rect(left+15,top+28,width-30,52),text,new GUIStyle(Style(17,paper)){wordWrap=true,alignment=TextAnchor.UpperLeft});
    }
}
