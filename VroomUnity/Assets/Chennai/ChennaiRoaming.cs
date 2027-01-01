using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Chennai {
    // The showroom cache can be evicted independently of traffic. Each driver
    // keeps one model for its entire trip, even across catalogue shuffles.
    sealed class StreetCar {
        public string key;
        public long start;
        public Mesh mesh;
        public Texture2D paint;
        public Vector2 half;
        public bool assigned;
    }
    readonly List<StreetCar> rotation=new();
    readonly Queue<StreetCar> forecourt=new();
    readonly System.Random vehicleMix=new();
    MaterialPropertyBlock roadFinish;
    BinaryReader roadLibrary;
    byte[] streamBuffer=Array.Empty<byte>();
    int rotationIndex,loadedStreet,highWater;
    static readonly int axleRoll=Shader.PropertyToID("_AxleRoll");
    static readonly VertexAttributeDescriptor[] trafficLayout={
        new(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
        new(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
        new(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
        new(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2),
        new(VertexAttribute.TexCoord1,VertexAttributeFormat.Float16,2)
    };
    void OpenTrafficPool(){
        roadFinish=new MaterialPropertyBlock();
        roadLibrary=new BinaryReader(File.OpenRead(FileAt("Roaming.bin")));
        if(roadLibrary.ReadInt32()!=1)throw new InvalidDataException("Unexpected traffic library");
        int count=roadLibrary.ReadInt32();
        var keys=new HashSet<string>();
        foreach(var item in imports)keys.Add(item.mesh);
        for(int i=0;i<count;i++){
            var id=System.Text.Encoding.UTF8.GetString(roadLibrary.ReadBytes(roadLibrary.ReadInt32()));
            int bytes=roadLibrary.ReadInt32();
            if(!keys.Remove(id)||bytes<=0)throw new InvalidDataException("Invalid traffic record "+id);
            rotation.Add(new StreetCar{key=id,start=roadLibrary.BaseStream.Position});
            roadLibrary.BaseStream.Seek(bytes,SeekOrigin.Current);
        }
        if(keys.Count!=0||rotation.Count<64)throw new InvalidDataException("Incomplete traffic library");
        rotationIndex=count;
        int slots=0;
        for(int i=0;i<104;i++)if(motorPool[i%motorPool.Length]=="Rotate")slots++;
        for(int i=0;i<slots;i++)StageCar();
    }
    void StageCar(){
        if(rotationIndex==rotation.Count){
            for(int i=rotation.Count-1;i>0;i--){
                int j=vehicleMix.Next(i+1);
                (rotation[i],rotation[j])=(rotation[j],rotation[i]);
            }
            rotationIndex=0;
        }
        // A driver still on the road stays in the draw for a later trip.
        int pick=rotationIndex;
        while(pick<rotation.Count&&rotation[pick].assigned)pick++;
        if(pick==rotation.Count){
            // The remaining models are still on the road. Begin a new draw
            // without ever assigning the same car to two drivers.
            rotationIndex=rotation.Count;StageCar();return;
        }
        var model=rotation[pick];
        rotation[pick]=rotation[rotationIndex];
        rotation[rotationIndex++]=model;
        model.assigned=true;
        LoadStreetCar(model);
        forecourt.Enqueue(model);
    }
    void ReadTrafficBytes(int bytes){
        if(streamBuffer.Length<bytes)streamBuffer=new byte[Mathf.NextPowerOfTwo(bytes)];
        int offset=0;
        while(offset<bytes){
            int got=roadLibrary.Read(streamBuffer,offset,bytes-offset);
            if(got==0)throw new EndOfStreamException();
            offset+=got;
        }
    }
    void LoadStreetCar(StreetCar model){
        roadLibrary.BaseStream.Position=model.start;
        int n=roadLibrary.ReadInt32(),count=roadLibrary.ReadInt32();
        Vector3 dimensions=new(roadLibrary.ReadSingle(),roadLibrary.ReadSingle(),roadLibrary.ReadSingle());
        model.half=new Vector2(dimensions.x,dimensions.z)*.5f;
        var mesh=model.mesh=new Mesh{name="Roaming "+model.key};
        mesh.SetVertexBufferParams(n,trafficLayout);
        const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        ReadTrafficBytes(28*n);
        mesh.SetVertexBufferData(streamBuffer,0,0,28*n,0,flags);
        int size=n<65536?2:4;
        mesh.SetIndexBufferParams(count,size==2?IndexFormat.UInt16:IndexFormat.UInt32);
        ReadTrafficBytes(count*size);
        mesh.SetIndexBufferData(streamBuffer,0,0,count*size,flags);
        var bounds=new Bounds(U*(dimensions.y*.5f),dimensions+Vector3.one*.08f);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,count){bounds=bounds,vertexCount=n},flags);
        mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        int bytes=roadLibrary.ReadInt32();
        if(bytes>0){
            var texture=new Texture2D(2,2,TextureFormat.RGB24,true,false){name=mesh.name,wrapMode=TextureWrapMode.Clamp};
            if(!texture.LoadImage(roadLibrary.ReadBytes(bytes),true))throw new InvalidDataException(model.key+" traffic paint");
            model.paint=texture;
        }
        highWater=Math.Max(highWater,++loadedStreet);
    }
    void ReturnStreetCar(StreetCar model){
        if(model==null||!model.mesh)return;
        Destroy(model.mesh);model.mesh=null;
        if(model.paint)Destroy(model.paint);
        model.paint=null;model.assigned=false;loadedStreet--;
    }
    void RotateTrafficModel(Fleet driver){
        if(!driver.shell)return;
        // A car seeded at a red light may be recycled before its first green.
        // Keep its place in the pool until it actually travels on the road.
        if(driver.variant!=null&&driver.rolling<.2f)return;
        if(forecourt.Count==0){
            // A map jump may reseed the whole city at once. Reuse a driver's
            // existing vehicle until the next trip instead of blocking a frame.
            if(driver.variant!=null)return;
            StageCar();
        }
        var old=driver.variant;
        var current=driver.variant=forecourt.Dequeue();
        driver.shell.sharedMesh=current.mesh;
        driver.body.name=current.mesh.name;
        driver.vehicleSize=current.half;
        driver.rolling=0;
        roadFinish.Clear();
        roadFinish.SetVector("_CarState",new Vector4(0,0,0,2));
        if(current.paint)roadFinish.SetTexture("_BaseMap",current.paint);
        driver.finish.SetPropertyBlock(roadFinish);
        ReturnStreetCar(old);
    }
    void RollTraffic(float dt){
        if(forecourt.Count<12)StageCar();
        float beams=Mathf.Clamp01((shower-.45f)*2+Shader.GetGlobalFloat("_Evening"));
        foreach(var v in traffic){
            if(!v.active||v.variant==null)continue;
            v.rolling+=dt*v.running;
            if((v.body.position-player).sqrMagnitude>64*64)continue;
            v.finish.GetPropertyBlock(roadFinish);
            roadFinish.SetFloat(axleRoll,v.rolling);
            roadFinish.SetVector("_CarState",new Vector4(1,beams,v.running<.6f?1:0,2));
            v.finish.SetPropertyBlock(roadFinish);
        }
    }
    void ReleaseTrafficPool(){
        roadLibrary?.Dispose();
        foreach(var model in rotation)ReturnStreetCar(model);
    }
}
