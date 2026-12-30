using System;
using System.Collections.Generic;

namespace LivingCity {
    public static class ResidentLines {
        public static readonly ResidentId[] Cast=(ResidentId[])Enum.GetValues(typeof(ResidentId));
        static readonly Dictionary<string,(ResidentId who,string tamil,string english,bool reaction)> lines=new();
        static readonly Dictionary<(ResidentId,bool,bool),string[]> pools=new();

        static ResidentLines(){
            void Add(ResidentId who,string key,string ta,string en,bool reaction=true)
                =>lines.Add(key,(who,ta,en,reaction));
            void PoolOf(ResidentId who,bool chat,(string key,string ta,string en) one,
                (string key,string ta,string en) two,(string key,string ta,string en) three,bool distant=false){
                var entries=new[]{one,two,three};
                var keys=new string[entries.Length];
                for(int i=0;i<entries.Length;i++){
                    var e=entries[i];
                    Add(who,e.key,e.ta,e.en,false);
                    keys[i]=e.key;
                }
                pools.Add((who,chat,distant),keys);
            }

            const ResidentId m=ResidentId.Madhavan,l=ResidentId.Lakshmi,a=ResidentId.Meenakshi,
                d=ResidentId.Durga,k=ResidentId.Krishna;
            Add(m,"warn","Nee sonnadhaala dhaan da workshop thappichudhu. Sathyamaa, enakku romba bayamaa irundhuchu.",
                "Your warning saved the workshop. Between us, machan, I was terrified.");
            Add(m,"quiet","Andha ledger pathi unakku theriyum la? Oru call panna enna da?",
                "You knew about that ledger, didn't you? Why couldn't you call me, Arjun?");
            Add(l,"cash","Andha noothi ambadhu roobaikku enna vaangina? Petrol potta seriya poidum la?",
                "What did you get with that Rs 150? I bet the petrol pump got the lot.");
            Add(l,"credit","Meena akka kanakkula ezhudhiten. Ava unna paakkanumaam. Pakkathu veedu dhaane, poittu vaa!",
                "I credited Meenakshi's tab. She wants to thank you herself. She's right next door!");
            Add(a,"tab","En tea kanakka nee kattiniyaame! Innikki saayangaalam bajji en selavu.",
                "Lakshmi said you cleared my tab. Evening bajji is on me.");
            Add(a,"flight","Gate mooda rendu nimisham munnaadi poitten! Nee illaama flight-a vittiruppen.",
                "I made it with two minutes to spare. I'd have missed that flight without you.");
            Add(a,"auto","Airport-ku vera vandi kidaichudhu paa. Driver en school friend-oda paiyan!",
                "I found another ride to the airport. The driver turned out to be my school friend's son!");
            Add(d,"won","Finish-la unna pudikka mudiyala! Adutha round-la andha gap irukkaadhu.",
                "Couldn't catch you at the finish. You won't get that gap in the rematch.");
            Add(d,"lost","Thothaa enna? Surya Fuel turn-la konjam munnaadi brake pannu. Thirumba polaam.",
                "So you lost a heat. Brake earlier at the fuel stop next time. Fancy another run?");
            Add(k,"reliable","Moonu savaari mudichutta. En regular customer oruthar nalla tip kuduppaar. Nee poriya?",
                "Three trips delivered. I've got a regular who tips well. Want the booking?");

            PoolOf(m,false,("m.g1","Dei, saaptiya?","Hey, have you eaten?"),
                ("m.g2","Enna da, semma busy pola?","Busy day, machan?"),
                ("m.g3","Arjun! Oru nimisham irukka?","Arjun! Got a minute?"));
            PoolOf(m,true,("m.c1","Namma lane cricket ball innum maadi mela dhaan irukku.","Our cricket ball is still up on that terrace."),
                ("m.c2","Garage-la radio repair pannen. Ippo horn adichaa paadudhu.","Fixed the workshop radio. Now it sings when you honk."),
                ("m.c3","Marina-la kaalaiyila oru round polaam da, koottam vara munnaadi.","Let's walk along Marina one morning before the crowds arrive."));
            PoolOf(m,false,("m.d1","Sollu, Arjun.","What is it, Arjun?"),
                ("m.d2","Ippo enna venum?","What do you need this time?"),
                ("m.d3","Enakku vela irukku. Seekkiram sollu.","I'm working. Make it quick."),distant:true);
            PoolOf(m,true,("m.d4","Workshop saaviya ippo naan dhaan vechurukken.","I keep the workshop keys myself these days."),
                ("m.d5","Vikram pathi pesa vendaam.","Let's leave Vikram out of this."),
                ("m.d6","Konjam time kudu da.","Just give me some time."),distant:true);
            PoolOf(l,false,("l.g1","Arjun, strong-aa light-aa?","Arjun, strong or light?"),
                ("l.g2","Ulle vaa paa, veyilla yen nikkara?","Come into the shade, why stand in the sun?"),
                ("l.g3","Un glass-a thaniyaa eduthu vechurukken!","I've kept your usual glass aside!"));
            PoolOf(l,true,("l.c1","Paal vara late aanaa indha lane-ey enna thittum.","If the milk's late, the whole lane blames me."),
                ("l.c2","Meena akka tea-la inji mattum double.","Meenakshi always asks for double ginger."),
                ("l.c3","Naalu manikku vaa. Appo dhaan vadai soodaa irukkum.","Come at four. That's when the vadai comes out hot."));
            PoolOf(a,false,("a.g1","Arjun paa, veetla ellam seriyaa?","Everything all right at the flat, Arjun?"),
                ("a.g2","Enna paa, nalla irukkiya?","How have you been?"),
                ("a.g3","Unna dhaan thedittu irundhen!","Just the person I wanted to see!"));
            PoolOf(a,true,("a.c1","Krishna-kitta un pera sollitten. Vela venumna poi kelu.","I gave Krishna your name. Ask him if you need work."),
                ("a.c2","Maadila thuni kaayudhu. Mazhai vandhaa koopdu paa.","My washing's on the roof. Give me a shout if it rains."),
                ("a.c3","Ganesha kadai kaalaila aaru manikke thirandhuduvaanga.","Ganesha Groceries opens at six in the morning."));
            PoolOf(d,false,("d.g1","Engine satham eppadi irukku?","How's the engine sounding?"),
                ("d.g2","Arjun, kai-la grease. Kai kudukka mudiyaadhu!","Greasy hands, Arjun. No handshakes today!"),
                ("d.g3","Enna, innum speed venuma?","Still looking for more speed?"));
            PoolOf(d,true,("d.c1","Turn-ku munnaadi brake. Naduvula illa.","Brake before the bend. Ease off once you're turning."),
                ("d.c2","Oru naal vittu oru naal, ezhu manikku Marina-la meet.","We meet at Marina at seven every other evening."),
                ("d.c3","Mazhai-la paint line mela tyre vazhukkum. Paathu po.","Those painted lines are slippery in the rain. Take care."));
            PoolOf(k,false,("k.g1","Savaari venumaa, Arjun?","Looking for a fare, Arjun?"),
                ("k.g2","Vandi ready-aa?","Car ready?"),
                ("k.g3","Vaa thambi, enna vishayam?","What's on your mind, little brother?"));
            PoolOf(k,true,("k.c1","Vandiya niruthittu G amukku. Savaari kidaikkum.","Stop by a pedestrian and press G to offer a ride."),
                ("k.c2","Moonu trip mudichaa dhaan en regular customer-a arimugam pannuven.","I only refer my regulars to drivers with three finished trips."),
                ("k.c3","Ezhu manikku mela mess-la iruppen. Anga vaa.","After seven I'll be at Annapurna Mess. Find me there."));
        }
        public static IEnumerable<string> VoiceIds=>lines.Keys;
        public static string[] Pool(ResidentId id,bool chat,bool distant)=>pools[(id,chat,distant)];
        public static bool BelongsTo(ResidentId id,string key)=>key!=null&&lines.TryGetValue(key,out var l)&&l.who==id;
        public static bool IsReaction(string key)=>lines.TryGetValue(key,out var l)&&l.reaction;
        public static (string tamil,string english) Text(string key){
            var l=lines[key];return (l.tamil,l.english);
        }
    }
}
