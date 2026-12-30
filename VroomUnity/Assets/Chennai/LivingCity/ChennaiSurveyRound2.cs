using TestKey=UnityEngine.InputSystem.Key;
using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections;
using System.IO;

public sealed partial class Chennai {
    IEnumerator SurveyRound2(string folder,Keyboard keyboard,Func<TestKey,IEnumerator> Press,Action<bool,string> Check,Action<string> Capture,bool resume){
        void StandBySite(LaneSite site){
            if(room)CloseInterior();
            Arrive(Id(site),true);
            mode=Mode.Walk;
            player=Lane(site).Pin;
            CameraPose();
            UpdateFriend(0);
            UpdateNamedResidents(0);
        }

        // 1. Mission catalog & Blender LivingProps verification
        Check(MissionCatalog.Validate(out _),"r2 catalog valid");
        Check(livingPropsLoaded&&raceGateProp!=null&&parcelProp!=null&&groceryProp!=null,"r2 blender props loaded");
        Check(npcLakshmi!=null&&npcMeenakshi!=null&&npcDurga!=null&&npcKrishna!=null&&npcVikram!=null,"r2 named residents");

        // Fresh Round 2 save file A (Branch: M02 Cash, M03 FuelBonus, M04 Lost->Story Advances, M05 WarnedFriend)
        string fileA=Path.Combine(folder,"r2-branchA-"+Guid.NewGuid().ToString("N")+".json");
        storyFile=fileA;sheet=Sheet.None;nextRing=8;incoming="";StopLine();
        story=new ChennaiStory();
        story.EnsureInitialized();
        SaveStory();
        SyncClockFromStory();
        GoHome(false);

        // 2. M01 with cutscene SKIP (Space) applies exact same state & unlocks M02 + Airport + Hangout
        yield return Press(TestKey.P);
        yield return Press(TestKey.Enter); // Answer call
        yield return Press(TestKey.E);     // Leave flat
        Check(MeetHere,"r2 m01 outside flat");
        yield return Press(TestKey.E);     // Starts M01 meet cutscene
        Check(InCutscene,"r2 m01 cutscene active");
        yield return Press(TestKey.Space); // Skip cutscene!
        Check(cutsceneSkippedLast&&!InCutscene&&story.invitation==Invitation.Breakfast&&story.introduced,"r2 m01 skip meet applies state");
        StandBySite(LaneSite.Tea);
        yield return Press(TestKey.E);     // Starts M01 breakfast cutscene
        yield return Press(TestKey.Space); // Skip breakfast cutscene!
        Check(story.StateOf(MissionId.M01_Breakfast)==MissionState.Completed
            &&story.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Available
            &&story.StateOf(MissionId.Side_AirportRequest)==MissionState.Available
            &&story.StateOf(MissionId.Act_TeaHangout)==MissionState.Available,"r2 m01 skip breakfast unlocks chapter");
        if(room)CloseInterior();

        // 3. M02 Closed Shop recovery (23:00 -> reserved -> sleep to morning -> collect!)
        StandBySite(LaneSite.Tea);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip M02 briefing
        Check(story.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Active&&story.StepOf(MissionId.M02_TeaKadaiTalks)==1,"r2 m02 active");
        Check(groceryProp.gameObject.activeSelf,"r2 m02 grocery prop visible");
        player=Lane(LaneSite.Grocery).Pin+E*2.8f;yaw=-90;pitch=8;CameraPose();yield return null;Capture("r2_m02_grocery");
        story.clockHour=23f;SyncClockFromStory();
        StandBySite(LaneSite.Grocery);
        yield return Press(TestKey.E);     // Shop closed!
        yield return Press(TestKey.Enter); // Dismiss notice
        Check(story.m02OrderReserved&&story.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Active&&story.StepOf(MissionId.M02_TeaKadaiTalks)==1,"r2 m02 closed shop reserves order");
        GoHome(false);
        yield return Press(TestKey.Digit1); // Sleep to Day 2 08:00
        yield return Press(TestKey.Enter);
        Check(story.day==2&&story.IsShopOpen(story.clockHour),"r2 sleep advances day and reopens shop");
        StandBySite(LaneSite.Grocery);
        yield return Press(TestKey.E);     // Collect grocery now that shop is open!
        yield return Press(TestKey.Enter);
        Check(!story.m02OrderReserved&&story.StepOf(MissionId.M02_TeaKadaiTalks)==2,"r2 m02 reopened collect succeeds");

        // 4. M02 Branch A (Cash) + skip cutscene lands on Choice (never skips decision) + no double reward + reload
        int cashBeforeM02=story.cash;
        StandBySite(LaneSite.Tea);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip intro -> must open M02Choice sheet!
        Check(sheet==Sheet.M02Choice,"r2 m02 skip preserves choice sheet");
        yield return Press(TestKey.Digit1); // Take Rs 150 cash
        yield return Press(TestKey.Enter);
        Check(story.m02Choice==M02Choice.Cash&&story.cash==cashBeforeM02+150,"r2 m02 cash paid");
        Check(!story.CommitM02(M02Choice.Cash)&&!story.PayOnce("m02:Cash",150)&&story.cash==cashBeforeM02+150,"r2 m02 duplicate reward blocked");
        var reloadM02A=LoadStory(fileA);
        Check(reloadM02A!=null&&reloadM02A.m02Choice==M02Choice.Cash&&reloadM02A.StateOf(MissionId.M02_TeaKadaiTalks)==MissionState.Completed,"r2 m02 cash survives reload");

        // 5. M02 Branch B (Neighbour Tab) + reload + next-day recall on separate save file B
        string fileB=Path.Combine(folder,"r2-branchB-"+Guid.NewGuid().ToString("N")+".json");
        var altStory=new ChennaiStory();
        altStory.Answer();altStory.Meet();altStory.Breakfast();
        altStory.StartM02();
        Check(altStory.TryCollectM02(10f),"r2 m02b collect");
        int altCash=altStory.cash;
        Check(altStory.CommitM02(M02Choice.NeighbourTab)&&altStory.cash==altCash&&altStory.trustMeenakshi>=2,"r2 m02b tab goodwill");
        File.WriteAllText(fileB,JsonUtility.ToJson(altStory,true));
        var reloadM02B=LoadStory(fileB);
        Check(reloadM02B!=null&&reloadM02B.m02Choice==M02Choice.NeighbourTab,"r2 m02b tab survives reload");
        reloadM02B.SleepUntilMorning();
        Check(reloadM02B.m02RecalledNextDay&&reloadM02B.messages.Exists(m=>m.id=="m02_nextday"&&m.english.Contains("tab")),"r2 m02b next day recall");

        if(resume)story=reloadM02A;
        story.EnsureInitialized();SyncClockFromStory();
        Check(story.StateOf(MissionId.M03_PetrolKaasu)==MissionState.Available,resume?"B6 resume chapter from paid grocery save":"B6 continue without reload");
        // 6. M03 Petrol Kaasu: cancelled fare recovery (X) -> rebook -> dropoff -> fuel bonus choice + reload
        StandBySite(LaneSite.Stand);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip Krishna briefing
        Check(story.StateOf(MissionId.M03_PetrolKaasu)==MissionState.Active&&story.StepOf(MissionId.M03_PetrolKaasu)==1,"r2 m03 active");
        Arrive(Id(LaneSite.Stand),true);
        nearPerson=0;OfferRide();
        Check(passenger>=0&&story.StepOf(MissionId.M03_PetrolKaasu)==2,"r2 m03 fare booked");
        EndFare(false); // Simulate X cancelling fare!
        Check(passenger<0&&story.StateOf(MissionId.M03_PetrolKaasu)==MissionState.Active&&story.StepOf(MissionId.M03_PetrolKaasu)==1,"r2 m03 cancelled fare recoverable");
        nearPerson=0;OfferRide();
        Check(passenger>=0&&story.StepOf(MissionId.M03_PetrolKaasu)==2,"r2 m03 fare rebooked");
        int preFareCash=story.cash;
        player=spots[drop].Road;velocity=0;RiderImpacts(.04f);
        Check(story.cash>preFareCash&&story.StepOf(MissionId.M03_PetrolKaasu)==3,"r2 m03 fare paid via wallet and advanced to fuel");
        StandBySite(LaneSite.Fuel);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space);
        Check(sheet==Sheet.M03Choice,"r2 m03 fuel choice sheet");
        yield return Press(TestKey.Digit1); // Fuel bonus
        yield return Press(TestKey.Enter);
        Check(story.m03Choice==M03Choice.FuelBonus&&story.Has(Benefit.Fuel)&&story.StateOf(MissionId.M03_PetrolKaasu)==MissionState.Completed&&story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Available,"r2 m03 fuel bonus complete");
        // Verify KeepCash branch on pure model as well
        var m03Keep=new ChennaiStory();m03Keep.Answer();m03Keep.Meet();m03Keep.Breakfast();
        m03Keep.StartM02();m03Keep.TryCollectM02(9f);m03Keep.CommitM02(M02Choice.Cash);
        m03Keep.StartM03();m03Keep.Fare(90);
        int keepBefore=m03Keep.cash;
        Check(m03Keep.CommitM03(M03Choice.KeepCash)&&m03Keep.cash==keepBefore+80,"r2 m03 keep cash option");

