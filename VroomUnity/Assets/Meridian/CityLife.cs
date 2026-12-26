using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    [Serializable] sealed class Vehicle {
        public string id,model,paint;
        public bool hot,stored,impounded;
        public double east,north;
        public float yaw,condition=100;
        public bool sold;
    }
    [Serializable] sealed class Life {
        public int money=145,hp=100,jacket,records,closet=1;
        public bool dark,home,business,passive,rented;
        public float closure,dividend;
        public string active;
        public List<Vehicle> cars=new();
        public int job=-1;
        public bool foot;
        public double px=22,pz=-19;
        public float angle=91;
        public int alert;
    }
    Life profile;
    int cash,health;
    bool sandbox,noPolice,ready;
    readonly Dictionary<Transform,Vehicle> fleet=new();
    bool stolen=>car&&fleet.TryGetValue(car,out var v)&&v.hot;
    bool Closed=>profile.closure>0;
    string SaveFile=>Path.Combine(test??Application.persistentDataPath,sandbox?"meridian-sandbox-v1.json":"meridian-city-v1.json");
    Transform Model(string name)=>name==gt.name?gt:name==unit.name?unit:sable;
    string CarName=>car.name==gt.name?"APEX GT":car.name==unit.name?"INTERCEPTOR":"SABLE";
    static string CarTint(Transform t)=>ColorUtility.ToHtmlStringRGB(t.GetComponent<Renderer>().sharedMaterial.GetColor("_Paint"));
    static Color Tint(string hex){
        ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;
    }
    Vehicle Register(Transform t,bool hot,string id=null){
        var v=new Vehicle{id=id??Guid.NewGuid().ToString("N"),hot=hot,model=t.name,paint=CarTint(t)};
        profile.cars.Add(v);fleet.Add(t,v);
        return v;
    }
    void Dress(){
        var prop=new MaterialPropertyBlock();
        prop.SetColor("_Paint",Tint(profile.jacket==0?"146B70":jackets[profile.jacket-1]));
        foreach(var m in rider.GetComponentsInChildren<MeshRenderer>(true))m.SetPropertyBlock(prop);
    }
    AudioSource effects;
    readonly Dictionary<(int,int),AudioClip> tones=new();
    void Tone(float hz,float duration,float gain=.1f){
        if(!effects)return;
        var id=(RoundToInt(hz),RoundToInt(duration*1000));
        if(!tones.TryGetValue(id,out var clip)){
            int n=Max(1,RoundToInt(24000*duration));
            var pcm=new float[n];
            for(int i=0;i<n;i++){
                float t=i/24000f;
                pcm[i]=Sin(2*PI*hz*t)*Min(i/90f,1)*Exp(-t*4/duration);
            }
            clip=AudioClip.Create("City UI",n,1,24000,false);clip.SetData(pcm,0);
            tones.Add(id,clip);
        }
        effects.PlayOneShot(clip,gain);
    }
    void InitCity(){
        effects=gameObject.AddComponent<AudioSource>();
        SetUpDistrict();SetUpProps();SetUpPhone();Presentation();
        guide=false;LoadCity();
    }
    void SaveCity(){
        if(!ready||profile==null||!car||!fleet.ContainsKey(car))return;
        profile.money=cash;profile.hp=health;profile.dark=evening;profile.passive=noPolice;
        profile.records=0;
        for(int i=0;i<found.Length;i++)if(found[i])profile.records|=1<<i;
        foreach(var p in parking)if(fleet.TryGetValue(p.body,out var v)){
            v.east=p.east;v.north=p.north;v.yaw=p.yaw;
        }
        var active=fleet[car];profile.active=active.id;
        active.paint=CarTint(car);
        if(free){
            active.east=walking?parkX:x;active.north=walking?parkZ:z;active.yaw=walking?parkYaw:heading;
            profile.px=x;profile.pz=z;profile.angle=heading;profile.foot=walking;
            profile.alert=wantedLevel;
        }
        try{
            string path=SaveFile;
            File.WriteAllText(path+".new",JsonUtility.ToJson(profile,true));
            if(File.Exists(path))File.Replace(path+".new",path,path+".bak");
            else File.Move(path+".new",path);
        }catch(Exception ex){Debug.LogWarning("Save error "+ex);Say("COULD NOT SAVE");}
    }
    void OnApplicationQuit(){SaveCity();}
    void LoadCity(){
        ready=false;
        var path=SaveFile;
        profile=null;
        foreach(string file in new[]{path,path+".bak"}){
            if(!File.Exists(file))continue;
            try{
                var p=JsonUtility.FromJson<Life>(File.ReadAllText(file));
                if(p!=null&&p.cars!=null&&p.cars.Exists(v=>v.id==p.active&&!v.sold)){profile=p;break;}
            }catch(Exception e){Debug.LogWarning(e.Message);}
        }
        if(profile==null){
            profile=new Life();
            Register(car,false,"first").east=22;
        }else{
            Destroy(car.gameObject);
            foreach(var v in profile.cars){
                if(v.id.StartsWith("park-")){
                    int old=parking.FindIndex(p=>p.body.name==v.model&&ParkingId(p)==v.id);
                    if(old>=0){Destroy(parking[old].body.gameObject);parking.RemoveAt(old);}
                }
                if(v.sold||v.stored||v.impounded)continue;
                var t=CopyCar(Model(v.model),Tint(v.paint));
                fleet.Add(t,v);
                if(v.id==profile.active){car=t;CarLayer(t,2);parkX=v.east;parkZ=v.north;parkYaw=v.yaw;}
                else{CarLayer(t,0);parking.Add(new Parked{body=t,east=v.east,north=v.north,yaw=v.yaw});}
            }
            walking=profile.foot;x=profile.px;z=profile.pz;heading=facing=profile.angle;
            if(walking){pitch=7;boom=3;Cursor.lockState=test==null?CursorLockMode.Locked:CursorLockMode.None;}
        }
        health=profile.hp;cash=profile.money;evening=profile.dark;noPolice=sandbox&&profile.passive;
        recordCount=0;
        for(int j=0;j<6;j++){
            found[j]=(profile.records&(1<<j))!=0;
            if(found[j])recordCount++;
            discs[j].gameObject.SetActive(!found[j]);
        }
        Dress();ready=true;nav=-1;holdTime=holdCrime=dayTimer=cabWait=cabCooldown=0;speed=0;guide=false;
        if(profile.alert>0)ReportCrime(profile.alert,true);
        if(sandbox)Say("SANDBOX    /    M   CITY MENU",5);
    }
    void SwitchProfile(){
        SaveCity();ResetLaw();CalmStreet();Holster();ClearRoom();ready=false;
        foreach(var p in parking)Destroy(p.body.gameObject);
        parking.Clear();Destroy(car.gameObject);fleet.Clear();
        sandbox=!sandbox;
        StartParking();Roam();LoadCity();
        Say(sandbox?"SANDBOX    /    UNLIMITED CASH":"CITY LIFE    /    PROGRESS RESTORED");
    }
    string ParkingId(Parked p)=>"park-"+RoundToInt((float)p.east*10)+"-"+RoundToInt((float)p.north*10);
    bool Spend(int n){
        if(!sandbox&&cash<n){Say("NEED $"+(n-cash)+" MORE");return false;}
        if(!sandbox)cash-=n;
        Tone(580,.13f);return true;
    }
    void Settle(int amount,string label){
        cash+=amount;Say(label+"     +$"+amount);Tone(845,.19f);SaveCity();
    }
    float holdTime;
    Transform holdCar,patrolTarget;
    bool HoldCar(Transform t){
        if(holdCar!=t){holdTime=0;holdCar=t;}
        if(Controls==null||!Controls.fKey.isPressed){holdTime=0;return false;}
        holdTime+=Min(Time.unscaledDeltaTime,.06f);
        if(holdTime<.68f)return false;
        holdTime=0;return true;
    }
    bool PatrolTheft(Transform vehicle){
        if(!walking||inside>=0||riding||!vehicle||!vehicle.gameObject.activeInHierarchy||Vector3.Distance(vehicle.position,land.Local(x,Ground(x,z),z))>3.35f)return false;
        patrolTarget=vehicle;
        if(test!=null||!HoldCar(vehicle))return false;
        parking.Add(new Parked{body=car,east=parkX,north=parkZ,yaw=parkYaw});
        CarLayer(car,0);car=CopyCar(unit,Color.white);CarLayer(car,2);
        x=land.ox+vehicle.position.x;z=land.oz+vehicle.position.z;heading=vehicle.eulerAngles.y;
        walking=false;speed=steer=slide=0;snap=true;Cursor.lockState=CursorLockMode.None;
        Register(car,true);ReportCrime(2,true);SaveCity();return true;
    }
    void Acquired(Transform vehicle,bool traffic,string id){
        if(!ready)return;
        if(!fleet.ContainsKey(vehicle)){
            Register(vehicle,true,id);ReportCrime(vehicle.name==unit.name?2:1,traffic||vehicle.name==unit.name);
            Say("STOLEN    /    "+CarName);
        }else Say(CarName);
        SaveCity();
    }
    void NewRide(Transform model,Color color,Vector2 point,bool drive){
        car=CopyCar(model,color);CarLayer(car,2);Register(car,false);
        parkX=point.x;parkZ=point.y;parkYaw=90;
        if(drive){x=parkX;z=parkZ;heading=parkYaw;walking=false;speed=0;snap=true;Cursor.lockState=CursorLockMode.None;}
    }
    void Detained(bool clinic){
        if(inside>=0)ClearRoom();
        int venue=clinic?4:5;
        var p=Front(venue);
        if(!sandbox)cash=Max(0,cash-(clinic?20:Min(75,cash/4)));
        health=100;profile.job=-1;
        if(!clinic){
            var v=fleet[car];
            v.sold=v.hot||v.id.StartsWith("loan-");v.impounded=!v.sold;
            fleet.Remove(car);Destroy(car.gameObject);
            NewRide(sable,Tint("9AA3AC"),new Vector2(6.3f,118),false);
            fleet[car].id="loan-"+fleet[car].id;
        }else if(!walking){parkX=x;parkZ=z;parkYaw=heading;}
        x=p.x;z=p.y-1.66f;walking=true;riding=false;heading=facing=180;
        speed=hop=vertical=footPace=pan=0;boom=2;pitch=6;nav=-1;
        Cursor.lockState=test==null?CursorLockMode.Locked:CursorLockMode.None;
        Say(clinic?"TREATED   /   SUNPIER CLINIC":"RELEASED   /   COURTESY CAR NEARBY",4);
        SaveCity();
    }
    void PaintRide(){
        string[] paints={"00B497","AD1D34","FFC040","243556","DDDCCC","8342AF","161C20"};
        var v=fleet[car];int index=Array.IndexOf(paints,v.paint);
        if(car.name==unit.name){Say("FIXED POLICE LIVERY");return;}
        if(!Spend(35))return;
        v.paint=paints[(index+1)%paints.Length];Paint(car,Tint(v.paint));Say("NEW FINISH    /    "+CarName);
    }
    void Trade(bool sell){
        var v=fleet[car];
        if(sell&&!v.hot){Say("ONLY STOLEN CARS ACCEPTED");return;}
        if(!sell&&(v.hot||v.id.StartsWith("loan-"))){Say("PERSONAL CARS ONLY");return;}
        v.sold=sell;v.stored=!sell;
        fleet.Remove(car);Destroy(car.gameObject);
        NewRide(sable,Tint("69727A"),new Vector2(-31,6),false);
        fleet[car].id="loan-"+fleet[car].id;
        if(sell)Settle(115,"SOLD   /   COURTESY CAR OUTSIDE");
        else Say("STORED   /   COURTESY CAR OUTSIDE");
    }
    void Retrieve(bool station){
        var v=profile.cars.Find(a=>station?a.impounded:a.stored);
        if(v==null){Say(station?"NO IMPOUNDED VEHICLES":"NO STORED VEHICLES");return;}
        if(station&&!Spend(30))return;
        var old=fleet[car];
        if(old.id.StartsWith("loan-"))old.sold=true;
        else if(!old.hot)old.stored=true;
        else{Say("SELL STOLEN VEHICLE FIRST");if(station&&!sandbox)cash+=30;return;}
        fleet.Remove(car);Destroy(car.gameObject);
        v.stored=v.impounded=false;car=CopyCar(Model(v.model),Tint(v.paint));CarLayer(car,2);fleet.Add(car,v);
        parkX=station?32:-32;parkZ=station?106:6;parkYaw=90;Say(CarName+"    /    PARKED OUTSIDE");
    }
}
