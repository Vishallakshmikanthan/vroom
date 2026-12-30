using TestKey=UnityEngine.InputSystem.Key;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.IO;
using System;

public sealed partial class Chennai {
    // Hidden batch players cannot capture a desktop back buffer.
    void CaptureReviewFrame(string folder,string name){
        var texture=RenderTexture.GetTemporary(1280,720,24);
        var previous=RenderTexture.active;
        var targetBefore=cam.targetTexture;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=texture;cam.Render();RenderTexture.active=texture;
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        }finally{
            RenderTexture.active=previous;cam.targetTexture=targetBefore;
            Destroy(image);RenderTexture.ReleaseTemporary(texture);
        }
    }
    // Standalone regression run. Never read or write the player's checkpoint.
    IEnumerator Survey(string folder){
        review=true;tour=false;
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"test-"+Guid.NewGuid().ToString("N")+".json");
        int failed=0;
        void Check(bool ok,string name){
            if(!ok){failed++;Debug.LogError("LIVING FAIL "+name);}
            else Debug.Log("LIVING PASS "+name);
        }
        // A hidden standalone test window can lose focus during startup.
        // Keep its synthetic device active for the duration of this test only.
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        IEnumerator Press(TestKey k){
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
            yield return null;
            if(!keyboard[k].wasPressedThisFrame){
                Check(false,"synthetic key "+k);
                Application.Quit(1);yield break;
            }
            if(!StoryInput(keyboard,.016f)&&room)InteriorInput(keyboard,null);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }
        void Capture(string name)=>CaptureReviewFrame(folder,name);
        bool Go(Vector3 p){
            for(int j=0;j<500&&Flat(p-player).magnitude>.19f;j++){
                var old=player;Move(Flat(p-player).normalized*.18f);
                if(old==player)break;
            }
            return Flat(p-player).magnitude<.2f;
        }
        BeginStory(file);
        yield return null;
        Check(AtFlat&&story.CanCall&&!tour&&mode==Mode.Walk,"fresh flat");
        Capture("flat");
        StoryInput(keyboard,19);
        Check(story.invitation==Invitation.Missed&&LoadStory(file).CanCall,"unanswered timeout");
        story=new ChennaiStory();ringTime=18;
        yield return Press(TestKey.P);yield return Press(TestKey.U);
        Check(sheet==Sheet.Call&&!story.english,"subtitles");
        yield return Press(TestKey.U);yield return Press(TestKey.Enter);
        Check(story.invitation==Invitation.Meet,"answer first call");
        story=new ChennaiStory();
        yield return Press(TestKey.Tab);
        Check(avatar.root.gameObject.activeSelf&&cam.transform.position.y>InteriorY,"indoor third person");
        yield return Press(TestKey.Tab);
        yield return Press(TestKey.O);
        yield return Press(TestKey.E);
        Check(!room&&story.invitation==Invitation.Missed&&LoadStory(file)?.CanCall==true,"decline and leave");
        Capture("lane");
        yield return Press(TestKey.Tab);
        Check(!avatar.root.gameObject.activeSelf&&!Physics.CheckSphere(cam.transform.position,.1f),"walking eye clear");
        yield return Press(TestKey.Tab);
        Check(Go(V(8055,6756))&&Go(V(8051.3f,6679))&&Go(Lane(LaneSite.Tea).Pin),"walk to tea without a quest");
        yaw=-90;CameraPose();yield return null;Capture("stall");
        yaw=155;
        Check(Go(V(8051.3f,6679))&&Go(V(8055,6756))&&Go(Lane(LaneSite.Flat).Pin),"walk home");
        Check(NearbyEntrance(out var door)&&door.place==Lane(LaneSite.Flat),"flat door");
        if(door.title==null){Application.Quit(1);yield break;}
        OpenInterior(door);
        yield return Press(TestKey.P);yield return Press(TestKey.Escape);
        Check(room&&story.CanCall,"back closes only the call");
        yield return Press(TestKey.P);yield return Press(TestKey.Enter);yield return Press(TestKey.E);
        Check(MeetHere&&story.invitation==Invitation.Meet&&friend.root.gameObject.activeSelf,"callback and meet");
        Capture("meeting");
        yield return Press(TestKey.E);yield return Press(TestKey.Enter);
        Check(story.invitation==Invitation.Breakfast&&story.introduced,"breakfast available");
        yield return null;
        Check(Go(V(8055,6756))&&Go(V(8051.3f,6679))&&Go(Lane(LaneSite.Tea).Pin),"walk after invitation");
        UpdateFriend(.016f);
        Check(friendPos==TeaSeat&&NearSite()==LaneSite.Tea,"friend waits at stall");
        GoHome();CloseInterior();
        Check(Go(V(8061.3f,6757.74f))&&ClosestDoor()==car,"walk to sedan");
        Interact(car,true,true,.016f);
        Check(mode==Mode.Drive&&car==starter,"enter car");
        ViewKey();
        Check(car.GetComponent<Renderer>().forceRenderingOff&&!Physics.CheckSphere(cam.transform.position,.1f),"sedan driver eye clear");
        Capture("sedan");
        ViewKey();
        Check(!car.GetComponent<Renderer>().forceRenderingOff,"sedan exterior restored");
        Directions(Id(LaneSite.Tea));
        Check(routing,"breakfast route");
        foreach(var p in network.path){
            if(!Go(p)){Check(false,"drive to tea "+player+" towards "+p);break;}
        }
        CameraPose();UpdateFriend(.016f);
        Check(ExitCar()&&friendPos==TeaSeat,"drive to tea and reunite");
        Check(Go(Lane(LaneSite.Tea).Pin)&&NearSite()==LaneSite.Tea,"reach tea door");
        if(NearSite()!=LaneSite.Tea)player=Lane(LaneSite.Tea).Pin;
        yield return Press(TestKey.E);yield return Press(TestKey.Enter);
        Check(room&&story.atTea&&story.Has(Benefit.Meal)&&friend.root.gameObject.activeSelf,"breakfast complete");
        Capture("breakfast");
        story=LoadStory(file);
        GoHome(story.atTea);
        Check(NearSite()==LaneSite.Tea&&story.invitation==Invitation.Finished,"reload at tea");
        foreach(LaneSite site in Enum.GetValues(typeof(LaneSite))){
            var s=Lane(site);
            var d=s.Road-s.Pin;
            Check(!Physics.CheckCapsule(s.Pin+U*.4f,s.Pin+U*1.55f,.34f)&&Depth(s.Pin)<.1f&&
                !Physics.SphereCast(s.Pin+U,.34f,d,out _,d.magnitude)&&
                !Physics.CheckBox(s.Road+U,V(1.05f,2.5f,.91f),Quaternion.Euler(0,s.angle,0))&&
                network.Find(Lane(LaneSite.Flat).Road,s.Road,default),"access "+site);
        }
        Arrive(Id(LaneSite.Flat),true);
        Directions(Id(LaneSite.Marina));
        Check(routing,"Marina directions");
        int i=0;
        foreach(var p in network.path){
            if(Flat(p-player).magnitude<.2f)continue;
            yaw=Quaternion.LookRotation(p-player).eulerAngles.y;
            if(!Go(p)){Check(false,"Marina drive "+player+" towards "+p);break;}
            if(i++%10==0){Stream(player,true);Physics.SyncTransforms();CameraPose();yield return null;}
        }
        Check(Flat(player-Lane(LaneSite.Marina).Road).magnitude<22,"Marina finish");
        OpenGuide();query="Madhava Lane";Search();Check(found.Count==4,"lane map search");map=false;
        nearPerson=0;OfferRide();int cash=story.cash;
        if(passenger>=0){player=spots[drop].Road;velocity=0;RiderImpacts(.04f);}
        Check(story.cash>cash&&passenger<0,"fare");
        void StandBy(LaneSite site){
            Arrive(Id(site),true);mode=Mode.Walk;player=Lane(site).Pin;CameraPose();
        }
        foreach(var c in new[]{Career.Business,Career.Underworld,Career.Racing}){
            StandBy(LaneSite.Stand);yield return Press(TestKey.E);
            yield return Press(c==Career.Business?TestKey.Digit1:c==Career.Racing?TestKey.Digit2:TestKey.Digit3);
            Check(story.job==c,"begin "+c);
            if(c==Career.Racing){
                Arrive(Id(LaneSite.Garage),true);yield return Press(TestKey.Y);
                Check(InTrial,"trial started");
                Arrive(Id(LaneSite.Marina),true);
                Check(!story.carrying&&!story.Finished(c),"spawn does not win trial");
                Arrive(Id(LaneSite.Garage),true);yield return Press(TestKey.Y);
                TrialTick(121);Check(!InTrial&&!story.Finished(c),"timeout and retry");
                yield return Press(TestKey.Enter);yield return Press(TestKey.Y);
                for(int leg=0;leg<2;leg++){
                    foreach(var p in network.path.ToArray()){
                        if(Flat(p-player).magnitude<.2f)continue;
                        yaw=Quaternion.LookRotation(p-player).eulerAngles.y;
                        if(!Go(p)){Check(false,"trial drive "+player+" towards "+p);break;}
                        TrialTick(1.2f);
                        if(!InTrial||leg==0&&passedFuel)break;
                    }
                }
            }else{
                StandBy(story.Objective.Value);yield return Press(TestKey.E);yield return Press(TestKey.Enter);
                Check(story.carrying&&LoadStory(file).carrying,"saved delivery "+c);
                StandBy(story.Objective.Value);yield return Press(TestKey.E);
            }
            Check(story.Finished(c)&&!story.Start(c)&&LoadStory(file).Finished(c),"ending "+c);
            yield return Press(TestKey.Enter);
        }
        story.useGT=true;GoHome();CloseInterior();ReturnCar();ViewKey();
        Check(car==gt&&gt.GetComponent<Renderer>().forceRenderingOff&&!Physics.CheckSphere(cam.transform.position,.1f),"GT driver eye clear");
        Capture("gt");
        ViewKey();
        Check(!gt.GetComponent<Renderer>().forceRenderingOff,"GT exterior restored");
        Check(story.Buy(Benefit.Shower)&&story.Buy(Benefit.Bills)&&story.Fare(50)==75,"fare perks");
        Check(story.Buy(Benefit.Fuel)&&!story.Buy(Benefit.Fuel),"fuel bonus once");
        story.PayOnce("survey:empty",-story.cash);yield return Press(TestKey.Home);yield return Press(TestKey.Enter);
        Check(AtFlat&&story.cash==0,"free trip home");
        Check(LoadStory(file+".bak")?.HasKeys==true,"backup retained");
        var skip=new ChennaiStory();skip.Miss();skip.introduced=true;
        Check(skip.Start(Career.Business)&&skip.CanCall&&skip.cash==500,"work without breakfast");
        yield return SurveyRound2(folder,keyboard,Press,Check,Capture,false);
        yield return SurveyRound2(folder,keyboard,Press,Check,Capture,true);
        yield return SurveyCity(folder,keyboard,Press,Check,Capture);
        if(room)CloseInterior();
        foreach(var q in new[]{Lane(LaneSite.Flat).Pin,V(8316,6467),V(8891,6027)}){
            player=q;Stream(q,true);Physics.SyncTransforms();CameraPose();
            var samples=new float[80];
            for(int j=-30;j<samples.Length;j++){
                Transit(.016f);UpdateFriend(.016f);UpdateNamedResidents(.016f);CityTick(.016f);CameraPose();yield return null;
                if(j>=0)samples[j]=Time.unscaledDeltaTime*1000;
            }
            Array.Sort(samples);Debug.Log("PROFILE "+q+" p95 "+samples[75]+" memory "+UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
        }
        InputSystem.RemoveDevice(keyboard);
        Debug.Log("LIVING COMPLETE failures="+failed);Application.Quit(failed==0?0:1);
    }
}
