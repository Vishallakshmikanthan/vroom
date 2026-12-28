using System;
using System.Collections;
using UnityEngine;

public sealed partial class Chennai {
    static readonly Vector3[] signChecks={V(7680.62f,8308.1f),V(7180.7f,9997.85f),V(-6253.34f,-4283.49f)};
    bool ReviewSign(Vector3 point){
        if(!signTiles.TryGetValue(Key(point),out var signsHere))return false;
        var board=signsHere.Find(b=>(b.Point-point).sqrMagnitude<1);
        if(board==null||board.rows.Length!=2)return false;
        mode=Mode.Drive;yaw=board.yaw;player=point-Forward(yaw)*14-Forward(yaw+90)*1.35f;
        Stream(player,true);ReadStreetName();CameraPose();
        return board.face && board.face.activeInHierarchy;
    }
    IEnumerator ReviewPlaces(Action<string> capture){
        foreach(var (term,sourceID) in new[]{
            ("bilal anna salai","triplicane-bilal"),("pothys t nagar","w1127416926"),
            ("saravana stores padi","w635188365"),("max chrompet","w819428970"),
            ("trends chromepet","w199149149"),("pantaloons chromepet","w356192719"),
            ("pvr cinemas vr","w1552400417"),("ashok pillar bus stop","n1024560151"),
            ("pothys padi","w1534023217"),("saravana stores chromepet","w369389652"),
            ("express avenue","w154030370"),("vr mall chennai","w634144271"),
            ("phoenix marketcity","r15321422"),("spencer plaza","w1128509238"),
            ("a2b perambur","n4799120033"),("casagrand asta","w1595932046"),
            ("cognizant office","w28856014"),("alpha industries","w355048412"),
            ("bharat petroleum","n257532624"),("starbucks phoenix","n10558960223")
        }){
            query=term;Search();
            int id=found.Find(i=>spots[i].source==sourceID);
            if(id<0){Debug.LogError("CHENNAI check failed search "+term);continue;}
            var p=spots[id];
            var entrance=Entrance(p);
            if(entrance.span<=0||entrance.record!=0&&!PlaceEntry(id,out _))Debug.LogError("CHENNAI check failed venue "+term);
            Directions(id);
            if(!routing)Debug.LogError("CHENNAI check failed route "+term);
            StreetView(id);
            if(mode!=Mode.Fly||map||target!=id)Debug.LogError("CHENNAI check failed street view "+term);
            yield return null;yield return null;
            capture(sourceID);
            if((sourceID=="triplicane-bilal"||sourceID=="w1552400417"||sourceID=="w634144271")&&PlaceEntry(id,out var entry)){
                OpenInterior(entry);yield return null;
                capture("Inside"+entry.use);CloseInterior();
            }
        }
        OpenGuide();query="bilal triplicane";Search();
        int bilal=found[0];
        var area=MapArea(1280,720);var uv=UV(spots[bilal].Pin);
        TestMapClick(area.x+area.width*uv.x,area.yMax-area.height*uv.y);
        if(selection!=bilal)Debug.LogError("CHENNAI check failed venue map hit");
        map=false;selection=-1;query="";Search();
    }
    IEnumerator ReviewLighting(Action<string> capture){
        void Check(bool pass,string what){
            if(!pass)Debug.LogError("CHENNAI check failed lighting "+what);
        }
        AdvanceLighting(60);
        Check(!cycling && lightHour==Morning && sun.intensity==daylightIntensity,"fixed startup");
        SwitchLight();
        Check(lightHour==Evening && Shader.GetGlobalFloat(EveningId)==1,"evening preset");
        cycling=true;
        AdvanceLighting(150);
        Check(lightHour==0 && Shader.GetGlobalVector(SkyId).x==1,"midnight");
        cycling=false;
        AdvanceLighting(30);
        Check(lightHour==0,"pause");
        cycling=true;
        OpenGuide();
        AdvanceLighting(30);
        Check(lightHour==0,"map pause");
        map=false;
        OpenInterior(new Entry(default,"Lighting check",Space.Shop));
        AdvanceLighting(30);
        Check(lightHour==0,"interior pause");
        CloseInterior();
        AdvanceLighting(240);
        Check(lightHour==Morning && Quaternion.Angle(sun.transform.rotation,daylightRotation)<.1f,"dawn");
        for(int i=0;i<720;i++){
            var before=sun.transform.rotation;
            AdvanceLighting(1);
            Check(Quaternion.Angle(before,sun.transform.rotation)<1 && sun.intensity>0,"continuous light");
        }
        SwitchLight();
        Check(!cycling && lightHour==Evening,"manual override");
        SwitchLight();
        Check(sun.color==daylightColor && sun.intensity==daylightIntensity &&
            Shader.GetGlobalFloat(EveningId)==0 && Shader.GetGlobalVector(SkyId)==Vector4.zero,"restore daylight");

        foreach(int id in new[]{0,1,2,5,6}){
            Arrive(id);
            for(int i=0;i<15;i++){Transit(.05f);CameraPose();yield return null;}
            foreach(float hour in new[]{8f,17.5f,19f,22f}){
                lightHour=hour;
                ApplyLighting();
                yield return null;
                capture("Stop"+id+"-"+(int)(hour*100));
            }
        }
    }
    IEnumerator ReviewStreets(Action<string> capture){
        void Check(bool pass,string what){
            if(!pass)Debug.LogError("CHENNAI check failed "+what);
        }
        void View(Vector3 eye,Vector3 focus){
            player=eye;mode=Mode.Fly;Stream(eye,true);CameraPose();
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        }
        Check(stations.Count==113&&terminals.Count==3,"hub count");
        foreach(bool metro in new[]{true,false}){
            var run=railService.Find(v=>v.metro==metro&&v.stops.Count>0);
            Check(run!=null,"matched station stops");
            if(run==null)continue;
            float stop=run.stops[0];
            foreach(float sign in new[]{1f,-1f}){
                run.at=stop-sign*5;run.wait=0;run.sign=sign;run.speed=2;
                for(int i=0;i<200;i++)run.Step(.04f);
                Check(run.at==stop&&run.wait>0&&run.speed==0,"platform dwell");
                run.wait=0;run.Step(.1f);
                Check((run.at-stop)*sign>0,"depart platform");
            }
        }
        Arrive(9,true);var start=player;
        foreach(int id in new[]{9,171,4,5,280,10,282,3,firstDestination-2,-1,-2}){
            Entry entry;
            if(id<0)entry=new Entry(default,id==-1?"Fruit market":"Residence",id==-1?Space.Shop:Space.Home,2);
            else if(!PlaceEntry(id,out entry)){Check(false,"entry "+id);continue;}
            OpenInterior(entry);yield return null;
            capture("Inside"+entry.use);
            if(entry.use==Space.Home){
                feet=V(-2,-4.33f);
                for(int j=0;j<12;j++)IndoorStep(N*.1f);
                Check(feet.z< -3.8f,"coffee table collision");
            }
            feet=V(halfRoom-1.5f,-3.5f);
            for(int j=0;j<74;j++)IndoorStep(.1f*N);
            Check(feet.y>3,"climb "+entry.title);
            for(int j=0;j<74;j++)IndoorStep(-.1f*N);
            Check(feet.y<.01f,"descend "+entry.title);
            CloseInterior();
            Check(player==start&&mode==Mode.Drive,"return to car");
            yield return null;
        }
        var guindy=stations[9];
        player=V(guindy.ex,guindy.ez);
        Check(NearbyEntrance(out var door)&&door.use==Space.Metro,"Guindy entrance");
        Arrive(7,true);start=player;
        Check(Depth(start)==0 && Depth(V(7448,3698))>1 && Depth(V(7448,3698,10))==0,"dry, tank and bridge samples");
        player=V(7942,-50);yaw=90;velocity=12;
        for(int i=0;i<12;i++)WetDrive(.04f);
        Check(velocity<12&&waterDepth>.1f&&!stranded,"shallow drag");
        player=V(7953,-50);Stream(player,true);
        for(int i=0;i<16;i++)WetDrive(.04f);
        CameraPose();
        cam.transform.SetPositionAndRotation(player+V(-5,-6,1.36f),Quaternion.LookRotation(V(5,6,-1)));
        yield return null;capture("Shore");
        player=V(8030,-50);
        for(int i=0;i<160;i++)WetDrive(.04f);
        Check(stranded&&flood>.99f&&submersion>5&&velocity<.5f,"flood and sink");
        Debug.Log($"CHENNAI water depth {waterDepth} submerged {submersion}");
        RecoverVehicle();
        Check(!stranded&&submersion==0&&Depth(player)==0&&(player-start).magnitude<8,"dry recovery");
        foreach(int i in new[]{9,212,184}){
            var s=stations[i];
            var p=V(s.x,s.z,s.mode==2?14:3);
            if(s.mode!=1){
                View(p+Forward(s.angle+58)*46+U*16,p);
                yield return null;capture("Platforms"+i);
            }
            p=V(s.ex,s.ez,2);
            View(p-Forward(s.angle)*9,p);
            yield return null;capture("Entry"+i);
        }
        foreach(var t in terminals.Values){
            var p=V(t.x,t.z,9);
            View(p+Forward(145)*208+U*79,p);
            yield return null;capture("Airport"+t.number);
        }
        foreach(int id in new[]{218,5,7,212,9,13}){
            var p=spots[id].Road;var fwd=Forward(spots[id].angle);
            if(id==5){p=V(7619,3719);fwd=Vector3.left;}
            if(id==218){
                View(V(4220,4497,1.72f),V(4234,4499,2.67f));
                yield return null;capture("Plaza");
            }
            View(p+U*1.75f,p+fwd*17+U*2.3f);
            for(int j=0;j<8;j++)Transit(.05f);
            yield return null;capture("Street"+id);
            if(id==218||id==5){
                int shots=0;
                bool testedDoor=false;
                foreach(var list in facades.Values)foreach(var bay in list){
                    if(shots>=2||!bay.retail||(bay.center-p).sqrMagnitude>135*135)continue;
                    var eye=bay.center+bay.normal*6.1f+U*.38f+Vector3.Cross(U,bay.normal)*1.11f;
                    if(Physics.Linecast(eye,bay.center+bay.normal*.34f)||Physics.CheckSphere(eye,.65f))continue;
                    if(!testedDoor){
                        var old=player;player=bay.bottom+bay.normal*1.65f;
                        testedDoor=NearbyEntrance(out var shop)&&shop.use==Space.Shop;
                        player=old;
                    }
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(bay.center+U*.65f-eye));
                    yield return null;capture("Shop"+id+"-"+shots++);
                }
                Check(testedDoor,"shop doorway "+id);
            }
        }
        foreach(var point in signChecks){
            Check(ReviewSign(point),"direction sign");
            yield return null;capture("Sign"+Mathf.RoundToInt(point.x));
        }
        var lot=V(9112,6027,.04f);
        View(lot+V(0,10,2.18f),lot+U*.8f);
        int slot=-2;
        foreach(var id in new[]{"Compact","Auto","SUV","Taxi","Estate"}){
            var t=NewVehicle(id);t.SetPositionAndRotation(lot+E*(slot++*3.15f),Quaternion.Euler(0,27,0));t.gameObject.SetActive(true);
        }
        yield return null;capture("Vehicles");
        View(lot+V(1,-8,1.8f),lot+U*.8f);
        yield return null;capture("Rear");
        lot+=N*25;slot=-1;
        foreach(var id in new[]{"Hatch","Sedan","SUV"}){
            var t=NewVehicle(id);t.SetPositionAndRotation(lot+E*(slot++*3.42f),Quaternion.Euler(0,-38,0));t.gameObject.SetActive(true);
        }
        View(lot+V(0,7,1.85f),lot+U*.8f);
        yield return null;capture("Cars");
        View(lot+V(0,-8,1.65f),lot+U*.8f);
        yield return null;capture("CarsRear");
    }
}
