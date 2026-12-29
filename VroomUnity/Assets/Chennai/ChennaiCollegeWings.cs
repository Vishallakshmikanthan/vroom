using UnityEngine;

public sealed partial class Chennai {
    void SairamInstitute(CollegeFrame f){
        // r10232013 has a 140 m light court and a passage to the forecourt.
        const int ash=0xd1d3d1,blue=0x596f84;
        CollegeRange(f,-84,-2.6f,-46,-33,4,ash,blue);
        CollegeRange(f,2.6f,84,-46,-33,4,ash,blue);
        CollegeRange(f,-84,-70,-33,34,4,ash,blue,returns:true);
        CollegeRange(f,70,84,-33,34,4,ash,blue,returns:true);
        CollegeRange(f,-84,84,34,46,4,ash,blue);
        f.Box(0,4.5f,-39.5f,5.2f,10.4f,13,ash);
        f.Box(0,4.6f,-47.3f,16,10.95f,2.9f,0x37556b,6);
        for(int i=-5;i<=5;i++)
            f.Box(i*1.47f,4.5f,-48.86f,.12f,11.1f,.24f,ivory);
        for(int i=0;i<4;i++)f.Box(0,4.5f+3.6f*i,-48.93f,16.4f,.22f,.23f,ivory);
        f.Box(0,4.28f,-49,24,.38f,6,ivory);
        f.Box(0,4.66f,-51.8f,22,1.1f,.38f,blue);
        f.Label(0,5.21f,-52.02f,21,1,"SRI SAIRAM INSTITUTE OF TECHNOLOGY",0xffffff,blue);
        foreach(int s in new[]{-1,1}){
            f.Box(8*s,0,-48.6f,1.3f,15.87f,2.18f,ivory,17,true);
            f.Box(s*10.85f,0,-50.92f,.5f,4.3f,.6f,ivory,17,true);
            for(int i=0;i<7;i++)f.Box(6.9f*s,.12f*i,-50+.25f*i,8,.122f,8-.5f*i,0xb8ad99);
            for(int i=0;i<6;i++)CampusPalm(f,s*(19+11*i),-51,5.2f+i%2);
            f.Box(36*s,.01f,0,60,.13f,47,0x6a8c52);
            for(int i=-2;i<=2;i++)CampusPalm(f,36*s+i*11,21,6.1f);
        }
    }
    void SairamPolytechnic(CollegeFrame f){
        CollegeRange(f,-51,-42,-63,54,2,returns:true);
        CollegeRange(f,42,51,-63,54,2,returns:true);
        CollegeRange(f,-51,51,54,63,2);
        f.Box(0,3.4f,51,17,.25f,6,ivory);
        f.Box(0,3.65f,48.2f,17,.96f,.36f,0x783533);
        f.Label(0,4.12f,48,16,.88f,"SRI SAIRAM POLYTECHNIC COLLEGE",ivory,0x783533);
        for(int s=-1;s<=1;s+=2){
            f.Box(s*8,0,49,.35f,3.4f,.35f,buff,17,true);
            f.Box(s*21,0,0,28,.13f,89,0x769353);
            for(int i=-2;i<=2;i++)CampusPalm(f,s*30,18*i,5.7f);
        }
    }
    void SairamSiddha(CollegeFrame f){
        const int sun=0xeab548;
        CollegeRange(f,-36,36,-7,4,3,ivory,sun,true);
        for(int s=-1;s<=1;s+=2){
            CollegeRange(f,s*41-4.6f,s*41+4.6f,-32,32,3,ivory,sun,true,true);
            CollegeRange(f,s*47-4,s*47+4,-32,-24,3,ivory,sun,true);
            CollegeRange(f,s*47-4,s*47+4,24,32,3,ivory,sun,true);
            f.Box(7*s,0,-9,1,12.28f,4.3f,sun,17,true);
            for(int i=0;i<3;i++)CampusPalm(f,s*28,-15-i*6,5);
        }
        f.Box(0,0,-9,13.4f,12,3.8f,0x20638b,6,true);
        for(int i=-4;i<=4;i++)f.Box(i*1.45f,0,-11,.1f,12,.22f,ivory);
        for(int i=1;i<=4;i++)f.Box(0,i*3,-11.12f,13.9f,.16f,.19f,ivory);
        f.Box(0,3.2f,-12,16,.3f,4,ivory);
        f.Box(0,3.5f,-13.85f,16,.92f,.3f,0x344364);
        f.Label(0,3.95f,-14.04f,15.8f,.8f,"SRI SAIRAM SIDDHA MEDICAL COLLEGE",ivory,0x344364);
    }
    void StellaMaris(CollegeFrame f){
        const int grey=0xdbd8d0,rust=0xad4931;
        CollegeRange(f,-23,24,-7.5f,2.5f,4,grey,rust);
        CollegeRange(f,-34,-23,-15,14,4,grey,rust,returns:true);
        CollegeRange(f,24,34,-14,14,4,grey,rust,returns:true);
        f.Box(0,0,4.8f,6,15,4.6f,grey,17,true);
        f.Box(0,3.13f,-9.83f,11,.28f,4.9f,ivory);
        f.Box(0,3.41f,-12,11,.82f,.42f,rust);
        f.Label(0,3.82f,-12.24f,10,.74f,"STELLA MARIS COLLEGE",ivory,rust);
        for(int s=-1;s<=1;s+=2){
            f.Box(s*5,0,-11.67f,.47f,3.13f,.47f,grey,17,true);
            for(int i=0;i<3;i++)CampusPalm(f,s*(9+5*i),-14,5.3f+i*.6f);
        }
    }
    void DovetonHouse(CollegeFrame f){
        const int white=0xfffcf0,tile=0x9b4028;
        CollegeRange(f,-14,14,-10,3,2,white,white,false,true,4.55f);
        for(int s=-1;s<=1;s+=2){
            CollegeRange(f,18*s-4.1f,18*s+4.1f,-5,3,2,white,white,false,true,4.35f);
            float u=s*14;
            var a=f.P(u-8,9.65f,-11);var b=f.P(u+8,9.65f,-11);
            var c=f.P(u+8,9.65f,4);var d=f.P(u-8,9.65f,4);
            var ridge=f.P(u,12.5f,-3.5f);
            f.Face(a,ridge,ridge,b,tile);f.Face(b,ridge,ridge,c,tile);
            f.Face(c,ridge,ridge,d,tile);f.Face(d,ridge,ridge,a,tile);
        }
        f.Box(0,0,6,18,9,7,white,17,true);
        Course(f,0,0,10,9.7f,9.7f,9,white,18);
        Course(f,0,9,10,10,0,3,tile,18);
        CollegePorch(f,0,-15,-10,11,8.85f,"");
    }
}
