using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

public sealed partial class Chennai {
    // Standalone diagnostic only. Identical camera, traffic steps and weather in each build.
    IEnumerator ReviewCity(string folder,Action<string> capture){
        Application.targetFrameRate=-1;
        QualitySettings.vSyncCount=0;
        cam.enabled=false;
        Debug.Log($"STUDY {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {SystemInfo.processorType} {SystemInfo.systemMemorySize} MiB");
        using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        using var trisCount=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        using var used=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        var timing=new FrameTiming[1];
        using var log=new StreamWriter(Path.Combine(folder,"frames.csv"));
        log.WriteLine("view,frame,wall_ms,main_ms,render_ms,gpu_ms,draws,triangles,unity_bytes,working_set,tiles,bays");
        foreach(var (id,name) in new[]{(432,"Pallavaram"),(328,"Station"),(7,"Besant"),(921,"GOCHS"),
            (218,"Bazaar"),(0,"Central"),(3,"Ripon"),(1,"Lighthouse"),(4,"SanThome"),(2,"Schmidt"),(6,"Tambaram")}){
            Arrive(id);
            for(int k=0;k<16;k++){Transit(.04f);CameraPose();yield return null;}
            Debug.Log($"STUDY {name} {spots[id].name} {cam.transform.position} {cam.transform.eulerAngles}");
            foreach(bool wet in new[]{false,true}){
                weatherMode=wet?WeatherMode.Auto:WeatherMode.Rain;
                ChangeWeather();
                for(int i=0;i<700;i++)AdvanceWeather(.1f);
                string view=name+(wet?"-rain":"-clear");
                // Settle the time-sliced probe and leave readback out of the timing interval.
                for(int i=0;i<28;i++){CameraPose();DrawGreenery();cam.Render();yield return null;}
                capture(view);
                for(int i=0;i<12;i++){DrawGreenery();cam.Render();yield return null;}
                const int count=64;
                var frames=new (double wall,double main,double render,double gpu,long calls,long triangles,long memory)[count];
                for(int i=0;i<count;i++){
                    double start=Time.realtimeSinceStartupAsDouble;
                    Transit(.016f);CameraPose();DrawGreenery();cam.Render();
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    double elapsed=1000*(Time.realtimeSinceStartupAsDouble-start);
                    var t=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0]:default;
                    frames[i]=(elapsed,t.cpuMainThreadFrameTime,t.cpuRenderThreadFrameTime,t.gpuFrameTime,
                        draws.Valid?draws.LastValue:-1,trisCount.Valid?trisCount.LastValue:-1,
                        used.Valid?used.LastValue:Profiler.GetTotalAllocatedMemoryLong());
                }
                process.Refresh();
                long rss=process.WorkingSet64;
                for(int i=0;i<count;i++){
                    var t=frames[i];
                    log.WriteLine(FormattableString.Invariant($"{view},{i},{t.wall:F4},{t.main:F4},{t.render:F4},{t.gpu:F4},{t.calls},{t.triangles},{t.memory},{rss},{live.Count},{visibleBays}"));
                }
                log.Flush();
            }
        }
        CheckMobility();
    }

    // Script the path so an NPC or a collision cannot change the workload.
    // This measures streaming and rendering. CheckMobility exercises real movement.
    IEnumerator ReviewTrace(string folder){
        review=true;hidden=true;tour=false;
        Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
        cam.enabled=false;
        var targetTexture=new RenderTexture(1280,720,24);
        cam.targetTexture=targetTexture;
        Directory.CreateDirectory(folder);
        using var file=new StreamWriter(Path.Combine(folder,"trace.csv"));
        file.WriteLine("start,frame,metres,wall_ms,stream_ms,tiles");
        foreach(int origin in new[]{432,7}){
            Arrive(origin,true);
            Directions(0);
            if(!routing)throw new InvalidDataException("Trace route missing");
            var path=new LineRun(network.path.ToArray());
            weatherMode=origin==432?WeatherMode.Rain:WeatherMode.Auto;
            ChangeWeather();
            for(int i=0;i<700;i++)AdvanceWeather(.1f);
            const int frames=1200;
            var samples=new (double wall,double stream,int tiles)[frames];
            for(int i=-32;i<frames;i++){
                double start=Time.realtimeSinceStartupAsDouble;
                float metres=Mathf.Max(0,i)*.4f;
                player=path.Sample(metres);
                var dir=path.Sample(metres+3)-player;
                yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                player.y=DeckHeight(player,dir,true);
                double loading=Time.realtimeSinceStartupAsDouble;
                Stream(player,false);
                double cost=Time.realtimeSinceStartupAsDouble-loading;
                Transit(.02f);CameraPose();DrawGreenery();cam.Render();
                yield return null;
                if(i>=0)samples[i]=((Time.realtimeSinceStartupAsDouble-start)*1000,cost*1000,live.Count);
            }
            for(int i=0;i<frames;i++){
                var s=samples[i];
                file.WriteLine(FormattableString.Invariant($"{origin},{i},{i*.4f:F1},{s.wall:F4},{s.stream:F4},{s.tiles}"));
            }
            file.Flush();
        }
        cam.targetTexture=null;
        Destroy(targetTexture);
        Debug.Log("CHENNAI TRACE COMPLETE");Application.Quit();
    }

    void CheckMobility(){
        void Verify(bool pass,string detail){
            if(!pass)Debug.LogError("CHENNAI check failed "+detail);
        }
        Arrive(432,true);
        var start=player;
        var dir=Forward(yaw);
        Move(dir*3);
        CameraPose();
        Verify(mode==Mode.Drive&&Vector3.Dot(player-start,dir)>2.8f,"local street drive");
        Verify(ExitCar()&&mode==Mode.Walk,"exit");
        start=player;Move(dir*.8f);
        Verify((player-start).magnitude>.65f,"walk");
        mode=Mode.Fly;start=player;Move(U*12);CameraPose();
        Verify(player.y>start.y+11,"fly");
        ReturnCar();
        Verify(mode==Mode.Drive&&(player-car.position).magnitude<.25f,"return to car");
        int hits=0;
        for(int i=0;i<36;i++){
            if(Physics.Raycast(player+U,Forward(i*10),out var hit,85)&&
               hit.collider is MeshCollider mc&&mc.sharedMesh!=mc.GetComponent<MeshFilter>().sharedMesh)hits++;
        }
        Verify(hits>0,"static wall raycast");
        Debug.Log($"STUDY drive, walk, fly and return checks complete, {hits} wall hits");
    }
}