        // 7. M04 Marina Midnight: early arrival time skip + 4-gate connectivity + teleport anti-cheat + LOSS advances story + reload
        story.clockHour=10f;SyncClockFromStory();
        StandBySite(LaneSite.Garage);
        yield return Press(TestKey.E);
        Check(sheet==Sheet.M04TimeSkip,"r2 m04 daytime offers time skip");
        yield return Press(TestKey.Digit1); // Skip to 20:00
        yield return Press(TestKey.Space);  // Skip Durga's night briefing
        Check(story.IsNight(story.clockHour)&&story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Active&&story.StepOf(MissionId.M04_MarinaMidnight)==1,"r2 m04 time skip and briefing");
        // Verify road connectivity across all 4 Marina Midnight loop gates
        var prevNode=Lane(LaneSite.Marina).Road;
        bool loopConnected=true;
        for(int g=0;g<MarinaLoopGates.Length;g++){
            if(!network.Find(prevNode,MarinaLoopGates[g],default))loopConnected=false;
            prevNode=MarinaLoopGates[g];
        }
        Check(loopConnected,"r2 m04 marina loop road connectivity");
        Arrive(Id(LaneSite.Marina),true);
        yield return Press(TestKey.Y);
        Check(inMarinaRace&&raceGateProp.gameObject.activeSelf&&rivalCar.gameObject.activeSelf,"r2 m04 race started with gate and rival");
        player=MarinaLoopGates[0]-Forward(12)*18f;yaw=12;CameraPose();Stream(player,true);Physics.SyncTransforms();yield return null;
        Capture("r2_m04_gate");
        // Teleport/spawn anti-cheat suspends race cleanly
        Arrive(Id(LaneSite.Marina),true);
        Check(!inMarinaRace&&story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Suspended&&story.m04Outcome==M04Outcome.None,"r2 m04 spawn suspends race");
        // Start again and LOSE race -> still unlocks Practice & M05 and survives reload!
        yield return Press(TestKey.Y);
        Check(inMarinaRace,"r2 m04 restarted from suspended");
        CompleteMarinaRace(false);
        yield return Press(TestKey.Space); // Skip loss scene
        Check(story.m04Outcome==M04Outcome.Lost&&story.StateOf(MissionId.M04_MarinaMidnight)==MissionState.Completed
            &&story.StateOf(MissionId.Act_RacePractice)==MissionState.Available
            &&story.StateOf(MissionId.M05_WrongParcel)==MissionState.Available,"r2 m04 loss opens practice and advances to m05");
        var reloadM04Loss=LoadStory(fileA);
        Check(reloadM04Loss!=null&&reloadM04Loss.m04Outcome==M04Outcome.Lost&&reloadM04Loss.StateOf(MissionId.M05_WrongParcel)==MissionState.Available,"r2 m04 lost race survives reload");
        // Also verify WIN outcome survives reload
        var m04Win=new ChennaiStory();m04Win.Answer();m04Win.Meet();m04Win.Breakfast();
        m04Win.StartM02();m04Win.TryCollectM02(9f);m04Win.CommitM02(M02Choice.Cash);
        m04Win.StartM03();m04Win.Fare(90);m04Win.CommitM03(M03Choice.KeepCash);
        m04Win.BriefM04(20f);m04Win.StartM04Race(20f);m04Win.FinishM04(true,94.5f);
        Check(m04Win.m04Outcome==M04Outcome.Won&&m04Win.respectDurga>=2&&m04Win.bestLapSeconds>90f,"r2 m04 win earns respect");

