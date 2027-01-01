using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    [Serializable] sealed class WorkDirectory {
        public int worldBytes,districtBytes;
        public WorkSite[] entries;
        public Employer[] tenants;
    }
    [Serializable] sealed class WorkSite {
        public string name,group,source,area,site,terms;
        public float x,z,cx,cz,aim,rise,dx,dz;
        public bool mapped;
        public int[] blocks;
        [NonSerialized] public Place place;
        [NonSerialized] public List<int> companies;
    }
    [Serializable] sealed class Employer {
        public string site,sector,reference,name,terms;
    }
    readonly Dictionary<string,WorkSite> workSites=new();
    readonly Dictionary<int,WorkSite> workBlocks=new();
    readonly Dictionary<string,string> employerTerms=new();
    readonly Dictionary<string,WorkSite> employers=new();

    void ReadWorkplaces(){
        // This overlay can be omitted from an older player installation.
        string file=FileAt("Workplaces.json");
        if(!File.Exists(file))return;
        WorkDirectory data;
        try{data=JsonUtility.FromJson<WorkDirectory>(File.ReadAllText(file));}
        catch(Exception ex) when(ex is IOException or ArgumentException){
            Debug.LogWarning("Workplace directory unavailable: "+ex.Message);return;
        }
        if(data?.entries==null||data.tenants==null||data.worldBytes!=source.BaseStream.Length||
           data.districtBytes!=districts.BaseStream.Length){
            Debug.LogWarning("Skipping stale Workplaces.json. Run workplaces.py.");return;
        }
        var places=new Dictionary<string,Place>();
        foreach(var p in spots)if(!string.IsNullOrEmpty(p.source))places[p.source]=p;
        var additions=new List<Place>();
        foreach(var site in data.entries){
            if(site==null||string.IsNullOrEmpty(site.source)||string.IsNullOrEmpty(site.site))continue;
            if(!places.TryGetValue(site.source,out var p)){
                if(string.IsNullOrEmpty(site.name))continue;
                int node=network.Nearest(V(site.x,site.z));
                var road=network.node[node];
                p=new Place{name=site.name,group=site.group,source=site.source,style="",model="",
                    x=site.x,z=site.z,sx=road.x,sz=road.z,angle=network.Departure(node)};
                additions.Add(p);
            }
            if(!string.IsNullOrEmpty(site.area))p.area=site.area;
            if(p.source=="w102580578")p.name="Intellion Park (Ramanujan IT City)";
            site.place=p;
            workSites[site.source]=site;
            if(site.blocks==null)continue;
            foreach(int id in site.blocks){
                if(id==0||replaced.Contains(id)||teachingBlocks.ContainsKey(id)||retailSites.ContainsKey(id))continue;
                workBlocks.TryAdd(id,site);
            }
        }
        foreach(var entry in workSites.Values){
            if(entry.site==entry.source||!workSites.TryGetValue(entry.site,out var campus))continue;
            var p=entry.place;
            p.sx=campus.place.sx;p.sz=campus.place.sz;p.angle=campus.place.angle;
        }
        // A park directory establishes an employer's host, not a private suite.
        // Append after all existing destinations, with no new door or collider.
        foreach(var row in data.tenants){
            if(row==null||string.IsNullOrEmpty(row.name)||string.IsNullOrEmpty(row.site)||
               !workSites.TryGetValue(row.site,out var site))continue;
            var host=site.place;
            string key="employer/"+row.site+"/"+row.name;
            if(!employers.TryAdd(key,site))continue;
            string aliases=site.terms.Replace("employment hubs regions","").Replace("it tech parks software","");
            employerTerms[key]=row.terms+" "+host.name+" "+aliases+" company companies";
            site.companies??=new();
            site.companies.Add(spots.Length+additions.Count);
            additions.Add(new Place{name=row.name,source=key,group=row.sector,area=site.area,
                street=host.name+"   /   "+row.reference,model="",style="",
                x=host.x,z=host.z,sx=host.sx,sz=host.sz,angle=host.angle});
        }
        int start=spots.Length;
        Array.Resize(ref spots,start+additions.Count);
        additions.CopyTo(spots,start);
    }

    WorkSite Workplace(Place p){
        if(string.IsNullOrEmpty(p.source))return null;
        if(employers.TryGetValue(p.source,out var host))return host;
        return workSites.TryGetValue(p.source,out var entry)&&workSites.TryGetValue(entry.site,out var site)?site:null;
    }
    void WorkplaceActions(WorkSite site,float x,float y){
        if(TouchButton(new Rect(x+29,y,165,32),site.mapped?"View workplace":"View area")){
            VisitWorkplace(selection,site);GUIUtility.ExitGUI();
        }
        if(site.companies!=null&&TouchButton(new Rect(x+210,y,179,32),"Companies ("+site.companies.Count+")")){
            selection=-1;
            query="At "+site.place.name;
            found.Clear();found.AddRange(site.companies);scroll=Vector2.zero;
            GUI.FocusControl(null);GUIUtility.ExitGUI();
        }
    }
    void VisitWorkplace(int id,WorkSite site){
        Arrive(id,true);
        mode=Mode.Fly;
        var focus=V(site.cx,site.cz,site.aim);
        player=V(site.cx+site.dx,site.cz+site.dz,site.rise);
        Stream(player,true);Physics.SyncTransforms();
        // Lift a blocked sight line rather than crossing the neighbouring roof.
        for(int step=0;step<4&&site.source!="w1153743743";step++){
            if(!Physics.Linecast(player,focus,out var hit))break;
            if(Vector3.Distance(hit.point,focus)<Vector3.Distance(player,focus)*.4f)break;
            player+=U*Max(9,site.rise*.45f);
        }
        var rot=Quaternion.LookRotation(focus-player).eulerAngles;
        yaw=rot.y;pitch=DeltaAngle(0,rot.x);
        SetCursor();ReadStreetName();CameraPose();
    }
}
