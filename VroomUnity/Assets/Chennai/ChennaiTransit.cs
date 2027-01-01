using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    sealed class LineRun {
        public Vector3[] points;
        public float[] meters;
        public float Length=>meters[^1];
        public float at,speed,wait,sign=1;
        public Transform[] coaches;
        public bool metro;
        public readonly List<float> stops=new();
        public LineRun(Vector3[] p){
            points=p;meters=new float[p.Length];
            for(int i=1;i<p.Length;i++)meters[i]=meters[i-1]+Vector3.Distance(p[i-1],p[i]);
        }
        public Vector3 Sample(float distance){
            int i=Array.BinarySearch(meters,distance);
            if(i>=0)return points[i];
            i=Clamp(~i,1,points.Length-1);
            return Vector3.Lerp(points[i-1],points[i],InverseLerp(meters[i-1],meters[i],distance));
        }
        public void Platform(Vector3 site){
            float best=12*12,stop=-1;
            for(int j=1;j<points.Length;j++){
                var d=points[j]-points[j-1];
                float t=Clamp01(Vector3.Dot(site-points[j-1],d)/Max(.001f,d.sqrMagnitude));
                float gap=(site-points[j-1]-d*t).sqrMagnitude;
                if(gap>=best)continue;
                best=gap;stop=Lerp(meters[j-1],meters[j],t);
            }
            // 'at' follows the leading coach. Centre the consist at the platform.
            if(stop<0)return;
            stop+=(coaches.Length-1)*10.275f;
            if(stop<20+(coaches.Length-1)*20.55f||stop>Length-20)return;
            foreach(float other in stops)if(Abs(other-stop)<85)return;
            stops.Add(stop);
        }
        public void Step(float dt){
            float end=Length-10.33f,begin=10.33f+(coaches.Length-1)*20.55f;
            if(wait>0)wait-=dt;
            else{
                float target=sign>0?end:begin;
                foreach(float stop in stops)
                    if((stop-at)*sign>0 && (target-stop)*sign>0)target=stop;
                float left=Abs(target-at);
                speed=MoveTowards(speed,Min(metro?17:21,Sqrt(Max(0,2.6f*left))),dt*1.26f);
                at=MoveTowards(at,target,speed*dt);
                if(Abs(target-at)<.12f){
                    speed=0;at=target;
                    if(target==begin||target==end){wait=4;sign=-sign;}
                    else wait=metro?14:21;
                }
            }
            for(int i=0;i<coaches.Length;i++){
                float d=at-i*20.55f;var a=Sample(d-8);var b=Sample(d+8);
                if((b-a).sqrMagnitude>.001f)coaches[i].SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a));
            }
        }
    }
    readonly List<LineRun> railService=new();
    void AddTrain(Vector3[] path,bool metro){
        var run=new LineRun(path){metro=metro};
        if(run.Length<175)return;
        int cars=metro?4:6;
        run.coaches=new Transform[cars];
        foreach(var s in stations.Values)
            if(s.mode==(metro?2:0))run.Platform(V(s.x,s.z,metro?10:0));
        run.at=Lerp(20.55f*cars,run.Length-15,Repeat(railService.Count*.647f+.26f,1));
        run.speed=9;
        for(int i=0;i<cars;i++)run.coaches[i]=Model(metro?"Train":"Suburban",run.Sample(run.at),0);
        run.Step(0);railService.Add(run);
    }
    void RailSetup(){
        foreach(var p in trainPaths)AddTrain(p,true);
        using var file=new BinaryReader(File.OpenRead(FileAt("Suburban.bin")));
        int runs=file.ReadInt32();
        for(int i=0;i<runs;i++){
            var p=new Vector3[file.ReadInt32()];
            for(int j=0;j<p.Length;j++)p[j]=V(file.ReadSingle(),file.ReadSingle(),.12f);
            AddTrain(p,false);
        }
    }
    UnityEngine.UI.Text Board(Transform parent,Vector3 offset,float yaw,float width,float height,Color colour){
        var go=new GameObject("Destination board",typeof(RectTransform),typeof(Canvas),typeof(Image));
        var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);
        rt.localPosition=offset;rt.localRotation=Quaternion.Euler(0,yaw,0);
        rt.sizeDelta=new Vector2(width,height)*220;
        rt.localScale=Vector3.one/220;
        go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        go.GetComponent<Image>().color=new Color(.018f,.035f,.039f);
        var child=new GameObject("Letters",typeof(RectTransform),typeof(UnityEngine.UI.Text));
        var text=child.GetComponent<UnityEngine.UI.Text>();
        var box=text.rectTransform;box.SetParent(rt,false);box.anchorMin=Vector2.zero;box.anchorMax=Vector2.one;
        box.offsetMin=new Vector2(6,2);box.offsetMax=new Vector2(-6,-2);
        text.font=label;text.alignment=TextAnchor.MiddleCenter;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=7;text.resizeTextMaxSize=69;
        text.horizontalOverflow=HorizontalWrapMode.Wrap;text.color=colour;text.raycastTarget=false;
        return text;
    }
    Fleet nearestBus;
    readonly List<Fleet> closeBuses=new();
    static string CurrentArea(Fleet bus){
        int i=bus.route.marks.Length-1;
        while(i>0 && bus.route.marks[i].m>bus.metres)i--;
        return bus.route.marks[i].area;
    }
    static string NextArea(Fleet b)=>b.call<b.route.calls.Length?b.route.calls[b.call].area:b.route.destination;
    void SetBoards(Fleet bus){
        if(bus.signs==null){
            var colour=new Color(1,.71f,.21f);
            bus.signs=new[]{Board(bus.body,V(0,5.487f,2.94f),180,2.4f,.57f,colour),
                Board(bus.body,V(0,-5.487f,2.94f),0,2.4f,.57f,colour),
                Board(bus.body,V(-1.438f,0,2.86f),90,4.48f,.49f,colour),
                Board(bus.body,V(1.438f,0,2.86f),-90,4.48f,.49f,colour)};
        }
        var area=CurrentArea(bus);
        if(bus.area==area&&bus.lastCall==bus.call)return;
        bus.area=area;bus.lastCall=bus.call;
        var r=bus.route;
        string main=r.number+"   "+r.destination.ToUpperInvariant();
        bus.signs[0].text=bus.signs[1].text=main+"\n"+area.ToUpperInvariant();
        bus.signs[2].text=bus.signs[3].text=r.number+"   "+r.origin+"  >  "+r.destination+"\nNEXT   "+NextArea(bus);
    }
    void BusStep(float dt){
        closeBuses.Clear();nearestBus=null;float nearest=55*55;
        foreach(var b in buses){
            var run=b.run;var calls=b.route.calls;
            float toStop=b.call<calls.Length?calls[b.call].m-b.metres:run.Length-b.metres;
            float goal=Min(b.speed,Sqrt(Max(0,3.8f*toStop)));
            float distance=(b.body.position-player).sqrMagnitude;
            if(distance<70*70){
                var obstacle=b.body.InverseTransformPoint(mode==Mode.Drive?player:car.position);
                if(obstacle.z>0 && Abs(obstacle.x)<2.3f && Abs(obstacle.y)<2)
                    goal=Min(goal,Max(0,(obstacle.z-8)*.8f));
                foreach(var v in traffic)if(v.active){
                    var pt=b.body.InverseTransformPoint(v.body.position);
                    if(pt.z>0 && Abs(pt.x)<2.18f&&Abs(pt.y)<2)goal=Min(goal,Max(0,(pt.z-8)*.86f));
                }
            }
            ApplyBusSignal(b,ref goal,dt);
            b.running=MoveTowards(b.running,goal,dt*(goal<b.running?5:1.42f));
            if(b.pause>0)b.pause-=dt;
            else if(toStop<.35f){
                if(b.call<calls.Length){b.call++;b.pause=5.2f;b.running=0;}
                else{b.metres=0;b.call=0;b.pause=3;}
            }else b.metres+=Min(toStop,b.running*dt);
            var pos=run.Sample(b.metres);
            var dir=run.Sample(b.metres+3)-run.Sample(b.metres-3);
            if(dir.sqrMagnitude>.001f)b.body.SetPositionAndRotation(pos+U*.03f,Quaternion.LookRotation(dir));
            if((pos-player).sqrMagnitude<160*160){closeBuses.Add(b);SetBoards(b);}
            if(distance<nearest){nearestBus=b;nearest=distance;}
        }
    }
    void TransitHUD(float w,float h){
        if(nearestBus==null)return;
        var b=nearestBus;var r=b.route;
        var point=cam.WorldToViewportPoint(b.body.position+U*2);
        if(point.z<0 || point.x<0 || point.x>1 || point.y<0 || point.y>1)return;
        Panel(new Rect(w-384,105,358,91),dark);
        Text(w-368,110,326,18,"MTC   "+r.number+"    /    "+r.destination,new Color(1,.78f,.39f));
        Text(w-368,140,325,16,"Near    "+CurrentArea(b),paper);
        Text(w-368,165,325,15,"Next    "+NextArea(b),mint);
    }
}
