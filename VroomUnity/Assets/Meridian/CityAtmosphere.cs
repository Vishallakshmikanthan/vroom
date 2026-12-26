using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    AudioSource tires,air;
    AudioClip stepSound;
    float lastStep,alarm;
    bool ultra;
    void Presentation(){
        var random=new System.Random(424);
        // Two filtered wind bands and a short impact, synthesised once.
        AudioClip Noise(int n,float filter,float decay){
            var samples=new float[n];float v=0;
            for(int i=0;i<n;i++){
                v=Lerp(v,(float)random.NextDouble()*2-1,filter);
                samples[i]=v*Min(i/32f,1)*Min((n-i)/48f,1)*Exp(-decay*i/n);
            }
            var c=AudioClip.Create("Port Meridian",n,1,24000,false);
            c.SetData(samples,0);return c;
        }
        AudioSource Bus(float band){
            var s=gameObject.AddComponent<AudioSource>();
            s.loop=true;s.volume=0;s.clip=Noise(48000,band,0);s.Play();return s;
        }
        air=Bus(.038f);tires=Bus(.25f);stepSound=Noise(5600,.17f,6);
        SetGraphics(PlayerPrefs.GetInt("HighDetail",1)==1);
    }
    void SetGraphics(bool high){
        ultra=high;
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(pipeline&&!Application.isEditor){
            pipeline.shadowDistance=high?86:46;
            pipeline.renderScale=high?1f:.82f;
        }
        var settings=cam.GetUniversalAdditionalCameraData();
        settings.antialiasing=high?AntialiasingMode.SubpixelMorphologicalAntiAliasing:AntialiasingMode.FastApproximateAntialiasing;
        settings.antialiasingQuality=AntialiasingQuality.High;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        reflections.resolution=high?256:128;
        if(test==null&&!Application.isEditor)PlayerPrefs.SetInt("HighDetail",high?1:0);
    }
    void RoadSounds(float dt){
        float pace=walking?0:Abs(speed);
        tires.volume=.17f*Clamp01(pace/12)*Clamp01((Abs(slide)-4)/12);
        tires.pitch=1.2f+.78f*Clamp01(pace/40);
        air.volume=inside<0||onRoof?.042f+.12f*Clamp01(pace/52):.01f;
        air.pitch=.76f+pace*.013f;
        if(walking&&!riding&&hop<.08f&&footPace>.45f){
            lastStep+=dt*Lerp(1.65f,3.4f,footPace/6);
            if(lastStep>=1){lastStep-=1;effects.PlayOneShot(stepSound,.32f);}
        }
        if(Closed&&profile.closure>83&&(Venue==0||Vector2.Distance(Here,Front(0))<36)&&inside<1){
            alarm-=dt;
            if(alarm<=0){Tone(1010,.42f,.092f);alarm=.56f;}
        }
    }
}
