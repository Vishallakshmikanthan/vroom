using System;
using System.Collections;
using UnityEngine;

public sealed partial class Chennai {
    IEnumerator ReviewWeather(Action<string> capture){
        void Check(bool ok,string what){
            if(!ok)Debug.LogError("CHENNAI check failed weather "+what);
        }
        void Step(int seconds){
            for(int j=0;j<seconds*10;j++)AdvanceWeather(.1f);
        }
        IEnumerator SampleFrames(string label){
            const int count=90;
            var samples=new double[count];
            for(int i=0;i<count;i++){
                double start=Time.realtimeSinceStartupAsDouble;
                cam.Render();
                yield return null;
                samples[i]=(Time.realtimeSinceStartupAsDouble-start)*1000;
            }
            Array.Sort(samples);
            Debug.Log($"CHENNAI offscreen {label} median {samples[count/2]:F2} ms, p95 {samples[85]:F2} ms");
        }
        if(!rainRenderer){
            Debug.LogError("CHENNAI check failed weather shader not available");
            yield break;
        }
        Check(weatherMode==WeatherMode.Auto && rain==0 && wetness==0,"dry startup");
        Step(52);
        Check(rain>.5f && wetness>0 && sun.intensity<daylightIntensity,"automatic rain");
        // Use the selected shower duration so the next shower cannot enter this check.
        Step(Mathf.CeilToInt(weatherTimer)+5);
        Check(rain==0 && wetness>0,"automatic clearing");
        Step(60);
        Check(wetness==0 && sun.intensity==daylightIntensity,"road dries");
        Arrive(6);
        for(int i=0;i<16;i++){Transit(.05f);CameraPose();yield return null;}
        yield return SampleFrames("dry");
        capture("TambaramDry");
        ChangeWeather();
        Step(3);
        Check(rain>0 && rain<1 && wetness<.5f,"gradual onset");
        float heldRain=rain,heldWetness=wetness;
        OpenGuide();
        Step(30);
        yield return null;
        Check(!rainRenderer.enabled && rain==heldRain && wetness==heldWetness,"map");
        map=false;
        OpenInterior(new Entry(default,"Weather check",Space.Shop));
        Step(30);
        yield return null;
        Check(!rainRenderer.enabled && rain==heldRain && wetness==heldWetness,"interior");
        CloseInterior();
        Step(13);
        for(int i=0;i<18;i++){CameraPose();yield return null;}
        Check(rainRenderer.enabled && rain==1 && wetness==1,"rain field");
        yield return SampleFrames("rain");
        capture("TambaramRain");
        foreach(int id in new[]{6,218,0,7,1}){
            if(id!=6)Arrive(id);
            foreach(int hour in new[]{8,19,22}){
                lightHour=hour;ApplyLighting();
                for(int i=0;i<18;i++){Transit(.04f);CameraPose();yield return null;}
                capture("Rain"+id+"-"+hour);
            }
        }
        ChangeWeather();
        Step(5);
        yield return null;
        Check(weatherMode==WeatherMode.Clear && rain==0 && wetness>.8f && !rainRenderer.enabled,"after rain");
        for(int i=0;i<16;i++){CameraPose();yield return null;}
        capture("AfterRain");
        Step(65);
        Check(wetness==0 && cloud==0,"clear override");
        ChangeWeather();
        Check(weatherMode==WeatherMode.Auto,"resume forecast");
    }
}
