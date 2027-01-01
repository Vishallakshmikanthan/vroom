using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class Chennai {
    IEnumerator ReviewRoaming(string folder){
        review=true;tour=false;hidden=true;SetCursor();Directory.CreateDirectory(folder);
        var seen=new HashSet<string>();
        var spawned=new HashSet<string>();
        int errors=0,simulated=0;
        void Check(bool pass,string label){
            if(pass)return;
            Debug.LogError("ROAMING FAILED "+label);errors++;
        }
        // Exercise the real navigation and driver lifecycle, including map
        // jumps, camera tracking, and several complete shuffles.
        var live=new HashSet<string>();
        int[] stops={432,218,6,0};
        var watch=new System.Diagnostics.Stopwatch();
        long worst=0;
        // Give stopped drivers another trip. The 26-pass baseline measures
        // normal turnover, with up to two more shuffles for delayed starts.
        for(int pass=0;pass<64&&(pass<26||seen.Count<imports.Count);pass++){
            Arrive(stops[pass%stops.Length],true);
            for(int j=0;j<19;j++){
                watch.Start();var begin=watch.ElapsedTicks;
                Transit(.044f);simulated++;
                worst=System.Math.Max(worst,watch.ElapsedTicks-begin);
                watch.Stop();
                CameraPose();
                if(j%8==0)yield return null;
                live.Clear();
                foreach(var v in traffic){
                    if(v.variant==null||!v.active)continue;
                    Check(live.Add(v.variant.key),"duplicate "+v.variant.key);
                    Check(v.shell.sharedMesh&&v.shell.sharedMesh==v.variant.mesh&&v.variant.assigned,"mesh");
                    Check(v.vehicleSize.x>0&&v.vehicleSize.y>0,"bounds");
                    spawned.Add(v.variant.key);
                    if(v.rolling>=.2f)seen.Add(v.variant.key);
                }
            }
            if(pass<3){
                CaptureReviewFrame(folder,"Street"+pass);
                foreach(var v in traffic){
                    if(v.variant==null||!v.active||v.running<1)continue;
                    var focus=v.body.position+U*.77f;
                    var eye=focus+v.body.forward*5.9f+v.body.right*3.4f+U*1.2f;
                    if(Physics.Linecast(eye,focus))continue;
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                    yield return null;CaptureReviewFrame(folder,"Moving"+pass);break;
                }
            }
            yield return null;
        }
        foreach(var entry in imports)if(!seen.Contains(entry.mesh))
            Debug.LogWarning(entry.mesh+(spawned.Contains(entry.mesh)?" stopped throughout review":" never spawned"));
        Check(seen.Count==imports.Count,"moving "+seen.Count+" of "+imports.Count);
        Check(highWater<=60,"pool high water "+highWater);
        int simulationPeak=highWater;
        // Inspect the real street LOD at bumper height, isolated from random
        // passing traffic. Use the same sun and reflection probe as in play.
        Arrive(432,true);
        var road=Forward(yaw);
        var along=Quaternion.LookRotation(road);
        var focusPoint=player+road*7;
        var testBody=traffic.Find(v=>v.shell);
        var testObject=testBody.body;
        testObject.SetPositionAndRotation(focusPoint+U*.03f,along);
        testObject.gameObject.SetActive(true);
        var focusPos=focusPoint+U*.8f;
        var cameraPos=focusPos+road*5.85f+testObject.right*3.45f+U*.9f;
        cam.transform.SetPositionAndRotation(cameraPos,Quaternion.LookRotation(focusPos-cameraPos));
        foreach(int id in new[]{47,46,158,0,3,37,49,52,59,80,85,100,107,162,217,237,241,243}){
            var entry=rotation.Find(item=>item.key=="Import-"+id);
            bool fresh=!entry.mesh;
            if(fresh)LoadStreetCar(entry);
            testBody.shell.sharedMesh=entry.mesh;
            roadFinish.Clear();
            if(entry.paint)roadFinish.SetTexture("_BaseMap",entry.paint);
            roadFinish.SetVector("_CarState",new Vector4(0,0,0,2));
            testBody.finish.SetPropertyBlock(roadFinish);
            yield return null;
            CaptureReviewFrame(folder,"Finish-"+id,896,504);
            if(fresh)ReturnStreetCar(entry);
        }
        Debug.Log($"ROAMING COMPLETE spawned={spawned.Count} moved={seen.Count} peakMeshes={simulationPeak} avgTransitMs={watch.Elapsed.TotalMilliseconds/simulated:F2} maxTransitMs={worst*1000.0/System.Diagnostics.Stopwatch.Frequency:F2} errors={errors}");
        Application.Quit(errors==0?0:1);
    }
}
