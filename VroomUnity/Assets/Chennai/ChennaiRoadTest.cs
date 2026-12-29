using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    IEnumerator RoadTest(string folder){
        review=true;tour=false;Directory.CreateDirectory(folder);
        int failed=0;
        void Check(bool ok,string name){
            if(!ok){failed++;Debug.LogError("ROAD TEST FAILED "+name);}
        }
        void Picture(string name)=>ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
        Arrive(432,true);
        var home=player;float heading=yaw;
        var f=Forward(yaw);var r=Forward(yaw+90);
        var landmark=spots[0].Road;
        for(int j=0;j<14;j++){Transit(.016f);CameraPose();yield return null;}
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var screen=InputSystem.AddDevice<Touchscreen>();
        InputSystem.EnableDevice(screen);
        void SendPad(int finger,int index,UnityEngine.InputSystem.TouchPhase phase){
            float scale=Min(Screen.width/1280f,Screen.height/720f);
            var p=Pad(index,Screen.width/scale,Screen.height/scale).center*scale;
            InputSystem.QueueStateEvent(screen,new TouchState{
                touchId=finger,position=new Vector2(p.x,Screen.height-p.y),phase=phase
            });
        }
        SendPad(1,Gas,UnityEngine.InputSystem.TouchPhase.Began);
        SendPad(2,Left,UnityEngine.InputSystem.TouchPhase.Began);
        yield return null;ReadPads(null);
        Check(Down(Gas)&&Down(Left)&&!Down(Back),"simultaneous touch");
        SendPad(1,Gas,UnityEngine.InputSystem.TouchPhase.Ended);
        SendPad(2,Left,UnityEngine.InputSystem.TouchPhase.Ended);
        yield return null;ReadPads(null);Check(!Down(Gas)&&!Down(Left),"release touch");
        InputSystem.RemoveDevice(screen);
        Directions(0);Check(routing,"initial directions");
        var road=network.path[segment+1];
        foreach(float angle in new[]{0f,90,180,270,359.99f,.01f,heading}){
            yaw=angle;PaintRadar();
            Vector2 ProjectReference(Vector3 v){
                var l=Quaternion.Inverse(Quaternion.Euler(0,angle,0))*(v-player);
                return new(l.x,l.z);
            }
            Check((ProjectRadar(road)-ProjectReference(road)).magnitude<.01f,"route coordinate");
            Check((ProjectRadar(landmark)-ProjectReference(landmark)).magnitude<.02f,"landmark coordinate");
            Check(ProjectRadar(player)==Vector2.zero,"player centre");
            Check((ProjectRadar(player+Forward(angle)*36)-Vector2.up*36).magnitude<.01f,"nose forward");
            Check(chart[0].a==0&&chart[^1].a==0,"clipping");
        }
        yaw=359.99f;SetRadarAxes();var wrap=ProjectRadar(road);
        yaw=.01f;SetRadarAxes();Check((wrap-ProjectRadar(road)).magnitude<.3f,"seam");
        yaw=heading;velocity=-4;Move(-f);CameraPose();PaintRadar();
        Check(ProjectRadar(home).y>.9f,"reverse");
        velocity=0;Check(ExitCar(),"door");
        Move(f*.7f);PaintRadar();Check(Abs(ProjectRadar(car.position).x)>1,"walk");
        Interact(car,true,true,.02f);Check(mode==Mode.Drive,"re-entry");
        Directions(7);Check(routing&&target==7,"reroute");
        PaintRadar();Check((ProjectRadar(projection)-ProjectRadar(network.path[segment])).magnitude<=Vector3.Distance(network.path[segment],network.path[segment+1])+.1f,"route start");
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<90;i++){yaw+=4;PaintRadar();}
        Debug.Log($"ROAD radar paint {timer.Elapsed.TotalMilliseconds/90:F3} ms per pass");
        Arrive(6,true);PaintRadar();
        Check(!routing&&ProjectRadar(player)==Vector2.zero&&(home-player).magnitude>500,"spawn");
        lightHour=22;ApplyLighting();
        for(int j=0;j<30;j++){Transit(.016f);CameraPose();yield return null;}
        Check(beams,"auto lamps");
        ToggleLights();CameraPose();yield return null;Picture("Off");yield return null;
        Check(!beams&&Shader.GetGlobalVector("_ChennaiDriver").x==0,"off");
        ToggleLights();CameraPose();yield return null;Picture("On");yield return null;
        Check(beams&&Shader.GetGlobalVector("_ChennaiDriver").x==1,"on");
        SoundHorn(true,.04f);yield return null;
        var pcm=new float[horn.clip.samples];
        Check(horn.clip.GetData(pcm,0)&&System.Array.Exists(pcm,v=>Abs(v)>.4f)&&horn.isPlaying,"horn audio source");
        yield return new WaitForSecondsRealtime(.16f);SoundHorn(false,.1f);Check(!horn.isPlaying,"horn release");
        lightHour=8;ApplyLighting();manualLights=false;
        Arrive(432,true);home=player;heading=yaw;
        velocity=24;steer=1;DriveGrip(.05f,24);
        Check(yaw>heading&&springRoll>0,"grip and suspension");
        ResetDynamics();yaw=heading;
        var v=traffic[0];
        foreach(float speed in new[]{1.5f,15,39}){
            v.body.SetPositionAndRotation(player+f*3.9f+r*.49f,Quaternion.Euler(0,heading,0));
            v.running=0;v.shove=default;v.spin=0;
            velocity=speed;carSlide=default;crashYaw=0;
            Check(HitCar(v,player+f*.16f)&&velocity<speed&&v.running>0,"momentum "+speed);
            Check(Abs(crashYaw)<=108&&Abs(v.spin)<=126&&v.shove.magnitude<=9.01f,"bounds");
            Debug.Log($"ROAD traffic {speed} m/s -> player {velocity:F2}, traffic {v.running:F2}, yaw {crashYaw:F2}, spin {v.spin:F2}");
        }
        var barrier=new GameObject("Diagnostic barrier");
        barrier.transform.SetPositionAndRotation(home+f*4,Quaternion.Euler(0,heading,0));
        barrier.AddComponent<BoxCollider>().size=new Vector3(8,2,.1f);
        Physics.SyncTransforms();ResetDynamics();velocity=46;
        Move(f*7);CameraPose();
        Check(Vector3.Dot(player-home,f) is >1 and <2&&velocity<0,"thin barrier");
        Check(spray.particleCount>0&&impactAudio.isPlaying,"crash effects");
        Debug.Log($"ROAD barrier {Vector3.Dot(player-home,f):F3} m, rebound {velocity:F2}, sparks {spray.particleCount}");
        barrier.SetActive(false);Destroy(barrier);
        player=home;ResetDynamics();velocity=22;
        Barrier(player+f*1.7f,(r-f*.24f).normalized);
        Check(velocity>16&&crashYaw!=0&&carSlide.magnitude>0,"glancing deflection");
        var cone=cones[0];cone.body.gameObject.SetActive(true);cone.home=player+f*2.43f+U*.45f;
        cone.body.position=cone.home;cone.age=0;
        ResetDynamics();velocity=12;Move(f*.64f);
        Check(cone.age>0&&cone.drift.magnitude>2&&velocity>10,"cone impulse");
        for(int i=0;i<135;i++)ConesStep(.016f);
        Check(cone.age>=2&&(cone.body.position-cone.home).magnitude<10,"cone settled");
        player=V(7953,-50);Stream(player,true);yaw=90;velocity=14;ResetDynamics();
        for(int i=0;i<9;i++){WetDrive(.04f);DriveGrip(.04f,velocity);}
        Check(waterDepth>.1f&&spray.particleCount>0,"splash");
        CameraPose();
        cam.transform.SetPositionAndRotation(player+V(-5,-6,1.36f),Quaternion.LookRotation(V(5,6,-1)));
        spray.Simulate(.14f,false,false);spray.Pause();
        hidden=true;yield return null;Picture("Spray");yield return null;
        Debug.Log($"ROAD TEST COMPLETE {failed} failed");
        Application.Quit(failed==0?0:1);
    }
}
