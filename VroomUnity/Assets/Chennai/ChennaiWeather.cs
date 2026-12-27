using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    enum WeatherMode { Auto, Rain, Clear }
    WeatherMode weatherMode;
    readonly System.Random forecast=new();
    float weatherTimer=45,shower,rain,wetness,cloud;
    static readonly int WeatherId=Shader.PropertyToID("_ChennaiWeather");
    Vector4 previousWeather;

    void SetupWeather(){
        previousWeather=Shader.GetGlobalVector(WeatherId);
        Shader.SetGlobalVector(WeatherId,Vector4.zero);
    }

    void RestoreWeather(){
        Shader.SetGlobalVector(WeatherId,previousWeather);
    }

    void ChangeWeather(){
        weatherMode=weatherMode switch {
            WeatherMode.Auto=>WeatherMode.Rain,
            WeatherMode.Rain=>WeatherMode.Clear,
            _=>WeatherMode.Auto
        };
        shower=weatherMode==WeatherMode.Rain ? 1 : 0;
        weatherTimer=45;
    }

    void AdvanceWeather(float seconds){
        if(room || map)return;
        if(weatherMode==WeatherMode.Auto){
            weatherTimer-=seconds;
            if(weatherTimer<=0){
                bool starting=shower==0;
                shower=starting ? forecast.Next(55,101)*.01f : 0;
                weatherTimer=starting ? forecast.Next(35,76) : forecast.Next(80,151);
            }
        }
        // Clouds gather before the rain. The road stays wet as the sky clears.
        float oldCloud=cloud;
        cloud=MoveTowards(cloud,shower>0 ? 1 : 0,seconds/(shower>0 ? 5 : 12));
        float target=shower*SmoothStep(0,1,InverseLerp(.15f,1,cloud));
        float oldRain=rain,oldWetness=wetness;
        rain=MoveTowards(rain,target,seconds*.33f);
        wetness=Clamp01(wetness+seconds*(rain*.115f-(1-rain)*.018f));
        if(oldCloud==cloud && oldRain==rain && oldWetness==wetness)return;
        Shader.SetGlobalVector(WeatherId,new Vector4(rain,wetness,cloud,0));
        if(oldCloud!=cloud && !cycling)ApplyLighting();
    }
}