        // Verify radio does NOT spoil M05 before M05 is completed!
        Check(!story.ActiveRadioBulletinId().StartsWith("rj_m05",StringComparison.Ordinal),"r2 radio no premature m05 spoiler");

        // 8. M05 Wrong Parcel: Branch A (WarnedFriend) + wreck checkpoint retry + evade + reload
        StandBySite(LaneSite.Stand);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip Vikram briefing
        Check(story.StateOf(MissionId.M05_WrongParcel)==MissionState.Active&&story.StepOf(MissionId.M05_WrongParcel)==1,"r2 m05 started");
        StandBySite(LaneSite.Garage);
        Check(parcelProp.gameObject.activeSelf,"r2 m05 parcel prop visible");
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip discovery scene -> must land on M05Branch decision!
        Check(sheet==Sheet.M05Branch,"r2 m05 skip preserves branch choice");
        yield return Press(TestKey.Digit1); // Warn Madhavan!
        Check(inPursuit&&pursuerCar.gameObject.activeSelf&&story.m05Branch==M05Branch.WarnedFriend&&story.m05CheckpointSaved,"r2 m05 warn friend starts pursuit");
        orbit=180;CameraPose();yield return null;Capture("r2_m05_pursuit");orbit=0;CameraPose();
        // Simulate wreck (3 heavy collisions) -> CheckpointRetry sheet -> Enter restores cleanly!
        OnLivingCollision(12f);OnLivingCollision(12f);OnLivingCollision(12f);
        Check(sheet==Sheet.CheckpointRetry&&!inPursuit,"r2 m05 wreck opens checkpoint retry");
        yield return Press(TestKey.Enter);
        Check(inPursuit&&story.m05Branch==M05Branch.WarnedFriend&&story.StepOf(MissionId.M05_WrongParcel)==2,"r2 m05 checkpoint retry resumes pursuit");
        // Drive 200 m away to evade pursuer cleanly
        player=Lane(LaneSite.Fuel).Road;mode=Mode.Drive;velocity=18f;
        for(int k=0;k<40&&inPursuit;k++)UpdateM05Pursuit(.2f);
        Check(!inPursuit&&story.StepOf(MissionId.M05_WrongParcel)==3&&story.M05ContactSite==LaneSite.Tea,"r2 m05 evade unlocks branch contact");
        StandBySite(LaneSite.Tea);
        yield return Press(TestKey.E);
        yield return Press(TestKey.Space); // Skip wrap-up scene
        Check(story.StateOf(MissionId.M05_WrongParcel)==MissionState.Completed&&story.followUpLead.Contains("Cooperative"),"r2 m05 warn branch complete");
        var reloadM05A=LoadStory(fileA);
        Check(reloadM05A!=null&&reloadM05A.m05Branch==M05Branch.WarnedFriend&&reloadM05A.StateOf(MissionId.M05_WrongParcel)==MissionState.Completed,"r2 m05 warn branch survives reload");

