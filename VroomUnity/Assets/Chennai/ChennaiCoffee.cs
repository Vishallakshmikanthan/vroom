using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // A timber service hatch, brass boiler, stacked tumblers and a glass
    // snack case. Everything is built in the frontage's local coordinate frame.
    void CoffeeCounter(Vector3 c,Vector3 d,Vector3 n,float width,float h,int bay){
        var brass=C(0xdfaa51,11);var wood=C(0x652f20,15);var porcelain=C(0xffe8c1);
        var dark=C(0x321e18);
        Vector3 At(float x,float y,float z)=>c+d*x+U*y+n*z;
        void Vessel(Vector3 p,float bottom,float top,float rise,Color32 finish){
            for(int k=0;k<16;k++){
                Vector3 Ray(int j)=>d*Cos(PI*j/8)+n*Sin(PI*j/8);
                var a=Ray(k);var b=Ray(k+1);
                var l=p+a*top+U*rise;var r=p+b*top+U*rise;
                Quad(p+a*bottom,l,r,p+b*bottom,finish);
                int t=pos.Count;
                Vertex(l,finish);Vertex(p+U*rise,finish);Vertex(r,finish);
                Tri(t,t+1,t+2);
            }
        }
        float half=width*.48f;
        Box(At(0,0,.36f),d*half,n*.18f,.94f,wood);
        for(float x=-half+.09f;x<half;x+=.155f)
            Box(At(x,.085f,.547f),d*.041f,n*.024f,.76f,C(0xa45331,15));
        Box(At(0,.94f,.45f),d*half,n*.29f,.075f,dark);
        Box(At(0,.945f,.75f),d*half,n*.014f,.031f,brass);
        if(bay%2==0){
            var boiler=At(-half*.52f,1.015f,.44f);
            Vessel(boiler,.21f,.18f,.1f,metal);
            Vessel(boiler+U*.1f,.185f,.185f,.56f,brass);
            Vessel(boiler+U*.66f,.21f,.07f,.084f,brass);
            Vessel(boiler+U*.744f,.043f,.05f,.05f,dark);
            Box(boiler+n*.217f+U*.2f,d*.028f,n*.07f,.045f,metal);
            for(int j=0;j<5;j++){
                var cup=At(half*(.09f+j*.17f),1.015f,.56f);
                Vessel(cup,.066f,.085f,.047f,brass);
                Vessel(cup+U*.047f,.044f,.06f,.127f,brass);
                Vessel(cup+U*.174f,.05f,.05f,.003f,dark);
            }
            RaisedSign(At(0,h-.39f,.24f),n,width*.76f,.47f,"FILTER COFFEE",0xffe7ab,0x41231d);
        }else{
            for(int i=0;i<3;i++){
                var shelf=At(0,1.02f+.31f*i,.427f);
                Box(shelf,d*(half*.81f),n*.211f,.033f,brass);
                if(i<2)for(int j=-3;j<=3;j++){
                    var tray=shelf+d*(half*j*.215f)+U*.033f;
                    Vessel(tray,.11f,.128f,.048f,porcelain);
                    Vessel(tray+U*.048f,.104f,.093f,i==0?.119f:.066f,C(i==0?0xc67a27:0xd3a45c));
                }
            }
            for(int s=-1;s<=1;s+=2)Box(At(s*half*.8f,1.02f,.64f),d*.023f,n*.021f,.63f,brass);
            RaisedSign(At(0,h-.39f,.24f),n,width*.76f,.47f,"TIFFIN",0xffe7ab,0x41231d);
        }
    }
}
