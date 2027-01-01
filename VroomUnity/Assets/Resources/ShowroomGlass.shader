Shader "Vroom/ShowroomGlass" {
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass {
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  samplerCUBE _RoadProbe;
  float4 _ChennaiWeather;
  float _Evening;
  struct Data {float4 h:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 pane:TEXCOORD2;};
  Data vert(float4 pos:POSITION){
    Data o;
    o.p=TransformObjectToWorld(pos.xyz);
    o.n=TransformObjectToWorldNormal(float3(0,0,-1));
    o.h=TransformWorldToHClip(o.p);
    o.pane=pos.xy;
    return o;
  }
  half4 frag(Data i):SV_Target{
    float3 v=normalize(_WorldSpaceCameraPos-i.p);
    float3 r=reflect(-v,normalize(i.n));
    float f=pow(1-saturate(abs(dot(v,i.n))),5);
    float3 reflected=texCUBElod(_RoadProbe,float4(r,.75+_ChennaiWeather.x)).rgb;
    float bevel=smoothstep(.487,.498,max(abs(i.pane.x),abs(i.pane.y)));
    float3 tint=float3(.17,.29,.36)*(.34+.65*saturate(r.y))*(1-.82*_Evening);
    return half4(reflected*float3(.82,.93,.99)+tint+bevel*.13,.13+.67*f+.12*bevel);
  }
  ENDHLSL
 }
}
}
