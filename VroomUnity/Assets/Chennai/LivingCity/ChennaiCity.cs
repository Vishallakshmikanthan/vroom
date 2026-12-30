using System;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    bool CityInput(Keyboard kb,float dt){
        if(PhoneTick(kb,dt))return true;
        if(kb.iKey.wasPressedThisFrame){sheet=Sheet.Journal;journalTab=4;hidden=false;return true;}
        return false;
    }
    void CityHUD(float w,float h){
        string info="";
        if(incoming!="")info=incoming+" calling    P   Answer     O   Later";
        if(info!=""){
            Panel(new Rect(w/2-248,156,496,39),dark);Text(w/2-231,161,473,16,info,PoliceActive?crimson:saffron,true);
        }
        if(!onAir&&Speaking&&(ShowCaption))CaptionBar(w,h,spokenBy,spokenText,room?218:275);
    }
}
