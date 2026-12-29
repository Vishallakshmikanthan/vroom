using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    bool walkFirst,driveFirst,indoorThird;
    Renderer[] hiddenBody;
    float exteriorNear;

    void RestoreBody(){
        if(hiddenBody==null)return;
        foreach(var part in hiddenBody)if(part)part.forceRenderingOff=false;
        hiddenBody=null;
    }
    void DriverView(){
        // The cars are solid exterior meshes. Hide only the controlled car
        // and keep the eye inside its protected collision capsule.
        if(hiddenBody==null){
            hiddenBody=car.GetComponentsInChildren<Renderer>();
            foreach(var part in hiddenBody)part.forceRenderingOff=true;
        }
        cam.transform.SetPositionAndRotation(car.TransformPoint(.31f,car==gt?1.08f:1.19f,.29f),
            Quaternion.Euler(3,yaw+Clamp(orbit,-105,105),0));
    }
    void ViewKey(){
        if(room){indoorThird=!indoorThird;IndoorView();return;}
        if(mode==Mode.Walk)walkFirst=!walkFirst;
        else if(mode==Mode.Drive)driveFirst=!driveFirst;
        CameraPose();
    }
    void RoomView(){
        var eye=feet+U*(InteriorY+1.61f);
        if(indoorThird){
            if(!room.TryGetComponent<MeshCollider>(out _)){
                room.AddComponent<MeshCollider>().sharedMesh=room.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
            }
            var offset=Quaternion.Euler(Clamp(tilt,-20,45),look,0)*V(.37f,-2.9f,.43f);
            if(Physics.SphereCast(eye,.18f,offset.normalized,out var hit,offset.magnitude))
                offset=offset.normalized*Max(0,hit.distance-.12f);
            if(offset.magnitude>.72f){
                avatar.Pose(feet+U*InteriorY,look,pace,Time.deltaTime);
                cam.transform.SetPositionAndRotation(eye+offset,Quaternion.LookRotation(eye+Forward(look)*2-offset));
                return;
            }
        }
        avatar.root.gameObject.SetActive(false);
        cam.transform.SetPositionAndRotation(eye,Quaternion.Euler(tilt,look,0));
    }
}
