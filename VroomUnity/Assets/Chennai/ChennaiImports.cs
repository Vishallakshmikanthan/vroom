using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Chennai {
    [Serializable] sealed class ImportCar {
        public string name,mesh;
        public int offset;
        public bool bike;
    }
    [Serializable] sealed class VehicleList { public List<ImportCar> vehicles; }
    List<ImportCar> imports;
    BinaryReader library;
    readonly List<string> recentImports=new();
    readonly Dictionary<string,Texture2D> finishesByMesh=new();

    // The player is Windows x64. Read tightly packed little-endian channels
    // directly rather than constructing millions of temporary vector objects.
    static T[] Channel<T>(BinaryReader r,int count,int stride) where T:struct {
        int length=checked(count*stride);
        var bytes=r.ReadBytes(length);
        if(bytes.Length!=length||Marshal.SizeOf<T>()!=stride)throw new InvalidDataException("Vehicle channel size");
        var result=new T[count];
        var handle=GCHandle.Alloc(result,GCHandleType.Pinned);
        try {Marshal.Copy(bytes,0,handle.AddrOfPinnedObject(),length);}
        finally {handle.Free();}
        return result;
    }
    void LoadImports(){
        imports=JsonUtility.FromJson<VehicleList>(File.ReadAllText(FileAt("Imports.json"))).vehicles;
        library=new BinaryReader(File.OpenRead(FileAt("Imports.bin")));
        // Street and showroom pairs share one texture and have distinct UV buffers.
        while(true){
            int n=library.ReadInt32();
            if(n==0)break;
            string id=System.Text.Encoding.UTF8.GetString(library.ReadBytes(n));
            ReadFinish(id,models[id]);
        }
    }
    void ReadFinish(string id,Mesh mesh){
        mesh.uv=Channel<Vector2>(library,mesh.vertexCount,8);
        int bytes=library.ReadInt32();
        if(bytes>0){
            var tex=new Texture2D(2,2,TextureFormat.RGB24,true,false){name=id,wrapMode=TextureWrapMode.Clamp,anisoLevel=3};
            if(!tex.LoadImage(library.ReadBytes(bytes),true)){
                Destroy(tex);throw new InvalidDataException(id+" texture");
            }
            finishesByMesh.Add(id,tex);
        }
    }
    void ApplyBodyTexture(Renderer target,string meshName){
        if(meshName.StartsWith("Traffic-",StringComparison.Ordinal))meshName="Dealer-"+meshName.Substring(8);
        if(!finishesByMesh.TryGetValue(meshName,out var tex))return;
        var props=new MaterialPropertyBlock();
        target.GetPropertyBlock(props);
        props.SetTexture("_BaseMap",tex);
        target.SetPropertyBlock(props);
    }
    Mesh ImportMesh(ImportCar item){
        string id=item.mesh;
        if(item.offset<0)return models[id];
        if(models.TryGetValue(id,out var mesh)){
            recentImports.Remove(id);recentImports.Add(id);return mesh;
        }
        library.BaseStream.Position=item.offset;
        int count=library.ReadInt32();
        var positions=Channel<Vector3>(library,count,12);
        var ns=Channel<Vector3>(library,count,12);
        var colors=Channel<Color32>(library,count,4);
        int[] faces=Channel<int>(library,library.ReadInt32(),4);
        mesh=new Mesh{name=id,indexFormat=IndexFormat.UInt32,vertices=positions,normals=ns,colors32=colors,triangles=faces};
        ReadFinish(id,mesh);
        models.Add(id,mesh);
        recentImports.Add(id);
        while(recentImports.Count>5){
            int k=recentImports[0]==loanMesh?1:0;
            string expired=recentImports[k];recentImports.RemoveAt(k);
            Destroy(models[expired]);models.Remove(expired);
            if(finishesByMesh.Remove(expired,out var tex))Destroy(tex);
        }
        return mesh;
    }
    void ReleaseImports(){
        library?.Dispose();
        foreach(var tex in finishesByMesh.Values)Destroy(tex);
        foreach(var id in recentImports)Destroy(models[id]);
    }
}
