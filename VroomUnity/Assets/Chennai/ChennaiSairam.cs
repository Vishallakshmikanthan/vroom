using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // Continuous runs of bays on the outer elevation and inside the courts.
    // The local front faces -Z. Return elevations run along the outer walls.
    const int ivory=0xfff5dc, honey=0xd39e58, buff=0xf2d29c, slate=0x213b46;
    void CollegeRange(CollegeFrame f,float left,float right,float front,float rear,int levels,
                      int stone=buff,int sill=honey,bool arches=false,bool returns=false,float step=3.6f){
        float w=right-left,d=rear-front,h=levels*step,x=(left+right)/2,z=(rear+front)/2;
        f.Box(x,-.1f,z,w,h+.1f,d,stone,17,true);
        f.Box(x,h,z,w+.46f,.19f,d+.46f,ivory);
        f.Box(x,h+.19f,z,w,.32f,d,stone);
        f.Box(x,h+.51f,z,w-.38f,.03f,d-.38f,0x978f82);
        void Run(Vector3 a,Vector3 axis,Vector3 outward,float len,bool veranda){
            int count=Max(1,RoundToInt(len/(arches?3.95f:3.55f)));
            float b=len/count, projection=veranda?1.03f:.34f;
            void Beam(float at,float y,float reach,float width,float height,float depth,int color){
                Box(a+axis*at+U*y+outward*reach,axis*(width*.5f),-outward*(depth*.5f),height,C(color,color==ivory?41:17));
            }
            Beam(len/2,0,.06f,len,.46f,.15f,0x927960);
            Beam(len/2,h+.47f,.05f,len,.09f,.22f,sill);
            for(int j=0;j<levels;j++){
                float y=j*step;
                Beam(len/2,y+step-.24f,projection/2,len,.21f,projection,ivory);
                Beam(len/2,y+step-.32f,projection-.04f,len,.09f,.12f,sill);
                if(j>0&&veranda){
                    Beam(len/2,y,projection-.12f,len,.64f,.16f,stone);
                    Beam(len/2,y+.65f,projection-.12f,len,.1f,.24f,sill);
                }
                for(int i=0;i<count;i++){
                    float t=(i+.5f)*b;
                    bool door=j==0&&i==count/2&&len>8;
                    float bottom=y+(door?.12f:.87f),opening=y+step-.72f-bottom;
                    var p=a+axis*t+outward*.035f+U*bottom;
                    var side=axis*(b*.335f);
                    Quad(p-side,p-side+U*opening,p+side+U*opening,p+side,C(slate,40));
                    Beam(t,bottom,.072f,.075f,opening,.07f,ivory);
                    Beam(t,y+step-1.1f,.072f,b*.67f,.066f,.07f,ivory);
                    Beam(t,bottom-.08f,.098f,b*.73f,.09f,.22f,sill);
                    if(!arches||!veranda)continue;
                    var spring=a+axis*t+U*(y+step-1.09f)+outward*projection;
                    Vector3 Edge(float angle)=>spring-axis*(Cos(angle)*(b*.5f-.134f))+U*(.76f*Sin(angle));
                    for(int k=0;k<10;k++){
                        var l=Edge(PI*k/10);var r=Edge(PI*(k+1)/10);
                        var top=y+step-.25f;
                        Quad(l,l+U*(top-l.y),r+U*(top-r.y),r,C(stone));
                        Quad(l,r,r-outward*.28f,l-outward*.28f,C(sill));
                    }
                }
            }
            if(veranda)for(int i=0;i<=count;i++){
                Beam(i*b,0,projection-.17f,.27f,h,.32f,ivory);
                Beam(i*b,0,projection-.17f,.4f,.73f,.44f,sill);
            }
        }
        Run(f.P(left,0,front),f.right,-f.back,w,true);
        Run(f.P(right,0,rear),-f.right,f.back,w,false);
        if(returns){
            Run(f.P(left,0,rear),-f.back,-f.right,d,true);
            Run(f.P(right,0,front),f.back,f.right,d,true);
        }
    }

    // Portico, pediment, raking cornice and turned shafts.
    static void CollegePorch(CollegeFrame f,float x,float front,float back,float width,float h,string caption){
        float d=back-front,z=(front+back)/2;
        for(int i=0;i<5;i++)f.Box(x,i*.136f,z-1.04f+i*.19f,width+1.6f-i*.3f,.137f,d+2.08f-i*.38f,0xb89872);
        foreach(float off in new[]{-.432f,-.252f,.252f,.432f}){
            float u=x+off*width;
            foreach(float a in new[]{front+.56f,back-1.27f}){
                float r=width*.032f;
                f.Box(u,.68f,a,r*2.75f,.66f,r*2.75f,ivory,17,true);
                Course(f,u,1.34f,a,r*1.32f,r,.24f,ivory);
                Course(f,u,1.58f,a,r,r*.82f,h-2.12f,ivory,material:41);
                Course(f,u,h-.54f,a,r*.82f,r*1.34f,.34f,ivory);
                f.Box(u,h-.2f,a,r*2.8f,.2f,r*2.8f,ivory);
            }
        }
        f.Box(x,h,z,width,.27f,d,ivory);
        f.Box(x,h+.27f,z,width-.34f,1.1f,d-.32f,buff);
        if(caption.Length>0)f.Label(x,h+.83f,front+.12f,width-.56f,.89f,caption,0x753822,0xf9dda7);
        f.Box(x,h+1.37f,z,width+.48f,.24f,d+.38f,ivory,41);
        float y=h+1.61f;
        for(int s=-1;s<=1;s+=2){
            var foot=f.P(x+s*width*.51f,y,front-.13f);var peak=f.P(x,y+width*.186f,front-.13f);
            var half=f.P(x,y,front-.13f);
            var run=f.back*(d+.28f);
            f.Face(foot,peak,half,half,buff,41);
            f.Face(half+run,peak+run,foot+run,foot+run,buff);
            f.Face(foot,foot+U*.24f,peak+U*.24f,peak,ivory);
            f.Face(foot+U*.24f,foot+run+U*.24f,peak+run+U*.24f,peak+U*.24f,0xc9996b);
        }
        // Small circular relief in the tympanum.
        var centre=f.P(x,y+width*.066f,front-.16f);
        for(int k=0;k<24;k++){
            Vector3 Rim(float a,float r)=>centre+(f.right*Cos(a)+U*Sin(a))*(width*r);
            float a=k*PI/12,b=(k+1)*PI/12;
            f.Face(Rim(a,.052f),Rim(b,.052f),Rim(b,.039f),Rim(a,.039f),ivory);
            f.Face(Rim(a,.039f),Rim(b,.039f),centre,centre,0x384964);
        }
        if(caption.Length>0){
            // Brass gear and open book in the centre of the school seal.
            Vector3 Mark(float u,float v)=>centre+f.right*u+U*v-f.back*.026f;
            for(int i=0;i<32;i++){
                Vector3 Gear(float t,float r)=>Mark(Cos(t)*r,Sin(t)*r);
                float a=i*PI/16,b=(i+1)*PI/16,r=i%2==0?.411f:.359f;
                f.Face(Gear(a,.3f),Gear(a,r),Gear(b,r),Gear(b,.3f),0xf5c961);
            }
            for(int s=-1;s<=1;s+=2)
                f.Face(Mark(0,-.14f),Mark(0,.06f),Mark(.21f*s,.13f),Mark(.21f*s,-.08f),ivory);
        }
    }

    static void CampusPalm(CollegeFrame f,float x,float z,float h){
        Course(f,x,0,z,.25f,.14f,h,0x896947,9);
        for(int i=0;i<18;i++){
            float a=i*2.4f;
            var dir=f.right*Cos(a)+f.back*Sin(a);
            var side=Vector3.Cross(U,dir);
            Vector3 Leaf(float t,float w)=>f.P(x,h,z)+dir*(t*(i%2==0?2.45f:1.82f))+
                U*(t*(i%2==0?2.1f:3.4f)-3.35f*t*t)+side*(w*Sin(PI*t));
            for(int k=0;k<6;k++){
                float l=k/6f,r=(k+1)/6f;
                for(int s=-1;s<=1;s+=2){
                    f.Face(Leaf(l,0),Leaf(l,s*.105f)-U*.06f,
                        Leaf(r,s*.105f)-U*.06f,Leaf(r,0),s==1?0x527631:0x729642);
                    for(int j=0;j<3;j++){
                        float t=l+j/18f;
                        var tip=Leaf(t,s*.4f)+dir*.19f-U*(.16f+.11f*t);
                        f.Face(Leaf(t,0),tip,tip+dir*.05f,Leaf(t+.051f,0),s==1?0x426d36:0x719746);
                    }
                }
            }
        }
    }

    // Seated figure, lotus pedestal and the angled resonator and neck of
    // the veena beside the water garden.
    static void Saraswati(CollegeFrame f,float x,float z){
        const int marble=0xfff4df,ochre=0xcf963f;
        void Shape(float dx,float y,float dz,float w,float h,float d,int color=marble){
            for(int i=0;i<8;i++){
                float a=i*PI/8,b=(i+1)*PI/8;
                Course(f,x+dx,y-h*Cos(a),z+dz,w*Sin(a),w*Sin(b),h*(Cos(a)-Cos(b)),color,12,d/w);
            }
        }
        void Join(Vector3 a,Vector3 b,float r,int color=marble){
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,f.back).normalized*r;
            var v=Vector3.Cross(axis,u);
            Vector3 At(int i)=>u*Cos(i*PI/6)+v*Sin(i*PI/6);
            for(int j=0;j<12;j++)f.Face(a+At(j),b+At(j),b+At(j+1),a+At(j+1),color);
        }
        Vector3 At(float dx,float y,float dz)=>f.P(x+dx,y,z+dz);
        f.Box(x,.13f,z,2.98f,.31f,2.98f,ivory,17,true);
        f.Box(x,.44f,z,2.52f,1.19f,2.52f,0x8c583e,17,true);
        f.Box(x,1.63f,z,2.8f,.16f,2.8f,ivory);
        Shape(0,1.91f,0,1.22f,.22f,1.12f);
        for(int i=0;i<16;i++)Shape(1.04f*Cos(i*PI/8),2,.91f*Sin(i*PI/8),.23f,.24f,.23f);
        Shape(0,2.3f,0,.91f,.38f,.69f);
        Course(f,x,2.33f,z,.66f,.37f,.64f,marble,24,.76f);
        Shape(0,3.15f,0,.51f,.58f,.35f);
        Course(f,x,3.5f,z,.19f,.18f,.35f,marble);
        Shape(0,3.97f,0,.29f,.37f,.29f);
        Shape(0,3.94f,-.279f,.042f,.071f,.04f);
        Course(f,x,4.14f,z,.32f,.11f,.48f,ochre);
        Shape(0,4.63f,0,.092f,.13f,.092f,ochre);
        foreach(int s in new[]{-1,1}){
            Shape(.26f*s,3.85f,-.12f,.073f,.105f,.063f,ochre);
            Shape(.55f*s,2.37f,-.37f,.51f,.27f,.41f);
            var elbow=At(.7f*s,2.99f,-.19f);
            var hand=At(.49f*s,3.08f+.24f*s,-.57f);
            Join(At(.38f*s,3.46f,0),elbow,.13f);
            Join(elbow,hand,.1f);
            Shape(.49f*s,3.08f+.24f*s,-.57f,.13f,.13f,.14f);
        }
        Shape(-.78f,2.59f,-.55f,.43f,.42f,.4f,ochre);
        Join(At(-.78f,2.66f,-.51f),At(1.34f,3.79f,-.51f),.096f,ochre);
        Shape(1.16f,3.52f,-.5f,.21f,.23f,.22f,ochre);
    }

    void SairamEngineering(CollegeFrame f){
        // OSM r10230998 and r10230999 contain interior rings that World.bin
        // flattens. Split the perimeter at the two light courts instead.
        CollegeRange(f,-76,-40,1,15,4,returns:true);
        CollegeRange(f,-40,-35,5,15,4);
        CollegeRange(f,-35,-27,12,15,3);
        CollegeRange(f,-27,-21,5,15,4);
        CollegeRange(f,-21,16,1,15,4,returns:true);
        CollegeRange(f,16,20,6,15,4);
        CollegeRange(f,-82,-73,15,47,4,returns:true);
        CollegeRange(f,13,27,15,47,4,returns:true);
        CollegeRange(f,-76,-40,47,60,4,returns:true);
        CollegeRange(f,-40,-21,47,51,4);
        CollegeRange(f,-21,16,47,60,4,returns:true);
        CollegeRange(f,16,22,47,56,4);
        CollegeRange(f,43,78,2.5f,10,3,returns:true);
        CollegeRange(f,35,45,10,43,3,returns:true);
        CollegeRange(f,73,86,10,43,3,returns:true);
        CollegeRange(f,41,78,43,60,3,returns:true);
        CollegeRange(f,78,82,43,56,3);
        // Recessed glazed lobby and projecting entrance.
        const float x=-3.5f;
        f.Box(x,.1f,-.21f,10.6f,13.4f,1.04f,slate,6,true);
        for(int i=-4;i<=4;i++)f.Box(x+i*1.24f,.12f,-.78f,.09f,13.3f,.14f,ivory,11);
        for(int i=1;i<=4;i++)f.Box(x,i*3.21f,-.8f,10.6f,.14f,.16f,ivory);
        CollegePorch(f,x,-7.2f,1,12.3f,12.82f,"SRI SAIRAM ENGINEERING COLLEGE");
        f.Box(x,3.66f,-1.28f,7.5f,.27f,1.46f,ivory);
        f.Box(x,3.55f,-1.98f,7.36f,.11f,.14f,0xffdc96,4);
        for(int i=-2;i<=2;i++)f.Box(x+i*1.48f,.68f,-.91f,.105f,2.98f,.19f,0xb78c56,11);
        f.Box(x,.7f,-.91f,6,.15f,.19f,0xb78c56,11);
        for(int s=-1;s<=1;s+=2){
            f.Box(x+s*.21f,1.48f,-1.06f,.065f,1.08f,.11f,0xefbe69,11);
            for(int k=0;k<3;k++){
                float cx=x+s*(2.82f+1.32f*k);
                f.Box(cx,12.77f,-3.84f,.15f,.07f,5.8f,0xffd682,4);
            }
            for(int k=0;k<3;k++){
                float at=x+s*(16+8*k);
                f.Box(at,0,-3.55f,6,.37f,1.74f,0xaf805c);
                f.Box(at,.37f,-3.55f,6.14f,.13f,1.85f,ivory);
                for(int j=-4;j<=4;j++){
                    Course(f,at+j*.61f,.49f,-3.55f,.68f,.46f,.56f,0x507236,9);
                    Course(f,at+j*.61f,1.05f,-3.55f,.46f,0,.29f,0x739646,9);
                }
            }
            float u=x+16*s;
            f.Box(u,0,-.07f,3.8f,15.52f,2.4f,buff,17,true);
            for(int j=0;j<4;j++){
                f.Box(u,.9f+3.6f*j,-1.3f,2.21f,2.1f,.08f,slate,40);
                f.Box(u,.79f+3.6f*j,-1.4f,2.53f,.13f,.32f,ivory);
                f.Box(u,1+3.6f*j,-1.38f,.09f,2,.12f,ivory);
            }
            f.Box(u,15.52f,0,4.28f,.28f,2.99f,ivory);
        }
        f.Box(-31,.012f,31,82,.065f,32,0xbca789);
        f.Box(59,.014f,26.5f,28,.063f,32,0xbca789);
        foreach(float a in new[]{-54f,-9f,59f}){
            f.Box(a,.08f,29,20,.1f,19,0x77994d);
            CampusPalm(f,a-7,24,5.7f);CampusPalm(f,a+7,34,6.3f);
        }
        // Reflecting pool lies between the two drive spurs, clear of the
        // east-west carriageways and the drop-off loop at the stairs.
        f.Box(x,.015f,-33.5f,22,.05f,32,0x80994d);
        f.Box(x,.075f,-33.5f,13,.07f,30,0xe1be8e);
        f.Box(x,.15f,-33.5f,10,.32f,26,0x785641,17,true);
        f.Box(x,.47f,-33.5f,10.4f,.1f,26.36f,ivory);
        f.Box(x,.57f,-33.5f,9.66f,.02f,25.67f,0x378798,6);
        Saraswati(f,x+7.67f,-30);
        foreach(float z in new[]{-26f,-34f,-42f}){
            Course(f,x,.59f,z,.75f,.52f,.61f,ivory);
            Course(f,x,1.2f,z,.52f,1.13f,.41f,ivory);
            Course(f,x,1.61f,z,1.13f,0,.02f,0x82cad2);
            for(int i=0;i<10;i++){
                var a=PI*i/5;
                var dir=f.right*Cos(a)+f.back*Sin(a);
                Vector3 Jet(float t)=>f.P(x,1.62f+2.6f*t-3.63f*t*t,z)+dir*t*1.9f;
                var w=Vector3.Cross(U,dir)*.023f;
                for(int j=0;j<8;j++){
                    var p=Jet(j/8f);var q=Jet((j+1)/8f);
                    f.Face(p-w,q-w,q+w,p+w,0xa8e2e7);
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            float u=x+8*s;
            f.Box(u,0,-23.5f,1.48f,.54f,9,0x507333);
            f.Box(u,0,-40.25f,1.48f,.54f,16.5f,0x507333);
            for(int i=0;i<4;i++)CampusPalm(f,u,-20-9*i+(i==1?3:0),5.25f+i*.37f);
            for(int i=0;i<5;i++)CampusPalm(f,x+s*(24+11*i),-6,5.7f+i%2);
        }
    }
}
