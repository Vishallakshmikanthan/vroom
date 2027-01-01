using System.Collections;
using System.IO;
using UnityEngine;

// Offline capture from the shipping camera and driving simulation, one frame per tick.
public sealed partial class Chennai {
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
        IEnumerator Shot(int id,int frames,float hour,int drive=0){
            lightHour=hour;ApplyLighting();
            Arrive(id,drive!=0);
            if(drive!=0){
                bool south=drive==2;
                player=south?eastEnd+bridgeRun:westEnd;
                yaw=spots[napier].angle+(south?180:0);
                Move(Forward(yaw)*(drive==3?55:19));
                velocity=24;
            }
            for(int i=-14;i<frames;i++){
                float t=Mathf.Max(0,i)/(float)frames;
                if(drive==0)LandmarkView(id,1+t*8);
                else if(i>=0){
                    float prior=velocity;
                    DrivePowertrain(dt,1,0,false);DriveGrip(dt,prior);
                    Move((Forward(yaw)*velocity+carSlide)*dt);
                    wheelTravel+=velocity*dt;
                    orbit=drive==2?155+24*t:drive==3?-34+34*t:0;
                }
                Stream(player,false);Transit(dt);CameraPose();
                if(drive==2||drive==4){
                    var eye=player+Forward(yaw+(drive==2?30-37*t:-43+27*t))*5.8f+U*1.06f;
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(player+U*.75f-eye));
                }
                yield return end;
                if(i<0)continue;
                DrawGreenery();
                cam.Render();
                var old=RenderTexture.active;
                RenderTexture.active=targetFrame;
                tex.ReadPixels(new Rect(0,0,1920,1080),0,0);
                RenderTexture.active=old;
                File.WriteAllBytes(Path.Combine(folder,$"{frame++:D4}.jpg"),tex.EncodeToJPG(96));

            }
            Debug.Log("Film "+frame+" "+spots[id].name+" "+velocity);
        }
        Checkout("Dealer-M4");
        yield return Shot(napier,36,9,2);
        yield return Shot(0,36,17.5f);
        yield return Shot(napier,36,10,1);
        Checkout("Import-77");
        yield return Shot(napier,36,16,4);
        yield return Shot(5,24,9);
        yield return Shot(4,24,9);
        yield return Shot(napier,36,16,3);
        yield return Shot(1,24,17);
        Checkout("Import-0");
        yield return Shot(napier,48,10,2);
        yield return Shot(napier,24,18.3f);
        yield return Shot(napier,60,16,3);
        yield return Shot(napier,48,19,1);
        Application.Quit();
    }
}
