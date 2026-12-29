using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    void IITAdministration(CollegeFrame f){
        const int stone=0xe8e3d7,edge=0xb6b7ab;
        // The ends are nearly blind. The north and south elevations have
        // a second concrete screen standing clear of the glazing.
        f.Box(0,-.18f,0,49.8f,4.25f,11.7f,0x5c6660,17,true);
        f.Box(0,4,0,51,20.7f,12.6f,stone,17,true);
        for(int s=-1;s<=1;s+=2){
            var side=s==1?f:new CollegeFrame(this,f.origin,-1.2f);
            for(int i=-5;i<=5;i++){
                float x=i*4.73f;
                side.Box(x,0,-6.67f,.51f,4.1f,.61f,stone,17,true);
                side.Box(x,.12f,-5.91f,4.61f,3.72f,.21f,0x26393a,36);
                side.Box(x,2.84f,-6.04f,4.73f,.09f,.11f,edge);
            }
            for(int k=0;k<6;k++){
                float y=4+3.43f*k;
                side.Box(0,y,-6.87f,51.6f,.31f,2.02f,stone);
                side.Box(0,y+.43f,-6.36f,50.6f,2.87f,.19f,0x244144,36);
                side.Box(0,y+2.52f,-6.54f,51,.12f,.39f,edge);
                side.Box(0,y+.33f,-7.73f,51.5f,.52f,.17f,stone);
                side.Box(0,y+1.05f,-7.75f,51.5f,.09f,.14f,edge);
                for(int j=-13;j<=13;j++){
                    float x=j*1.94f;
                    side.Box(x,y+.26f,-7.08f,.14f,3.21f,1.6f,stone);
                    side.Box(x+.92f,y+.41f,-6.57f,.086f,2.91f,.21f,edge);
                }
                // End wall returns and expressed slab edge.
                f.Box(s*25.63f,y,0,.66f,.29f,14.82f,edge);
                f.Box(s*25.69f,y+.29f,0,.51f,3.15f,1.34f,0xa7a498);
                f.Box(s*25.73f,y+.4f,4.92f,.59f,2.83f,.51f,0x375054,36);
            }
            f.Box(s*25.53f,4,0,.55f,20.66f,14.58f,stone);
            f.Box(s*25.89f,4,0,.41f,21.6f,.89f,edge);
            for(int i=0;i<3;i++){
                float x=s*(10.6f+i*5.35f);
                f.Box(x,.03f,-8.1f,5.16f,.36f,1.02f,edge);
                f.Box(x,.38f,-8.1f,5.09f,.63f,.94f,0x496435);
            }
            f.Box(s*5.75f,.08f,-11.74f,.4f,3.68f,.45f,stone,17,true);
            f.Box(s*23.22f,0,-6.28f,1.28f,4.2f,1.21f,stone);
        }
        f.Box(0,24.58f,0,52.3f,.63f,15.84f,stone);
        f.Box(0,25.2f,1.23f,15.3f,2.73f,8.45f,edge);
        f.Box(0,27.9f,1.23f,16.7f,.29f,9.71f,stone);
        f.Box(0,3.59f,-9.11f,13.42f,.41f,6.97f,stone);
        f.Box(0,3.91f,-12.58f,13.51f,.62f,.26f,0x603b2f);
        f.Label(0,4.22f,-12.73f,12.8f,.58f,"ADMINISTRATION",0xfff3df,0x603b2f);
        for(int i=-2;i<=2;i++)f.Box(i*1.4f,.1f,-6.08f,.073f,3.54f,.17f,stone);
        for(int i=0;i<3;i++)f.Box(0,.07f+i*.14f,-7,9.12f,.14f,3.8f-i*.75f,edge);
        foreach(var pair in tenancies){
            if(pair.Key.Item1!=19454260)continue;
            localDoors.Add(new Entry(f.P(0,0,-7.94f),pair.Value.name,Space.Hall,0,pair.Value));
        }
    }

    void IITGate(CollegeFrame f){
        const int red=0x773631,pale=0xeee9d9,dark=0x322c27;
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                float x=s*(5.47f+6.59f*j);
                f.Box(x,-.16f,0,1.22f,3.59f,1.22f,red,24,true);
                f.Box(x,.06f,0,1.42f,.52f,1.38f,0x5f4539);
                f.Box(x,3.42f,0,1.51f,.21f,1.48f,pale);
                f.Box(x,3.62f,0,1.63f,.19f,1.58f,red);
                f.Box(x,3.8f,0,1.69f,.11f,1.62f,pale);
                Course(f,x,3.9f,0,.41f,.08f,.25f,pale,12);
            }
            for(int k=0;k<2;k++){
                float x=s*(8.8f+k*6.59f);
                f.Box(x,0,0,6.12f,.63f,.51f,red,24,true);
                for(int i=-10;i<=10;i++){
                    float t=i*.27f;
                    float h=1.45f+.078f*t*t;
                    f.Box(x+t,.54f,0,.075f,h,.08f,dark,11);
                    f.Box(x+t,h+.54f,0,.283f,.2f,.42f,red);
                }
                f.Box(x,.97f,0,6.3f,.12f,.12f,dark,11);
            }
            for(int i=0;i<17;i++)f.Box(s*4.78f,.13f,i*.25f,.08f,2.54f-i*.044f,.082f,dark,11);
            for(int j=0;j<2;j++)f.Box(s*4.76f,.41f+j*1.17f,2,.13f,.12f,4.15f,dark,11);
        }
        // Freestanding granite monument beside the carriageway.
        f.Box(-11.93f,-.11f,-1.1f,8.28f,5.2f,1.4f,0x6c3834,17,true);
        for(int j=-1;j<=1;j+=2)f.Box(-11.93f+j*4.18f,0,-1.15f,.25f,5.2f,1.5f,pale);
        f.Box(-11.93f,5.06f,-1.11f,8.95f,.26f,1.76f,pale);
        f.Box(-11.93f,5.32f,-1.11f,8.83f,.29f,1.68f,red);
        f.Box(-11.93f,5.61f,-1.11f,9.28f,.33f,1.95f,pale);
        f.Label(-11.93f,4.21f,-1.83f,7.88f,.94f,"Indian Institute of Technology\nMadras",0xf5d899,0x6c3834);
        // The inset seal is cast in brass. The directory logo includes a
        // wide white wordmark which is absent from the stone panel.
        for(int i=0;i<40;i++){
            Vector3 Seal(float a,float r)=>f.P(-11.93f+r*Cos(a),2.36f+r*Sin(a),-1.86f);
            float t=i*PI/20,u=(i+1)*PI/20;
            foreach(float r in new[]{1.18f,.91f})
                f.Face(Seal(t,r),Seal(t,r-.05f),Seal(u,r-.05f),Seal(u,r),0xe6bb72);
            f.Face(Seal(t,1.09f),Seal(t,.99f),Seal(t+.061f,.99f),Seal(t+.061f,1.09f),0xe6bb72);
        }
        const int gold=0xe6bb72;
        f.Box(-11.93f,1.89f,-1.87f,.75f,.09f,.063f,gold);
        f.Box(-11.93f,1.97f,-1.87f,.12f,.29f,.063f,gold);
        f.Face(f.P(-12.55f,2.37f,-1.87f),f.P(-11.31f,2.37f,-1.87f),f.P(-11.72f,2.16f,-1.87f),f.P(-12.14f,2.16f,-1.87f),gold);
        f.Face(f.P(-11.93f,2.42f,-1.87f),f.P(-12.12f,2.65f,-1.87f),f.P(-11.93f,3.09f,-1.87f),f.P(-11.74f,2.65f,-1.87f),gold);
        f.Box(-11.93f,.01f,-2.65f,9.8f,.36f,1.7f,0xb39877);
        for(int j=-5;j<=5;j++)
            f.Box(-11.93f+j*.85f,.36f,-2.65f,.89f,.52f+(j%2)*.09f,1.53f,0x627e3e);
        foreach(float x in new[]{-17.21f,-6.73f,7.9f,16.8f})
            Model("Palm",f.P(x,0,2.8f),x*12,sector);
    }

    void Gajendra(CollegeFrame f){
        const int cream=0xecd8ad,stone=0x4a525c;
        for(int i=0;i<64;i++){
            float a=2*PI*i/64,b=2*PI*(i+1)/64;
            Vector3 Rim(float t,float h)=>f.P(6.8f*Cos(t),h,6.8f*Sin(t));
            f.Face(Rim(a,0),Rim(a,.32f),Rim(b,.32f),Rim(b,0),i%2==0?0x303238:0xf2ecdb);
        }
        Course(f,0,.32f,0,6.8f,.01f,.03f,0x627a38,64);
        Course(f,0,.36f,0,5.48f,5.5f,.28f,cream,48);
        Course(f,0,.64f,0,5.5f,.01f,.02f,0x4f777a,48);
        Course(f,0,.66f,0,1.1f,.89f,1.14f,cream);
        Course(f,0,1.8f,0,.89f,2.2f,.99f,cream,40);
        Course(f,0,2.79f,0,2.2f,2.28f,.17f,cream,40);
        Course(f,0,2.96f,0,2.28f,.03f,.01f,0x749691,40);
        Course(f,0,2.96f,0,.16f,.43f,.37f,cream);
        Course(f,0,3.33f,0,.43f,.02f,.1f,cream);
        solid=true;Box(f.origin,f.right*1.16f,f.back*1.16f,2.64f,C(cream));solid=false;
        // Paired, outward-facing stone elephants with turquoise cloths.
        for(int s=-1;s<=1;s+=2){
            void Oval(float x,float y,float z,float a,float b,float c,int color){
                for(int j=0;j<8;j++){
                    float u=j*PI/8,v=(j+1)*PI/8;
                    Course(f,s*x,y-b*Cos(u),z,a*Sin(u),a*Sin(v),b*(Cos(u)-Cos(v)),color,14,c/a);
                }
            }
            Oval(3.17f,2.05f,0,1.3f,.8f,.7f,stone);
            Oval(4.25f,2.31f,0,.58f,.7f,.58f,stone);
            for(int j=0;j<4;j++)Course(f,s*(3.14f+(j%2-.5f)*1.43f),.6f,(j/2-.5f)*.79f,.19f,.27f,1.35f,stone,10);
            for(int j=-1;j<=1;j+=2){
                Oval(4.03f,2.23f,.49f*j,.38f,.54f,.19f,0x3c444f);
                Oval(4.63f,2.45f,.36f*j,.06f,.06f,.06f,0x12181b);
                Oval(4.8f,2.01f,.3f*j,.37f,.077f,.063f,cream);
                f.Box(s*3.04f,1.7f,.7f*j,1.3f,.79f,.063f,0x149182);
                f.Box(s*3.04f,1.65f,.7f*j,1.3f,.09f,.069f,0xe2a73f);
            }
            for(int j=0;j<12;j++){
                float a=j*PI/12,b=(j+1)*PI/12;
                Vector3 Cloth(float t,float x)=>f.P(s*3.04f+x,2.46f+.46f*Sin(t),.728f*Cos(t));
                f.Face(Cloth(a,-.65f),Cloth(a,.65f),Cloth(b,.65f),Cloth(b,-.65f),0x149182);
                Oval(4.66f+j*.037f,2.26f-.131f*j+.024f*Max(0,j-8)*j,0,.21f-.009f*j,.24f-.008f*j,.19f-.007f*j,stone);
            }
            Model("Palm",f.P(4.85f*s,.26f,3.4f),s*23,sector);
        }
    }
}
