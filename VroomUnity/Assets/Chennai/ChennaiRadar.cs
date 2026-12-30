using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // One metre per texel, with the same XZ basis as the street builder.
    const int RadarSize=320, Radius=RadarSize/2;
    readonly Color32[] chart=new Color32[RadarSize*RadarSize];
    Texture2D radar;
    readonly int[] rim=new int[RadarSize];
    Vector3 radarForward,radarRight;
    Vector2 ProjectRadar(Vector3 p){
        var d=p-player;
        return new(Vector3.Dot(d,radarRight),Vector3.Dot(d,radarForward));
    }
    void SetRadarAxes(){
        radarForward=Forward(yaw);
        radarRight=Vector3.Cross(U,radarForward);
    }
    // Scan along the major axis. Clamp each row to the disk, including
    // lines whose endpoints both fall outside the map (long flyovers).
    void Stroke(Vector2 a,Vector2 b,float half,Color32 ink){
        a+=Vector2.one*Radius;b+=Vector2.one*Radius;
        Vector2 d=b-a;
        bool vertical=Abs(d.y)>Abs(d.x);
        if(vertical){a=new(a.y,a.x);b=new(b.y,b.x);}
        if(a.x>b.x)(a,b)=(b,a);
        float slope=(b.y-a.y)/Max(.001f,b.x-a.x);
        float width=half*Sqrt(1+slope*slope);
        int end=Min(RadarSize,CeilToInt(b.x+half*.45f));
        for(int x=Max(0,FloorToInt(a.x-half*.45f));x<end;x++){
            float y=a.y+slope*(Clamp(x+.5f,a.x,b.x)-a.x);
            int top=Min(Radius+rim[x],RoundToInt(y+width));
            for(int j=Max(Radius-rim[x],RoundToInt(y-width));j<top;j++)
                chart[vertical?x*RadarSize+j:j*RadarSize+x]=ink;
        }
    }
    void RadarDot(Vector3 p,int size,Color32 colour){
        var v=ProjectRadar(p);
        if(v.sqrMagnitude>(Radius-size-6)*(Radius-size-6)||v.sqrMagnitude<225)return;
        int x=Radius+RoundToInt(v.x),y=Radius+RoundToInt(v.y);
        for(int i=-size;i<=size;i++)for(int j=-size;j<=size;j++){
            int d=i*i+j*j;
            if(d<=size*size)chart[(y+j)*RadarSize+x+i]=d<=(size-2)*(size-2)?colour:C(0x0b1b23,255);
        }
    }
    void PaintRadar(){
        if(!radar){
            radar=new Texture2D(RadarSize,RadarSize,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<RadarSize;i++){
                float x=i+.5f-Radius;
                rim[i]=RoundToInt(Sqrt((Radius-4)*(Radius-4)-Min(x*x,(Radius-4)*(Radius-4))));
                int extent=RoundToInt(Sqrt(Radius*Radius-x*x));
                System.Array.Fill(chart,C(0xe4e6de,235),i*RadarSize+Radius-extent,extent*2);
            }
        }
        SetRadarAxes();
        for(int i=0;i<RadarSize;i++)
            System.Array.Fill(chart,C(0x10232d,242),i*RadarSize+Radius-rim[i],rim[i]*2);
        var centre=Key(player);
        for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
            var tile=centre+new Vector2Int(x,z);
            if(!details.TryGetValue(tile,out var batch))continue;
            foreach(var s in batch.roads){
                var a=ProjectRadar(s.a);var b=ProjectRadar(s.b);
                if(Min(a.x,b.x)>174||Max(a.x,b.x)<-174||Min(a.y,b.y)>174||Max(a.y,b.y)<-174)continue;
                Stroke(a,b,Clamp(s.half,2.35f,12),s.half>=4?C(0x80959b,255):C(0x536871,255));
            }
        }
        if(routing){
            Vector2 a=ProjectRadar(projection);
            for(int i=segment+1;i<network.path.Count;i++){
                var b=ProjectRadar(network.path[i]);
                Stroke(a,b,3.8f,C(0xffbc45,255));a=b;
            }
        }
        foreach(var v in traffic)if(v.active&&(v.body.position-player).sqrMagnitude>24*24)RadarDot(v.body.position,5,C(0x72ddee,255));
        foreach(int i in tourStops)if(i!=target)RadarDot(spots[i].Pin,7,C(0xf2eee2,255));
        if(mode!=Mode.Drive)RadarDot(car.position,9,C(0x48efc9,255));
        RadarDot(spots[target].Pin,10,C(0xffad28,255));
        if(story!=null){
            for(int i=laneStart;i<pinID;i++)RadarDot(spots[i].Pin,6,C(0x81e6c4,255));
            if(TrackedWorldPoint() is Vector3 goal)RadarDot(goal,10,C(0xffad28,255));
            if(inMarinaRace&&rivalCar)RadarDot(rivalPos,8,C(0x48efc9,255));
            if(PoliceActive){
                RadarDot(policePosition,8,C(0x5093ff,255));
                RadarDot(LastSeen,9,C(0xff6259,255));
            }
            if(inPursuit&&pursuerCar)RadarDot(pursuerPos,10,C(0xf24444,255));
        }
        // Fixed forward arrow with a dark outline.
        for(int layer=0;layer<2;layer++){
            int r=layer==0?18:14;
            for(int y=-r*2/3;y<=r;y++){
                int w=RoundToInt((r-y)*.43f);
                for(int x=-w;x<=w;x++)if(y>=-r*.34f-Abs(x)*.48f)
                    chart[(Radius+y)*RadarSize+Radius+x]=layer==0?C(0x081a23,255):C(0xffffff,255);
            }
        }
        radar.SetPixelData(chart,0);radar.Apply(false);
    }
    void Compass(float h){
        if(Event.current.type!=EventType.Repaint)return;
        PaintRadar();
        var c=new Vector2(128,h-132);
        GUI.DrawTexture(new Rect(c.x-94,c.y-94,188,188),radar);
        var northPoint=c+new Vector2(radarRight.z,-radarForward.z)*92;
        var r=new Rect(northPoint.x-12,northPoint.y-12,24,24);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,dark,0,12);
        GUI.Label(r,"N",new GUIStyle(Style(15,mint,true)){alignment=TextAnchor.MiddleCenter});
    }
}
