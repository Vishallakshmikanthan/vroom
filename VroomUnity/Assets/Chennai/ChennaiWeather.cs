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
        Shader.SetGlobalVector(WeatherId,new Vector4(0,0,0,1));
        SetupRain();
    }

    void RestoreWeather(){
        Shader.SetGlobalVector(WeatherId,previousWeather);
        if(rainRenderer)Destroy(rainRenderer.gameObject);
        Destroy(rainMesh);
        Destroy(rainMaterial);
    }

    Mesh rainMesh;
    Material rainMaterial;
    MeshRenderer rainRenderer;

    // A fixed set of seeds. The shader wraps them in world space around the camera.
    void SetupRain(){
        var shader=Resources.Load<Shader>("ChennaiRain");
        if(!shader || !shader.isSupported)return;
        const int drops=5800;
        var seeds=new Vector3[drops*4];
        var corners=new Vector2[drops*4];
        var indices=new int[drops*6];
        var random=new System.Random(291);
        float Sample()=>(float)random.NextDouble();
        for(int i=0;i<drops;i++){
            int v=i*4,t=i*6;
            var seed=new Vector3(Sample(),Sample(),Sample());
            for(int j=0;j<4;j++){
                seeds[v+j]=seed;
                corners[v+j]=new Vector2((j&1)*2-1,(j&2)-1);
            }
            indices[t]=v;indices[t+1]=v+1;indices[t+2]=v+2;
            indices[t+3]=v+2;indices[t+4]=v+1;indices[t+5]=v+3;
        }
        rainMesh=new Mesh{name="Rain field",vertices=seeds,uv=corners,triangles=indices};
        rainMesh.bounds=new Bounds(Vector3.zero,Vector3.one*48);
        rainMesh.UploadMeshData(true);
        rainMaterial=new Material(shader);
        // The reflection probe sees layer 0 only. No rain in its six faces.
        var go=new GameObject("Chennai rain"){layer=2};
        go.transform.SetParent(cam.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=rainMesh;
        rainRenderer=go.AddComponent<MeshRenderer>();
        rainRenderer.sharedMaterial=rainMaterial;
        rainRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        rainRenderer.receiveShadows=false;
        rainRenderer.enabled=false;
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
        Shader.SetGlobalVector(WeatherId,new Vector4(rain,wetness,cloud,1));
        if(oldCloud!=cloud && !cycling)ApplyLighting();
    }
}
