using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // One active loan. Walking away leaves it accessible, including after
    // borrowing a parked sedan. A fresh checkout returns the previous loan.
    Transform loan;
    string loanMesh;
    bool loanBike,drivingExhibit,drivingBike;
    float wheelTravel,driveRoof;
    Vector2 driveBox=new(.96f,2.12f),loanBox;
    Vector2 ParkedSize(Transform t)=>t==loan?loanBox:new(.94f,2.12f);
    void ActivateDrive(){
        drivingExhibit=car==loan;
        drivingBike=drivingExhibit&&loanBike;
        driveBox=drivingExhibit?loanBox:new(.96f,2.12f);
        driveRoof=drivingExhibit?models[loanMesh].bounds.size.y:1.4f;
        SelectPowertrain(drivingExhibit?loanMesh:car.name=="ApexGT"?"ApexGT":"Saloon",car.name,drivingBike,driveBox.y*2);
    }
    void TakeVehicle(string mesh,string displayName,Color32 paint,bool bike){
        if(!room||visiting.use!=Space.Dealer||!models.TryGetValue(mesh,out var model))return;
        int dealer=System.Array.IndexOf(spots,visiting.place);
        if(dealer<0)return;
        var next=MakeShowroomRig(mesh,displayName,paint,bike);
        if(loan){
            parked.Remove(loan);owned.Remove(loan);
            ForgetShowroomRig(loan);
            loan.gameObject.SetActive(false);Destroy(loan.gameObject);
        }
        if(car!=loan){
            LeaveLights(car);
            foreach(var child in car.GetComponentsInChildren<Transform>())child.gameObject.layer=0;
            parked.Add(car);
        }
        loan=car=next;loanMesh=mesh;loanBike=bike;wheelTravel=0;
        var ext=model.bounds.extents;
        loanBox=new(Clamp(ext.x*.96f,bike?.34f:.49f,1.24f),Max(.75f,ext.z));
        foreach(var child in car.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
        owned.Add(car);
        ActivateDrive();
        CloseInterior();
        // All indoor rooms share a hidden stage. Resolve the actual dealer
        // through its route anchor, including when entering via the map.
        Arrive(dealer,true);
        enteredAt=Time.time;
        helpTime=0;
        Notify(displayName+"    /    F to "+(bike?"dismount":"step out"));
    }
}
