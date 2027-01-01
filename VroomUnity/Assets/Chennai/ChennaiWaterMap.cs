using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class Chennai {
    // One texel per two-metre sounding. Keep enough overlap between windows
    // that the shader can fade to distant water before it reaches an edge.
    const int waterTiles=5, waterTexels=64*waterTiles;
    readonly byte[] waterSamples=new byte[waterTexels*waterTexels];
    Texture2D waterMap,waveSlopes;
    Texture priorSlopes;
    Vector2Int waterOrigin=new(int.MinValue,int.MinValue);
    Mesh seaGrid;
    Transform seaWaves;
    bool oceanNearby;

    void UpdateWaterMap(Vector3 eye){
        if(!waterMap){
            waterMap=new Texture2D(waterTexels,waterTexels,TextureFormat.R8,false,true){
                name="Water depth (dm)",wrapMode=TextureWrapMode.Clamp
            };
            waveSlopes=WaveSlopes();
            cityMaterial.SetTexture("_ChennaiDepth",waterMap);
            priorSlopes=Shader.GetGlobalTexture("_ChennaiSlopes");
            Shader.SetGlobalTexture("_ChennaiSlopes",waveSlopes);
        }
        var origin=new Vector2Int(FloorToInt((eye.x-waterX)/128)-waterTiles/2,
                                  FloorToInt((eye.z-waterZ)/128)-waterTiles/2);
        if(origin!=waterOrigin){
            waterOrigin=origin;
            System.Array.Clear(waterSamples,0,waterSamples.Length);
            oceanNearby=false;
            inlandSamples.Clear();
            for(int z=0;z<waterTiles;z++)for(int x=0;x<waterTiles;x++){
                var block=WaterBlock(origin.x+x,origin.y+z);
                if(block==null)continue;
                for(int row=0;row<64;row++)
                    System.Buffer.BlockCopy(block,row*64,waterSamples,(z*64+row)*waterTexels+x*64,64);
                // Inland depths are capped at 7 m. Deep sea samples in the
                // central nine blocks allow the near-field swell mesh.
                if(!lowDetail&&!oceanNearby&&x>=1&&x<=3&&z>=1&&z<=3)
                    for(int k=0;k<block.Length;k+=17)if(block[k]>70){oceanNearby=true;break;}
                if(!lowDetail&&x>=1&&x<=3&&z>=1&&z<=3){
                    for(int j=3;j<64;j+=8)for(int i=3;i<64;i+=8){
                        int dm=block[j*64+i];
                        if(dm>=15&&dm<=70)inlandSamples.Add(V(
                            waterX+128*(origin.x+x)+2*i,waterZ+128*(origin.y+z)+2*j));
                    }
                }
            }
            waterMap.SetPixelData(waterSamples,0);
            waterMap.Apply(false,false);
            cityMaterial.SetVector("_ChennaiDepthRect",new Vector4(
                waterX+128*origin.x-1,waterZ+128*origin.y-1,1f/(2*waterTexels),lowDetail?0:1));
        }
        bool swell=oceanNearby && eye.y<130;
        if(swell){
            if(!seaWaves)BuildSeaGrid();
            // Snap to the mesh spacing. World-space phase and attenuation
            // remain unchanged as the camera moves over a grid cell.
            seaWaves.position=V(Floor(eye.x),Floor(eye.z),-.084f);
        }
        if(seaWaves&&seaWaves.gameObject.activeSelf!=swell)seaWaves.gameObject.SetActive(swell);
        UpdateRiverReflection(eye);
    }

    // A level, mirrored camera renders the opposite bank into a small target.
    // The stored projection reuses that image as the player moves between
    // captures. Only large inland surfaces near the view activate this pass.
    readonly System.Collections.Generic.List<Vector3> inlandSamples=new();
    Camera riverCamera;
    RenderTexture riverView;
    float riverTime;
    float riverLight;
    Vector3 riverEye,riverDirection;
    static readonly int riverActive=Shader.PropertyToID("_ChennaiRiverActive");
    static readonly int riverImage=Shader.PropertyToID("_ChennaiRiverView");
    static readonly int riverProjection=Shader.PropertyToID("_ChennaiRiverMatrix");
    void UpdateRiverReflection(Vector3 eye){
        var forward=cam.transform.forward;
        bool visible=false;
        if(!lowDetail&&!oceanNearby&&eye.y>.15f&&eye.y<49&&forward.y<.48f){
            foreach(var p in inlandSamples){
                var delta=p-eye;
                if(delta.sqrMagnitude<128*128&&Vector3.Dot(delta,forward)>-9){visible=true;break;}
            }
        }
        if(!visible){
            Shader.SetGlobalFloat(riverActive,0);
            return;
        }
        float now=Time.unscaledTime;
        if(!riverCamera){
            var go=new GameObject("Inland water mirror");
            riverCamera=go.AddComponent<Camera>();riverCamera.enabled=false;
            var data=go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderShadows=false;data.renderPostProcessing=false;
            data.requiresColorTexture=false;data.requiresDepthTexture=false;
            riverView=new RenderTexture(512,288,24,RenderTextureFormat.ARGB32){
                name="Reflected bank",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            riverCamera.targetTexture=riverView;
            riverCamera.cullingMask=1;
            riverCamera.clearFlags=CameraClearFlags.Skybox;
            riverCamera.allowHDR=false;riverCamera.allowMSAA=false;
            riverCamera.useOcclusionCulling=false;
            riverCamera.nearClipPlane=.09f;riverCamera.farClipPlane=330;
        }else{
            float travel=(eye-riverEye).sqrMagnitude;
            float alignment=Vector3.Dot(forward,riverDirection);
            bool moved=travel>.45f||alignment<.996f;
            if(travel<25&&alignment>.946f&&Abs(riverLight-(float)lightHour)<.08f
                    &&now-riverTime<(moved?.12f:.44f)){
                Shader.SetGlobalFloat(riverActive,1);
                return;
            }
        }
        riverEye=eye;riverDirection=forward;riverTime=now;riverLight=(float)lightHour;
        const float surface=-.084f;
        var reflected=eye;reflected.y=2*surface-eye.y;
        var look=forward;look.y=-look.y;
        riverCamera.transform.SetPositionAndRotation(reflected,Quaternion.LookRotation(look,U));
        riverCamera.fieldOfView=Min(130,cam.fieldOfView+12);
        riverCamera.aspect=cam.aspect;
        riverCamera.ResetProjectionMatrix();
        // Clip the ground, water, and anything below the waterline. Keep the
        // camera upright, so no global winding or culling changes are required.
        var view=riverCamera.worldToCameraMatrix;
        var plane=view.inverse.transpose*new Vector4(0,1,0,-surface-.02f);
        riverCamera.projectionMatrix=riverCamera.CalculateObliqueMatrix(plane);
        Shader.SetGlobalFloat(riverActive,0);
        Shader.SetGlobalTexture(riverImage,Texture2D.blackTexture);
        riverCamera.Render();
        Shader.SetGlobalMatrix(riverProjection,riverCamera.projectionMatrix*view);
        Shader.SetGlobalTexture(riverImage,riverView);
        Shader.SetGlobalFloat(riverActive,1);
    }

    void BuildSeaGrid(){
        const int half=88,side=half*2+1;
        var p=new Vector3[side*side];var n=new Vector3[p.Length];
        var colours=new Color32[p.Length];var indices=new int[half*half*24];
        int at=0;
        for(int z=0;z<side;z++)for(int x=0;x<side;x++){
            int id=z*side+x;
            p[id]=V(x-half,z-half);n[id]=U;
            colours[id]=C(0x19657c,45);
            if(x==0||z==0)continue;
            indices[at++]=id-side-1;indices[at++]=id-1;indices[at++]=id;
            indices[at++]=id-side-1;indices[at++]=id;indices[at++]=id-side;
        }
        seaGrid=new Mesh{name="Bay of Bengal swell",vertices=p,normals=n,colors32=colours,triangles=indices};
        seaGrid.bounds=new Bounds(Vector3.zero,V(side,side,2));
        seaGrid.UploadMeshData(true);
        var go=new GameObject(seaGrid.name){layer=2};
        go.AddComponent<MeshFilter>().sharedMesh=seaGrid;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=cityMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;
        seaWaves=go.transform;
    }

    // Bake a periodic, directional wave field once. Store its two derivatives,
    // elevation and an independent field for patchy foam. The integer modes
    // match at opposite edges and the mip chain filters distant capillaries.
    static Texture2D WaveSlopes(){
        const int size=128,mask=size-1;
        var sin=new float[size];
        for(int i=0;i<size;i++)sin[i]=Sin(2*PI*i/size);
        var field=new Vector4[size*size];
        var rng=new System.Random(1729);
        for(int i=0;i<44;i++){
            int kx=2+i*29/44,kz=rng.Next(-kx,kx+1);
            int phase=rng.Next(size);
            float inverse=1/Sqrt(kx*kx+kz*kz);
            for(int z=0;z<size;z++)for(int x=0;x<size;x++){
                int a=x*kx+z*kz+phase;
                float gradient=sin[(a+size/4)&mask]*inverse;
                field[z*size+x]+=new Vector4(kx*gradient,kz*gradient,
                    sin[a&mask]*inverse*7,sin[(a+phase)&mask]);
            }
        }
        byte Pack(float v)=> (byte)Clamp(RoundToInt(127.5f+v*10.2f),0,255);
        var pixels=new Color32[field.Length];
        for(int i=0;i<pixels.Length;i++){
            var v=field[i];
            pixels[i]=new Color32(Pack(v.x),Pack(v.y*1.45f),Pack(v.z),Pack(v.w));
        }
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
            name="Chennai wind waves",wrapMode=TextureWrapMode.Repeat,
            filterMode=FilterMode.Trilinear,anisoLevel=2
        };
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }

    void ReleaseWaterMap(){
        if(waveSlopes)Shader.SetGlobalTexture("_ChennaiSlopes",priorSlopes);
        Shader.SetGlobalFloat(riverActive,0);
        Shader.SetGlobalTexture(riverImage,null);
        if(riverCamera)Destroy(riverCamera.gameObject);
        if(riverView){riverView.Release();Destroy(riverView);}
        if(seaWaves)Destroy(seaWaves.gameObject);
        Destroy(seaGrid);Destroy(waterMap);Destroy(waveSlopes);
    }
}
