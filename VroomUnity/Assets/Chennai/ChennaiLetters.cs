using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Front triangles plus perimeter loops in units of cap height. Holes are
    // wound opposite the outside so their reveals also face the light.
    sealed class CastPart {
        public Vector2[] points;
        public int[] ends,indices;
    }
    readonly (float advance,CastPart[] parts)[] castLetters=new (float,CastPart[])[127];
    void ReadLetters(){
        using var f=new BinaryReader(File.OpenRead(FileAt("Letters.bin")));
        for(int i=32;i<127;i++){
            float advance=f.ReadSingle();
            var parts=new CastPart[f.ReadByte()];
            for(int k=0;k<parts.Length;k++){
                var part=parts[k]=new CastPart{
                    ends=new int[f.ReadByte()],points=new Vector2[f.ReadUInt16()],indices=new int[f.ReadUInt16()]};
                for(int j=0;j<part.ends.Length;j++)part.ends[j]=f.ReadUInt16();
                for(int j=0;j<part.points.Length;j++)part.points[j]=new Vector2(f.ReadSingle(),f.ReadSingle());
                for(int j=0;j<part.indices.Length;j++)part.indices[j]=f.ReadUInt16();
            }
            castLetters[i]=(advance,parts);
        }
    }
    void RaisedSign(Vector3 center,Vector3 normal,float w,float h,string text,int ink,int background){
        if(string.IsNullOrWhiteSpace(text)||w<=0||h<=0)return;
        text=text.Trim().Replace('’','\'').Replace('–','-').Replace('·','.');
        float run=0;
        foreach(char ch in text){
            if(ch<32||ch>=127){
                Fascia(center,normal,w,h,text,ink,background,true);
                return;
            }
            run+=castLetters[ch].advance+.035f;
        }
        float scale=Min(w*.94f/run,h*.63f);
        var d=Vector3.Cross(normal,U);
        // Fit flush to both the older inset signs and the new exposed lintels.
        Box(center-normal*.026f-U*(h*.5f),d*(w*.5f),normal*.032f,h,C(background));
        currentDetail.letters.Add((center+normal*.006f-U*(scale*.49f)-d*(run*scale*.5f),normal,scale,text,ink));
    }
    void CastName(Vector3 origin,Vector3 n,float scale,string text,int ink){
        var d=Vector3.Cross(n,U);
        var relief=n*Clamp(scale*.115f,.025f,.17f);
        var side=C(ink,11);
        var face=C(ink,43);
        foreach(char ch in text){
            var glyph=castLetters[ch];
            foreach(var part in glyph.parts){
                int first=pos.Count;
                foreach(var p in part.points)Vertex(origin+(d*p.x+U*p.y)*scale+relief,face);
                var t=part.indices;
                for(int i=0;i<t.Length;i+=3)Tri(first+t[i],first+t[i+2],first+t[i+1]);
                int start=0;
                foreach(int end in part.ends){
                    for(int j=start;j<end;j++){
                        var a=pos[first+j];var b=pos[first+(j+1==end?start:j+1)];
                        Quad(a-relief,b-relief,b,a,side);
                    }
                    start=end;
                }
            }
            origin+=d*((glyph.advance+.035f)*scale);
        }
    }
}
