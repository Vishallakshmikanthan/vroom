using UnityEngine;

public sealed partial class Chennai {
    // All trim, glazing, paint and lights are baked with their parent panels.
    // Fit the two driveable bodies before cloning the parked and traffic rigs.
    void Coachwork(){
        void Fit(Transform rig,string body,float halfTrack,float halfSpan,float radius,float wheelWidth){
            rig.GetComponent<MeshFilter>().sharedMesh=models[body];
            foreach(Transform wheel in rig){
                var p=wheel.localPosition;
                wheel.GetComponent<MeshFilter>().sharedMesh=models[p.x<0?"AlloyL":"AlloyR"];
                wheel.GetComponent<Renderer>().sharedMaterial=cityMaterial;
                wheel.localPosition=new Vector3(Mathf.Sign(p.x)*halfTrack,radius,Mathf.Sign(p.z)*halfSpan);
                wheel.localScale=new Vector3(wheelWidth/.276f,radius/.354f,radius/.354f);
            }
        }

        // The GT retains its dedicated lacquer material. Each saloon gets
        // its own paint colour through the existing material property block.
        sedan.GetComponent<Renderer>().sharedMaterial=cityMaterial;
        Fit(car,"ApexGT",.84f,1.4025f,.354f,.276f);
        Fit(sedan,"Saloon",.786f,1.43f,.335f,.223f);
    }
}
