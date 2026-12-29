using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // All three footprints follow the exterior rings in the Chennai extract.
    // Coordinates inside a CollegeFrame are metres from that site's origin.
    const int Limestone=0xecd8b6, Ivory=0xfff5de, Granite=0x968982, RedBrick=0xb1442d;

    void CollegeTriangle(Vector3 a,Vector3 b,Vector3 c,int rgb){
        int start=pos.Count;
        var tint=C(rgb);
        Vertex(a,tint);Vertex(b,tint);Vertex(c,tint);
        Tri(start,start+1,start+2);
    }

    // Open to the back for a walkable arcade, or closed with a glazed/shuttered infill.
    // A lancet is formed by two intersecting circular arcs, rather than an ellipse.
    void CollegeArch(CollegeFrame f,float x,float y,float z,float width,float jamb,
                            float rise,float trim,int edge,int fill=0,bool pointed=false,
                            int side=0,float reveal=.24f,int spandrel=0){
        Vector3 Point(float u,float h,float d)=>side==0 ? f.P(x+u,y+h,z+d) : f.P(x-d*side,y+h,z+u*side);
        float radius=width*.5f;
        const int segments=12;
        Vector3 Crown(int i,float dr,float depth){
            float a=i*PI/segments;
            float u=-Cos(a),v=Sin(a);
            if(pointed){
                float theta=Min(i,segments-i)*PI/(3*segments);
                u=(1-2*Cos(theta))*(i>segments/2?-1:1);
                v=Sin(theta)*1.15470054f;
            }
            return Point(u*(radius+dr),jamb+v*(rise+dr),depth);
        }
        int shade=fill==0?0x796454:0x968479;
        for(int s=-1;s<=1;s+=2){
            float u=radius*s,t=(radius+trim)*s;
            f.Face(Point(u,0,0),Point(u,jamb,0),Point(t,jamb,0),Point(t,0,0),edge);
            f.Face(Point(u,0,reveal),Point(u,jamb,reveal),Point(u,jamb,0),Point(u,0,0),shade);
        }
        if(fill!=0)f.Face(Point(-radius,0,reveal),Point(-radius,jamb,reveal),
                          Point(radius,jamb,reveal),Point(radius,0,reveal),fill);
        for(int i=0;i<segments;i++){
            var a=Crown(i,0,0);var b=Crown(i+1,0,0);
            var c=Crown(i+1,0,reveal);var d=Crown(i,0,reveal);
            var l=Crown(i,trim,0);var r=Crown(i+1,trim,0);
            f.Face(a,b,r,l,edge);
            f.Face(a,d,c,b,shade);
            if(fill!=0)CollegeTriangle(d,c,Point(0,jamb,reveal),fill);
            if(spandrel==0)continue;
            float cap=y+jamb+rise+trim+.12f;
            f.Face(l,l+U*(cap-l.y),r+U*(cap-r.y),r,spandrel,spandrel==RedBrick?24:17);
        }
    }

    // Ruled bands approximate stone drums, ogival roofs and octagonal needles.
    void CollegeDrum(CollegeFrame f,float x,float z,float y,float h,float r,float top,int rgb,int n=8){
        Vector3 Ring(int i,float height,float radius){
            float angle=(2*i+1)*PI/n;
            return f.P(x+Sin(angle)*radius,height,z-Cos(angle)*radius);
        }
        for(int i=0;i<n;i++){
            if(top<.01f)CollegeTriangle(Ring(i,y,r),f.P(x,y+h,z),Ring(i+1,y,r),rgb);
            else f.Face(Ring(i,y,r),Ring(i,y+h,top),Ring(i+1,y+h,top),Ring(i+1,y,r),rgb);
        }
    }

    void ClockDial(CollegeFrame f,float x,float y,float z,float r,int side=0){
        Vector3 Point(float a,float radius,float depth){
            float u=Sin(a)*radius*r,v=Cos(a)*radius*r;
            return side==0?f.P(x+u,y+v,z-depth):f.P(x+depth*side,y+v,z+u*side);
        }
        const int dial=0xffecc0,ironwork=0x392927;
        for(int i=0;i<36;i++){
            float a=i*PI/18,b=(i+1)*PI/18;
            f.Face(Point(a,1,0),Point(b,1,0),Point(b,.86f,.025f),Point(a,.86f,.025f),ironwork);
            CollegeTriangle(Point(a,.86f,.025f),Point(b,.86f,.025f),Point(0,0,.025f),dial);
            if(i%3==0)f.Face(Point(a-.04f,.66f,.04f),Point(a-.04f,.81f,.04f),
                              Point(a+.04f,.81f,.04f),Point(a+.04f,.66f,.04f),ironwork);
        }
        void Hand(float angle,float length){
            var root=Point(0,0,.06f);var end=Point(angle,length,.06f);
            var w=Point(angle+PI*.5f,.042f,.06f)-root;
            f.Face(root-w,end-w,end+w,root+w,ironwork);
        }
        Hand(-1.08f,.49f);Hand(1.04f,.72f);
    }

    // Presidency College, Kamarajar Salai. W31900265 has two deep courtyards,
    // projecting end pavilions and a much narrower outer wing.
    void Presidency(CollegeFrame f){
        const int arch=0xdbc6a8,shutter=0x166765,shadow=0x392f2d;
        // Recessed passages behind the three portico bays and both arcades.
        void Block(float x,float z,float width,float depth,float h=14.5f){
            f.Box(x,-.12f,z,width,h+.12f,depth,RedBrick,24,true);
            f.Box(x,0,z,width+.16f,1,depth+.16f,Granite);
            f.Box(x,6.08f,z,width+.32f,.32f,depth+.32f,Limestone);
            f.Box(x,h-.58f,z,width+.56f,.26f,depth+.56f,arch);
            f.Box(x,h,z,width+.6f,.25f,depth+.6f,Granite);
        }
        Block(1,11,75,25.4f);
        Block(-45,20.9f,18.7f,52.4f);
        Block(46.8f,23.2f,18.8f,58.5f);
        Block(-65,6,21,17.7f,10);
        Block(-73,69,14.1f,51,10);
        Block(-52.6f,55.3f,39.2f,14.9f,10);
        Block(63,32.8f,20,52,10);
        // Long return walls and the rear court, including the slate-green shutters.
        for(int s=-1;s<=1;s+=2){
            float outer=s<0?-54.4f:56.25f;
            for(int j=0;j<11;j++){
                float z=-2.9f+j*4.55f;
                for(int level=0;level<2;level++){
                    float baseY=level*6.7f+1.28f;
                    CollegeArch(f,outer+s*.28f,baseY,z,2.34f,2.64f,1.15f,.2f,arch,shutter,false,s,.19f);
                    f.Box(outer+s*.21f,baseY,z,.11f,3.55f,.083f,shadow);
                    f.Box(outer+s*.22f,baseY+2.64f,z,.12f,.1f,2.4f,Limestone);
                }
            }
            for(int j=0;j<7;j++){
                float x=1+s*(j+.5f)*5;
                f.Box(x,1,23.85f,2.42f,3.65f,.24f,shutter);
                f.Box(x,7.8f,23.85f,2.42f,4.39f,.24f,shutter);
                f.Box(x,7.5f,24,2.9f,.25f,.45f,Limestone);
            }
        }
        // Granite courses, oversized keystones and paired lights in the upper arcade.
        void Gallery(float cx,float z,float width,int bays,bool paired,bool glazed){
            float unit=width/bays;
            int stone=0x9f9185;
            f.Box(cx,0,z+1.83f,width,.22f,3.88f,Granite);
            f.Box(cx,5.26f,z+1.92f,width,1.08f,3.84f,RedBrick,24);
            f.Box(cx,5.94f,z+1.78f,width+.18f,.25f,4.08f,arch);
            f.Box(cx,6.45f,z+1.72f,width+.24f,.31f,4.1f,Granite);
            f.Box(cx,12.54f,z+1.88f,width,1.38f,3.76f,RedBrick,24);
            f.Box(cx,13.42f,z+1.74f,width+.3f,.36f,4.12f,Limestone);
            f.Box(cx,13.87f,z+1.67f,width+.49f,.22f,4.23f,Granite);
            f.Box(cx,14.14f,z,width,.15f,.46f,Granite);
            f.Box(cx,15.05f,z,width+.19f,.19f,.5f,Limestone);
            for(int j=0;j<=bays;j++){
                float x=cx-width*.5f+j*unit;
                f.Box(x,-.1f,z+.48f,1.21f,3.55f,1.08f,stone,17,true);
                for(int k=0;k<6;k++)f.Box(x,.15f+k*.51f,z+.46f,1.29f,.46f,1.2f,k%2==0?0xafa69c:0xa79c91);
                f.Box(x,3.14f,z+.46f,1.4f,.23f,1.29f,arch);
                f.Box(x,6.28f,z+.26f,1.14f,6.58f,.68f,RedBrick,24);
                f.Box(x,6.34f,z-.11f,.41f,6.59f,.34f,arch);
                f.Box(x,10.69f,z-.1f,.83f,.32f,.5f,Granite);
                f.Box(x,13.83f,z,.55f,1.43f,.6f,RedBrick,24);
                f.Box(x,15.21f,z,.72f,.23f,.72f,arch);
                if(j==bays)break;
                float mid=x+unit*.5f,clear=unit-1.14f;
                CollegeArch(f,mid,.19f,z-.09f,clear,3.06f,1.7f,.39f,stone,0,false,0,.84f,RedBrick);
                f.Box(mid,4.91f,z-.1f,.42f,.67f,.27f,arch);
                f.Box(mid,6.73f,z+.28f,clear,.65f,.79f,RedBrick,24);
                f.Box(mid,7.28f,z+.19f,clear,.16f,.98f,Limestone);
                CollegeArch(f,mid,7.41f,z-.064f,clear,3.32f,1.72f,.26f,arch,glazed?shutter:0,false,0,.46f,RedBrick);
                if(paired){
                    for(int s=-1;s<=1;s+=2)
                        CollegeArch(f,mid+s*(clear*.25f),7.41f,z+.025f,clear*.5f-.27f,3.33f,.88f,.14f,arch,0,false,0,.29f,RedBrick);
                    f.Box(mid,7.34f,z+.24f,.25f,3.56f,.39f,0x64534c);
                }
                if(glazed){
                    f.Box(mid,7.36f,z+.28f,.13f,4.91f,.14f,0x25413f);
                    f.Box(mid,10.65f,z+.3f,clear,.13f,.12f,0x314644);
                    for(int i=0;i<7;i++)f.Box(mid,7.76f+i*.39f,z+.33f,clear,.078f,.057f,0x277773);
                }
                for(int k=1;k<=8;k++)
                    f.Box(x+unit*k/9,14.23f,z,.14f,.85f,.2f,Granite);
            }
        }
        for(int s=-1;s<=1;s+=2){
            float end=1+s*45.6f;
            Gallery(1+s*25.5f,-5.05f,21,5,true,false);
            Gallery(end,-9,18.9f,4,false,true);
            // These side returns close the exposed ends of the covered porticos.
            f.Box(end+s*9.38f,.18f,-7.15f,.58f,13.58f,3.7f,RedBrick,24,true);
            f.Box(end-s*9.34f,.18f,-7.15f,.58f,13.58f,3.7f,RedBrick,24,true);
            float flank=1+s*10.6f;
            Block(flank,-9.55f,8.2f,15.8f,14);
            Gallery(flank,-21,8.3f,1,false,true);
            f.Box(flank+s*4.04f,.16f,-19.1f,.62f,13.51f,3.82f,RedBrick,24,true);
            for(int j=0;j<3;j++)
                CollegeArch(f,flank+4.38f*s,7.43f,-7.55f-j*4.03f,2.53f,3.38f,1.52f,.24f,Limestone,shutter,false,s,.23f);
            for(int j=0;j<5;j++){
                float x=1+s*(16.8f+j*4.27f);
                f.Box(x,1,-1.83f,2.55f,3.62f,.16f,shadow);
                f.Box(x,7.55f,-1.82f,2.55f,4.42f,.15f,shutter);
            }
        }
        Block(1,-6.78f,13.5f,11.7f);
        Gallery(1,-16.1f,13.1f,3,false,false);
        f.Box(1,.12f,-12.74f,3.38f,4.43f,.24f,shadow);
        // Red drum with deep vents, raised clock bezels, ribs and a brass finial.
        f.Box(1,14.45f,-6.4f,13.6f,5.95f,13.6f,RedBrick,24);
        for(int s=-1;s<=1;s+=2)for(int k=-2;k<=2;k++){
            f.Box(1+2.48f*k,15,-6.4f+s*6.88f,.45f,4.09f,.39f,arch);
            f.Box(1+6.89f*s,15,-6.4f+2.48f*k,.39f,4.09f,.45f,arch);
        }
        f.Box(1,17.77f,-6.4f,14.31f,.52f,14.31f,arch);
        for(int k=-1;k<=1;k++)for(int s=-1;s<=1;s+=2){
            f.Box(1+k*4.16f,18.4f,-6.4f+s*6.87f,2.96f,1.62f,.15f,shadow);
            f.Box(1+s*6.88f,18.4f,-6.4f+k*4.16f,.15f,1.62f,2.96f,shadow);
        }
        f.Box(1,20.18f,-6.4f,14.35f,.52f,14.35f,Limestone);
        CollegeDrum(f,1,-6.4f,20.69f,.53f,6.85f,6.76f,arch,20);
        for(int i=0;i<10;i++){
            float a=i*PI/20,b=(i+1)*PI/20;
            CollegeDrum(f,1,-6.4f,21.22f+8.2f*Sin(a),8.2f*(Sin(b)-Sin(a)),6.69f*Cos(a),6.69f*Cos(b),0xb57665,24);
        }
        for(int i=0;i<12;i++){
            float angle=(i+.5f)*PI/6;
            Vector3 Rib(int j,float d){
                float a=j*PI/20,r=6.79f*Cos(a);
                return f.P(1+r*Sin(angle+d),21.23f+8.32f*Sin(a),-6.4f-r*Cos(angle+d));
            }
            for(int j=0;j<9;j++)f.Face(Rib(j,-.02f),Rib(j+1,-.02f),Rib(j+1,.02f),Rib(j,.02f),Limestone);
            CollegeTriangle(Rib(9,-.02f),Rib(10,0),Rib(9,.02f),Limestone);
        }
        ClockDial(f,1,23.8f,-13.26f,1.69f);
        for(int s=-1;s<=1;s+=2)ClockDial(f,1+s*6.86f,23.8f,-6.4f,1.69f,s);
        CollegeDrum(f,1,-6.4f,29.2f,.56f,1.83f,1.25f,Granite);
        CollegeDrum(f,1,-6.4f,29.76f,.93f,1.25f,.11f,0xc6923d);

        // Kamarajar Salai gateway straddles the southern service lane. Leave
        // the carriageway and both adjacent pedestrian entrances unobstructed.
        const float gate=-39;
        for(int s=-1;s<=1;s+=2){
            f.Box(gate+s*4,0,-46,2,5.8f,1.3f,Granite,17,true);
            f.Box(gate+s*4,3.35f,-46,2,5.57f,1.4f,RedBrick,24);
            f.Box(gate+s*7.34f,0,-46,.82f,5.26f,1.35f,Granite,17,true);
            CollegeArch(f,gate+s*5.98f,0,-46.74f,1.97f,3.32f,1,.27f,Limestone,0,false,0,1.48f,RedBrick);
            f.Box(gate+s*5.99f,4.62f,-46,2.31f,.43f,1.39f,RedBrick,24);
            f.Box(gate+s*6,5.03f,-46,2.63f,.17f,1.54f,arch);
            f.Box(gate+s*4.88f,3.36f,-46,.27f,5.42f,1.58f,Limestone);
        }
        CollegeArch(f,gate,0,-46.77f,6.04f,3.4f,2.94f,.47f,arch,0,false,0,1.54f,RedBrick);
        f.Box(gate,6.91f,-46,9.69f,1.92f,1.36f,RedBrick,24);
        f.Box(gate,8.69f,-46,10.35f,.36f,1.64f,arch);
        f.Label(gate,7.89f,-46.72f,9.12f,.87f,"PRESIDENCY COLLEGE",0xffecba,0x973f2c);
    }

    // Christ the King, Loyola College (w354759920). The narrow sanctuary
    // projects a further six metres south of the nave and its two aisles.
    void Loyola(CollegeFrame f){
        const int chalk=0xfbf4df,ash=0xc8c1b3,glass=0x384955,timber=0x633422;
        void Pinnacle(float x,float y,float z,float scale){
            f.Box(x,y,z,.63f*scale,.24f*scale,.63f*scale,chalk);
            f.Box(x,y+.24f*scale,z,.42f*scale,1.19f*scale,.42f*scale,Ivory);
            f.Box(x,y+1.38f*scale,z,.58f*scale,.19f*scale,.58f*scale,ash);
            CollegeDrum(f,x,z,y+1.57f*scale,2.2f*scale,.35f*scale,.045f*scale,chalk,6);
        }
        void Gable(float x,float y,float z,float half,float rise){
            var peak=f.P(x,y+rise,z);
            for(int s=-1;s<=1;s+=2){
                var edge=f.P(x+s*half,y,z);
                CollegeTriangle(f.P(x,y,z),peak,edge,ash);
                f.Face(edge,peak,peak+U*.34f,edge+U*.34f,Ivory);
                for(int j=1;j<=5;j++){
                    var p=Vector3.Lerp(edge,peak,j/6f);
                    Box(p+U*.28f,f.right*.09f,f.back*.1f,.26f,C(Ivory));
                }
            }
        }
        f.Box(0,-.12f,-1.95f,15.7f,7.9f,31.9f,chalk,17,true);
        f.Box(.62f,-.1f,16.74f,7.38f,11.8f,7.21f,ash,17,true);
        f.Box(0,7.74f,-1.95f,8.28f,5.04f,31.87f,Ivory);
        f.Box(0,0,-16.89f,6.04f,21.88f,6.71f,chalk,17,true);
        f.Box(0,.09f,-20.68f,6.49f,.21f,2.73f,ash);
        f.Box(0,.3f,-20.25f,6.36f,.22f,2.54f,Ivory);
        f.Box(0,.52f,-20.07f,6.21f,.17f,2.24f,ash);
        for(int s=-1;s<=1;s+=2){
            f.Face(f.P(s*4.37f,12.73f,-15),f.P(0,16.07f,-15),f.P(0,16.07f,14.2f),f.P(s*4.37f,12.73f,14.2f),0x887a6e);
            f.Face(f.P(s*7.98f,7.83f,-18),f.P(s*4.01f,9.1f,-18),f.P(s*4.01f,9.1f,14),f.P(s*7.98f,7.83f,14),0x877b6e);
            f.Box(s*7.96f,7.57f,-2,.51f,.41f,32,ash);
            f.Box(s*4.2f,12.38f,-2,.42f,.41f,32,ash);
            // Pier and open flier at each nave bay. Gaps under the struts
            // preserve the distinctive sawtooth silhouette from the sides.
            for(int i=0;i<=6;i++){
                float z=-17.9f+i*5.26f;
                float top=i==0?10.49f:8.17f;
                f.Box(s*8.17f,0,z,.94f,top,.88f,chalk,17,true);
                f.Box(s*8.17f,.2f,z,1.19f,1.07f,1.17f,ash);
                f.Box(s*8.17f,top-.63f,z,1.09f,.35f,1.09f,ash);
                Pinnacle(s*8.17f,top,z,i==0?1.54f:.94f);
                f.Box(s*4.24f,7.95f,z,.47f,5.32f,.67f,Ivory);
                Pinnacle(s*4.24f,13.2f,z,i==0?1.24f:.58f);
                float peak=i==0?16.15f:12.41f;
                float Span(float t)=>s*Lerp(8.18f,i==0?2.84f:4.13f,t);
                float Rise(float t)=>Lerp(top,peak,t);
                for(int j=0;j<8;j++){
                    float a=j/8f,b=(j+1)/8f;
                    Vector3 Flier(float t,float depth,bool bottom)=>f.P(Span(t),Rise(t)+(bottom?-.56f-.98f*Pow(2*t-1,2):0),z+depth);
                    for(int k=-1;k<=1;k+=2)
                        f.Face(Flier(a,k*.23f,true),Flier(a,k*.23f,false),Flier(b,k*.23f,false),Flier(b,k*.23f,true),chalk);
                    f.Face(Flier(a,-.23f,false),Flier(b,-.23f,false),Flier(b,.23f,false),Flier(a,.23f,false),ash);
                    f.Face(Flier(a,-.23f,true),Flier(a,.23f,true),Flier(b,.23f,true),Flier(b,-.23f,true),ash);
                    float m=(a+b)*.5f;
                    f.Box(Span(m),Rise(m)-.16f,z,.18f,.78f,.21f,Ivory);
                }
                if(i==6)continue;
                float mid=z+2.63f;
                CollegeArch(f,s*8.12f,1.54f,mid,2.31f,3.38f,1.87f,.23f,ash,glass,true,s,.2f);
                for(int k=-1;k<=1;k++)
                    f.Box(s*8.04f,1.54f,mid+k*.56f,.18f,k==0?5.18f:4.42f,.11f,chalk);
                for(int k=-1;k<=1;k++)
                    CollegeArch(f,s*4.37f,9.13f,mid+k*.89f,.59f,1.98f,.76f,.088f,ash,glass,true,s,.16f);
            }
            float entry=5.54f*s;
            CollegeArch(f,entry,.16f,-18.23f,1.76f,2.82f,1.62f,.21f,ash,timber,true);
            CollegeArch(f,entry,3.14f,-18.44f,1.55f,1.73f,1.44f,.18f,chalk,glass,true);
            for(int j=-1;j<=1;j++)
                f.Box(entry+j*.38f,3.13f,-18.36f,.083f,2.68f,.18f,Ivory);
            f.Box(entry,6.89f,-18.02f,4.89f,.39f,.53f,ash);
            f.Box(entry,7.35f,-17.85f,4.9f,.63f,.38f,chalk);
            f.Box(s*2.84f,.15f,-20.34f,.83f,20.59f,.85f,Ivory,17,true);
            f.Box(s*2.84f,.18f,-20.34f,1.21f,2.22f,1.21f,ash);
            for(int j=1;j<=4;j++)
                f.Box(s*2.84f,2.18f+j*3.3f,-20.34f,1.01f,.22f,1.01f,ash);
            Pinnacle(s*2.84f,20.6f,-20.34f,1.49f);
        }
        f.Face(f.P(-4.17f,12.6f,14.05f),f.P(0,16.08f,14.05f),f.P(4.17f,12.6f,14.05f),f.P(0,12.6f,14.05f),Ivory);
        // The central pointed portal, tracery, clock and octagonal lantern.
        Gable(0,4.06f,-20.63f,2.39f,3.54f);
        CollegeArch(f,0,.61f,-20.96f,2.91f,3.34f,2.33f,.35f,Ivory,timber,true,0,.25f);
        f.Box(0,.65f,-20.76f,.072f,3.84f,.1f,0x412119);
        f.Box(0,4.09f,-20.79f,2.73f,.12f,.13f,0x412119);
        for(int i=-2;i<=2;i++)CollegeArch(f,i*.71f,7.89f,-20.57f,.53f,.43f,.42f,.12f,chalk,ash,true);
        CollegeArch(f,0,9.04f,-20.68f,2.96f,3.29f,2.47f,.3f,ash,glass,true);
        for(int j=-2;j<=2;j++)
            f.Box(j*.53f,9.07f,-20.55f,.13f,j==0?5.54f:4.96f-.43f*Abs(j),.18f,Ivory);
        for(int s=-1;s<=1;s+=2)
            CollegeArch(f,s*.66f,9.06f,-20.71f,1.04f,3.17f,1.12f,.096f,chalk,0,true,0,.11f);
        f.Box(0,15.33f,-16.93f,6.42f,.36f,7.14f,ash);
        f.Box(0,19.61f,-16.93f,6.62f,.43f,7.27f,ash);
        ClockDial(f,0,17.77f,-20.36f,1.38f);
        for(int s=-1;s<=1;s+=2)ClockDial(f,s*3.17f,17.77f,-17.05f,1.38f,s);
        const float centre=-16.93f;
        CollegeDrum(f,0,centre,19.99f,8.89f,3.37f,2.91f,chalk);
        for(int i=0;i<8;i++){
            float a=i*PI*.25f;
            var normal=f.right*Sin(a)-f.back*Cos(a);
            var d=f.right*Cos(a)+f.back*Sin(a);
            var basePoint=f.P(0,20.68f,centre)+normal*3.21f;
            Vector3 P(float x,float y,float offset=0)=>basePoint+d*x+U*y+normal*(offset-y*.048f);
            f.Face(P(-.84f,0),P(-.84f,5.29f),P(.84f,5.29f),P(.84f,0),glass);
            f.Face(P(-.84f,5.29f),P(0,7.2f),P(.84f,5.29f),P(0,5.29f),glass);
            for(int s=-1;s<=1;s+=2){
                f.Face(P(.84f*s,0),P(.84f*s,5.29f),P(1.02f*s,5.29f),P(1.02f*s,0),ash);
                f.Face(P(.84f*s,5.29f),P(0,7.2f),P(0,7.67f),P(1.02f*s,5.29f),ash);
            }
            f.Face(P(-.075f,0,.04f),P(-.075f,7.21f,.04f),P(.075f,7.21f,.04f),P(.075f,0,.04f),Ivory);
            for(int j=1;j<=11;j++)f.Face(P(-.8f,j*.36f,.019f),P(-.8f,j*.36f+.09f,.019f),
                                         P(.8f,j*.36f+.09f,.019f),P(.8f,j*.36f,.019f),0x93918b);
            float corner=a+PI/8;
            Pinnacle(Sin(corner)*3,26.85f,centre-Cos(corner)*3,.93f);
            for(int level=0;level<2;level++){
                float h=level*7+31,r=2.71f-level*1.19f;
                var p=f.P(0,h,centre)+normal*r;
                var w=d*(level==0?.39f:.24f);
                var tip=p+U*(level==0?1.9f:1.44f)-normal*.24f;
                f.Face(p-w,tip,p+w,p,0x837a70);
                f.Face(p-w*1.48f,tip+U*.55f,tip,p-w,chalk);
                f.Face(p+w,tip,tip+U*.55f,p+w*1.48f,chalk);
            }
        }
        CollegeDrum(f,0,centre,28.81f,.67f,3.12f,2.93f,ash);
        CollegeDrum(f,0,centre,29.48f,16.89f,2.94f,.11f,Ivory);
        f.Box(0,46.32f,centre,.16f,1.53f,.16f,0x58483f,11);
        f.Box(0,47.26f,centre,1.04f,.13f,.16f,0x58483f,11);

        // Continue the mapped approach to the forecourt without blocking its fork.
        f.Box(0,-.09f,-24.95f,18.82f,.15f,8.45f,0xc17e68,14);
        f.Box(0,-.15f,-39.62f,6.36f,.19f,21.02f,0x77685c,14);
        for(int s=-1;s<=1;s+=2){
            f.Box(s*3.12f,.025f,-39.62f,.11f,.04f,21.03f,Ivory);
            for(int i=0;i<10;i++){
                f.Box(s*4.38f,0,-30.12f-1.9f*i,2.38f,.13f,1.88f,0xc79975,14);
                f.Box(s*5.82f,0,-30.12f-1.9f*i,.78f,.67f+.06f*(i%3),1.91f,0x49622f);
            }
        }
    }

    // MCC Main Building, Tambaram (w1019657152). Retain the walkable
    // axial passage and the offset classroom projections on the quadrangle.
    void MadrasChristian(CollegeFrame f){
        const int cream=0xffedcc,oxblood=0x853e32,clay=0x744942,shadow=0x44332b;
        void Roof(float x,float z,float width,float depth,float eaves,float rise){
            float a=width*.5f,b=depth*.5f,ridge=Max(.43f,a-b*.69f);
            var l=f.P(x-ridge,eaves+rise,z);var r=f.P(x+ridge,eaves+rise,z);
            for(int s=-1;s<=1;s+=2){
                var corner=f.P(x-a,eaves,z+b*s);
                var end=f.P(x+a,eaves,z+b*s);
                f.Face(corner,l,r,end,clay);
                var apex=s<0?l:r;
                f.Face(f.P(x+s*a,eaves,z-b),apex,f.P(x+s*a,eaves,z+b),f.P(x+s*a,eaves,z),clay);
                f.Box(x,eaves-.21f,z+s*b,width,.23f,.21f,oxblood);
                f.Box(x+s*a,eaves-.21f,z,.21f,.23f,depth,oxblood);
                for(int j=1;j<16;j++){
                    float t=j/16f;
                    var p=Vector3.Lerp(corner,l,t)+U*.035f;var q=Vector3.Lerp(end,r,t)+U*.035f;
                    var step=f.back*s*.053f-U*.022f;
                    f.Face(p,q,q+step,p+step,0x936157);
                }
            }
            f.Box(x,eaves+rise-.02f,z,ridge*2,.17f,.23f,oxblood);
        }
        void Vent(float x,float y,float z,float w,float h){
            f.Box(x,y,z,w+.23f,h+.26f,.2f,oxblood);
            f.Box(x,y+.09f,z-.11f,w,h,.1f,shadow,6);
            f.Box(x,y-.1f,z-.08f,w+.42f,.15f,.52f,Ivory);
            f.Box(x,y,z-.17f,.084f,h,.08f,oxblood);
        }
        void Wing(float left,float right,float front,float rear,int bays){
            float width=right-left,center=(right+left)*.5f;
            f.Box(center,-.12f,(rear+front+3)*.5f,width,10.36f,rear-front-3,cream,17,true);
            f.Box(center,4.26f,front+1.53f,width,.38f,3.46f,oxblood);
            f.Box(center,4.53f,front+1.5f,width,.18f,3.58f,Ivory);
            f.Box(center,.02f,front+1.46f,width,.26f,3.51f,oxblood);
            f.Box(center,8.36f,front+1.97f,width,1.88f,2.24f,cream);
            f.Box(center,8.34f,front+1.58f,width,.21f,3.52f,oxblood);
            f.Box(center,8.56f,front+1.56f,width,.24f,3.55f,Ivory);
            f.Box(center,0,rear,width,1.04f,.27f,oxblood);
            for(int j=0;j<=bays;j++){
                float step=width/bays,x=left+step*j;
                f.Box(x,.09f,front,.69f,8.79f,.72f,cream,17,true);
                f.Box(x,.1f,front,.8f,1.21f,.86f,oxblood);
                f.Box(x,8.78f,front+.32f,.21f,1.51f,1.54f,Ivory);
                if(j==bays)continue;
                float mid=x+step*.5f;
                for(int k=0;k<4;k++)f.Box(mid,4.91f+.25f*k,front,step-.62f,.109f,.14f,k==3?oxblood:Ivory);
                f.Box(mid,4.63f,front,.084f,1.07f,.094f,oxblood);
                for(int level=0;level<2;level++){
                    float baseY=level*4.31f;
                    if(j%3==1){
                        f.Box(mid,.29f+baseY,front+2.89f,1.58f,2.86f,.26f,shadow);
                        f.Box(mid,1.34f+baseY,front+2.73f,.12f,.34f,.13f,Limestone);
                    }else Vent(mid,1.32f+baseY,front+2.87f,1.84f,1.86f);
                    f.Box(mid,1.3f+baseY,rear+ .05f,2.3f,2.19f,.21f,shadow,6);
                    f.Box(mid,3.5f+baseY,rear+.22f,2.69f,.14f,.66f,Ivory);
                    f.Box(mid,1.3f+baseY,rear+.19f,.16f,2.2f,.13f,oxblood);
                }
                Vent(mid,9.02f,front+.78f,1.44f,.65f);
            }
            Roof(center,(front+rear)*.5f,width+1.87f,rear-front+1.61f,10.42f,3.48f);
        }
        Wing(-58.7f,-9.7f,-8.63f,6.07f,11);
        Wing(1.7f,18.88f,-8.63f,6.07f,4);
        Wing(18.88f,47.88f,-12.13f,6.07f,7);
        Wing(47.88f,58.78f,-8.97f,8.34f,3);
        // North balcony and entrance crest, visible across the grass.
        const float x0=-4;
        f.Box(x0,4.25f,-.52f,11.49f,6.94f,21.74f,cream);
        f.Box(x0,4.24f,-11.9f,11.76f,.46f,2.32f,oxblood);
        f.Box(x0,3.64f,-12.63f,6.21f,1.04f,.74f,Ivory);
        f.Box(x0,4.39f,-12.96f,6.22f,.82f,.33f,Ivory);
        f.Box(x0,.018f,-.79f,5.25f,.044f,24.84f,0xb99579,14);
        for(int s=-1;s<=1;s+=2){
            f.Box(x0+s*3.87f,0,-.56f,3.52f,4.31f,21.83f,cream,17,true);
            f.Box(x0+s*2.54f,0,-12.15f,.86f,4.26f,1.52f,Ivory,17,true);
            f.Box(x0+s*2.54f,0,-12.15f,.94f,.57f,1.67f,oxblood);
            f.Box(x0+s*4.91f,0,-11.17f,.56f,8.3f,.52f,Ivory);
            Vent(x0+s*3.68f,5.51f,-11.44f,1.49f,2.36f);
            f.Box(x0+s*3.05f,4.65f,-12.83f,1.39f,1.38f,.49f,Ivory);
            var palm=Model("Palm",f.P(x0+s*6.66f,0,-12.27f),s*68,sector);
            palm.localScale=Vector3.one*.55f;
        }
        for(int i=0;i<4;i++)f.Box(x0,5.17f+i*.27f,-12.78f,10.32f,.12f,.16f,i==3?oxblood:Ivory);
        f.Box(x0,4.67f,-11.42f,4.22f,3.39f,.23f,shadow);
        for(int j=-1;j<=1;j++){
            Vent(x0+3.39f*j,9.12f,-11.44f,1.87f,1.09f);
            f.Box(x0+1.06f*j,4.69f,-11.66f,.17f,3.29f,.19f,oxblood);
        }
        // Modest cross-and-book relief below the flagpole.
        f.Box(x0,3.81f,-13.16f,.1f,.97f,.09f,oxblood);
        f.Box(x0,4.47f,-13.16f,.45f,.09f,.09f,oxblood);
        for(int s=-1;s<=1;s+=2)
            f.Face(f.P(x0,3.87f,-13.2f),f.P(x0,4.12f,-13.2f),f.P(x0+s*.47f,4.26f,-13.2f),f.P(x0+s*.47f,4,-13.2f),oxblood);
        f.Box(x0,6.03f,-12.79f,.064f,8.41f,.064f,0xa79d83,11);
        Roof(x0,-.54f,13.49f,23.8f,11.41f,3.95f);
        // Three projecting rooms behind the main range follow the staggered south wall.
        void Rear(float x,float width,float length){
            f.Box(x,0,6+length*.5f,width,9.78f,length,cream,17,true);
            Roof(x,6+length*.5f,width+.95f,length+1.13f,9.89f,1.87f);
            for(int i=-2;i<=2;i++)for(int j=0;j<2;j++){
                float px=x+i*width*.19f;
                f.Box(px,1.29f+j*4.47f,6.17f+length,2.39f,2.37f,.36f,shadow,6);
                f.Box(px,1.29f+j*4.47f,6.37f+length,.13f,2.37f,.14f,oxblood);
            }
        }
        Rear(-39.29f,27.15f,4.61f);Rear(-4,22.84f,5.6f);Rear(32,28.85f,6.14f);
        // The quadrangle fits between two diagonal drives. A central paved
        // walk and low border hedges frame the passage to the south garden.
        f.Box(x0,-.107f,-43.51f,3.38f,.15f,49.8f,0xc69472,14);
        for(int s=-1;s<=1;s+=2){
            f.Box(x0+s*1.72f,-.05f,-43.51f,.17f,.16f,49.8f,0xe7c7a4);
            for(int j=0;j<9;j++){
                float z=-22.22f-4.83f*j;
                f.Box(x0+s*2.59f,0,z,.99f,.54f+(j%3)*.049f,4.76f,0x59732e);
                if(j%3==1){
                    float x=x0+s*(8.68f+j*.96f);
                    Model("Palm",f.P(x,0,z),j*29+s*62,sector).localScale=Vector3.one*(.71f+j*.024f);
                }
            }
        }
    }
}
