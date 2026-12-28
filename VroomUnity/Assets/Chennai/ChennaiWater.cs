using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // One 64 x 64 block covers 128 m. Inflate only visited blocks.
    BinaryReader water;
    int waterX,waterZ;
    readonly Dictionary<int,long> wetBlocks=new();
    readonly Dictionary<int,byte[]> depthCache=new();
    float flood,submersion,sinkRate,waterDepth;
    Vector3 lastDry;
    float dryYaw;
    bool stranded;

    void OpenWater(){
        water=new BinaryReader(File.OpenRead(FileAt("Water.bin")));
        waterX=water.ReadInt32();waterZ=water.ReadInt32();
        int n=water.ReadInt32();
        for(int i=0;i<n;i++){
            int id=water.ReadUInt16()+water.ReadUInt16()*1024;
            wetBlocks.Add(id,water.BaseStream.Position);
            int length=water.ReadUInt16();
            water.BaseStream.Position+=length;
        }
    }
    float Sounding(int x,int z){
        int key=(x>>6)+1024*(z>>6);
        if(!wetBlocks.TryGetValue(key,out long at))return 0;
        if(!depthCache.TryGetValue(key,out var block)){
            water.BaseStream.Position=at;
            using var zip=new GZipStream(new MemoryStream(water.ReadBytes(water.ReadUInt16())),CompressionMode.Decompress);
            block=new byte[4096];
            for(int i=0;i<block.Length;){
                int read=zip.Read(block,i,block.Length-i);
                if(read==0)throw new InvalidDataException("Incomplete water tile");
                i+=read;
            }
            if(depthCache.Count>=128)depthCache.Clear();
            depthCache[key]=block;
        }
        return block[(z&63)*64+(x&63)]*.1f;
    }
    float Depth(Vector3 point){
        if(point.y>.48f)return 0;
        float x=(point.x-waterX)*.5f,z=(point.z-waterZ)*.5f;
        int i=FloorToInt(x),j=FloorToInt(z);
        return Lerp(Lerp(Sounding(i,j),Sounding(i+1,j),x-i),
                    Lerp(Sounding(i,j+1),Sounding(i+1,j+1),x-i),z-j);
    }
    void ResetWater(){
        flood=submersion=sinkRate=waterDepth=0;stranded=false;
        lastDry=player;dryYaw=yaw;
        cityMaterial.SetVector("_ChennaiWake",Vector4.zero);
    }
    void WetDrive(float dt){
        var dir=Forward(yaw);
        float bow=Depth(player+dir*1.55f),stern=Depth(player-dir*1.55f);
        waterDepth=(bow+2*Depth(player)+stern)*.25f;
        if(waterDepth<.025f && !stranded){
            lastDry=player;dryYaw=yaw;
            flood=Max(0,flood-dt*.42f);
        }
        float immersed=SmoothStep(0,1,InverseLerp(.1f,1.3f,waterDepth));
        velocity*=Exp(-dt*immersed*(.72f+Abs(velocity)*.028f));
        carSlide*=Exp(-dt*immersed*2);
        if(waterDepth>.55f)flood=Min(1,flood+dt*(.09f+.16f*immersed));
        else if(!stranded)flood=Max(0,flood-dt*.23f);
        if(flood>.46f && !stranded){stranded=true;EndFare(false);routing=false;}
        // Axles follow the bed in the shallows. Trapped air supports the
        // chassis briefly before the cabin floods and the car settles.
        float draft=.29f+flood*.32f+Max(0,flood-.35f)*Max(0,waterDepth-.61f)/.65f;
        float targetDepth=Min(waterDepth,draft);
        sinkRate+=((targetDepth-submersion)*14-sinkRate*5.8f)*dt;
        submersion=Clamp(submersion+sinkRate*dt,0,waterDepth);
        float speed=Abs(velocity);
        float foam=Clamp01(waterDepth*3)*Clamp01(speed*.18f+.17f+Abs(sinkRate))*Clamp01(2-submersion);
        cityMaterial.SetVector("_ChennaiWake",new Vector4(player.x,player.z,foam,waterDepth));
        cityMaterial.SetVector("_ChennaiHeading",new Vector4(dir.x,dir.z,Mathf.Sign(velocity),speed));
    }
    void RecoverVehicle(){
        ResetDynamics();player=lastDry;yaw=dryYaw;velocity=steer=crashYaw=orbit=0;carSlide=default;
        ResetWater();Stream(player,true);Physics.SyncTransforms();SafeArrival();CameraPose();
        Notify("Vehicle recovered on dry ground");
    }
    void WaterHUD(float w,float h){
        if(mode!=Mode.Drive || (waterDepth<.08f&&!stranded))return;
        var r=new Rect(w*.5f-205,h-203,410,55);
        Panel(r,dark);
        Text(r.x+12,r.y+6,390,16,"Water   "+waterDepth.ToString("0.0")+" m    /    "+
             (stranded?"Engine stalled    R   Recover":"Flooding   "+RoundToInt(flood*100)+"%    R   Recover"),paper);
        Panel(new Rect(r.x+12,r.y+39,386,5),new Color(.3f,.39f,.41f));
        Panel(new Rect(r.x+12,r.y+39,386*flood,5),stranded?Color.yellow:mint);
    }
}
