using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    float springPitch,springRoll,pitchRate,rollRate,fxDelay,sprayDelay;
    readonly System.Random effects=new(9654);
    ParticleSystem spray;
    Material sprayMaterial;
    void ResetDynamics(){
        springPitch=springRoll=pitchRate=rollRate=crashYaw=fxDelay=sprayDelay=0;
        carSlide=default;braking=false;ResetPowertrain();
        if(spray)spray.Clear();
    }
    void DriveGrip(float dt,float prior){
        float speed=Abs(velocity);
        float grip=(1-.19f*wetness)*(braking?.86f:1);
        float input=steer*Mathf.Sign(velocity);
        // Speed-sensitive steering with a lateral acceleration ceiling.
        float steeringRate=11*2.805f/Wheelbase;
        float turn=input*Min(speed*steeringRate,Min(powertrain.bike?125:101,Rad2Deg*powertrain.lateral*grip/Max(speed,1)));
        // Bikes bank into the turn about the wheel contact line, cars roll out.
        float lateral=turn*Deg2Rad*velocity;
        float bank=powertrain.bike?-Clamp(Atan(lateral/9.81f)*Rad2Deg,-42,42):0;
        BikeLean=Lerp(BikeLean,bank,1-Exp(-8*dt));
        yaw+=turn*dt;
        var right=Forward(yaw+90);
        carSlide-=right*(lateral*dt*((powertrain.bike?.10f:.18f)+.26f*wetness));
        float accel=(velocity-prior)/Max(dt,.001f);
        void Spring(ref float angle,ref float rate,float target){
            rate+=(target-angle)*96*dt;
            rate*=Exp(-11*dt);
            angle=Clamp(angle+rate*dt,-2.6f,2.6f);
        }
        Spring(ref springPitch,ref pitchRate,Clamp(-accel*.082f,-1.15f,1.8f));
        Spring(ref springRoll,ref rollRate,powertrain.bike?0:lateral*.11f);
        sprayDelay-=dt;
        if(waterDepth>.045f&&submersion<1&&speed>2&&sprayDelay<=0){
            sprayDelay=.04f;
            for(int s=-1;s<=1;s+=2)
                Burst(player+right*s*(powertrain.bike?.08f:.92f)+Forward(yaw)*Mathf.Sign(velocity)*Wheelbase*.5f,right*s,speed,true);
        }
    }
    void SetupSpray(){
        var go=new GameObject("Tyre spray and sparks"){layer=2};
        go.transform.SetParent(transform,false);
        spray=go.AddComponent<ParticleSystem>();spray.Stop();
        var main=spray.main;main.playOnAwake=false;main.maxParticles=lowDetail?48:144;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=1.4f;
        var emission=spray.emission;emission.enabled=false;
        var shape=spray.shape;shape.enabled=false;
        var size=spray.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var render=go.GetComponent<ParticleSystemRenderer>();
        render.renderMode=ParticleSystemRenderMode.Stretch;render.velocityScale=.028f;render.lengthScale=1.1f;
        render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        sprayMaterial=new Material(Resources.Load<Shader>("ChennaiSpray"));
        render.sharedMaterial=sprayMaterial;
        spray.Play();
    }
    void Burst(Vector3 point,Vector3 direction,float speed,bool waterSpray){
        spray.transform.position=point;
        int count=waterSpray?Clamp((int)speed,3,13):Clamp((int)(speed*1.7f),4,46);
        float Sample()=>(float)effects.NextDouble();
        for(int i=0;i<count;i++){
            float rise=(waterSpray?2.1f:1)+3.4f*Sample();
            var jet=direction*(1+Sample()*Min(6,speed*.37f))+Forward(360*Sample())*2+U*rise;
            var particle=new ParticleSystem.EmitParams{
                position=point+U*.08f,velocity=jet,startLifetime=.12f+.085f*rise,
                startSize=(waterSpray?.135f:.045f)*(.45f+Sample()),
                startColor=waterSpray?new Color(.79f,.92f,1,.86f):new Color(1,.35f+.55f*Sample(),.1f)
            };
            spray.Emit(particle,1);
        }
    }
    void ImpactFX(Vector3 point,Vector3 normal,float speed){
        if(speed<1.1f||fxDelay>0)return;
        ShakePlanting(point,normal,speed);
        fxDelay=.19f;
        float strength=InverseLerp(1,24,speed);
        impactAudio.pitch=1.29f-.49f*strength;
        impactAudio.volume=.13f+.65f*strength;impactAudio.Play();
        pitchRate+=Vector3.Dot(normal,Forward(yaw))*strength*32;
        rollRate-=Vector3.Dot(normal,Forward(yaw+90))*strength*37;
        if(speed>6)Burst(point,normal,speed,false);
    }
    void Barrier(Vector3 point,Vector3 n){
        n=Flat(n).normalized;
        float closing=-Vector3.Dot(PlayerMotion,n);
        if(closing<=0)return;
        ImpactFX(point,n,closing);
        var f=Forward(yaw);
        var bounce=PlayerMotion+n*(closing*(closing>3?1.14f:1));
        velocity=Clamp(Vector3.Dot(bounce,f)*.94f,-ReverseLimit,DriveLimit);
        carSlide=Vector3.ClampMagnitude(bounce-f*velocity,9);
        crashYaw=Clamp(crashYaw+Vector3.Cross(Flat(point-player),n).y*closing*1.8f,-87,87);
        if(closing>2)Incident("Impact   /   Check the road");
    }

    // A small ring of movable cones. No physics bodies or extra renderers
    // are allocated as the car travels between streamed tiles.
    sealed class Cone {
        public Transform body;
        public Vector3 home,drift;
        public float age;
    }
    readonly Cone[] cones=new Cone[12];
    Mesh coneMesh;
    Vector3 lastCones=Vector3.positiveInfinity;
    void SetupCones(){
        BeginBatch();
        Box(-U*.34f,E*.245f,N*.245f,.066f,C(0x282a29));
        for(int j=0;j<5;j++)for(int k=0;k<12;k++){
            Vector3 Ring(int h,int a)=>U*(-.28f+h*.119f)+Forward(a*30)*(.188f-.029f*h);
            Quad(Ring(j,k),Ring(j+1,k),Ring(j+1,k+1),Ring(j,k+1),C(j%2==0?0xe05416:0xede7cd));
        }
        var cone=EndBatch("Road cone");
        coneMesh=cone.GetComponent<MeshFilter>().sharedMesh;
        cone.SetActive(false);
        for(int i=0;i<cones.Length;i++)cones[i]=new Cone{body=(i==0?cone:Instantiate(cone)).transform};
    }
    void PlaceCones(){
        if((player-lastCones).sqrMagnitude<13*13)return;
        lastCones=player;
        foreach(var c in cones)if((c.home-player).sqrMagnitude>95*95)c.body.gameObject.SetActive(false);
        var origin=Key(player);
        foreach(var pair in details){
            if((pair.Key-origin).sqrMagnitude>2)continue;
            foreach(var p in pair.Value.cones){
                if((p-player).sqrMagnitude>82*82)continue;
                Cone free=null;bool duplicate=false;
                foreach(var c in cones){
                    if(!c.body.gameObject.activeSelf)free=c;
                    else if((c.home-p).sqrMagnitude<1)duplicate=true;
                }
                if(free==null)return;
                if(duplicate)continue;
                free.home=p;free.age=0;free.drift=default;
                free.body.SetPositionAndRotation(p,Quaternion.identity);free.body.gameObject.SetActive(true);
            }
        }
    }
    void ScatterProps(Vector3 next){
        foreach(var c in cones){
            if(!c.body.gameObject.activeSelf||c.age>0||(c.body.position-next).sqrMagnitude>8)continue;
            if(!Contact(next,Forward(yaw),new(.99f,2.24f),c.body.position,N,new(.21f,.21f),out var n,out _))continue;
            float hit=-Vector3.Dot(PlayerMotion,n);
            if(hit<.4f)continue;
            c.age=.001f;c.drift=-n*Min(7,hit*.56f)+U*Min(4,hit*.27f);
            velocity*=.992f;
        }
    }
    void ConesStep(float dt){
        PlaceCones();
        foreach(var c in cones){
            if(!c.body.gameObject.activeSelf||c.age<=0||c.age>=2)continue;
            c.age+=dt;c.drift.y-=12*dt;
            var p=c.body.position+c.drift*dt;
            if(Physics.Linecast(c.body.position,p)){p=c.body.position;c.drift=default;}
            if(p.y<c.home.y-.1f){
                p.y=c.home.y-.1f;c.drift.y=0;c.drift*=Exp(-7*dt);
            }
            c.body.SetPositionAndRotation(p,Quaternion.LookRotation(Flat(p-c.home).sqrMagnitude>.001f?Flat(p-c.home):N)*Quaternion.Euler(Min(90,c.age*282),0,0));
        }
    }
}
