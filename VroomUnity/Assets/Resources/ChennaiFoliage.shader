Shader "Vroom/Chennai foliage" {
 Properties { _Sprig("Leaflets",2D)="white"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  CBUFFER_START(UnityPerMaterial)
    float4 _Brush,_Motion,_Strike,_Knock;
    float _HitTime;
  CBUFFER_END
  TEXTURE2D(_Sprig);
  SAMPLER(sampler_Sprig);
  float4 _ChennaiWeather;
  float _Evening;
  struct PlantVertex {
    float3 position:POSITION;
    float3 normal:NORMAL;
    float4 color:COLOR;
    float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct PlantVaryings {
    float4 clipPos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 normal:TEXCOORD1;
    half4 color:TEXCOORD2;
    float2 uv:TEXCOORD3;
  };
  float3 Sway(float3 p,float3 root,float bend){
    // Wide gust fronts cross the street. High frequency motion is restricted
    // to young foliage. The stem and roots stay pinned.
    float phase=dot(p.xz,float2(.21,.12))+p.y*.17;
    float t=_Time.y;
    float gust=.63*sin(phase+t*1.47)+.37*sin(phase*1.41+t*2.17);
    float flutter=sin(t*6.1+dot(p,float3(3.8,4.3,-4.1)));
    float low=step(.645,bend);
    float sway=lerp(.39,.06,low)*bend*bend*(gust+.19*flutter)*(1+1.34*_ChennaiWeather.x);
    p.xz+=float2(sway,sway*.48);
    float3 delta=p-_Brush.xyz;
    delta.xz-=_Motion.xy*clamp(dot(delta.xz,_Motion.xy),-_Motion.w,_Motion.w);
    float push=saturate(1-length(delta.xz)/max(_Brush.w,.01))*saturate(1.75-abs(delta.y))*low;
    p.xz+=(delta.xz*rsqrt(.01+dot(delta.xz,delta.xz))-_Motion.xy*_Motion.z*.52)*push*bend*.49;
    p.y-=push*bend*.16;
    // Transmit an impact into the entire crown, with damped recovery.
    float shock=saturate(1-distance(root.xz,_Strike.xz)*.39)*saturate(2-abs(root.y-_Strike.y));
    p.xz+=_Knock.xy*shock*_Strike.w*sin(_HitTime*14)*exp(-_HitTime*3.7)*bend*1.08;
    return p;
  }
  PlantVaryings Plant(PlantVertex v){
    UNITY_SETUP_INSTANCE_ID(v);
    PlantVaryings o;
    float3 root=TransformObjectToWorld(float3(0,0,0));
    o.world=Sway(TransformObjectToWorld(v.position),root,v.color.a);
    o.clipPos=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.uv=v.uv;
    float tint=frac(dot(root.xz,float2(.112,.174)));
    o.color=half4(pow(abs(v.color.rgb),2.2)*lerp(float3(.79,.88,1.03),float3(1.24,1.08,.8),tint),v.color.a);
    return o;
  }
  ENDHLSL
  Pass {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Plant
   #pragma fragment Surface
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 Surface(PlantVaryings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target{
     if(i.uv.x>=0){
       half4 leaf=SAMPLE_TEXTURE2D(_Sprig,sampler_Sprig,i.uv);
       clip(leaf.a-.42);
       i.color.rgb*=.68+.72*leaf.r;
     }
     Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
     half3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1.,-1.);
     float3 view=_WorldSpaceCameraPos-i.world;
     float dist=length(view);
     float night=_Evening;
     half response=saturate(.48+.52*dot(n,sun.direction));
     half rim=pow(saturate(dot(-view/max(dist,.01),sun.direction)),3);
     half green=step(.28,i.color.a);
     half3 ambient=lerp(half3(.41,.49,.55),half3(.065,.096,.16),night);
     half3 light=ambient*(.72+.26*n.y)+sun.color*(.185+.56*response+.24*rim*green)*(.24+.76*sun.shadowAttenuation);
     half3 result=i.color.rgb*light;
     float2 cell=floor((i.world.xz+i.world.y*float2(.52,.78))*37);
     float grain=frac(52.982*frac(dot(cell,float2(.06711056,.00583715))));
     result*=lerp(1,.87+grain*.26,green*(1-smoothstep(17,39,dist)));
     result*=1-.19*_ChennaiWeather.y;
     float fog=(1-exp(-max(0.,dist-16)*.00164))*(.36+.64*smoothstep(290.,785.,dist));
     fog=lerp(fog,1-exp(-max(0.,dist-8)*.0048),_ChennaiWeather.x);
     half3 haze=lerp(half3(.64,.69,.72),half3(.052,.086,.155),night);
     haze=lerp(haze,lerp(half3(.4,.47,.53),half3(.045,.065,.103),night),_ChennaiWeather.z);
     return half4(lerp(result,haze,fog),1);
   }
   ENDHLSL
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex ShadowTree
   #pragma fragment ShadowColour
   #pragma multi_compile_instancing
   float3 _LightDirection;
   PlantVaryings ShadowTree(PlantVertex v){
     PlantVaryings o=Plant(v);
     o.clipPos=TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,_LightDirection));
     return o;
   }
   half4 ShadowColour(PlantVaryings i):SV_Target{
     if(i.uv.x>=0)clip(SAMPLE_TEXTURE2D(_Sprig,sampler_Sprig,i.uv).a-.42);
     return 0;
   }
   ENDHLSL
  }
 }
}