        // 9. M05 Branch B (ProtectedClient) survives reload with different trust, contact & lead
        string fileC=Path.Combine(folder,"r2-branchC-"+Guid.NewGuid().ToString("N")+".json");
        var branchB=new ChennaiStory();
        branchB.Answer();branchB.Meet();branchB.Breakfast();
        branchB.StartM02();branchB.TryCollectM02(9f);branchB.CommitM02(M02Choice.NeighbourTab);
        branchB.StartM03();branchB.Fare(80);branchB.CommitM03(M03Choice.KeepCash);
        branchB.BriefM04(20f);branchB.StartM04Race(20f);branchB.FinishM04(true,99f);
        branchB.StartM05();branchB.CommitM05Decision(M05Branch.ProtectedClient);
        Check(branchB.M05ContactSite==LaneSite.Fuel&&branchB.standingVikram>0&&branchB.followUpLead.Contains("Harbour"),"r2 m05 protect client branch state");
        branchB.OnM05Evaded();branchB.CompleteM05();
        File.WriteAllText(fileC,JsonUtility.ToJson(branchB,true));
        var reloadM05B=LoadStory(fileC);
        Check(reloadM05B!=null&&reloadM05B.m05Branch==M05Branch.ProtectedClient&&reloadM05B.followUpLead.Contains("Harbour"),"r2 m05 protect client survives reload");

        // 10. Chapter 1 Payoff (morning after M05) — works even with radio OFF!
        story.radioOn=false;SaveStory();
        GoHome(false);
        yield return Press(TestKey.Digit1); // Sleep to morning after M05
        yield return Press(TestKey.Enter);
        Check(story.chapterPayoffDelivered&&story.m02RecalledNextDay,"r2 chapter payoff triggered next morning");
        Check(story.messages.Exists(m=>m.id=="payoff_friend"&&m.english.Contains("warning")),"r2 payoff friend message matches branch");
        Check(story.messages.Exists(m=>m.id=="payoff_lead"&&m.english.Contains(story.followUpLead)),"r2 payoff lead available by phone without radio");
        Check(story.LedgerValid()&&story.chapterPayoffDelivered,resume?"B6 resumed chapter payoff":"B6 fresh chapter payoff");
        if(!resume)yield break;
        ToggleRadio(); // Turn Madras Meter FM ON
        Check(story.ActiveRadioBulletinId()=="rj_m05_warned"&&!radioSub.Contains("Arjun"),"r2 payoff rj bulletin avoids naming player");

