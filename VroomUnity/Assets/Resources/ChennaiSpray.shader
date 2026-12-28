Shader "Vroom/ChennaiSpray" {
SubShader {
 Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  struct Vary {float4 pos:SV_POSITION;float4 col:COLOR;float2 uv:TEXCOORD0;};
  Vary vert(float4 pos:POSITION,float4 c:COLOR,float2 uv:TEXCOORD0){
    Vary o;o.pos=TransformObjectToHClip(pos.xyz);o.col=c;o.uv=uv*2-1;return o;
  }
  half4 frag(Vary i):SV_Target{return half4(i.col.rgb,i.col.a*saturate(1-dot(i.uv,i.uv)));}
  ENDHLSL
 }
}
}
