using UnityEngine;

// Standalone build integration checks, started only with the -vroomTest switch.
public sealed partial class Drive {
    System.Collections.IEnumerator StreetReview(){
        var wait=new WaitForSecondsRealtime(1.25f);
        void Check(bool ok,string name){
            if(!ok)Debug.LogError("SUNPIER failed "+name);
            else Debug.Log("SUNPIER pass "+name);
        }
        void Capture(string name)=>ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(test,name+".png"));
        var initial=car;
        Check(free&&!walking&&!done,"start in free roam");
        Door();yield return wait;Capture("ExitCar");
        Check(walking&&rider.gameObject.activeInHierarchy&&Vector3.Distance(cam.transform.position,rider.position)>2.5f,"visible third person");
        yield return wait;
        for(int i=0;i<75;i++){
            Foot(.025f,1,0,true,i==8);
            if(i==35)Capture("Running");
            if(i%3==0)yield return null;
        }
        Check(x>30,"move on foot");
        x=33;z=-16.15;heading=facing=10;footPace=0;
        yield return wait;Capture("Parked");yield return wait;
        var parked=parking[0].body;
        Door();yield return wait;
        Check(!walking&&car==parked&&parking.Exists(p=>p.body==initial),"take parked car and retain original");
        Door();yield return wait;
        x=4.14;z=215;heading=facing=180;
        roadTime[2]=-10/(14.5+2*2.17);
        Traffic(2,pack[2]);
        yield return null;
        for(int j=0;j<58;j++){
            YieldTraffic(2,pack[2],.02f);Traffic(2,pack[2]);
        }
        Check(driverSpeed[2]<.02f,"approaching traffic yields");
        yield return wait;Debug.Log("SUNPIER nearest="+candidateSlot+" local="+pack[2].InverseTransformPoint(land.Local(x,0,z)));Capture("TakeSeat");yield return wait;
        var target=pack[2];var origin=target.position;
        Door();yield return wait;
        Check(!walking&&car==target&&pack[2]!=target,"actual traffic object transferred");
        for(int j=0;j<100;j++)Move(.01f,1,0,false);
        yield return wait;
        Check(car==target&&!walking&&Vector3.Distance(car.position,origin)>4,"drive acquired vehicle");
        speed=0;Door();yield return wait;
        x=22;z=-17.3;heading=facing=93;
        yield return wait;Door();yield return wait;
        Check(car==initial&&!walking,"return to original car");
        x=57;z=-18;heading=112;Door();yield return wait;
        x=60;z=-20;heading=facing=123;pitch=2;
        evening=true;yield return wait;Capture("Market");yield return wait;
        x=76;z=-22;heading=facing=180;
        yield return wait;Board();
        Check(riding,"board observation wheel");
        wheelAngle=180-seat*15+360;rideProgress=17;yield return wait;Capture("Ride");yield return wait;
        LeavePier();evening=false;yield return wait;
        Check(!riding&&walking,"leave wheel on foot");
        for(int i=0;i<drops.Length;i++){x=drops[i].x;z=drops[i].y;yield return null;yield return null;}
        Check(recordCount==drops.Length,"find six gold records");
        yield return wait;
    }
}
