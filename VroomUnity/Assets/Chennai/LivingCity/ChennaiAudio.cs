using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using LivingCity;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Dynamic instructions use Windows' local voices. No microphone or network access.
    [DllImport("ChennaiSpeech",CharSet=CharSet.Unicode,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern int ReadChennaiLine(string words,int female,int rate,[Out] short[] pcm,int capacity);

    static float[] ReadOffline(string words,bool female,int rate){
        try{
            var buf=new short[22050*24];
            int n=ReadChennaiLine(words,female?1:0,rate,buf,buf.Length);
            if(n<1)return null;
            var data=new float[n];
            for(int i=0;i<n;i++)data[i]=buf[i]/32768f;
            return data;
        }catch(Exception){return null;}
    }

    AudioSource speech,station;
    AudioClip synthetic;
    Task<float[]> reading;
    float speechTime,speechWait,interruption,navCooldown;
    string spokenText="",spokenBy="",navLast="";
    bool onAir,voiceUnavailable;
    bool ShowCaption=>story.captions||story.voiceLevel<=0||voiceUnavailable;
    int playingTrack=-1,radioSlot=-1;
    float Effects=>story?.effectsLevel??1;
    bool Speaking=>reading!=null||speechTime>0||interruption>0;
    bool InCarRadio=>story.radioOn&&!room&&!tour&&mode==Mode.Drive;
    void SetupSound(){
        speech=gameObject.AddComponent<AudioSource>();
        station=gameObject.AddComponent<AudioSource>();
        speech.playOnAwake=station.playOnAwake=false;
        station.volume=0;
        ringer=gameObject.AddComponent<AudioSource>();
        // A pair of short vibration pulses on a hard surface.
        var buzz=new float[22050];
        for(int i=0;i<buzz.Length;i++){
            float t=i/22050f;
            float phase=t<.35f?t:t-.35f;
            if(phase<.21f)buzz[i]=Sin(PI*phase/.21f)*(.28f*Sin(2*PI*158*t)+.1f*Sin(2*PI*475*t));
        }
        ringer.clip=AudioClip.Create("Vibration",buzz.Length,1,22050,false);
        ringer.clip.SetData(buzz,0);
    }
    AudioSource ringer;
    float vibrationDelay;
    void TickRinger(float dt){
        bool ring=(story.invitation==Invitation.Ringing||incoming!="")&&sheet==Sheet.None&&!InCutscene&&!map&&!tour&&!PoliceActive;
        if(!ring){vibrationDelay=0;ringer.Stop();return;}
        if((vibrationDelay-=dt)<=0){ringer.volume=Effects;ringer.Play();vibrationDelay=3;}
    }
    void StopLine(){
        if(speech)speech.Stop();
        if(synthetic)Destroy(synthetic);
        synthetic=null;reading=null;speechTime=speechWait=interruption=0;
        spokenBy=spokenText="";onAir=voiceUnavailable=false;
    }
    void PlayLine(AudioClip clip){
        speech.clip=clip;speech.volume=story.voiceLevel;
        speechTime=clip.length/Abs(speech.pitch)+.22f;
        speech.Play();
    }
    void Speak(string who,string words,string key=null,bool radio=false){
        if(string.IsNullOrWhiteSpace(words)||!speech)return;
        StopLine();
        spokenText=words;spokenBy=who;onAir=radio;
        speechTime=Clamp(words.Length/15f,2.4f,12);
        speech.pitch=1;
        if(story.voiceLevel<=0)return;
        var clip=key!=null?Resources.Load<AudioClip>("Meter/"+key):null;
        if(clip){PlayLine(clip);return;}
        string name=who.Split('/')[0].Trim();
        bool female=name is "Lakshmi" or "Durga" or "Meenakshi" or "Malar" or "GPS" or "Meter FM";
        speech.pitch=name switch {"Madhavan"=>1.08f,"Vikram"=>.90f,"Durga"=>1.04f,"Meenakshi"=>.94f,"Krishna"=>.96f,_=>1};
        var clean=words.Replace("Rs ","rupees ").Replace("M05","the parcel").Replace("M04","the race").Replace("M03","the cab").Replace("M02","the order");
        reading=Task.Run(()=>ReadOffline(clean,female,name=="GPS"?2:1));
    }
    void PauseForImpact(){
        if(Speaking&&!onAir&&!InCutscene&&speech.clip&&speech.isPlaying){
            speech.Stop();interruption=1.2f;
        }
    }
    void TickSpeech(float dt){
        if(!speech)return;
        TickRinger(dt);
        speech.volume=story.voiceLevel;
        if(interruption>0){
            interruption-=dt;
            if(interruption<=0&&speech.clip)PlayLine(speech.clip);
            return;
        }
        if(reading!=null){
            speechWait+=dt;
            if(!reading.IsCompleted&&speechWait<2)return;
            var pcm=reading.IsCompleted&&!reading.IsFaulted?reading.Result:null;
            reading=null;
            if(pcm!=null){
                synthetic=AudioClip.Create("Offline direction",pcm.Length,1,22050,false);
                synthetic.SetData(pcm,0);PlayLine(synthetic);
            }else voiceUnavailable=true;
        }
        if(speechTime>0&&(speechTime-=dt)<=0)StopLine();
    }
    void SpeakBeat(){
        var beat=activeScene[sceneIndex];
        string key=beat.speaker switch {
            "Madhavan"=>story.invitation==Invitation.Meet?"meet":story.invitation==Invitation.Breakfast?"breakfast":"warnEnd",
            "Lakshmi"=>story.StepOf(MissionId.M02_TeaKadaiTalks)==2?"deliver":sceneIndex==0?"order":"hours",
            "Krishna"=>sceneIndex==0?"cab":"cancel",
            "Surya Fuel"=>"fuel",
            "Durga"=>story.m04Outcome==M04Outcome.None?(sceneIndex==0?"race":"raceGo"):
                sceneIndex==0?(story.m04Outcome==M04Outcome.Won?"winFinish":"loseFinish"):"rematch",
            "Arjun"=>sceneIndex==0?"ledger":"warnChoice",
            "Vikram"=>story.StepOf(MissionId.M05_WrongParcel)==3?"privateEnd":"parcel",
            _=>null
        };
        Speak(beat.speaker,beat.english,key);
    }
    void SpeakChoice(){
        switch(sheet){
            case Sheet.M02Choice:Speak("Lakshmi","Take the payment, or credit Meenakshi's tab?","payment");break;
            case Sheet.M03Choice:Speak("Krishna","One for a fuel boost. Two to keep the money.");break;
            case Sheet.M04TimeSkip:Speak("Durga","Race at seven. One to wait, two to come back later.","raceInvite");break;
            case Sheet.M05Branch:Speak("Arjun","One to warn Madhavan. Two to protect the client.");break;
            case Sheet.AirportOffer:Speak("Meenakshi","Can you take me to the airport for three hundred rupees?","airport");break;
            case Sheet.CheckpointRetry:Speak("Arjun","Press Enter to retry from the garage.");break;
            case Sheet.Malar:Speak("Malar","The market closes soon. Take these flowers to the tank. You can sell them or give them to the neighbours.");break;
        }
    }

    static readonly string[] PilotKeys={"id","talk1","dry","ad1","traffic","talk2","rain","ad2","traffic","id"};
    static string Caption(string key)=>key switch {
        "id"=>"Vanakkam, Chennai! This is Madras Meter FM.",
        "talk1"=>"Tea, two idlis and the sea breeze. What more could you want? This one's for you.",
        "rain"=>"Rain in Chennai. Slippery roads today, take it slow.",
        "dry"=>"No rain for now. There's a good breeze along Marina.",
        "ad1"=>"Milk at six in the morning? Ganesha Groceries, right on your street.",
        "traffic"=>"Watch for buses by the Chepauk turn. Give them room.",
        "talk2"=>"Let the meter run! This one's for the night shift drivers.",
        "ad2"=>"Hot sambar and crisp dosa. Come to Annapurna Mess today.",
        "rj_m05_warned"=>"After a chase in Triplicane, an early warning helped a local mechanic get away.",
        "rj_m05_protected"=>"A quiet handoff by Surya Fuel. The courier has kept the details private.",
        "rj_m04_won"=>"A newcomer won the Marina race. Triplicane is celebrating!",
        "rj_m04_lost"=>"The defending champion won at Marina. A rematch may be on the cards.",
        _=>"Market day on Madhava Lane. Watch out for carts near the tea stall."
    };
    void QueueRadioBulletin(bool forceShow=false){
        if(!InCarRadio||Speaking||InCutscene||sheet!=Sheet.None||map)return;
        if(story.voiceLevel==0&&!story.captions)return;
        string key=story.ActiveRadioBulletinId();
        bool news=story.FreshBulletin(key);
        int slot=(int)(story.CityHours*2);
        if(!news){
            if(slot==radioSlot)return;
            string cue=radioSlot<0?"id":PilotKeys[slot%10];
            key=cue is "dry" or "rain"?(rain>.3f?"rain":"dry"):cue;
        }
        radioSlot=slot;
        radioHeadline=news?"MADRAS METER FM   /   LOCAL NEWS":"MADRAS METER FM   /   LIVE";
        radioSub=Caption(key);
        Speak("Meter FM",radioSub,key,true);
        radioBannerTimer=speechTime;
        if(news){story.heardBulletins.Add(key);SaveStory();}
    }
    void TickRadio(float dt){
        if(!station)return;
        bool audible=InCarRadio&&!map;
        if(mode==Mode.Drive&&!room&&!map)NavigationAudio(dt);
        if(!audible){
            if(onAir)StopLine();
            if(station.isPlaying)station.Stop();
            station.volume=0;playingTrack=-1;return;
        }
        var position=(float)story.RadioSeconds;
        int track=Clamp((int)(position/150),0,3);
        float t=position%150;
        if(playingTrack!=track){
            playingTrack=track;station.Stop();
            station.clip=Resources.Load<AudioClip>("Meter/Drive"+track);
        }
        if(station.clip){
            bool pause=sheet!=Sheet.None||InCutscene;
            if(pause&&station.isPlaying)station.Pause();
            if(!pause){
                if(!station.isPlaying||(!cycling&&Abs(station.time-t)>1.4f))station.time=Min(t,station.clip.length-.06f);
                if(!station.isPlaying)station.Play();
                station.pitch=1;
            }
        }
        station.volume=MoveTowards(station.volume,story.musicLevel*(Speaking||InCutscene||incoming!=""?.085f:.54f),dt*2);
        if(!onAir)radioBannerTimer=0;
        else radioBannerTimer=speechTime;
        if(incoming==""&&story.invitation!=Invitation.Ringing&&!inPursuit&&!inMarinaRace)QueueRadioBulletin();
    }
    void NavigationAudio(float dt){
        navCooldown-=dt;
        if(!routing){navLast="";return;}
        if(incoming!=""||story.invitation==Invitation.Ringing)return;
        if(routing&&!string.IsNullOrEmpty(instruction)&&navCooldown<=0&&(!Speaking||onAir)&&!InCutscene&&sheet==Sheet.None){
            var cue=instruction.StartsWith("Left ")||instruction.StartsWith("Head left ")? "Turn left ahead.":
                instruction.StartsWith("Right ")||instruction.StartsWith("Head right ")?"Turn right ahead.":
                instruction.StartsWith("Turn around")||instruction.StartsWith("U-turn")?"Turn around when safe.":"";
            if(cue!=navLast){
                navLast=cue;
                if(cue!=""){Speak("GPS",cue);navCooldown=5;}
            }
        }
    }
}
