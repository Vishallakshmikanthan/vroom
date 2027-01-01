using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    IEnumerator ReviewCheckout(string folder){
        review=true;tour=false;hidden=true;
        Directory.CreateDirectory(folder);
        int failed=0,visits=0,rides=0;
        void Check(bool ok,string label){
            if(ok)return;
            failed++;Debug.LogError("CHECKOUT FAILED "+label);
        }
        var seen=new HashSet<string>();
        int last=-1;
        for(int id=0;id<pinID;id++){
            var p=spots[id];
            if(!IsDealer(p)||!PlaceEntry(id,out var entry))continue;
            visits++;last=id;
            for(int stand=0;stand<3;stand++){
                string mesh=ExhibitMesh(p.dealer,stand);
                bool first=seen.Add(mesh);
                if(stand>0&&!first)continue;
                OpenInterior(entry);
                if(stand==0)Check(CheckDealerBrowser(),p.name+" browser");
                OpenDealerBrowser(stand);
                if(first&&mesh=="Dealer-Nexon"){
                    yield return null;CaptureReviewFrame(folder,"Exhibit");
                    if(!Application.isBatchMode){ScreenCapture.CaptureScreenshot(Path.Combine(folder,"Chooser.png"));yield return null;}
                }
                ChooseExhibit();
                Check(!room&&target==id&&mode==Mode.Drive&&car==loan&&loanMesh==mesh,p.name+" delivery "+mesh);
                Check((player-p.Road).magnitude<75,p.name+" far from road "+player);
                Check(SafePlace(player),p.name+" unsafe delivery "+player);
                if(first){
                    var rig=exhibitRigs[car];
                    Check(rig.wheels.Length==(drivingBike?2:4),mesh+" wheels "+rig.wheels.Length);
                    var start=player;
                    for(int j=0;j<32;j++){
                        float prior=velocity;
                        DrivePowertrain(.03f,1,.17f,false);DriveGrip(.03f,prior);
                        Move(Forward(yaw)*velocity*.03f);wheelTravel+=velocity*.03f;
                    }
                    CameraPose();yield return null;
                    Check((start-player).sqrMagnitude>.25f,mesh+" blocked");
                    Check(drivingBike==!SellsCars(p)&&(!drivingBike||Abs(BikeLean)>.1f),mesh+" type or lean");
                    CaptureReviewFrame(folder,mesh);
                    velocity=0;
                    if(ExitCar()){
                        Check(!rig.pilot||!rig.pilot.gameObject.activeSelf,mesh+" rider still seated");
                        Interact(car,true,true,.02f);
                        Check(mode==Mode.Drive&&car==loan&&(!rig.pilot||rig.pilot.gameObject.activeSelf),mesh+" remount");
                        rides++;
                    }
                }
                yield return null;
            }
        }
        Check(visits>=47&&seen.Count==24&&rides>=18,"branch or test drive count");
        Debug.Log($"CHECKOUT branches={visits} vehicle types={seen.Count} remounted={rides}");
        PlaceEntry(last,out var showroom);
        OpenInterior(showroom);OpenDealerBrowser();SetDealerTab(true);
        int rolling=0;
        for(int i=0;i<imports.Count;i++){
            SelectExhibit(i);
            var m=dealerPreview.sharedMesh;
            Check(m&&m.name==imports[i].mesh&&m.bounds.size.y>.45f,imports[i].name+" preview");
            if(i%8==0)yield return null;
            CaptureReviewFrame(folder,"Lot-"+m.name,320,180);
            var spec=MotorFor(m.name,imports[i].name,false,m.bounds.size.z);
            Check(spec.limit>0&&spec.gears>0&&spec.mass>0,m.name+" tuning");
            var audio=new EngineVoice{spec=spec,rpm=spec.redline*.65f,load=.8f,speed=21};
            var wave=new float[8192];
            audio.Read(wave);
            float peak=0;
            foreach(var sample in wave)peak=Max(peak,Abs(sample));
            Check(peak>.001f&&peak<1,m.name+" engine "+peak);
            {
                var rig=MakeShowroomRig(m.name,imports[i].name,dealerRows[i].paint,false);
                if(exhibitRigs[rig].wheels.Length==(m.name=="Import-143"?3:4))rolling++;else Debug.Log("Integrated wheels "+m.name);
                UpdateShowroomRig(rig,.3f,1.3f,true);
                rig.gameObject.SetActive(false);
                ForgetShowroomRig(rig);Destroy(rig.gameObject);
            }
        }
        Check(recentImports.Count<=5,"catalogue cache");
        Debug.Log("CHECKOUT rotating wheel sets "+rolling+" of "+imports.Count);
        SelectExhibit(imports.FindIndex(x=>x.mesh=="Import-0"));
        var picked=dealerRows[dealerChoice].mesh;
        ChooseExhibit();
        Check(drivingExhibit&&loanMesh==picked&&mode==Mode.Drive,"import drive");
        yield return null;CaptureReviewFrame(folder,"Checkout");
        Arrive(432,true);
        weatherMode=WeatherMode.Rain;shower=1;
        for(int i=0;i<30;i++)AdvanceWeather(.5f);
        var model=NewVehicle("Traffic-Nexon");
        model.gameObject.SetActive(true);
        model.SetPositionAndRotation(player+Forward(yaw)*6.6f,Quaternion.Euler(0,yaw+155,0));
        for(int i=0;i<8;i++){CameraPose();yield return null;}
        var focus=model.position+U*.76f;
        var eye=focus-Forward(yaw)*5+U*.94f;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        yield return null;CaptureReviewFrame(folder,"Rain");
        Destroy(model.gameObject);
        Debug.Log($"CHECKOUT COMPLETE imports={imports.Count} errors={failed}");
        Application.Quit(failed==0?0:1);
    }
}