        // 11. Practice Mode Replay Isolation (never mutates main save cash, choices, or file on disk!)
        string diskBeforePractice=File.ReadAllText(fileA);
        int mainCash=story.cash;
        var mainM02=story.m02Choice;
        Check(BeginPracticeReplay(MissionId.M02_TeaKadaiTalks)&&practiceMode,"r2 practice replay started");
        story.StartM02();story.TryCollectM02(10f);story.CommitM02(M02Choice.NeighbourTab);story.cash+=999;
        SaveStory(); // Must be a strict no-op in practice mode!
        Check(File.ReadAllText(fileA)==diskBeforePractice,"r2 practice replay does not touch save file");
        EndPracticeReplay();
        Check(!practiceMode&&story.cash==mainCash&&story.m02Choice==mainM02,"r2 practice replay restores main save cleanly");

        // 12. Chapter 1 Activities: Airport (completed & missed), Parcel Job, Grocery Run, Tea Hangout, Night Drive, Race Practice
        // 12a. Missed appointment recovery on fresh post-M01 state
        var missAir=new ChennaiStory();missAir.Answer();missAir.Meet();missAir.Breakfast();
        missAir.SleepUntilMorning();
        Check(missAir.airportOutcome==AirportOutcome.DeclinedOrMissed&&missAir.messages.Exists(m=>m.id=="s01_missed"),"r2 airport missed appointment recovery");
        // 12b. Complete Airport Request on a clean active state
        story.airportOutcome=AirportOutcome.None;story.GetRecord(MissionId.Side_AirportRequest).state=MissionState.Available;
        StandBySite(LaneSite.Neighbour);
        yield return Press(TestKey.E);
        Check(sheet==Sheet.AirportOffer,"r2 airport offer sheet");
        yield return Press(TestKey.Digit1);
        Check(story.StateOf(MissionId.Side_AirportRequest)==MissionState.Active&&story.TrackedIsAirport(),"r2 airport accepted");
        int cashBeforeAir=story.cash;
        Arrive(airportSpotId,true);velocity=0;UpdateSideActivities(.05f);
        Check(story.airportOutcome==AirportOutcome.None&&story.cash==cashBeforeAir,"r7 spawning cannot complete airport drop");
        for(int i=10;i>=0;i--){player=spots[airportSpotId].Road+N*(3*i);velocity=10;UpdateSideActivities(.3f);}
        velocity=0;UpdateSideActivities(.05f);
        Check(story.airportOutcome==AirportOutcome.Completed&&story.cash==cashBeforeAir+300,"r2 airport completed and paid");
        yield return Press(TestKey.Enter);
        // 12c. Repeatable Parcel Job & Grocery Favour
        int cashPreAct=story.cash;
        Check(story.StartParcelJob()&&story.PickUpParcel()&&story.DeliverParcel()&&story.cash==cashPreAct+110,"r2 repeatable parcel job");
        Check(story.StartGroceryRun()&&story.PickUpGrocery(10f)&&story.DeliverGrocery()&&story.cash==cashPreAct+180,"r2 repeatable grocery favour");
        // 12d. Tea Stall Hangout
        float hourBeforeHang=story.clockHour;
        string clue=story.CompleteTeaHangout();
        Check(!string.IsNullOrEmpty(clue)&&story.clockHour!=hourBeforeHang,"r2 tea stall hangout clue and clock");
        // 12e. Nighttime Drive
        story.clockHour=21f;SyncClockFromStory();
        Check(story.StartNightDrive(story.clockHour),"r2 nighttime drive started");
        int cashPreNight=story.cash;
        for(int s=0;s<NightDriveWaypoints.Length;s++){
            mode=Mode.Drive;player=NightDriveWaypoints[s];UpdateSideActivities(.05f);
        }
        Check(story.cash==cashPreNight+60&&story.StateOf(MissionId.Act_NightDrive)==MissionState.Available,"r2 nighttime drive complete");
        yield return Press(TestKey.Enter);
        // 12f. Race Practice (preserves M04 outcome!)
        var savedM04Outcome=story.m04Outcome;
        Arrive(Id(LaneSite.Marina),true);
        BeginMarinaLoop(true);
        Check(inMarinaRace&&raceIsPractice,"r2 race practice started");
        CompleteMarinaRace(true);
        yield return Press(TestKey.Enter);
        Check(!inMarinaRace&&story.m04Outcome==savedM04Outcome&&story.GetRecord(MissionId.Act_RacePractice).completions>=1,"r2 race practice preserves m04 story outcome");
        CleanupRace();CleanupPursuit();
        yield return SurveyRound3(folder,Press,Check,reloadM05A,reloadM05B,Capture);
    }
}
