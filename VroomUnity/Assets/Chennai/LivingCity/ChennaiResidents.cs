using LivingCity;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    ResidentId talkingTo;
    bool walkingTogether, residentCut;
    readonly LaneSite?[] placedAt=new LaneSite?[ResidentLines.Cast.Length];

    Drive.Walker ResidentActor(ResidentId id)=>id switch {
        ResidentId.Madhavan=>friend, ResidentId.Lakshmi=>npcLakshmi,
        ResidentId.Meenakshi=>npcMeenakshi, ResidentId.Durga=>npcDurga,
        _=>npcKrishna
    };

    bool ResidentInView(Vector3 p){
        var v=cam.WorldToViewportPoint(p+U);
        return v.z>0&&v.x>-.08f&&v.x<1.08f&&v.y>-.15f&&v.y<1.15f&&
            !Physics.Linecast(cam.transform.position,p+U);
    }

    // Keep the road clear, especially at the Marina pin (the starting grid itself).
    Vector3 ResidentAnchor(ResidentId id,LaneSite site){
        var pin=Lane(site).Pin;
        return site switch {
            LaneSite.Flat=>Meeting,
            LaneSite.Tea=>id==ResidentId.Madhavan?TeaSeat:pin+E*.85f-N*.4f,
            LaneSite.Grocery=>pin+E*1.12f+N*1.05f,
            LaneSite.Garage=>id==ResidentId.Madhavan?pin+N*1.55f-E*1.7f:pin+N*.9f,
            LaneSite.Marina=>pin+E*9,
            LaneSite.Mess=>pin+(Lane(site).Road-pin).normalized,
            _=>pin+E*.9f
        };
    }

    bool ResidentClear(Vector3 p){
        if(AtSea(p)||Depth(p)>.1f||Physics.CheckCapsule(p+U*.4f,p+U*1.55f,.34f)||Touches(car,p,.42f))return false;
        foreach(var t in parked)if(Touches(t,p,.42f))return false;
        return true;
    }

    void PlaceResident(ResidentId id,LaneSite? site,float dt,bool cut=false){
        var actor=ResidentActor(id);
        var root=actor.root;
        int index=(int)id;
        if(room||tour||mode==Mode.Fly){
            root.gameObject.SetActive(false);placedAt[index]=null;return;
        }
        if(InCutscene||sheet==Sheet.Conversation)return;
        bool active=root.gameObject.activeSelf;
        Vector3 next=site.HasValue?ResidentAnchor(id,site.Value):default;
        bool near=site.HasValue&&(player-next).sqrMagnitude<150*150;
        if(!active&&!near)return;
        // Accepting the ride immediately transfers Meenakshi out of the street.
        if(id==ResidentId.Meenakshi&&site==null)cut=true;
        if(!active||placedAt[index]!=site||!near){
            // A doorway, teleport or scene cut can stage the cast before the first frame.
            // Otherwise wait for both ends of a schedule change to be out of sight.
            if(!cut&&!residentCut&&active&&ResidentInView(root.position))return;
            root.gameObject.SetActive(false);placedAt[index]=null;
            if(!near)return;
            if(!cut&&!residentCut&&ResidentInView(next))return;
            if(!ResidentClear(next)){
                if(site==LaneSite.Marina)return;
                next=Lane(site.Value).Pin;
                if(!ResidentClear(next)||(!cut&&!residentCut&&ResidentInView(next)))return;
            }
            placedAt[index]=site;
        }else next=root.position;
        var dir=Flat(player-next);
        actor.Pose(next,Atan2(dir.x,dir.z)*Rad2Deg,0,dt);
        if(id==ResidentId.Madhavan)friendPos=next;
    }

    // Stage the speaker at the existing mission destination for the duration of a scene.
    void StageSpeaker(Vector3 focus,string name){
        if(name==nameof(ResidentId.Lakshmi))PlaceResident(ResidentId.Lakshmi,LaneSite.Tea,0,true);
        if(name==nameof(ResidentId.Krishna))PlaceResident(ResidentId.Krishna,LaneSite.Stand,0,true);
        if(name==nameof(ResidentId.Durga)&&(Lane(LaneSite.Garage).Pin-focus).sqrMagnitude<.01f)
            PlaceResident(ResidentId.Durga,LaneSite.Garage,0,true);
    }

    ResidentId? NearbyResident(){
        if(story==null||room||mode!=Mode.Walk||tour||InCutscene||inMarinaRace||inPursuit||InTrial)return null;
        float best=3.6f*3.6f;
        ResidentId? result=null;
        foreach(var id in ResidentLines.Cast){
            var root=ResidentActor(id).root;
            if(!root.gameObject.activeSelf)continue;
            float d=(player-root.position).sqrMagnitude;
            if(d>=best||Physics.Linecast(player+U,root.position+U))continue;
            result=id;best=d;
        }
        return result;
    }

    void TalkTo(ResidentId id,bool chat=false){
        talkingTo=id;
        hidden=false;
        sheet=Sheet.Conversation;
        var key=story.Talk(id,chat);
        (line,translation)=ResidentLines.Text(key);
        Speak(id.ToString(),translation,key);
        SaveStory();
    }

    string OfferLabel()=>story.Offer(talkingTo) switch {
        InvitationKind.Walk=>walkingTogether?"Go our separate ways":"Walk together",
        InvitationKind.Tea=>"Stay for tea (+1 hour)",
        InvitationKind.Airport=>"Ask about the airport drop",
        InvitationKind.Rematch=>"Go to Marina for a practice rematch",
        InvitationKind.Referral=>"Take the referral (+Rs 50 on your next fare)",
        InvitationKind.Dispatch=>"Look at dispatch jobs",
        _=>""
    };

    void ConversationInput(Keyboard kb,bool back,bool enter){
        if(back){sheet=Sheet.None;return;} // pending line is already on disk
        if(kb.digit1Key.wasPressedThisFrame){TalkTo(talkingTo,true);return;}
        var offer=kb.digit2Key.wasPressedThisFrame?story.Offer(talkingTo):InvitationKind.None;
        if(!enter&&offer==InvitationKind.None)return;
        if(offer==InvitationKind.Rematch&&passenger>=0){line="Savaari mudichittu vaa.";translation="Finish the fare first.";return;}
        story.Memory(talkingTo).FinishLine();
        sheet=Sheet.None;
        switch(offer){
            case InvitationKind.Walk:
                walkingTogether=!walkingTogether;
                friendPos=friend.root.position;
                break;
            case InvitationKind.Tea:TeaHangout();break;
            case InvitationKind.Airport:sheet=Sheet.AirportOffer;break;
            case InvitationKind.Rematch:Arrive(Id(LaneSite.Marina),true);BeginMarinaLoop(true);break;
            case InvitationKind.Referral:
                if(story.BookReferral())Say("Krishna","Adutha savaarikku ambadhu rooba extra. Vandi eduthuttu po!",
                    "Pick up a passenger with G. Your next completed fare pays an extra Rs 50.");
                break;
            case InvitationKind.Dispatch:sheet=Sheet.Jobs;break;
        }
        SaveStory();
    }

    void TeaHangout(){
        string clue=story.CompleteTeaHangout();
        SyncClockFromStory();SaveStory();
        Say("Lakshmi Tea Stall   /   Hangout","Sooda tea + area kadhai! +1 hr, Meal perk active.",clue);
    }
}
