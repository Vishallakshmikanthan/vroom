using System;
using System.Collections;
using UnityEngine;

public sealed partial class Chennai {
    // Offscreen review uses the same search, cameras, streamed meshes and
    // colliders as the in-game directory. No change to normal play.
    IEnumerator ReviewArchitecture(Action<string> capture){
        int errors=0;
        void Check(bool ok,string message){
            if(!ok){errors++;Debug.LogError("CHENNAI check failed architecture "+message);}
        }
        Debug.Log($"CHENNAI campuses {teachingBlocks.Count} blocks, {retailSites.Count} retail sites");
        Check(teachingBlocks.Count>2000&&retailSites.Count==20,"site count");
        int mapped=0,areas=0;
        bool audit=Array.IndexOf(Environment.GetCommandLineArgs(),"-allCampuses")>=0;
        for(int i=0;i<pinID;i++){
            var p=spots[i];
            if(p.group is "College" or "University")
                Check(collegeViews.ContainsKey(p.source)||!string.IsNullOrEmpty(p.model),"missing "+p.name);
            if(!collegeViews.TryGetValue(p.source,out var view)||searchText[i]==null)continue;
            if(view.overview)areas++;else mapped++;
            Check(view.eye!=view.focus&&p.Road!=Vector3.zero,"camera or road "+p.source);
            if(!audit)continue;
            query=p.name;Search();
            Check(found.Contains(i),"lookup "+p.source);
            VisitCollege(i,view);
            yield return null;
            Check(mode==Mode.Fly&&live.ContainsKey(Key(view.frame.origin)),"stream "+p.source);
            if(view.overview||p.group=="Bus stop")continue;
            WalkCollege(i,view);
            if(mode!=Mode.Walk)Debug.LogWarning("CHENNAI forecourt unavailable "+p.source);
            yield return null;
        }
        Debug.Log($"CHENNAI directory {mapped} campus and feature views, {areas} area views, full audit {audit}");
        query="sairam";Search();
        Check(found.Count>=4&&spots[found[0]].source=="w740106806","Sairam search order");
        foreach(var (term,key) in new[]{
            ("sai ram engineering college","w740106806"),("sairam institute","w740146569"),
            ("sairam siddha","w740106807"),("sairam polytechnic","w740619001"),
            ("stella maris","w23813849"),("doveton","Q8030853"),
            ("kcg college","w1409953860"),("kilpauk medical","w28295766"),
            ("panimalar","w95639900"),("crescent","w158851236"),
            ("velammal","w354248394"),("mit chromepet","w30749075"),
            ("queen","w24261542"),("new college","w23954873"),
            ("vivekananda","w23929908"),("jeppiaar","w1067904862"),
            ("presidency college","Q3276757"),("loyola college","Q6694542"),("mcc tambaram","w28260605"),
            ("sathyabama","w1067160183"),("iit madras","w24730814"),("gajendra circle","n4384980791"),
            ("madras university","w23895842"),("anna university","n5846492985")
        }){
            query=term;Search();
            int id=found.FindIndex(i=>spots[i].source==key);
            Check(id>=0,term+" search");
            if(id<0)continue;
            id=found[id];
            var site=collegeViews[key];
            Directions(id);
            Check(routing,term+" route");
            if(site.name.StartsWith("Sairam")){
                float gap=Vector3.Distance(spots[id].Road,site.frame.P(site.approach,0,-site.clearDepth-9));
                Debug.Log($"CHENNAI access {site.name} {gap:F1} m from approach");
                Check(gap<20,term+" road access");
            }
            VisitCollege(id,site);
            yield return null;yield return null;
            Check(mode==Mode.Fly&&live[Key(site.frame.origin)]!=null,term+" view");
            capture(site.name);
            if(site.name=="Sairam"){
                lightHour=18.25;ApplyLighting();
                yield return null;yield return null;capture("Sairam-dusk");
                lightHour=Morning;ApplyLighting();
            }
            if(site.gate!=null){
                VisitCollege(id,site.gate);
                yield return null;yield return null;
                capture(site.gate.name);
            }
            if(!site.overview&&spots[id].group!="Bus stop"){
                WalkCollege(id,site);
                Check(mode==Mode.Walk&&!Physics.CheckSphere(player+U,.25f),term+" walk");
                yield return null;capture(site.name+"-walk");
            }
        }
        foreach(var site in retailSites.Values){
            var p=site.store;
            int id=Array.IndexOf(spots,p);
            Check(id>=0&&PlaceEntry(id,out _),p.name+" entrance");
            StreetView(id);yield return null;yield return null;
            capture(p.source);
        }
        var lot=collegeViews["w740106806"].frame.P(-4,.04f,-12.83f);
        Stream(lot,true);mode=Mode.Fly;
        cam.fieldOfView=31;
        foreach(string model in new[]{"ApexGT","Sedan","Hatch","SUV","Taxi","Compact","Estate"}){
            var t=model=="ApexGT"?car:NewVehicle(model);
            t.SetPositionAndRotation(lot,Quaternion.Euler(0,101,0));t.gameObject.SetActive(true);
            Check(t.GetComponent<MeshFilter>().sharedMesh.vertexCount>1500,model+" body");
            if(model=="ApexGT"||model=="Sedan")Check(t.childCount==4,model+" wheels");
            for(int s=1;s>=-1;s-=2){
                player=t.TransformPoint(new Vector3(3.8f,1.45f,4.73f*s));
                var look=Quaternion.LookRotation(lot+U*.71f-player).eulerAngles;
                pitch=look.x;yaw=look.y;CameraPose();
                yield return null;yield return null;
                capture(model+(s>0?"-front":"-rear"));
            }
            t.gameObject.SetActive(false);
            if(t!=car)Destroy(t.gameObject);
        }
        Debug.Log($"CHENNAI architecture review {errors} failures");
        if(errors>0)Application.Quit(1);
    }
}
