using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class Chennai {
    IEnumerator ReviewWorkplaces(string folder){
        review=true;tour=false;hidden=true;SetCursor();
        Directory.CreateDirectory(folder);
        int errors=0;
        void Check(bool ok,string title){
            if(!ok){errors++;Debug.LogError("WORKPLACE FAILED "+title);}
        }
        Debug.Log($"WORKPLACES {workSites.Count} sites {workBlocks.Count} roofs {employers.Count} tenants");
        Check(workSites.Count>=1000&&workBlocks.Count>=2700&&employers.Count>=350,"coverage");
        foreach(var pair in workSites){
            var site=pair.Value;
            if(site.companies==null)continue;
            foreach(int i in site.companies){
                var p=spots[i];
                Check(Workplace(p)==site&&p.Pin==site.place.Pin&&p.Road==site.place.Road,"tenant access "+p.name);
            }
        }
        query="employment hubs";Search();
        Check(found.Count>=35,"regions");
        Check(!found.Exists(i=>employers.ContainsKey(spots[i].source)),"employers listed as regions");
        foreach(string filter in new[]{"software companies","industries","regional workplaces"}){
            query=filter;Search();
            Debug.Log("WORKPLACE filter "+filter+" "+found.Count);
            Check(filter=="regional workplaces"?found.Count==southSites.Count&&found.Count>=24&&found.TrueForAll(southSites.ContainsKey):found.Count>100,filter);
        }
        foreach(var (term,key,name) in new[]{
            ("amazon wtc","employer/w1153743743/Amazon MAA15","WorldTradeCenter"),
            ("tidel pattabiram","w1539684772","Pattabiram"),
            ("ibm manapakkam","employer/w28225303/IBM","DLF"),
            ("olympia guindy","w1136406530","Olympia"),
            ("software iit madras","employer/w102580647/Tata Elxsi","ResearchPark"),
            ("tcs tharamani","employer/w102580578/Tata Consultancy Services","Intellion"),
            ("itpc taramani","w32014471","Ascendas"),
            ("sify tidel","employer/Q566225/Sify Technologies","Tidel"),
            ("freshworks perungudi","n13286910921","Freshworks"),
            ("ambit ambattur","w1558781672","Ambit"),
            ("wipro elcot","employer/w82874932/Wipro CDC 5","ELCOT"),
            ("ashok leyland ennore","r8321893","Ennore"),
            ("icf perambur","w28348128","ICF"),
            ("mepz tambaram","w23648236","MEPZ")
        }){
            query=term;Search();
            int id=found.Find(i=>spots[i].source==key);
            Check(id>=0,term);
            if(id<0)continue;
            var site=Workplace(spots[id]);
            Check(site!=null&&site.mapped,name+" building");
            if(site==null)continue;
            Directions(id);Check(routing,name+" directions");
            VisitWorkplace(id,site);
            Check(mode==Mode.Fly&&target==id&&live.ContainsKey(Key(V(site.cx,site.cz))),name+" stream");
            for(int i=0;i<4;i++){CameraPose();yield return null;}
            CaptureReviewFrame(folder,name);
            Debug.Log("WORKPLACE view "+name+" "+player);
        }
        Arrive(0,true);yield return null;
        var before=player;
        OpenGuide();
        foreach(var (term,key,title) in new[]{("tcs siruseri","w98357336","Siruseri"),("zoho","w263483403","Estancia")}){
            query=term;Search();
            selection=found.Find(i=>spots[i].source==key);
            Check(selection>=0,term);
            if(selection<0)continue;
            ChooseTrip(true);
            Check(previewSite!=null&&!routing&&map,title+" preview");
            if(previewSite==null)continue;
            yield return null;
            CaptureReviewFrame(folder,title);
            LeaveSouth();
            Check(before==player&&mode==Mode.Drive,title+" preserved drive");
        }
        map=false;selection=-1;
        Check(mode==Mode.Drive&&live.ContainsKey(Key(player)),"return to street");
        Debug.Log("WORKPLACES COMPLETE errors="+errors);
        Application.Quit(errors==0?0:1);
    }
}
