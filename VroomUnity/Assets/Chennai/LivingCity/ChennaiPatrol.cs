using LivingCity;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    readonly Patrol patrol=new();
    Transform cruiser;
    Vector3 policePosition;
    Vector3 LastSeen=>V(patrol.seenX,patrol.seenZ);
    bool PoliceActive=>patrol.state!=PatrolState.Clear;
    float policeSpeed;
}
