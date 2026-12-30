using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // One game hour every 30 seconds outdoors, independent of transit and fares.
    const double SecondsPerHour=30;
    const float Morning=8,Evening=19;
    double lightHour=Morning;
    bool cycling;
    static readonly int EveningId=Shader.PropertyToID("_Evening");
    static readonly int SkyId=Shader.PropertyToID("_ChennaiSky");
    float previousEvening;
    Vector4 previousSky;
    Color daylightColor;
    float daylightIntensity;
    Quaternion daylightRotation;
    bool lightingReady;

    void SetupLighting(){
        if(!sun)return;
        daylightColor=sun.color;
        daylightIntensity=sun.intensity;
        daylightRotation=sun.transform.rotation;
        previousEvening=Shader.GetGlobalFloat(EveningId);
        previousSky=Shader.GetGlobalVector(SkyId);
        lightingReady=true;
        Shader.SetGlobalVector(SkyId,Vector4.zero);
        Shader.SetGlobalFloat(EveningId,0);
    }

    void RestoreLighting(){
        if(!lightingReady)return;
        Shader.SetGlobalVector(SkyId,previousSky);
        Shader.SetGlobalFloat(EveningId,previousEvening);
        if(!sun)return;
        sun.color=daylightColor;
        sun.intensity=daylightIntensity;
        sun.transform.rotation=daylightRotation;
    }

    void SwitchLight(){
        cycling=false;
        lightHour=lightHour>=6.5 && lightHour<17.5 ? Evening : Morning;
        if(story!=null)story.clockHour=(float)lightHour;
        ApplyLighting();
    }

    void AdvanceLighting(float seconds){
        if(!cycling || map || room)return;
        lightHour=(lightHour+seconds/SecondsPerHour)%24;
        ApplyLighting();
    }

    void ApplyLighting(){
        if(!sun)return;
        float hour=(float)lightHour;
        float offset=hour-12;
        float distance=Abs(offset);
        float dusk=SmoothStep(0,1,InverseLerp(4,7,distance));
        float night=SmoothStep(0,1,InverseLerp(7,8.5f,distance));
        // Match the authored 32 degree morning sun at 08:00. Keep one
        // shadow caster above the horizon as it becomes cool moonlight.
        float arc=Cos(offset*PI/12);
        float elevation=8+48*Max(0,arc)+30*Max(0,-arc);
        float azimuth=distance<=4 ? offset*8 : Mathf.Sign(offset)*(32+(distance-4)*18.5f);
        sun.transform.rotation=Quaternion.Euler(elevation,azimuth,0);
        var warm=Color.Lerp(daylightColor,new Color(1,.61f,.36f),dusk);
        sun.color=Color.Lerp(warm,new Color(.59f,.73f,1),night);
        sun.intensity=Lerp(Lerp(daylightIntensity,.23f,dusk),.17f,night)*(1-.72f*cloud);
        Shader.SetGlobalFloat(EveningId,dusk);
        Shader.SetGlobalVector(SkyId,new Vector4(night,4*dusk*(1-dusk),0,0));
    }
}
