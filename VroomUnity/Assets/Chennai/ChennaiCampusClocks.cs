using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Masonry bezels and hands on the four elevations. Clockwork is a fixed
    // architectural detail, like the dial on Central station.
    static void CollegeDial(CollegeFrame f,float y,float z,float r){
        Vector3 At(float a,float radius,float depth)=>f.P(Sin(a)*radius*r,y+Cos(a)*radius*r,z-depth);
        for(int i=0;i<48;i++){
            float a=PI*i/24,b=PI*(i+1)/24;
            f.Face(At(a,.01f,.04f),At(a,1,.04f),At(b,1,.04f),At(b,.01f,.04f),0xfff2d6);
            f.Face(At(a,.92f,.06f),At(a,1.06f,.06f),At(b,1.06f,.06f),At(b,.92f,.06f),0x45332b);
            f.Face(At(a,1.06f,-.11f),At(b,1.06f,-.11f),At(b,1.06f,.06f),At(a,1.06f,.06f),0x4c3b32);
            float k=i%4==0?.038f:.011f,t=i%4==0?.69f:.84f;
            f.Face(At(a-k,t,.08f),At(a-k,.91f,.08f),At(a+k,.91f,.08f),At(a+k,t,.08f),0x201f26);
        }
        foreach(float a in new[]{-PI/3,PI/3}){
            var w=(f.right*Cos(a)-U*Sin(a))*(r*.038f);
            var a0=At(a,-.13f,.1f);var tip=At(a,a<0?.59f:.81f,.1f);
            f.Face(a0-w,tip-w*.55f,tip+w*.55f,a0+w,0x181922);
        }
    }

    void ChepaukTower(CollegeFrame f){
        const int brick=0xa94a35,trim=0xedd0b5;
        var centre=f.P(-3,0,-13.2f);
        // The shaft sits on the projecting central bay in the library court.
        f.Box(-3,7,-13.2f,10.2f,23.8f,10.2f,brick,24);
        f.Box(-3,30.72f,-13.2f,11.51f,.47f,11.51f,trim);
        f.Box(-3,31.18f,-13.2f,9.37f,1.42f,9.37f,brick,24);
        f.Box(-3,32.6f,-13.2f,8.15f,3.96f,8.15f,trim);
        f.Box(-3,36.56f,-13.2f,9.2f,.35f,9.2f,trim);
        Cupola(f,-3,36.91f,-13.2f,4.17f,trim,0x4b352a);
        for(int i=0;i<4;i++){
            var side=new CollegeFrame(this,centre,-79.3f+i*90);
            CollegeDial(side,26.22f,-5.19f,1.84f);
            for(int s=-1;s<=1;s+=2){
                side.Box(4.57f*s,13,-5.15f,.61f,17.69f,.31f,brick,24);
                side.Box(4.24f*s,31.3f,-4.3f,1.14f,2.08f,1.17f,trim);
                Cupola(side,4.24f*s,33.35f,-4.3f,.72f,trim,trim);
            }
            for(int k=-1;k<=1;k++){
                side.Box(k*2.06f,32.79f,-4.17f,1.3f,2.68f,.17f,0x382c29);
                ArcadeHead(side,k*2.06f,35.13f,-4.29f,.65f,.74f,.14f,.12f,trim,trim,8);
                for(int j=-2;j<=2;j++)side.Box(k*2.06f+j*.21f,32.79f,-4.29f,.05f,2.42f,.07f,trim);
            }
            side.Box(0,15,-5.24f,1.68f,6.15f,.35f,trim);
            side.Box(0,15.15f,-5.45f,1.12f,5.58f,.12f,0x322821);
            side.Box(0,17.71f,-5.69f,1.98f,.53f,.76f,trim);
            ArcadeHead(side,0,20.25f,-5.61f,.55f,.59f,.19f,.13f,trim,trim);
        }
        f.Box(-3,10.3f,-18.52f,12.5f,.58f,2.46f,trim);
        f.Label(-3,11.53f,-18.48f,9.72f,1.18f,"UNIVERSITY OF MADRAS",0xffedc4,0x913c2c);
    }

    void GuindyCourt(CollegeFrame f){
        const int cream=0xf6e7cf,red=0xa3372c;
        var clock=f.P(0,0,-23);
        for(int i=0;i<4;i++){
            var face=new CollegeFrame(this,clock,-172.3f+i*90);
            face.Box(0,15.96f,-5.43f,9.61f,5.43f,1.03f,red,24);
            CollegeDial(face,18.82f,-6,1.21f);
            for(int s=-1;s<=1;s+=2)face.Box(s*4.46f,16,-5.78f,.52f,5.37f,.42f,cream);
            face.Box(0,21.37f,-5.67f,10.24f,.42f,1.16f,cream);
        }
        // The Red Building's deep porte-cochère projects from the original hall.
        f.Box(0,6.35f,-33.56f,13.36f,.62f,7.53f,cream);
        f.Box(0,6.98f,-33.56f,12.94f,.48f,7.5f,red,24);
        f.Box(0,7.47f,-37.03f,13.45f,.18f,.63f,cream);
        for(int i=-10;i<=10;i++)f.Box(.61f*i,7.61f,-37,.2f,.68f,.24f,cream);
        f.Box(0,8.27f,-37.03f,13.22f,.18f,.39f,cream);
        for(int s=-1;s<=1;s+=2){
            f.Box(s*4.76f,0,-36.1f,3.45f,6.37f,2.31f,red,24,true);
            for(int k=0;k<6;k++)f.Box(s*5.92f,.45f+k,-36.23f,1.29f,.28f,2.48f,cream);
            f.Box(s*4.76f,0,-36.29f,3.68f,.56f,2.55f,cream);
            var side=new CollegeFrame(this,f.P(s*6.5f,0,-32.54f),-172.3f-s*90);
            ArcadeHead(side,0,3.48f,0,2.54f,2.44f,.62f,.26f,red,cream);
            for(int j=0;j<11;j++){
                float z=-42-j*2.4f;
                f.Box(5*s,.04f,z,1.36f,.63f,2.36f,0x486937);
                if(j%3==0){
                    Course(f,s*3.7f,.09f,z,.11f,.12f,1.01f,0x4f4638,10);
                    Course(f,s*3.7f,1.08f,z,.29f,.33f,.23f,0xffdfac,12);
                    Course(f,s*3.7f,1.31f,z,.38f,0,.2f,0x574731,12);
                }
            }
        }
        ArcadeHead(f,0,3.43f,-37.29f,3.04f,2.46f,1.21f,.4f,red,cream);
        f.Box(0,14.47f,-31.33f,13.56f,1.29f,.22f,red);
        f.Label(0,15.12f,-31.48f,13.37f,1.17f,"COLLEGE OF ENGINEERING, GUINDY",cream,red,"anna");
    }
}
