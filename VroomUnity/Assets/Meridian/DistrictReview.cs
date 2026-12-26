using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class Drive {
    Keyboard reviewKeys;
    Keyboard Controls=>reviewKeys??Keyboard.current;
    bool Playing=>test==null||reviewKeys!=null;
    RenderTexture capture;
    void SetUpCapture(){
        capture=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=capture;
        var c=hint.GetComponentInParent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=.75f;
    }
    void CaptureFrame(string path){
        var prior=RenderTexture.active;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active=capture;
        var pixels=new Texture2D(capture.width,capture.height,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,capture.width,capture.height),0,0);
        pixels.Apply();RenderTexture.active=prior;
        System.IO.File.WriteAllBytes(path,pixels.EncodeToPNG());
        Destroy(pixels);
    }
    System.Collections.IEnumerator DistrictReview(){
        void Check(bool ok,string id){
            if(ok)Debug.Log("CITY pass "+id);else Debug.LogError("CITY failed "+id);
        }
        var wait=new WaitForSecondsRealtime(.32f);
        void Shot(string id)=>CaptureFrame(System.IO.Path.Combine(test,id+".png"));
        Roam();ResetLaw();noPolice=false;profile.closure=0;
        if(!fleet.ContainsKey(car))Register(car,false);
        Door();parkX=22;parkZ=-19;
        guide=false;keyTimer=0;notice=0;heading=facing=0;pitch=5;boom=3;
        x=Front(0).x;z=Front(0).y-3.5f;
        yield return wait;Shot("ShopFront");yield return wait;
        Check(Nearby(out bool back)==0&&!back,"shop front");
        for(int i=0;i<7;i++){
            x=Front(i).x;z=Front(i).y-1.5;
            EnterRoom(i);yield return wait;Shot("Indoor"+i);yield return wait;
            Check(Walkable(roomPos)&&Walkable(Counter)&&Walkable(new Vector2(0,6.3f)),"entry counter exit "+i);
            roomPos=Counter;heading=86;
            if(i==0){
                yield return wait;Shot("Clerk");yield return wait;
                int before=cash;
                OpenPhone(Services);yield return wait;Shot("ShopMenu");yield return wait;Choose(0);
                Check(cash==before-8,"buy lunch");
                RobShop();RobShop();Check(Wanted&&cash==before+88,"alarm and one payout");
                for(int t=0;t<1200;t++)TickLaw(.03f,null);
                Check(!Wanted,"lose patrol indoors");
            }
            if(i==3){EnterRoom(3,false,true);yield return wait;Shot("Rooftop");yield return wait;}
            ExitRoom(true);Check(Nearby(out bool rear)==i&&rear,"rear exit "+i);
        }
        int clear=0;
        for(int i=0;i<locations.Count;i++)for(int side=0;side<2;side++){
            var p=side==0?Front(i):Rear(i);
            x=p.x;z=p.y+(side==0?-1.47f:1.47f);
            bool open=Nearby(out bool rear)==i&&rear==(side==1)&&
                !Physics.CheckBox(land.Local(x,Ground(x,z)+.83f,z),new Vector3(.29f,.69f,.29f),Quaternion.identity,1);
            if(open)clear++;else Debug.LogError("Portal blocked "+i+" side "+side+" at "+x+","+z);
        }
        Check(clear==locations.Count*2,"all doors "+clear);
        EnterRoom(CabinId);yield return wait;Shot("Suite");yield return wait;
        Check(Walkable(Counter)&&Walkable(roomPos),"suite access");
        ExitRoom(false);
        z-=7;heading=0;pitch=-5;yield return wait;Shot("Cabin");yield return wait;
        x=45;z=5;walking=true;ResetLaw();patrols[0].pos=new Vector2(44,0);
        yield return wait;
        ReportCrime(1,true);
        for(int j=0;j<64;j++)TickLaw(.03f,null);
        Check(seesSuspect&&patrols[0].onFoot,"officer deploys");
        for(int j=0;j<300;j++)TickLaw(.03f,null);
        Check(!Wanted&&walking,"arrest after hold");
        Check(recordCount==6,"collection retained");
        OpenPhone(Directory);yield return wait;Shot("Directory");yield return wait;ClosePhone();
        ReportCrime(4,true);Check(Wanted&&scout,"air support");
        Surrender();Check(!Wanted&&health==100&&walking&&fleet.ContainsKey(car),"surrender");
        int balance=cash;Retrieve(true);Check(cash==balance-30,"impound retrieval");
        walking=false;speed=0;
        foreach(int task in new[]{0,2,3,5}){
            int pay=cash;StartJob(task);
            for(int stop=0;stop<2&&profile.job>=0;stop++){
                var p=JobPoint;x=p.x;z=p.y;UpdateJob();
            }
            Check(profile.job<0&&cash>pay,"job "+task);
        }
        walking=true;x=Front(2).x;z=Front(2).y-1.5;EnterRoom(2);
        var previous=car;Trade(false);Retrieve(false);
        Check(car!=previous&&fleet.ContainsKey(car)&&!stolen,"garage store and retrieve");
        ExitRoom(false);
        var old=cash;SwitchProfile();Check(sandbox,"sandbox");
        SwitchProfile();Check(!sandbox&&cash==old&&recordCount==6,"profile reload");
        var heldCar=car;
        profile.closure=0;walking=false;speed=0;x=22;z=-19;heading=90;
        noPolice=false;ResetLaw();
        roadTime[9]=(137-36.3)/16.67;Traffic(9,pack[9]);
        for(int j=0;j<55;j++){YieldTraffic(9,pack[9],.03f);Traffic(9,pack[9]);}
        Check(cabWait>0&&driverSpeed[9]<.01f,"taxi at market");
        var other=pack[9];var pos=other.position;
        Door();x=pos.x+land.ox;z=pos.z+land.oz+1.8;
        TakeWheel();
        Check(car==other&&car!=heldCar&&stolen&&Wanted,"witnessed taxi theft");
        ResetLaw();walking=true;parkX=x;parkZ=z;
        int walletBefore=cash;Trade(true);Trade(true);
        Check(cash==walletBefore+115&&!stolen,"one resale per vehicle");
        yield return KeyboardReview();
        Debug.Log("CITY REVIEW COMPLETE");
    }

    // An isolated Unity input device exercises the same Update path as a player.
    // No key events go to Windows or to other applications.
    System.Collections.IEnumerator KeyboardReview(){
        void Check(bool ok,string id){
            if(ok)Debug.Log("INPUT pass "+id);else Debug.LogError("INPUT failed "+id);
        }
        System.Collections.IEnumerator Press(Key key,int frames=1){
            InputSystem.QueueStateEvent(reviewKeys,new KeyboardState(key));
            for(int n=0;n<frames;n++)yield return null;
            InputSystem.QueueStateEvent(reviewKeys,new KeyboardState());
            yield return null;
        }
        ResetLaw();Roam();profile.job=-1;profile.closure=0;
        reviewKeys=InputSystem.AddDevice<Keyboard>();
        try{
            yield return null;
            yield return Press(Key.M);
            Check(hasPhone&&paused,"open menu");
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            yield return Press(Key.Enter);
            Check(!paused&&nav==0,"choose market from directory");
            yield return Press(Key.F);
            Check(walking,"exit car");
            x=Front(0).x;z=Front(0).y-1.5;heading=0;
            yield return Press(Key.E);
            Check(Venue==0,"enter market");
            yield return Press(Key.W,48);
            Check(AtCounter,"walk to checkout");
            int before=cash;
            yield return Press(Key.E);
            yield return Press(Key.Enter);
            Check(!paused&&cash==before-8,"checkout purchase");
            yield return Press(Key.F,21);
            Check(Wanted&&Closed&&cash==before+88,"hold to rob");
            yield return Press(Key.W,50);
            yield return Press(Key.E);
            Check(inside<0&&Vector2.Distance(Here,Rear(0))<2,"walk out back");
            yield return Press(Key.B);
            Check(!Wanted&&Vector2.Distance(Here,Front(5))<3,"surrender on foot");
            yield return Press(Key.T);
            Check(Aiming,"draw weapon");
            yield return Press(Key.T);
            Check(!Aiming,"holster weapon");
            if(hasPhone)ClosePhone();
            ClearRoom();Roam();ResetLaw();
            yield return Press(Key.W,10);
            Check(!walking&&speed>2&&free,"drive without a race");
        }finally{
            InputSystem.RemoveDevice(reviewKeys);reviewKeys=null;
        }
    }
}
