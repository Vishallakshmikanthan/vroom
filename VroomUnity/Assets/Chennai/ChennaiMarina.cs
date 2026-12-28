using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    const string MarinaTrail="Marina walk";
    int gandhi,labour,pillar;
    static bool OutdoorStop(Place s)=>s.model is "Gandhi" or "Labour" or "Napier" or "Independence";
    void MarinaWalk(){
        using(var file=File.OpenRead(FileAt("Marina.gz")))ReadModels(file);
        BuildNapier();
        // OSM node 9789561219, on the traffic island west of Kamarajar Salai.
        pillar=spots.Length;Array.Resize(ref spots,pillar+1);
        spots[pillar]=new Place{name="75th Independence Pillar",group="Monument",area=MarinaTrail,
            street="The lotus, four lions and Ashoka Chakra crown the column.",
            source="n9789561219",model="Independence",x=9091.22f,z=7368.62f,
            sx=9106.54f,sz=7365.2f,angle=12.57f,yaw=-78,distance=23.8f,aim=8.75f};
        // Upgrade the original OSM pins without disturbing their route IDs or road access.
        int Sculpture(string source,string model,float angle,float distance,float focus,string caption){
            int id=Array.FindIndex(spots,p=>p.source==source);
            if(id<0)throw new InvalidDataException("Missing Marina pin "+source);
            var s=spots[id];
            s.model=model;s.yaw=angle;s.distance=distance;s.aim=focus;
            s.area=MarinaTrail;s.street=caption;
            return id;
        }
        gandhi=Sculpture("n310981680","Gandhi",74,10,3.82f,"1959    /    Gandhi strides forward with his walking staff.");
        labour=Sculpture("n310981471","Labour",76,11,2.1f,"1959    /    Four labourers work together to move a boulder.");
    }
    bool OnPromenade(Vector3 p){
        return (p-spots[pillar].Pin).sqrMagnitude<11*11 || (p-spots[gandhi].Pin).sqrMagnitude<8*8 || (p-spots[labour].Pin).sqrMagnitude<10*10;
    }
    void InstallMarinaStop(Place s,Transform root){
        if(s.model=="Napier"){BridgeRails(root);return;}
        bool wide=s.model=="Labour";
        // A smooth pedestal collision boundary avoids cooking hands, faces and cast lettering.
        var block=root.gameObject.AddComponent<BoxCollider>();
        block.size=wide?new Vector3(8.25f,1.88f,4.25f):new Vector3(2.72f,3.67f,2.77f);
        if(s.model=="Independence")block.size=new Vector3(3.65f,2.8f,3.65f);
        block.center=U*block.size.y*.5f;
        var lod=root.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(lowDetail?.027f:.014f,new Renderer[]{root.GetComponent<Renderer>()})});
        lod.RecalculateBounds();
        models[s.model].UploadMeshData(true);
        Promenade(s,root);
    }
    void MarinaView(Place s,float seconds){
        float phase=SmoothStep(0,1,seconds*.1f);
        if(s.model=="Napier"){BridgeView(s,phase);return;}
        bool column=s.model=="Independence";
        float sweep=column?Lerp(-32,-7,phase):Lerp(-32,s.model=="Gandhi"?16:32,phase);
        var axis=Forward(s.yaw+sweep);
        float height=column?Lerp(2,15,Sin(phase*PI*.5f)):1.72f+phase*s.aim*1.18f;
        player=s.Pin-axis*(s.distance*(1-(column?.093f:.21f)*phase))+U*height;
        var look=Quaternion.LookRotation(s.Pin+U*s.aim-player).eulerAngles;
        yaw=look.y;pitch=DeltaAngle(0,look.x);
    }
    void WalkToStop(int id){
        Arrive(id,true);
        var s=spots[id];
        if(id==napier){
            if(!ExitCar())Notify("No space to walk. Drive ahead and stop at a clear spot.");
            else{pitch=2;CameraPose();}
            return;
        }
        for(int j=0;j<12;j++){
            float angle=s.yaw+(j%2==0?1:-1)*((j+1)/2)*22;
            var p=s.Pin-Forward(angle)*(id==pillar?9.2f:id==labour?6.4f:5.05f);
            if(AtSea(p)||Depth(p)>.1f||Physics.CheckCapsule(p+U*.39f,p+U*1.52f,.36f)||
                Touches(car,p,.4f)||parked.Exists(t=>Touches(t,p,.4f)))continue;
            player=p;player.y=PromenadeHeight(p);mode=Mode.Walk;walkYaw=yaw=angle;
            pitch=-Atan2(s.aim-1.43f,Vector3.Distance(s.Pin,p)+4)*Rad2Deg;
            pitch=Max(-19,pitch);
            pace=hold=0;candidate=null;Notify(s.name);SetCursor();ReadStreetName();CameraPose();
            return;
        }
        Notify("Promenade blocked. Parked at the nearest road.");
    }
}
