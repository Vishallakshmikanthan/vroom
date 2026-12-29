using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Bands of a turned moulding. Front and back radii can differ for
    // flattened bowls, fluted columns and dome finials.
    static void Course(CollegeFrame f,float x,float y,float z,float r,float top,float height,int color,int sides=24,float aspect=1,int material=17){
        Vector3 Point(int i,float radius,float h){
            float a=2*PI*i/sides;
            return f.P(x+Cos(a)*radius,y+h,z+Sin(a)*radius*aspect);
        }
        for(int i=0;i<sides;i++)
            f.Face(Point(i,r,0),Point(i,top,height),Point(i+1,top,height),Point(i+1,r,0),color,material);
    }
    static void Cupola(CollegeFrame f,float x,float y,float z,float r,int stone,int metalwork){
        Course(f,x,y,z,r*1.04f,r,.09f*r,stone);
        for(int j=0;j<9;j++){
            float a=j*PI/18,b=(j+1)*PI/18;
            Course(f,x,y+r*(Sin(a)+.09f),z,r*Cos(a),Max(.02f,r*Cos(b)),r*(Sin(b)-Sin(a)),stone);
        }
        Course(f,x,y+r*1.08f,z,r*.16f,r*.06f,.16f*r,metalwork,12);
        Course(f,x,y+r*1.24f,z,r*.07f,0,.24f*r,metalwork,12);
    }
    // A true arch opening with a soffit and a raised outer band.
    static void ArcadeHead(CollegeFrame f,float x,float y,float z,float r,float rise,float depth,float trim,int wall,int stone,int segments=14){
        Vector3 Arc(float t,float outwards,float back)=>f.P(x-Cos(t)*(r+outwards),y+Sin(t)*(rise+outwards),z+back);
        Vector3 Top(Vector3 v)=>v+U*(y+rise+trim+.12f-v.y);
        for(int j=0;j<segments;j++){
            float a=PI*j/segments,b=PI*(j+1)/segments;
            var l=Arc(a,0,0);var h=Arc(b,0,0);
            var ll=Arc(a,trim,0);var hh=Arc(b,trim,0);
            f.Face(l,ll,hh,h,stone);
            f.Face(ll,Top(ll),Top(hh),hh,wall);
            f.Face(l,h,h+depth*f.back,l+depth*f.back,stone);
            f.Face(l+depth*f.back,h+depth*f.back,Top(h)+depth*f.back,Top(l)+depth*f.back,wall);
        }
    }
    static void SathyabamaLantern(CollegeFrame f,float x,float y,float z,float r,bool open){
        const int white=0xfff9eb;
        int count=open?12:8;
        Course(f,x,y,z,r*1.1f,r,.18f*r,white);
        Course(f,x,y+r*.17f,z,r*.83f,r*.83f,.72f*r,open?0x473b34:white);
        for(int j=0;j<count;j++){
            float angle=2*PI*j/count;
            float dx=x+r*.93f*Cos(angle),dz=z+r*.93f*Sin(angle);
            Course(f,dx,y+.13f*r,dz,.09f*r,.073f*r,.75f*r,white,8);
            Course(f,dx,y+.74f*r,dz,.08f*r,.18f*r,.16f*r,white,8);
        }
        Course(f,x,y+r*.84f,z,r*.94f,1.06f*r,r*.14f,white);
        Cupola(f,x,y+.97f*r,z,r,white,0xcb9d56);
    }

    void Sathyabama(CollegeFrame f){
        const int white=0xf8f6ec,cream=0xe4d7bb;
        // Three storeys, with twice as many narrow arches above the loggia.
        f.Box(0,-.2f,1,74,14.8f,24,0xb7afa0,17,true);
        for(int end=-1;end<=1;end+=2){
            var side=end==1?f:new CollegeFrame(this,f.origin,101.4f);
            float z=end==1?-14.7f:-14.25f;
            for(int row=0;row<3;row++){
                int bays=row==0?17:34;
                float pitch=74f/bays;
                float baseY=row==0?.14f:5.4f+(row-1)*4.55f;
                float spring=baseY+(row==0?3.1f:2.8f);
                float radius=pitch*(row==0?.425f:.389f);
                float rise=row==0?1.61f:1;
                for(int i=0;i<bays;i++){
                    float x=(i+.5f)*pitch-37;
                    side.Box(x,baseY,z+3.15f,pitch-.16f,spring-baseY+rise,1.3f,0x263033,36);
                    ArcadeHead(side,x,spring,z,radius,rise,.68f,.125f,white,row==0?cream:white,10);
                    side.Box(x,baseY,z+.54f,pitch,.16f,1.4f,cream);
                    if(row!=0)side.Box(x,baseY,z+.16f,pitch,.72f,.3f,white);
                }
                for(int i=0;i<=bays;i++){
                    float x=i*pitch-37;
                    side.Box(x,baseY,z+.35f,pitch-2*radius,spring-baseY+rise+.3f,.66f,white);
                    side.Box(x,spring-.15f,z+.32f,pitch-2*radius+.22f,.16f,.91f,cream);
                    if(row==0)side.Box(x,.09f,z+.4f,pitch-2*radius+.26f,.51f,.95f,cream);
                }
                float y=spring+rise+.24f;
                side.Box(0,y,z+1.91f,75,.5f,4.02f,white);
                side.Box(0,y+.32f,z-.11f,75.3f,.12f,.41f,cream);
            }
            side.Box(0,14.58f,z+1,74.7f,.59f,2,white);
            for(int i=-36;i<=36;i++)side.Box(i,15.17f,z+.11f,.46f,.39f,.32f,white);
            for(int i=-2;i<=2;i++)
                side.Box(i*14.88f,.1f,z-.06f,.41f,15.31f,.49f,white);
        }
        f.Box(0,14.59f,0,75,.36f,29,0xc6bda3);
        for(int s=-1;s<=1;s+=2){
            for(int row=0;row<3;row++)
                for(int j=-3;j<=3;j++){
                    float z=j*3.47f;
                    f.Box(37.08f*s,1.1f+row*4.6f,z,.25f,2.73f,2.21f,0x263e43,36);
                    f.Box(37.28f*s,3.84f+row*4.6f,z,.68f,.25f,2.86f,white);
                }
            f.Box(s*34.3f,0,-12.2f,5.9f,15.78f,5.9f,white,17,true);
            for(int k=0;k<3;k++)f.Box(s*34.3f,1+k*4.71f,-15.21f,2.13f,2.98f,.18f,0x253039,36);
            SathyabamaLantern(f,34.3f*s,15.75f,-12.2f,2.83f,true);
            // Low planting beside the portico, clear of the approach road.
            for(int j=1;j<6;j++){
                float x=s*(j*5.25f+3);
                f.Box(x,.05f,-16.85f,5,.4f,1.4f,cream);
                f.Box(x,.46f,-16.85f,4.87f,.48f,1.26f,0x5c7933);
            }
        }
        f.Box(0,14.95f,-4,15,.96f,15,white);
        SathyabamaLantern(f,0,15.9f,-4,6.82f,true);
        f.Box(0,4.83f,-16.1f,14,.67f,4.57f,white);
        f.Label(0,5.19f,-18.42f,13.8f,.56f,"SATHYABAMA",0x254654,white);
        foreach(float x in new[]{-6.4f,-2.34f,2.34f,6.4f}){
            Course(f,x,.11f,-17.72f,.33f,.27f,4.85f,white,12);
            Course(f,x,.1f,-17.72f,.48f,.4f,.61f,cream,12);
        }
        for(int j=0;j<3;j++)f.Box(0,.045f+.12f*j,-15.61f,15-j,.12f,5-j,0xbaa88e);
    }

    void SathyabamaGate(CollegeFrame f){
        // Parallel carriageways are 19.4 m apart. Keep both portals open.
        const int stone=0xfaf7eb,cream=0xe2c795;
        f.Box(0,-.16f,0,6.9f,13.86f,5,stone,17,true);
        f.Box(0,.02f,-2.56f,2.34f,3.4f,.17f,0x302e2b);
        f.Box(0,3.44f,-2.61f,2.76f,.32f,.38f,cream);
        for(int s=-1;s<=1;s+=2){
            float x=s*9.7f;
            ArcadeHead(f,x,5.17f,-2.42f,6.25f,5.9f,4.84f,.41f,stone,cream,28);
            f.Box(s*17.71f,-.16f,0,3.52f,13.86f,5,stone,17,true);
            f.Box(s*20.9f,0,0,3.04f,3.63f,3.5f,stone,17,true);
            for(int k=0;k<5;k++)
                f.Box(s*20.9f,3.61f+k*.14f,0,3.38f-.11f*k,.14f,3.82f-.11f*k,stone);
            Cupola(f,s*20.9f,4.3f,0,1.57f,stone,cream);
            SathyabamaLantern(f,s*17.6f,13.74f,0,1.9f,false);
            foreach(float post in new[]{s*2.78f,s*16.62f,s*18.84f}){
                Course(f,post,0,-2.57f,.33f,.28f,5.18f,stone,12);
                Course(f,post,4.93f,-2.57f,.29f,.5f,.24f,cream,12);
            }
            f.Box(s*9.7f,11.52f,0,12.52f,2.18f,4.92f,stone);
            f.Box(s*9.7f,11.51f,-2.59f,13,.19f,.55f,cream);
            // Open iron leaves folded behind the piers.
            for(int side=-1;side<=1;side+=2){
                float hinge=x+side*6.14f;
                for(int i=0;i<25;i++)f.Box(hinge,.16f,1+i*.24f,.059f,2.82f-i*.036f,.048f,0x34302c,11);
                for(int j=0;j<2;j++)f.Box(hinge,.32f+j*1.28f,3.87f,.09f,.09f,5.96f,0x373331,11);
            }
        }
        f.Box(0,13.65f,0,39.5f,.46f,5.67f,stone);
        for(int i=-23;i<=23;i++)f.Box(i*.819f,14.09f,0,.37f,.46f,5.25f,stone);
        SathyabamaLantern(f,0,14.1f,0,3.82f,true);
        f.Label(0,12.61f,-2.55f,28,1.92f,"SATHYABAMA",0x0b495d,stone);
        f.Box(0,5.1f,-2.61f,7.8f,.43f,.87f,cream);
        f.Label(0,6.48f,-2.58f,6.19f,.79f,"INSTITUTE OF SCIENCE AND TECHNOLOGY",0x705126,stone);
    }
}
