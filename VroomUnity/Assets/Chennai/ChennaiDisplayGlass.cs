using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Chennai {
    Material clearGlass;
    Mesh displayPane;
    void DealerGlass(Vector3 mid,Vector3 wing,Vector3 n){
        if(!clearGlass){
            clearGlass=new Material(Resources.Load<Shader>("ShowroomGlass"));
            displayPane=new Mesh{name="Laminated showroom glazing"};
            displayPane.vertices=new[]{V(-.5f,0,-.5f),V(-.5f,0,.5f),V(.5f,0,.5f),V(.5f,0,-.5f)};
            displayPane.triangles=new[]{0,1,2,0,2,3};
            displayPane.UploadMeshData(true);
        }
        // Exclude the sheet itself from the live reflection capture.
        var go=new GameObject("Display window"){layer=2};
        go.transform.SetParent(sector,false);
        go.transform.SetPositionAndRotation(mid+n*.027f+U*1.7f,Quaternion.LookRotation(-n));
        go.transform.localScale=new Vector3(2*wing.magnitude,3.4f,1);
        go.AddComponent<MeshFilter>().sharedMesh=displayPane;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=clearGlass;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
}
