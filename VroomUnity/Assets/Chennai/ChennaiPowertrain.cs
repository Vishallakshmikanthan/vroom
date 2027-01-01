using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Gameplay tuning, not manufacturer performance figures. Axle spacing
    // follows the baked models. Speed limits are specified here in km/h.
    sealed class MotorSpec {
        public readonly float wheelbase,mass,acceleration,limit,brake,lateral,idle,redline;
        public readonly int cylinders,gears;
        public readonly bool bike;
        public MotorSpec(float wheelbase,float kg,float launch,float top,float brake,float lateral,
                         int cylinders,int idle,int redline,int gears){
            this.wheelbase=wheelbase;mass=kg;acceleration=launch;limit=top/3.6f;
            this.brake=brake;this.lateral=lateral;this.cylinders=cylinders;
            this.idle=idle;this.redline=redline;this.gears=gears;bike=wheelbase<1.8f;
        }
        public float ShiftSpeed(int gear)=>limit*(gear+.7f)/(gears+.7f);
    }

    static MotorSpec MotorFor(string meshName,string displayName,bool twoWheeler,float length){
        string model=meshName??"";
        if(model.StartsWith("Traffic-",System.StringComparison.Ordinal))model="Dealer-"+model.Substring(8);
        if(model=="Dealer-e-tron")
            return new(2.9f,2300,8.3f,240,21,14,0,0,15500,1);
        return model switch {
            // wheelbase, mass, launch, speed, brake, lateral grip, cylinders, idle, redline, gears
            "ApexGT"=>new(2.805f,1450,10,194.4f,26,16.5f,8,830,7200,6),
            "Saloon" or "Sedan"=>new(2.86f,1400,5.3f,182,20,13,4,780,6600,6),
            "Show-BMW"=>new(2.961f,1690,6.1f,220,21,14.3f,4,780,6800,8),
            "Show-Audi"=>new(2.819f,1570,5.8f,215,20,14,4,810,6500,7),
            "Show-MINI"=>new(2.495f,1290,6.3f,209,21,15.7f,4,880,6850,7),
            "Show-Skoda"=>new(2.651f,1250,5.2f,190,19,13.5f,4,800,6400,6),
            "Show-Maruti Suzuki"=>new(2.45f,970,4.2f,157,17,13.2f,3,870,6300,5),
            "Show-Hyundai"=>new(2.58f,1060,4.4f,165,17.5f,12.8f,4,840,6500,5),
            "Show-Mercedes-Benz"=>new(2.865f,1660,5.9f,210,21,13.9f,4,740,6450,9),
            "Show-Tata"=>new(2.498f,1310,4.7f,176,18,12.2f,3,815,6200,6),
            "Dealer-Nexon"=>new(2.526f,1350,4.8f,179,18.3f,12.3f,3,840,6250,6),
            "Show-Nissan"=>new(2.5f,1090,4.6f,168,17.4f,12,3,860,6350,5),
            "Dealer-M4"=>new(2.864f,1740,9.3f,254,24,16.7f,6,880,7300,8),
            "Dealer-M8"=>new(2.833f,1950,9.9f,262,24,16,8,790,7150,8),
            "Dealer-Q3"=>new(2.661f,1695,5.4f,198,19.4f,12.7f,4,790,6450,7),
            "Dealer-Veloster"=>new(2.635f,1320,6.6f,215,22,15,4,895,7000,6),
            "Dealer-AMG"=>new(2.68f,1350,10.4f,276,27,18,8,1150,7850,6),
            "Dealer-Alto" or "Compact"=>new(2.557f,810,3.8f,144,16,11.9f,3,910,6250,5),
            "Dealer-R34"=>new(2.671f,1560,8.2f,242,22,15.9f,6,930,8100,6),
            // Mass includes a rider. The two scooters use a continuously variable ratio.
            "Show-TVS"=>new(1.274f,182,3.1f,84,12,7.6f,1,1650,7950,1),
            "Show-Honda" or "Scooter"=>new(1.26f,185,3.3f,87,12.5f,7.9f,1,1720,8150,1),
            "Show-Royal Enfield"=>new(1.39f,270,4.7f,121,13.4f,9.1f,1,1040,5800,5),
            "Show-Yamaha"=>new(1.326f,216,5.4f,135,14.5f,10.9f,1,1520,10500,6),
            "Show-KTM"=>new(1.358f,245,7.9f,168,16,11.6f,1,1610,10000,6),
            "Show-BMW Motorrad"=>new(1.374f,240,6.8f,148,15,10.6f,1,1450,9600,6),
            _=>ImportedMotor(displayName,twoWheeler,length)
        };
    }

    // Local catalogue meshes are named by an opaque import ID. Use the model
    // title for a family and the baked length for mass and steering response.
    static MotorSpec ImportedMotor(string title,bool bike,float length){
        string name=(title??"").ToLowerInvariant();
        bool Has(params string[] words){
            foreach(string word in words)if(name.Contains(word))return true;
            return false;
        }
        bool electric=Has("electric","tesla","e-tron","etron","eqs","polestar synergy","taycan","macan ev",
                          "terzo millennio","maybach vision","maybach concept","vision n 74","hover car","flying car");
        if(bike){
            float span=Clamp(length*.65f,1.2f,1.7f);
            if(electric)return new(span,210,6,140,15,10,0,0,11500,1);
            if(Has("scooter","activa","jupiter"))return new(span,180,3.4f,87,12,8,1,1650,8200,1);
            if(Has("superbike","sport bike","ninja","s1000","s 1000"))return new(span,265,9,232,17,12,4,1550,13500,6);
            return new(span,225,5,125,14,9,1,1400,8500,5);
        }
        float metres=Clamp(length,2,12);
        float axle=Clamp(metres*.59f,1.82f,6.4f);
        float mass=Max(720,metres*319);
        if(Has("golf cart","mars rover","single seat commuter"))return new(axle,475,2.9f,46,10,6,0,0,5800,1);
        if(Has("work quad"))return new(axle,465,4.2f,86,13,7,1,1480,7150,1);
        if(Has("monster truck"))return new(axle,4850,6.8f,136,12,6,8,1140,7150,3);
        if(Has("motorhome","camper","caravan","recreational vehicle"," rv ","city bus","minibus","school bus")||metres>=6.6f)
            return new(axle,metres*670,2.6f,111,11,6.4f,6,650,3400,6);
        if(electric){
            if(Has("cybertruck","model x","macan"))return new(axle,mass*1.66f,7.1f,195,18,11,0,0,14800,1);
            if(Has("roadster","terzo","synergy","dragster"))return new(axle,mass*1.17f,10.7f,273,24,16,0,0,19100,1);
            return new(axle,mass*1.38f,8.3f,231,21,14.5f,0,0,16200,1);
        }
        if(Has("type b 1899","leyat","model a","messerschmitt"))return new(axle,mass*.63f,1.9f,68,7,5,2,620,3200,3);
        if(Has("beetle","2cv","fiat 500","126p","lada","mg t-type","renault 5"))
            return new(axle,mass*.78f,3.1f,120,11,8.5f,4,820,4900,4);
        if(Has("kombi","bread car","van","armor car")&&!Has("avant","vantage"))
            return new(axle,mass*1.37f,3,132,13,8.7f,4,790,4850,5);
        if(Has("pickup","pick up","pick-up","truck","4x4","jeep","suv","land cruiser","bronco","raptor","defender",
               "escalade","m1008","m1009","ramcharger","g900","cullinan","off road"))
            return new(axle,mass*1.57f,Has("g900","m8")?7.2f:4.5f,175,16,9.6f,8,740,5600,6);
        if(Has("vintage","1935","2900 spider","540 k","1967","1968","507","gaz 13","p1800","retro","plymouth"))
            return new(axle,mass*1.12f,4.7f,165,13,9.5f,8,690,5250,4);
        if(Has("787b","gt3","f40 lm","fxx","599xx","lemans","rally","caterham"))
            return new(axle,mass*.71f,10.5f,284,27,18.5f,Has("787b","caterham")?4:Has("gt3")?6:8,1350,8900,6);
        if(Has("tourbillon","chiron","bugatti"))return new(axle,mass*1.31f,11.5f,301,26,16.5f,16,780,7250,7);
        if(Has("lamborghini","ferrari","pagani","aston martin valour","revuelto","lfa","r8 ","cgt x","mclaren","slr","918 spyder")){
            int cylinders=Has("gallardo","r8 ","lfa","cgt x")?10:Has("296")?6:Has("f40","mclaren","f8","sf90","918 spyder")?8:12;
            return new(axle,mass*.96f,10.2f,276,25,17.5f,cylinders,1040,cylinders==10?8950:8350,7);
        }
        if(Has("mustang","muscle","corvette","camaro","challenger","trans am","lumina","dodge","brabus",
               "amg","sls","vantage","m8","rs6","rs8","toyota gr gt"))
            return new(axle,mass*1.15f,8.5f,235,21,14,8,835,7100,6);
        if(Has("911","gtr","gt-r","skyline","supra","m340i","m4","m3","sport","wrx","kimera","lancia","g86","jaguar","rs q3"))
            return new(axle,mass,7.4f,224,21,15.5f,Has("wrx","kimera","lancia","g86")?4:6,905,7700,6);
        if(Has("maybach","rolls royce","ghost"))return new(axle,mass*1.45f,6.1f,219,19,12,12,640,5950,8);
        if(Has("police","sheriff","bmw","mercedes","volvo","regal","polestar 1","audi"))
            return new(axle,mass*1.1f,6.3f,210,21,13.5f,6,790,6800,7);
        return new(axle,mass,Clamp(6.8f-metres*.42f,3.1f,5.5f),174,18,12,4,810,6200,6);
    }

    MotorSpec powertrain=MotorFor("ApexGT","Apex GT",false,4.68f);
    float shiftCut,engineLoad;
    float BikeLean {get;set;}
    int DriveGear {get;set;}=1;
    float Wheelbase=>powertrain.wheelbase;
    float DriveMass=>powertrain.mass;
    float DriveLimit=>powertrain.limit;
    float ReverseLimit=>powertrain.bike?2.2f:Min(12,DriveLimit*.2f);
    readonly EngineVoice engineVoice=new();
    AudioClip engineClip;

    void ResetPowertrain(){
        BikeLean=shiftCut=engineLoad=0;DriveGear=1;
    }
    void SelectPowertrain(string meshName,string displayName,bool twoWheeler,float length){
        powertrain=MotorFor(meshName,displayName,twoWheeler,length);
        ResetPowertrain();
        engineVoice.spec=powertrain;engineVoice.rpm=powertrain.idle;engineVoice.load=0;
        if(!motor)motor=gameObject.AddComponent<AudioSource>();
        if(!engineClip){
            #if UNITY_WEBGL && !UNITY_EDITOR
            var buffer=new float[EngineVoice.SampleRate*2];
            engineVoice.Read(buffer);
            engineClip=AudioClip.Create("Vehicle engine",buffer.Length,1,EngineVoice.SampleRate,false);
            engineClip.SetData(buffer,0);
            #else
            engineClip=AudioClip.Create("Vehicle engine",EngineVoice.SampleRate*2,1,EngineVoice.SampleRate,true,engineVoice.Read);
            #endif
            motor.clip=engineClip;motor.loop=true;motor.spatialBlend=0;motor.pitch=1;motor.volume=0;
            motor.Play();
        }
    }
    void ReleasePowertrain(){
        if(!engineClip)return;
        if(motor){motor.Stop();motor.clip=null;}
        Destroy(engineClip);
    }

    void DrivePowertrain(float dt,float throttle,float steering,bool brake){
        var tune=powertrain;
        steer=MoveTowards(steer,steering,dt*(tune.bike?5.5f:4.6f*2.805f/Wheelbase));
        float speed=Abs(velocity),fraction=Clamp01(speed/DriveLimit);
        shiftCut=Max(0,shiftCut-dt);
        if(velocity<=0)DriveGear=1;
        if(shiftCut==0&&tune.gears>1){
            // Downshift below the upshift threshold to avoid hunting.
            if(DriveGear<tune.gears&&speed>tune.ShiftSpeed(DriveGear)){
                DriveGear++;shiftCut=tune.bike?.075f:.115f;
            }else if(DriveGear>1&&speed<tune.ShiftSpeed(DriveGear-1)*.79f){
                DriveGear--;shiftCut=.055f;
            }
        }
        if(stranded||brake)throttle=0;
        engineLoad=MoveTowards(engineLoad,shiftCut>0?0:Abs(throttle),dt*11);
        float grip=1-wetness*(tune.bike?.27f:.16f);
        float thrust=tune.acceleration*(1-.63f*fraction*fraction);
        if(throttle<0)thrust=tune.bike?1.7f:Min(5,thrust);
        velocity=Clamp(velocity+throttle*thrust*dt*grip*(shiftCut>0?.21f:1),-ReverseLimit,DriveLimit);
        WetDrive(dt);
        float coast=tune.cylinders==0?2.7f:tune.bike?1.65f:1.3f;
        float drag=(throttle==0?coast:.24f)+tune.acceleration*.20f*fraction*fraction;
        velocity=MoveTowards(velocity,0,dt*(brake?tune.brake*grip:drag));
    }

    void TickPowertrain(float dt){
        if(!motor)return;
        bool running=mode==Mode.Drive&&!map&&!room&&!tour&&!review&&previewSite==null&&!stranded&&dt>0;
        if(!running){motor.volume=0;engineVoice.load=0;return;}
        var t=powertrain;
        float speed=Abs(velocity);
        float ratio=Clamp01(speed/(velocity<0?ReverseLimit:t.ShiftSpeed(DriveGear)));
        float rpm=t.redline*ratio;
        if(t.cylinders!=0){
            float clutch=t.gears==1?.65f:.24f;
            rpm=Max(rpm,Lerp(t.idle,t.redline*clutch,engineLoad));
        }
        engineVoice.rpm=rpm;engineVoice.load=engineLoad;
#if UNITY_WEBGL && !UNITY_EDITOR
        motor.pitch=Lerp(1,3,ratio);
#endif
        engineVoice.speed=speed;
        motor.volume=MoveTowards(motor.volume,.29f,dt*2.8f);
    }

    // One persistent mono stream. Only the audio thread owns phase, filter
    // and noise state. Per-buffer controls are published by the game thread.
    sealed class EngineVoice {
        public const int SampleRate=44100;
        public volatile MotorSpec spec;
        public volatile float rpm,load,speed;
        double phase,air,rumble,rev,gas,road,flutter;
        uint seed=61739;
        public void Read(float[] samples){
            var tune=spec;
            if(tune==null){System.Array.Clear(samples,0,samples.Length);return;}
            double target=rpm,demand=load,motion=speed;
            int cylinders=tune.cylinders;
            const double tau=System.Math.PI*2;
            for(int i=0;i<samples.Length;i++){
                rev+=(target-rev)*.00061;
                gas+=(demand-gas)*.00085;
                road+=(motion-road)*.00062;
                seed=unchecked(seed*1664525+1013904223);
                double noise=seed/2147483648.0-1;
                flutter+=(noise-flutter)*.0018;
                air+=(noise-air)*.22;
                rumble+=(air-rumble)*.042;
                double signal;
                if(cylinders==0){
                    // Reduction-gear whine builds with rotor speed. No idle exhaust.
                    phase+=(rev/60*5)/SampleRate;phase-=System.Math.Floor(phase);
                    double x=tau*phase;
                    signal=System.Math.Min(1,rev/1250)*(.06+.095*gas)*
                           (System.Math.Sin(x)+.42*System.Math.Sin(x*2)+.19*System.Math.Sin(x*4));
                }else{
                    // A four-stroke engine fires each cylinder once per two turns.
                    // Singles emphasise the exhaust pulse, V8s alternate bank pressure.
                    phase+=rev*(1+.14*flutter)/(120*SampleRate);phase-=System.Math.Floor(phase);
                    double fire=tau*phase*cylinders;
                    double fundamental=System.Math.Sin(fire),overtone=System.Math.Cos(fire);
                    double pulse=fundamental*(.51+.57*overtone+.39*overtone*overtone);
                    double accent=cylinders==8?.24:cylinders==3?.17:.08;
                    double bank=System.Math.Sin(tau*phase*System.Math.Max(1,cylinders/2));
                    double edge=cylinders==1?.56:.25;
                    double exhaust=pulse*(1+accent*bank)+edge*System.Math.Sin(fire*4)+
                                   .21*System.Math.Sin(fire*3)+.19*bank;
                    signal=exhaust*(.18+.24*gas+.085*rev/tune.redline)
                         +(.19+.56*gas)*rumble*(1+.57*fundamental)+air*gas*.095;
                }
                signal+=(air*.12+rumble*.31)*System.Math.Min(1,road/39);
                samples[i]=(float)(signal/(1+.7*System.Math.Abs(signal)));
            }
        }
    }
}
