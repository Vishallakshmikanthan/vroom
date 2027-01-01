using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    AudioSource horn,impactAudio;
    bool beams,manualLights,braking,lowDetail;
    int heldPads,pressedPads;
    MaterialPropertyBlock controls;
    const int Door=0,Horn=1,LightPad=2,Left=3,Right=4,Gas=5,Back=6,Stop=7;
    static readonly string[] padText={"F  Exit","B  Horn","V  Auto","A","D","W","S","Brake"};
    bool Down(int bit)=>(heldPads&(1<<bit))!=0;
    bool Tap(int bit)=>(pressedPads&(1<<bit))!=0;

    // The two detuned diaphragms and impact noise are generated once.
    static AudioClip CarSound(bool crash){
        const int rate=44100;
        var data=new float[crash?17640:22050];
        var rng=new System.Random(751);
        float low=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)rate;
            if(crash){
                float noise=(float)rng.NextDouble()*2-1;
                low+=.15f*(noise-low);
                data[i]=(.55f*Sin(t*(522-340*t))+low)*Exp(-13*t)+noise*(.44f*Exp(-38*t)+.16f*Exp(-9*t));
            }else{
                float a=t*2*PI*404,b=t*2*PI*496;
                data[i]=.29f*(Sin(a)+Sin(b)+.37f*Sin(2*a)+.28f*Sin(2*b)+.16f*Sin(3*a));
            }
        }
        var clip=AudioClip.Create(crash?"Body impact":"Dual horn",data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void SetupCockpit(){
        controls=new MaterialPropertyBlock();
        horn=gameObject.AddComponent<AudioSource>();horn.clip=CarSound(false);horn.loop=true;horn.volume=0;
        impactAudio=gameObject.AddComponent<AudioSource>();impactAudio.clip=CarSound(true);
        if(lowDetail)probe.resolution=64;
        SetupSpray();
    }
    void ReleaseCockpit(){
        if(horn)Destroy(horn.clip);
        if(impactAudio)Destroy(impactAudio.clip);
        Destroy(radar);Destroy(sprayMaterial);
        Shader.SetGlobalVector("_ChennaiDriver",Vector4.zero);
    }
    float hornUntil;
    void SoundHorn(bool held,float dt){
        if(held)hornUntil=Time.unscaledTime+.105f;
        bool active=mode==Mode.Drive&&!map&&!room&&Time.unscaledTime<hornUntil;
        if(active&&!horn.isPlaying)horn.Play();
        horn.volume=MoveTowards(horn.volume,active?.48f:0,dt*14);
        if(!active&&horn.volume==0&&horn.isPlaying)horn.Stop();
    }
    void ToggleLights(){manualLights=true;beams=!beams;}
    void VehicleLights(){
        if(!manualLights)beams=lightHour>=17.5||lightHour<6.5||rain>.38f;
        var state=new Vector4(1,beams?1:0,braking&&mode==Mode.Drive?1:0,car.name=="ApexGT"?1:2);
        Shader.SetGlobalVector("_ChennaiDriver",new Vector4(state.y,state.z,car.position.y,1));
        if(beams){
            var dir=Flat(car.forward).normalized;
            float range=36;
            if(Physics.Raycast(car.position+U*.64f+dir*2.19f,dir,out var obstacle,34))
                range=2.19f+obstacle.distance;
            Shader.SetGlobalFloat("_BeamLimit",range);
        }
        var renderer=car.GetComponent<Renderer>();
        renderer.GetPropertyBlock(controls);
        controls.SetVector("_CarState",state);
        renderer.SetPropertyBlock(controls);
    }
    void LeaveLights(Transform t){
        var renderer=t.GetComponent<Renderer>();
        renderer.GetPropertyBlock(controls);controls.SetVector("_CarState",new Vector4(0,0,0,t.name=="ApexGT"?1:2));
        renderer.SetPropertyBlock(controls);
    }
    static Rect Pad(int i,float w,float h)=>i switch {
        Door or Horn or LightPad=>new Rect(w-249+i*77,24,69,69),
        Left or Right=>new Rect(250+(i-Left)*85,h-207,76,76),
        Gas=>new Rect(w-106,h-286,80,80),
        Back=>new Rect(w-106,h-198,80,80),
        _=>new Rect(w-195,h-198,80,80)
    };
    bool PadVisible(int i)=>i==Door||mode==Mode.Drive;
    void ReadPads(Mouse mouse){
        if(TouchMode)return;
        heldPads=pressedPads=0;
        if(map||hidden||room)return;
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        void Point(Vector2 pos,bool start){
            pos.y=Screen.height-pos.y;pos/=scale;
            for(int i=0;i<8;i++)if(PadVisible(i)&&(mode==Mode.Drive?Pad(i,Screen.width/scale,Screen.height/scale):new Rect(Screen.width/scale-95,24,69,69)).Contains(pos)){
                heldPads|=1<<i;
                if(start)pressedPads|=1<<i;
            }
        }
        if(Touchscreen.current!=null)
            foreach(var touch in Touchscreen.current.touches)
                if(touch.press.isPressed||touch.press.wasPressedThisFrame)Point(touch.position.ReadValue(),touch.press.wasPressedThisFrame);
        if(mouse!=null&&Cursor.lockState!=CursorLockMode.Locked&&(mouse.leftButton.isPressed||mouse.leftButton.wasPressedThisFrame))
            Point(mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame);
    }
    void Dashboard(float w,float h){
        if(Event.current.type!=EventType.Repaint)return;
        void Label(Rect rect,string s,int size,Color col,bool bold=false){
            GUI.Label(rect,s,new GUIStyle(Style(size,col,bold)){alignment=TextAnchor.MiddleCenter});
        }
        void Tile(Rect rect,Color col,float radius=10)=>GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,col,0,radius);
        if(mode==Mode.Drive){
            float x=w-404;
            Tile(new Rect(x,24,147,69),dark);
            int speed=RoundToInt(Abs(velocity)*3.6f);
            Label(new Rect(x,26,91,44),speed.ToString(),35,paper,true);
            Label(new Rect(x,66,91,20),"km/h",13,mint);
            Tile(new Rect(x+93,38,40,41),new Color(.1f,.26f,.29f),7);
            if(drivingExhibit){
                Tile(new Rect(x,99,147,27),dark,7);
                Label(new Rect(x+3,99,141,27),car.name,Clamp(231/Max(1,car.name.Length),10,15),paper);
            }
            Label(new Rect(x+93,38,40,41),velocity<-.2f?"R":speed==0?"N":"D"+DriveGear,18,mint,true);
        }
        for(int i=0;i<8;i++){
            if(!PadVisible(i))continue;
            var r=Pad(i,w,h);
            if(mode!=Mode.Drive)r.x=w-95;
            bool lit=Down(i)||i==LightPad&&beams;
            var ink=lit?mint:paper;
            Tile(r,lit?mint:new Color(.83f,.94f,1,i<3?.58f:.34f));
            Tile(new Rect(r.x+1.5f,r.y+1.5f,r.width-3,r.height-3),i<3?dark:new Color(.02f,.06f,.08f,.63f),9);
            Vector2 c=r.center-Vector2.up*9;
            void Line(float x,float y,float u,float v,float width=3){
                var p=c+new Vector2(x,y);var d=new Vector2(u-x,v-y);
                GUIUtility.RotateAroundPivot(Atan2(d.y,d.x)*Rad2Deg,p);
                Panel(new Rect(p.x-1,p.y-width*.5f,d.magnitude+2,width),ink);GUI.matrix=baseMatrix;
            }
            string title=padText[i];
            if(i==Door){
                title=mode==Mode.Walk?"F  Enter":mode==Mode.Fly?"F  Drive":drivingBike?"F  Off":title;
                Line(-10,-1,-4,-12);Line(-4,-12,10,-12);Line(10,-12,10,12);Line(10,12,-10,12);Line(-10,12,-10,-1);
                Line(-10,-1,10,-1);Line(3,4,6,4);
            }else if(i==Horn){
                Line(-15,-4,-9,-4);Line(-15,4,-9,4);Line(-15,-4,-15,4);
                Line(-9,-4,0,-12);Line(-9,4,0,12);Line(0,-12,0,12);
                for(int s=5;s<=10;s+=5){Line(s,-s,s+3,0,2);Line(s+3,0,s,s,2);}
            }else if(i==LightPad){
                title=!manualLights?"V  Auto":beams?"V  On":"V  Off";
                Line(-1,-11,-1,11);Line(-1,-11,9,-10);Line(-1,11,9,10);Line(9,-10,14,-5);Line(14,-5,14,5);Line(14,5,9,10);
                for(int j=-8;j<=8;j+=8)Line(-16,j+3,-6,j,2);
            }else if(i==Stop){Line(-5,-10,-5,10,5);Line(5,-10,5,10,5);}
            else if(i==Left||i==Right){int s=i==Left?1:-1;Line(6*s,-11,-6*s,0,4);Line(-6*s,0,6*s,11,4);}
            else{int s=i==Gas?1:-1;Line(-11,6*s,0,-6*s,4);Line(0,-6*s,11,6*s,4);}
            Label(new Rect(r.x,r.yMax-26,r.width,22),title,14,ink);
        }
    }
}
