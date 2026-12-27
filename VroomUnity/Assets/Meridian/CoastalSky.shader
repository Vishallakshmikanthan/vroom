Shader "Vroom/Coastal Sky" {
 Properties { _Daylight("Daylight",2D)="white"{} }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct Output {float4 h:SV_POSITION;float3 ray:TEXCOORD0;};
 Output vert(float4 p:POSITION) {
    Output o;o.h=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o;
 }
 sampler2D _Daylight;
 float _Evening;
 float4 _ChennaiWeather;
 float4 _ChennaiSky; // x = moonlight, y = sunrise or sunset warmth
 half4 frag(Output i):SV_Target {
   float3 d=normalize(i.ray);
   float2 uv=float2(.5+atan2(d.x,d.z)*.15915494,.5+asin(clamp(d.y,-1.,1.))*.31830989);
   uv.y=max(uv.y,.506);
   float3 sky=tex2D(_Daylight,uv).rgb;
   float sunlight=saturate(dot(d,GetMainLight().direction));
   sky=lerp(float3(.77,.79,.82),sky*1.06,smoothstep(-.04,.11,d.y));
   float grey=dot(sky,float3(.25,.65,.1));
   float3 overcast=float3(.18,.235,.29)*(.65+.55*grey)+float3(.16,.17,.19)*saturate(1-d.y*4);
   // Preserve the cloud texture while replacing the sunset glow at night.
   float3 moonlit=sky*float3(.022,.045,.108)+float3(.023,.036,.055)*saturate(1-d.y*5);
   moonlit+=float3(.6,.76,1)*(.085*pow(sunlight,64)+smoothstep(.9999,.99997,sunlight)*1.8);
   sky+=float3(1,.67,.36)*(.44*pow(sunlight,17)+3.6*pow(sunlight,270)+smoothstep(.99973,.99992,sunlight)*30);
   float3 dusk=sky*float3(.058,.084,.178)+float3(.52,.177,.053)*exp(-max(0,d.y)*11)*(.24+sunlight);
   float3 twilight=lerp(sky,dusk,_Evening)*lerp(float3(1,1,1),float3(1.19,.76,.56),_ChennaiSky.y);
   float3 clear=lerp(twilight,moonlit,_ChennaiSky.x);
   overcast*=lerp(float3(1,1,1),float3(.105,.145,.24),_Evening);
   return half4(lerp(clear,overcast,_ChennaiWeather.z),1);
 }
 ENDHLSL
 }
 }
}
