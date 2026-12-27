Shader "Hidden/Chennai/Rain" {
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _ChennaiWeather;
   float _Evening;
   struct RainVertex {float4 position:SV_POSITION; half3 fade:TEXCOORD0;};
   RainVertex vert(float3 seed:POSITION,float2 corner:TEXCOORD0){
      float random=frac(seed.x*73.31+seed.y*31.37);
      float3 velocity=float3(2.6,-13-5*random,1.4);
      // Wrap an entire fixed-size volume, fading before a streak crosses its edge.
      float3 offset=(frac(seed+(_Time.y*velocity-_WorldSpaceCameraPos)*.025+.5)-.5)*40;
      float3 eye=mul((float3x3)UNITY_MATRIX_V,offset);
      float3 dir=mul((float3x3)UNITY_MATRIX_V,velocity);
      float distanceToEye=length(eye);
      float2 side=float2(-dir.y,dir.x)*rsqrt(max(.001,dot(dir.xy,dir.xy)));
      eye+=dir*corner.y*(.008+.006*random);
      eye.xy+=side*corner.x*(.006+.00095*distanceToEye);
      RainVertex o;
      o.position=mul(UNITY_MATRIX_P,float4(eye,1));
      float fade=smoothstep(1.1,3.5,distanceToEye)*(1-smoothstep(12.,20.,distanceToEye));
      o.fade=half3(corner,fade*_ChennaiWeather.x*(.18+.26*random));
      return o;
   }
   half4 frag(RainVertex i):SV_Target{
      half opacity=saturate(1-abs(i.fade.x))*(1-i.fade.y*i.fade.y)*i.fade.z;
      return half4(half3(.72,.84,.94)*(1-.65*_Evening),opacity);
   }
   ENDHLSL
  }
 }
}
