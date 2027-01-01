using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Optional citywide geometry audit, separate from the interactive drive suite.
    // Rebuild the actual mesh buffers one tile at a time without keeping renderers.
    IEnumerator RoadMeshTest(){
        review=true;tour=false;
        var joins=new Dictionary<Vector3,(Vector3 a,Vector3 b)>();
        int seams=0,mismatches=0,paths=0,faces=0,folds=0,tiles=0;
        void End(Vector3 p,int i,float half){
            if(roadAxes[i]==default)return; // isolated cap, fork or junction fan
            var a=roadPath[i]-roadAxes[i]*half;var b=roadPath[i]+roadAxes[i]*half;
            if(!joins.TryGetValue(p,out var old)){joins[p]=(a,b);return;}
            seams++;
            // Account for reversed ways and millimetre float precision at the map edge.
            if(Min((a-old.a).magnitude,(a-old.b).magnitude)>.007f||
               Min((b-old.a).magnitude,(b-old.b).magnitude)>.007f){
                if(++mismatches<=5)Debug.LogError($"ROAD seam {p}");
            }
        }
        var trips=new List<Vector3[]>();
        var scratch=new StreetDetail();
        var keys=new HashSet<Vector2Int>(index.Keys);keys.UnionWith(deckTiles.Keys);
        foreach(var key in keys){
            if(++tiles%128==0)yield return null;
            currentDetail=scratch;
            scratch.roads.Clear();scratch.sites.Clear();trips.Clear();surfaced.Clear();
            pos.Clear();colors.Clear();tris.Clear();walls.Clear();
            IndexRoads(key);
            if(index.TryGetValue(key,out var data)){
                source.BaseStream.Position=data.start;
                while(source.BaseStream.Position<data.end){
                    int kind=source.ReadByte();float width=source.ReadSingle();
                    int n=source.ReadUInt16(),m=source.ReadUInt16();
                    if(kind<11||kind>13||n<2){source.BaseStream.Position+=8*n+2*m;continue;}
                    poly.Clear();
                    for(int i=0;i<n;i++)poly.Add(V(source.ReadSingle(),source.ReadSingle()));
                    source.BaseStream.Position+=2*m;
                    Route(kind,width,trips);paths++;
                    End(poly[0],0,width*.5f+RoadGrowth);
                    End(poly[^1],roadPath.Count-1,width*.5f+RoadGrowth);
                }
            }
            DrawDecks(key);
            for(int i=0;i<tris.Count;i+=3){
                if(colors[tris[i]].a!=26)continue;
                faces++;
                var a=pos[tris[i]];var b=pos[tris[i+1]];var c=pos[tris[i+2]];
                if(!(Vector3.Cross(b-a,c-a).y>=0)&&++folds<=5)Debug.LogError($"ROAD reversed face near {a}");
            }
        }
        bool pass=mismatches==0&&folds==0&&seams>0&&faces>0&&paths>0;
        Debug.Log($"ROAD MESH COMPLETE {paths} paths, {faces} triangles, {seams} shared joins, {mismatches} seam errors, {folds} reversed");
        Application.Quit(pass?0:1);
    }

    IEnumerator RoadTest(string folder){
        review=true;tour=false;Directory.CreateDirectory(folder);
        int failed=0;
        void Check(bool ok,string name){
            if(!ok){failed++;Debug.LogError("ROAD TEST FAILED "+name);}
        }
        void Picture(string name)=>CaptureReviewFrame(folder,name);
        // An isolated right angle with ample tangent length should round off.
        var corner=V(30000,30000);
        poly.Clear();poly.Add(corner-N*20);poly.Add(corner);poly.Add(corner+E*20);
        PrepareRoad(3+RoadGrowth);
        Check(roadPath.Count>4&&roadPath[0]==poly[0]&&roadPath[^1]==poly[^1],"rounded bend");
        var sample=new Span{a=corner,b=corner+E*20,half=3+RoadGrowth};
        Check(RoadOverlap(corner+E-N*7,corner+E+N*7,sample,.2f)&&
              !RoadOverlap(corner+N*4,corner+N*4+E*12,sample,.2f),"kerb clearance");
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
