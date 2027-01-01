using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    IEnumerator ReviewSignals(string folder){
        review=true;tour=false;hidden=true;Directory.CreateDirectory(folder);
        int failures=0;
        void Check(bool ok,string note){
            if(ok)return;
            Debug.LogError("SIGNAL REVIEW FAILED "+note);failures++;
        }
        var centre=V(6375.97f,8787.52f);
        var arms=signalNodes[NodeKey(centre)];
        var s=arms.Find(arm=>!arm.secondary);
        var branch=arms.Find(arm=>arm.secondary);
        var eye=s.centre+s.d*15-s.r*1.65f+U*2.9f;
        player=eye;mode=Mode.Fly;Stream(eye,true);Physics.SyncTransforms();
        var angles=Quaternion.LookRotation(s.centre+U*2.38f-eye).eulerAngles;
        yaw=angles.y;pitch=DeltaAngle(0,angles.x);
        CameraPose();
        void Advance(float t){
            signalClock=t-s.phase+s.Cycle;StepSignals(0);
        }
        Advance(1);
        Check(s.Light(signalClock)==Aspect.Green&&branch.Light(signalClock)==Aspect.Red,"through phase");
        Check(s.pole!=default&&signalMesh.vertexCount>0,"visible street heads");
        yield return null;CaptureReviewFrame(folder,"Green");
        Advance(18);
        Check(s.Light(signalClock)==Aspect.Amber,"amber interval");
        yield return null;CaptureReviewFrame(folder,"Amber");
        Advance(22.2f);
        Check(branch.Light(signalClock)==Aspect.Green&&s.Light(signalClock)==Aspect.Red,"other approach");
        var test=traffic.Find(v=>v.body.name=="Hatch");
        if(test==null)test=traffic[0];
        var size=Dimensions(test);
        float dt=.04f;
        var position=s.Stop+s.d*25+s.r*1.8f;
        float speed=12;
        for(int i=0;i<160;i++){
            float gap=SignalGap(position,-s.d,size.y,speed);
            speed=Min(gap/dt,MoveTowards(speed,ApproachSpeed(gap,4.3f,dt),12*dt));
            position-=s.d*(speed*dt);
        }
        float stopped=Vector3.Dot(position-s.Stop,s.d)-size.y;
        Check(stopped>.4f&&stopped<.68f&&speed<.03f,"front bumper "+stopped);
        test.body.SetPositionAndRotation(position+U*.032f,Quaternion.LookRotation(-s.d));
        test.body.gameObject.SetActive(true);test.active=true;
        yield return null;CaptureReviewFrame(folder,"Red");
        Advance(s.VehicleTime+.1f);
        Check(s.WalkLeft(signalClock)>8&&s.Light(signalClock)==Aspect.Red&&branch.Light(signalClock)==Aspect.Red,"pedestrian phase");
        crossings.Clear();crossings.Add(s);
        var start=s.centre+s.r*(s.width*.5f+.39f);
        bool assigned=false;
        for(int j=0;j<63;j++){
            StepSignals(dt);
            assigned=CrossAtSignal(0,dt);
            CrossAtSignal(1,dt);
        }
        Check(assigned&&commuters[0].walking&&(people[0].pos-start).magnitude>2,"pedestrian motion");
        yield return null;CaptureReviewFrame(folder,"Walk");
        for(int j=0;j<130;j++){StepSignals(dt);CrossAtSignal(0,dt);CrossAtSignal(1,dt);}
        Check(!commuters[0].walking&&Vector3.Dot(people[0].pos-s.centre,s.r)<-s.width*.49f,"far pavement");
        Advance(3);
        Check(SignalGap(position,-s.d,size.y,0)>5,"release on green");
        mode=Mode.Drive;player=position+s.d*9;car.forward=-s.d;
        hornUntil=Time.unscaledTime+1;
        test.running=6;float cruise=10;
        HornResponse(test,position,-s.d,size,float.PositiveInfinity,ref cruise);
        Check(cruise<10&&givingWay.ContainsKey(test),"driver heard horn");
        Debug.Log($"SIGNAL REVIEW COMPLETE {failures} failed, stop clearance {stopped:F2} m, {signalNodes.Count} sites");
        Application.Quit(failures==0?0:1);
    }
}
