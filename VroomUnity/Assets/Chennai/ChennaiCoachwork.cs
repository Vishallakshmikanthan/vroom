using UnityEngine;

public sealed partial class Chennai {
    static (string key,string label) Catalogue(string brand,int stand)=> (brand,stand) switch {
        ("BMW",0)=>("M4","M4 Competition"),
        ("BMW",1)=>("M8","M8 Competition"),
        ("Audi",0)=>("e-tron","e-tron GT quattro"),
        ("Audi",1)=>("Q3","Q3 Sportback"),
        ("Tata",0)=>("Nexon","Nexon"),
        ("Hyundai",0)=>("Veloster","Veloster"),
        ("Mercedes-Benz",0)=>("AMG","AMG GT3 Evo"),
        ("Maruti Suzuki",0)=>("Alto","Alto"),
        ("Nissan",0)=>("R34","Skyline GT-R R34"),
        _=>default
    };
    static string ExhibitMesh(string brand,int stand){
        var key=Catalogue(brand,stand).key;
        return key==null?"Show-"+brand:"Dealer-"+key;
    }

    static (string model,int primary,int alternate,int third) Stock(string brand)=>brand switch {
            "BMW"=>("3 Series LWB",0x2252a6,0xf2f1ed,0x3a4549),
            "Audi"=>("A4",0xac1830,0xb0b9bd,0x17243e),
            "MINI"=>("Cooper S",0x14624a,0xb61b25,0xffa72a),
            "Skoda"=>("Slavia",0x146080,0xebebe7,0xbc232e),
            "Maruti Suzuki"=>("Swift",0xc6202f,0x1d529e,0xf8f5ef),
            "Hyundai"=>("i20",0x1f54a1,0xf8f8f6,0xc8283c),
            "Mercedes-Benz"=>("C-Class",0xb6bdc2,0x142236,0xeeeae5),
            "Tata"=>("Nexon",0x6b4481,0xf1f2eb,0xa32636),
            "Nissan"=>("Magnite",0xb61a34,0x284d68,0x969a9c),
            "TVS"=>("Jupiter",0x31607d,0x913347,0xe5ddd6),
            "Royal Enfield"=>("Classic 350",0x812c27,0x395049,0x252526),
            "Honda"=>("Activa 110",0x862638,0xebe8e2,0x204672),
            "Yamaha"=>("MT-15",0x1c34ac,0x29adba,0x38383d),
            "KTM"=>("390 Duke",0xfe5918,0x282935,0x243678),
            "BMW Motorrad"=>("G 310 R",0x343538,0xeae9e4,0x204e9b),
            _=>throw new System.ArgumentException("Unknown showroom brand "+brand)
        };
    static Color32 DisplayPaint(string brand,int displayIndex){
        var (_,primary,alternate,third)=Stock(brand);
        return C((displayIndex%3) switch {0=>primary,1=>alternate,_=>third});
    }
    Transform DisplayVehicle(Transform parent,string brand,int displayIndex,Vector3 localPosition,Quaternion localRotation){
        var model=Stock(brand).model;
        var t=Model(ExhibitMesh(brand,displayIndex),default,0,parent);
        t.name=brand+" "+(Catalogue(brand,displayIndex).label??model);
        t.SetLocalPositionAndRotation(localPosition,localRotation);
        var paint=new MaterialPropertyBlock();
        paint.SetColor("_Paint",DisplayPaint(brand,displayIndex));
        if(SellsCars(brand))
            paint.SetVector("_CarState",new Vector4(0,0,0,2));
        t.GetComponent<Renderer>().SetPropertyBlock(paint);
        ApplyBodyTexture(t.GetComponent<Renderer>(),ExhibitMesh(brand,displayIndex));
        return t;
    }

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
