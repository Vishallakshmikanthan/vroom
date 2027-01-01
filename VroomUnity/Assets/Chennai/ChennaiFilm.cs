using System.Collections;
using System.IO;
using UnityEngine;

// Offline capture from the shipping camera and driving simulation, one frame per tick.
public sealed partial class Chennai {
#if UNITY_STANDALONE_WIN
    IEnumerator FilmCollection(string folder){
        review=true;hidden=tour=false;SetCursor();
        Directory.CreateDirectory(folder);
        for(int i=0;i<pinID;i++){
            if(!IsDealer(spots[i])||spots[i].dealer!="BMW"||!PlaceEntry(i,out var place))continue;
            OpenInterior(place);OpenDealerBrowser();SetDealerTab(true);
            break;
        }
        if(!dealerBrowsing)throw new InvalidDataException("Missing BMW showroom");
        var end=new WaitForEndOfFrame();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        yield return end;
        for(int i=0;i<dealerRows.Count;i++){
            SelectExhibit(i);
            if(!dealerPreview.sharedMesh)throw new InvalidDataException(dealerRows[i].name);
            dealerScroll.y=Mathf.Max(0,(i-3)*51);
            // Hold the look direction steady across the rapid model changes.
            dealerAngle=208+30f*i/dealerRows.Count;
            PoseExhibit();
            yield return end;
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
            File.WriteAllBytes(Path.Combine(folder,$"{i:0000}.jpg"),image.EncodeToJPG(95));
            Debug.Log($"CATALOGUE {i+1}/{dealerRows.Count} {dealerRows[i].name}");
        }
        Application.Quit();
    }
#endif
    IEnumerator Film(string folder){
        review=hidden=true;tour=false;SetCursor();
        Directory.CreateDirectory(folder);
        Time.captureFramerate=30;
        const float dt=1f/30;
        int frame=0;
        var targetFrame=new RenderTexture(1920,1080,24);
        cam.targetTexture=targetFrame;
        var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        void Checkout(string mesh){
            for(int i=0;i<pinID;i++){
                if(!IsDealer(spots[i])||!PlaceEntry(i,out var place))continue;
                OpenInterior(place);OpenDealerBrowser();SetDealerTab(true);
                SelectExhibit(imports.FindIndex(x=>x.mesh==mesh));
                ChooseExhibit();
                if(!drivingExhibit||loanMesh!=mesh)throw new InvalidDataException(mesh);
                Debug.Log("Driving "+car.name);
                hidden=true;
                return;
            }
            throw new InvalidDataException("No showroom");
        }
        IEnumerator Shot(string name,int frames,float hour,int landmark,int rig=0){
            lightHour=hour;ApplyLighting();
            bool drive=rig!=0;
            if(!drive)Arrive(landmark);
            else{
                Arrive(0,true);
                (player,yaw)=landmark switch{
                    1=>(V(5314.49f,-279.75f),165.814f),  // Rajiv Gandhi IT Expressway
                    2=>(V(-4327,-2435.86f),-124.111f),   // Grand Southern Trunk Road
                    3=>(V(4059.32f,3276.6f),-132.263f), // Anna Salai
                    4=>(V(1716.67f,-3432.47f),-49.725f),// Inner Ring Road
                    _=>(V(5458.22f,-888.32f),-14.128f)
                };
                player+=Forward(yaw)*(landmark==4?260:38);
                Stream(player,true);Physics.SyncTransforms();
                player.y=DeckHeight(player,Forward(yaw),true);
                velocity=rig==5?0:26;
            }
            var start=player;
            var path=Path.Combine(folder,name);
            Directory.CreateDirectory(path);
            for(int i=-12;i<frames;i++){
                float t=Mathf.Max(0,i)/(float)frames;
                if(!drive){
                    if(landmark==napier){
                        var center=spots[napier].Pin+U*4;
                        player=center+Forward(-65+82*t)*Mathf.Lerp(147,105,t)+U*Mathf.Lerp(106,52,t);
                        var rot=Quaternion.LookRotation(center-player).eulerAngles;
                        yaw=rot.y;pitch=rot.x;
                    }else LandmarkView(landmark,1+t*9);
                }else if(i>=0){
                    float prior=velocity;
                    DrivePowertrain(dt,1,0,false);DriveGrip(dt,prior);
                    Move((Forward(yaw)*velocity+carSlide)*dt);
                    wheelTravel+=velocity*dt;
                    orbit=rig==1?0:rig==3?-26+24*t:0;
                }
                Stream(player,false);
                if(landmark!=napier||drive)Transit(dt);
                CameraPose();
                if(drive&&rig!=1&&rig!=3){
                    float a=rig switch {2=>26-44*t,4=>-38+30*t,5=>-155+33*t,6=>165+34*t,_=>-78+67*t};
                    float d=rig switch{5=>3.85f+t*1.5f,6=>5.2f+t*3,7=>5.1f,_=>6.1f-1.2f*t};
                    float up=rig==6?2+8*t:rig==5?.65f:.93f+.34f*t;
                    var eye=player+Forward(yaw+a)*d+U*up;
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(player+U*.72f-eye));
                }
                yield return end;
                if(i<0)continue;
                DrawGreenery();
                cam.Render();
                var old=RenderTexture.active;
                RenderTexture.active=targetFrame;
                tex.ReadPixels(new Rect(0,0,1920,1080),0,0);
                RenderTexture.active=old;
                File.WriteAllBytes(Path.Combine(path,$"{i:D4}.jpg"),tex.EncodeToJPG(96));
                frame++;
            }
            Debug.Log($"FILM {name} {frame} distance={(player-start).magnitude} {street}");
        }
        yield return Shot("orbit",108,17.6f,napier);
        Checkout("Dealer-M4");
        yield return Shot("start",78,17.1f,1,5);
        yield return Shot("bmw",75,9,2,2);
        yield return Shot("m4chase",75,16,1,1);
        yield return Shot("m4side",54,16,3,7);
        yield return Shot("central",60,17.5f,0);
        yield return Shot("temple",45,10,5);
        yield return Shot("church",45,8,4);
        yield return Shot("ripon",45,15,3);
        Checkout("Import-77");
        yield return Shot("audi",72,16,4,4);
        yield return Shot("audichase",72,10,2,3);
        yield return Shot("r8",65,18,0,2);
        yield return Shot("audiwide",60,10,1,6);
        yield return Shot("light",54,16.8f,1);
        yield return Shot("tower",40,8,16);
        yield return Shot("fort",40,15,13);
        yield return Shot("gandhi",45,9,gandhi);
        yield return Shot("stadium",45,17,164);
        yield return Shot("palace",42,9,18);
        Checkout("Import-0");
        yield return Shot("rev",82,9,0,2);
        yield return Shot("rear",62,18.2f,4,5);
        yield return Shot("chase",90,16,2,1);
        yield return Shot("lambo",74,17,3,4);
        yield return Shot("pass",64,9,1,7);
        yield return Shot("away",100,17.7f,4,6);
        yield return Shot("night",65,19,2,3);
        yield return Shot("dusk",85,18.4f,napier);
        Application.Quit();
    }
}
