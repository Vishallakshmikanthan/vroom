using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Drive {
    public Transform rider;
    Walker player;
    float facing,footPace,boom;
    readonly List<Walker> people=new();
    readonly List<Walker> leaving=new();
    static readonly string[] jackets={"235A8D","B5462C","B59257","2B333D","31716E","AF5A72","796597","375368","8F4136"};
    internal sealed class Walker {
        public readonly Transform root;
        readonly Transform hips,chest,head;
        readonly Transform[] arms=new Transform[2],hands=new Transform[2],thighs=new Transform[2],knees=new Transform[2],feet=new Transform[2];
        readonly Vector3 hipBase;
        public float phase,age;
        public float reaction,downTime,punch,windup,reload,guard;
        public bool angry,aiming;
        public Transform RightHand=>hands[1];
        public Vector2 streetPos;
        public Vector3 path;
        public Vector2 delta;
        public Walker(Transform rig,string color,float scale=1){
            root=rig;root.localScale=Vector3.one*scale;
            Transform Joint(string id){
                foreach(var part in rig.GetComponentsInChildren<Transform>(true))
                    if(part.name=="Actor_"+id)return part;
                throw new InvalidOperationException("Missing joint "+id);
            }
            hips=Joint("Hips");hipBase=hips.localPosition;chest=Joint("Jacket");head=Joint("Head");
            for(int j=0;j<2;j++){
                var s=j==0?"L":"R";
                arms[j]=Joint("Arm"+s);hands[j]=Joint("Elbow"+s);
                thighs[j]=Joint("Thigh"+s);knees[j]=Joint("Shin"+s);feet[j]=Joint("Shoe"+s);
            }
            var props=new MaterialPropertyBlock();
            ColorUtility.TryParseHtmlString("#"+color,out var tint);props.SetColor("_Paint",tint);
            foreach(var r in rig.GetComponentsInChildren<MeshRenderer>(true))r.SetPropertyBlock(props);
        }
        public void Pose(Vector3 position,float yaw,float pace,float dt,float air=0){
            root.gameObject.SetActive(true);
            root.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            float amount=Clamp01(pace/1.65f),run=InverseLerp(2.5f,6.55f,pace);
            phase=Repeat(phase+dt*Lerp(5.3f,11.8f,Clamp01(pace/6))*amount,PI*2);
            float cycle=Sin(phase),breath=Sin(Time.time*2.56f);
            hips.localPosition=hipBase+Vector3.up*(.005f+.004f*breath+amount*(.021f-.052f*cycle*cycle)+run*.025f);
            hips.localRotation=Quaternion.Euler(0,cycle*amount*5,amount*3*Cos(phase));
            chest.localRotation=Quaternion.Euler(3+run*13+air*4,-cycle*amount*(10+6*run),-2*amount*Cos(phase));
            head.localRotation=Quaternion.Euler(-2-run*10,cycle*amount*5+breath*2,0);
            for(int j=0;j<2;j++){
                float side=j==0?-1:1;
                float c=cycle*side, swing=Cos(phase)*side;
                float lift=Max(0,swing);
                float thigh=amount*(-c*(26+run*19)-lift*(9+run*13))-air*(j==0?39:-13);
                float knee=4+amount*lift*(37+run*58)+air*(j==0?41:52);
                thighs[j].localRotation=Quaternion.Euler(thigh,0,side*1.3f);
                knees[j].localRotation=Quaternion.Euler(knee,0,0);
                feet[j].localRotation=Quaternion.Euler(-thigh-knee+lift*amount*23+air*24,side*5,0);
                arms[j].localRotation=Quaternion.Euler(4+amount*(c*(26+run*23)+run*13),0,side*(1.5f+run*7+air*38));
                hands[j].localRotation=Quaternion.Euler(-2-amount*(12+run*40+10*c),side*3,0);
            }
            if(punch>0||windup>0){
                float extend=punch>0?Sin(Clamp01(punch/.34f)*PI):0;
                arms[1].localRotation=Quaternion.Euler(-41-46*extend,0,13-12*extend);
                hands[1].localRotation=Quaternion.Euler(-79+78*extend,0,-10);
                arms[0].localRotation=Quaternion.Euler(-43,0,-8);
                hands[0].localRotation=Quaternion.Euler(-91,0,8);
                chest.localRotation=Quaternion.Euler(5+15*extend,26-54*extend,0);
            }
            if(guard>0)chest.localRotation=Quaternion.Euler(29,8,22);
            if(aiming&&guard<=0){
                chest.localRotation=Quaternion.Euler(2,-12,0);
                arms[1].localRotation=Quaternion.Euler(-75,8,0);
                hands[1].localRotation=Quaternion.Euler(-16,0,0);
                arms[0].localRotation=Quaternion.Euler(-56,23,0);
                hands[0].localRotation=Quaternion.Euler(-43,12,0);
            }
            if(downTime>0)Flinch(downTime);
        }
        public void Flinch(float remaining){
            float crouch=Clamp01(remaining*3);
            hips.localPosition=hipBase-Vector3.up*(.42f*crouch);
            chest.localRotation=Quaternion.Euler(59*crouch,0,11);
            for(int i=0;i<2;i++){
                thighs[i].localRotation=Quaternion.Euler(-64*crouch,0,i==0?-9:9);
                knees[i].localRotation=Quaternion.Euler(108*crouch,0,0);
                hands[i].localRotation=Quaternion.Euler(-97*crouch,0,0);
            }
        }
    }
    readonly Dictionary<(Mesh,int),Mesh> outfits=new();
    // Keep the winged jacket exclusive to the player. Share the alternate meshes
    // between pedestrians instead of allocating a complete new mesh per walker.
    Mesh Outfit(Mesh source,int style,string part)=>Outfit(source,style,part,outfits);
    internal static Mesh Outfit(Mesh source,int style,string part,Dictionary<(Mesh,int),Mesh> outfits){
        if(outfits.TryGetValue((source,style),out var previous))return previous;
        var mesh=Instantiate(source);var colors=mesh.colors32;
        Color32[] skin={new(132,73,48,0),new(209,141,95,0),new(239,179,132,0),new(169,98,53,0)};
        Color32[] hair={new(28,22,24,0),new(85,49,34,0),new(157,104,54,0),new(52,40,33,0)};
        Color32[] pants={new(37,43,48,0),new(54,68,88,0),new(144,123,99,0),new(25,38,54,0)};
        for(int v=0;v<colors.Length;v++){
            var c=colors[v];
            if(c.r>165&&c.r<182&&c.g>94&&c.g<112&&c.b<82)colors[v]=skin[style];
            if(c.r<55&&c.b<48&&part=="Actor_Head"&&c.r>28)colors[v]=hair[style];
            if(c.r>34&&c.r<64&&c.b>48&&c.b<85)colors[v]=pants[style];
            if(c.r>230&&(part=="Actor_Jacket"||part.StartsWith("Actor_Arm")||part.StartsWith("Actor_Elbow")))
                colors[v]=new Color32(117,112,110,20);
        }
        mesh.colors32=colors;
        if(part=="Actor_Jacket"){
            var tri=mesh.triangles;var verts=mesh.vertices;var keep=new List<int>(tri.Length);
            for(int i=0;i<tri.Length;i+=3){
                Vector3 p=(verts[tri[i]]+verts[tri[i+1]]+verts[tri[i+2]])/3;
                if(p.z<-.13f&&p.y>.21f&&p.y<.405f&&Abs(p.x)<.16f&&colors[tri[i]].r==117)continue;
                keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
            }
            mesh.triangles=keep.ToArray();
        }
        outfits.Add((source,style),mesh);return mesh;
    }
    Walker Person(int i){
        var root=Instantiate(rider);
        root.name="Local "+i;
        foreach(var piece in root.GetComponentsInChildren<MeshFilter>(true))
            piece.sharedMesh=Outfit(piece.name=="Actor_Head"&&i%3!=0?detail["Actor_HeadLocal"]:piece.sharedMesh,i%4,piece.name);
        var w=new Walker(root,jackets[i%jackets.Length],.9f+(i%7)*.023f){phase=i*1.8f};
        root.localScale=Vector3.Scale(root.localScale,new Vector3(.88f+.08f*(i%5),1,.93f+.06f*(i%4)));
        return w;
    }
    void SetUpPeople(){
        player=new Walker(rider,"146B70");
        foreach(var mesh in rider.GetComponentsInChildren<MeshRenderer>(true))mesh.gameObject.layer=2;
        for(int i=0;i<63;i++){
            var w=Person(i);
            if(i>=57)w.path=new Vector3(new[]{38,48,57,95,105,115}[i-57],-27.35f,0);
            else if(i<12)w.path=new Vector3(31+i*6.9f,-21.47f-(i%3)*.87f,8.5f);
            else if(i<17)w.path=new Vector3(-14+(i-12)*7, -15.8f,18);
            else {
                int j=i-17;
                w.path=new Vector3((j%8-3)*100-31,(j/8)*100+(j%2==0?13.7f:86.7f),61);
            }
            people.Add(w);
        }
    }
    void Crowd(float dt){
        for(int i=0;i<people.Count;i++){
            var w=people[i];var t=w.path;
            if(t.z==0){
                if(!free||Math.Abs(t.x-x)>92||Math.Abs(t.y-z)>92){w.root.gameObject.SetActive(false);continue;}
                w.Pose(land.Local(t.x,.267f,t.y),Sin(elapsed*.63f+i)*27,0,dt);continue;
            }
            float distance=PingPong(elapsed*(.89f+i%5*.17f)+i*7.13f,t.z);
            bool right=Repeat(elapsed*(.89f+i%5*.17f)+i*7.13f,t.z*2)<t.z;
            float a=t.x+distance,b=t.y;
            if(!free||Math.Abs(a-x)>91||Math.Abs(b-z)>91){
                w.root.gameObject.SetActive(false);continue;
            }
            if(StreetReaction(w,new Vector2(a,b),dt))continue;
            float pace=1.4f;
            if(Math.Abs(a-x)<2.9&&Math.Abs(b-z)<2.6){b+=b<z?-1.4f:1.4f;pace=2.4f;}
            w.Pose(land.Local(a,Ground(a,b),b),right?90:-90,pace,dt);
        }
        for(int i=leaving.Count-1;i>=0;i--){
            var w=leaving[i];w.age+=dt;
            if(w.age>7||!free){Destroy(w.root.gameObject);leaving.RemoveAt(i);continue;}
            w.path.x+=w.delta.x*dt;w.path.z+=w.delta.y*dt;
            var pos=land.Local(w.path.x,Ground(w.path.x,w.path.z),w.path.z);
            if(Physics.CheckSphere(pos+Vector3.up,.23f,1)||Math.Abs(w.path.x)>334||(w.path.z< -31&&Abs(w.path.x)>9)){
                w.delta=-w.delta;w.path.x+=w.delta.x*dt;w.path.z+=w.delta.y*dt;
            }
            w.Pose(pos,Atan2(w.delta.x,w.delta.y)*Rad2Deg,4.3f,dt);
        }
    }
    void ShoulderView(float dt){
        Vector3 pos=land.Local(x,Ground(x,z)+hop,z);
        player.Pose(pos,facing,footPace,dt,Clamp01(hop*4));
        var look=Quaternion.Euler(pitch,heading,0);
        Vector3 pivot=pos+Vector3.up*1.32f;
        Vector3 ray=look*new Vector3(.47f,.14f,-3.62f);
        float goal=ray.magnitude;
        if(Physics.SphereCast(pivot,.18f,ray.normalized,out var hit,goal,1,QueryTriggerInteraction.Ignore))
            goal=Max(.24f,hit.distance-.15f);
        boom=Min(goal,boom+dt*5);
        var eye=pivot+ray.normalized*boom;
        eye.y=Max(eye.y,Ground(eye.x+land.ox,eye.z+land.oz)+.37f);
        cam.transform.SetPositionAndRotation(eye,look);
        cam.fieldOfView=Lerp(cam.fieldOfView,55+footPace*1.07f,1-Exp(-dt*8));
        if(boom<.66f)rider.gameObject.SetActive(false);
        Shader.SetGlobalVector("_Walker",new Vector4(pos.x,pos.z,1-Clamp01(hop),pos.y));
    }
}
