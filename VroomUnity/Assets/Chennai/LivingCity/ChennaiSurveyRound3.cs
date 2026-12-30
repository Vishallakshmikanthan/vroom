using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using LivingCity;
using UnityEngine;
using TestKey=UnityEngine.InputSystem.Key;

public sealed partial class Chennai {
    IEnumerator SurveyRound3(string folder,Func<TestKey,IEnumerator> Press,Action<bool,string> Check,
        ChennaiStory warned,ChennaiStory quiet,Action<string> Capture){
        const ResidentId m=ResidentId.Madhavan,l=ResidentId.Lakshmi,a=ResidentId.Meenakshi,
            d=ResidentId.Durga,k=ResidentId.Krishna;
        storyFile=Path.Combine(folder,"r3-"+Guid.NewGuid().ToString("N")+".json");
        void Visit(LaneSite site,float hour){
            if(room)CloseInterior();
            story.clockHour=hour;SyncClockFromStory();
            Arrive(Id(site),true);mode=Mode.Walk;
            player=Lane(site).Pin;CameraPose();UpdateFriend(0);UpdateNamedResidents(0);
        }
        bool Present(ResidentId id,LaneSite site){
            var actor=ResidentActor(id).root;
            return actor.gameObject.activeSelf&&placedAt[(int)id]==site&&ResidentClear(actor.position);
        }
        var roots=new HashSet<Transform>();
        foreach(var id in ResidentLines.Cast)roots.Add(ResidentActor(id).root);
        Check(roots.Count==5&&crowd.TrueForAll(w=>!roots.Contains(w.root)),"r3 five unique actors outside the crowd");
        story=warned;
        story.version=2;story.residents=null;SaveStory();
        story=LoadStory(storyFile);
        Check(story.version==ChennaiStory.CurrentVersion&&story.residents.Count==5&&story.Trust(m)==5&&story.m02Choice==M02Choice.Cash,"r3 v2 migration preserves trust and choices");
        story.SleepUntilMorning();SaveStory();story=LoadStory(storyFile);
        Check(story.Talk(m)=="warn"&&story.Offer(m)==InvitationKind.Walk,"r3 friend confides after reload");
        Check(story.Talk(d)=="lost"&&story.Offer(d)==InvitationKind.Rematch,"r3 lost race rematch");
        Visit(LaneSite.Tea,8);
        Check(Present(l,LaneSite.Tea)&&Present(a,LaneSite.Grocery)&&NearbyResident()==l,"r3 morning tea and grocery entrances");
        yield return Press(TestKey.Q);
        Check(sheet==Sheet.Conversation&&story.Memory(l).pending=="cash"&&translation.Contains("150"),"r3 Lakshmi recalls payment");
        var held=npcLakshmi.root.position;
        story.clockHour=13;UpdateNamedResidents(.1f);
        Check(npcLakshmi.root.gameObject.activeSelf&&npcLakshmi.root.position==held,"r3 resident reserved during conversation");
        story.clockHour=8;
        yield return Press(TestKey.Digit1);
        string savedLine=line;
        yield return Press(TestKey.Escape);
        Check(sheet==Sheet.None&&story.Memory(l).heard.Contains("cash"),"r3 interrupt after acknowledgement");
        story=LoadStory(storyFile);
        int previous=story.Memory(l).lastDay;
        story.SleepUntilMorning();Visit(LaneSite.Tea,8);
        yield return Press(TestKey.Q);
        Check(sheet==Sheet.Conversation&&line==savedLine&&story.Memory(l).lastDay==previous+1,"r3 resume exact chat line across day and reload");
        var focus=npcLakshmi.root.position+U*1.37f;
        var eye=focus+E*2.45f+N*.6f;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        Capture("r3-tea-stall");
        yield return Press(TestKey.Enter);
        Check(string.IsNullOrEmpty(LoadStory(storyFile).Memory(l).pending),"r3 polite exit clears saved conversation");
        yield return Press(TestKey.Q);
        Check(story.Memory(l).pending!="cash","r3 one-time reaction consumed");
        yield return Press(TestKey.Digit2);
        Check(sheet==Sheet.Message&&story.clockHour==9,"r3 tea invitation advances clock once");
        yield return Press(TestKey.Enter);
        Visit(LaneSite.Flat,9);
        Check(Present(m,LaneSite.Flat)&&NearbyResident()==m,"r3 morning friend");
        yield return Press(TestKey.Q);yield return Press(TestKey.Digit2);
        var start=friendPos;
        player+=N*4;UpdateFriend(.1f);
        Check(walkingTogether&&friendPos!=start,"r3 companion follows player");
        Visit(LaneSite.Garage,14);
        Check(!walkingTogether&&Present(m,LaneSite.Garage)&&Present(d,LaneSite.Garage)&&
            (friend.root.position-npcDurga.root.position).sqrMagnitude>.75f,"r3 separate garage positions");
        Check(!npcLakshmi.root.gameObject.activeSelf,"r3 no distant tea actor");
        Visit(LaneSite.Stand,10);Check(Present(k,LaneSite.Stand),"r3 morning dispatcher");
        Visit(LaneSite.Mess,20);Check(Present(k,LaneSite.Mess),"r3 dinner at mess");
        Visit(LaneSite.Neighbour,18);Check(Present(a,LaneSite.Neighbour),"r3 neighbour returns after airport");
        Visit(LaneSite.Tea,18);Check(Present(l,LaneSite.Tea),"r3 evening tea");
        var p=npcLakshmi.root.position;
        cam.transform.SetPositionAndRotation(p+E*2+U,Quaternion.LookRotation(-E));
        story.clockHour=13;UpdateNamedResidents(.1f);
        Check(npcLakshmi.root.gameObject.activeSelf,"r3 no departure in view");
        cam.transform.rotation=Quaternion.LookRotation(E);UpdateNamedResidents(.1f);
        Check(!npcLakshmi.root.gameObject.activeSelf,"r3 break between rushes");
        cam.transform.rotation=Quaternion.LookRotation(-E);
        story.clockHour=18;UpdateNamedResidents(.1f);
        Check(!npcLakshmi.root.gameObject.activeSelf,"r3 no arrival in view");
        cam.transform.rotation=Quaternion.LookRotation(E);UpdateNamedResidents(.1f);
        Check(Present(l,LaneSite.Tea),"r3 arrival when camera turns away");
        Visit(LaneSite.Tea,13);
        StartScene(Lane(LaneSite.Tea).Pin,new[]{new SceneBeat("Lakshmi","Vaa","Come in")},null);
        UpdateNamedResidents(.1f);
        Check(Present(l,LaneSite.Tea),"r3 mission scene reserves off-shift speaker");
        SkipScene();
        story.day=5;
        Visit(LaneSite.Marina,21);Check(Present(d,LaneSite.Marina),"r3 Marina meet off road");
        story.AdvanceClock(4);Check(story.Routine(d)==LaneSite.Marina,"r3 meet spans midnight");
        Visit(LaneSite.Marina,21);Check(!npcDurga.root.gameObject.activeSelf,"r3 alternate night off");
        story=quiet;
        var first=story.Talk(l);
        Check(!ResidentLines.IsReaction(first),"r3 no early tab reaction");
        story.SleepUntilMorning();SaveStory();story=LoadStory(storyFile);
        Check(story.Talk(l)=="credit"&&story.Talk(a)=="auto"&&story.Talk(a,true)=="tab","r3 credit overrides small talk and neighbour remembers both outcomes");
        Check(story.Talk(m)=="quiet"&&story.Offer(m)==InvitationKind.None,"r3 silence changes friendship");
        Check(story.Talk(m,true).StartsWith("m.d"),"r3 friend keeps his distance in later chats");
        Check(story.Talk(d)=="won"&&story.Offer(d)==InvitationKind.Rematch,"r3 winner earns rematch");
        Visit(LaneSite.Garage,10);
        yield return Press(TestKey.Q);yield return Press(TestKey.Digit2);
        Check(inMarinaRace&&raceIsPractice,"r3 accept rematch");
        if(inMarinaRace){CompleteMarinaRace(false);yield return Press(TestKey.Enter);}
        Check(story.m04Outcome==M04Outcome.Won,"r3 rematch preserves win");
        story.Fare(60);story.OnM03FareCancelled();
        Check(story.Trust(k)==2&&story.Offer(k)!=InvitationKind.Referral,"r3 cancellation earns no trust");
        story.Fare(60);Visit(LaneSite.Mess,20);
        yield return Press(TestKey.Q);
        Check(story.Memory(k).pending=="reliable","r3 referral after three fares");
        yield return Press(TestKey.Digit2);yield return Press(TestKey.Enter);
        story=LoadStory(storyFile);story.OnM03FareCancelled();
        Check(story.Fare(60)==110&&story.Fare(60)==60&&!story.BookReferral(),"r3 referral survives cancellation and pays once");
        story=new ChennaiStory();story.Answer();story.Meet();story.Breakfast();
        Visit(LaneSite.Grocery,9);
        yield return Press(TestKey.Q);yield return Press(TestKey.Digit2);
        Check(sheet==Sheet.AirportOffer,"r3 airport request while shopping");
        yield return Press(TestKey.Digit1);UpdateNamedResidents(0);
        Check(!npcMeenakshi.root.gameObject.activeSelf,"r3 no duplicate neighbour while aboard");
        story.CompleteAirport();
        Check(story.Talk(a)=="flight","r3 thanks for completed ride");
        story=new ChennaiStory();
        foreach(var id in ResidentLines.Cast){
            var pool=new HashSet<string>();
            for(int i=0;i<3;i++){
                pool.Add(story.Talk(id));
                pool.Add(story.Talk(id,true));
                story.Memory(id).FinishLine();
            }
            Check(pool.Count==6&&pool.Contains(story.Talk(id)),"r3 greetings and chats cycle "+id);
        }
        sheet=Sheet.None;SaveStory();
    }
}
