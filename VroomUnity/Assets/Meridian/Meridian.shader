Shader "Vroom/Harbour" {
Properties {
_Asphalt("Asphalt",2D)="white"{}
_AsphaltSurface("AsphaltSurface",2D)="white"{}
_Stone("Stone",2D)="white"{}
_ShoreProfile("Shoreline",2D)="black"{}
[HideInInspector] _ChennaiDepth("Soundings",2D)="black"{}
_ChennaiCover("Land cover",2D)="black"{}
_ChennaiClarity("City haze adjustment",Range(0,1))=0
_StoneSurface("StoneSurface",2D)="white"{}
_Meadow("Meadow",2D)="white"{}
_Paving("Paving",2D)="white"{}
_PavingSurface("PavingSurface",2D)="white"{}
_Ridge("Ridge",2D)="white"{}
_Broadleaf("Street canopy",2D)="white"{}
_Fir("Fir",2D)="white"{}
_Daylight("Daylight",2D)="white"{}
 [HideInInspector] _AxleRoll("Wheel travel",Float)=0
 [HideInInspector] _CarState("Vehicle lights",Vector)=(0,0,0,0)
 _Paint("Lacquer",Color)=(0.65,0.012,0.018,1)
_BaseMap("Default",2D)="white"{} _BaseColor("Base",Color)=(1,1,1,1)
_Cull("Cull",Float)=0 _Cutoff("Cutoff",Float)=0 }
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
  Tags {"LightMode"="UniversalForward"}
  Cull Off
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
  #pragma multi_compile_fragment _ _SHADOWS_SOFT
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  CBUFFER_START(UnityPerMaterial)
  float4 _Paint,_CarState;
  float _AxleRoll;
  float _ChennaiClarity;
  float4 _ShoreRange,_ChennaiDepthRect;
  float4 _ChennaiWake, _ChennaiHeading;
  float4 _ChennaiProbe;
  CBUFFER_END
  sampler2D _Asphalt;
  sampler2D _AsphaltSurface;
  sampler2D _Stone;
  TEXTURE2D(_ChennaiCover);
  TEXTURE2D(_ShoreProfile);
  sampler2D _StoneSurface;
  sampler2D _Meadow;
  sampler2D _Paving;
  sampler2D _PavingSurface;
  sampler2D _Ridge;
  sampler2D _Fir;
   sampler2D _Broadleaf;
  sampler2D _Daylight;
  sampler2D _BaseMap;
  samplerCUBE _RoadProbe;
  // WebGL 2 guarantees 16 fragment textures including the shadow map.
  // Reuse stone detail and the deciduous atlas in the forward pass.
  #if defined(SHADER_API_GLES3)
    #define _Paving _Stone
    #define _PavingSurface _StoneSurface
    #define _Ridge _Stone
    #define _Fir _Broadleaf
  #endif
  float _Brake;
  float _Evening;
  float4 _ChennaiWeather; // rain, surface water, cloud cover, Chennai active
  float4 _Walker;
  float4 _Contact[13],_ChennaiDriver,_ChennaiLamps[8];
  float _BeamLimit;
  struct Attributes {float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;float2 axle:TEXCOORD1;};
  struct Data {float4 h:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:TEXCOORD2;float2 uv:TEXCOORD3;};
  float hash(float2 p) {
    float3 a=frac(p.xyx*float3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
  }
  float noise(float2 uv) {
   float2 i=floor(uv),f=frac(uv);f=f*f*(3-2*f);
   return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
  }
  float2 sphere(float3 r){return float2(.5+atan2(r.x,r.z)*.15915494,.5+asin(clamp(r.y,-1.,1.))*.31830989);}
  float3 reflection(float3 ray,float3 p){
    float3 sky=tex2Dlod(_Daylight,float4(sphere(ray),0,1.25)).rgb;
    float a=atan2(ray.x,ray.z)*8;
    float roof=.03+.38*hash(float2(floor(a+p.x*.004+p.z*.005),3));
    float2 lattice=frac(float2(a*4,ray.y*18));
    float3 city=float3(.067,.088,.115)*(.59+step(.15,lattice.x)*step(.12,lattice.y)*.9);
    return lerp(city,sky,smoothstep(roof-.036,roof+.036,ray.y))*lerp(float3(1,1,1),float3(.095,.128,.26),_Evening);
  }
  // Locally reflected traffic and architecture fade into the panoramic sky
  // above the street. Attenuate the live capture when the pane is distant
  // from the probe, where its parallax would be conspicuously wrong.
  float3 facadeReflection(float3 ray,float3 p,float2 cell,float fresnel,float3 tint){
    float2 uv=frac(cell)-.5;
    float bow=hash(floor(cell))-.5;
    ray=normalize(ray+float3(uv.x,uv.y,-uv.x)*(.009+.017*bow));
    float3 delta=p-_ChennaiProbe.xyz;
    float weight=1.-smoothstep(32.,155.,length(delta));
    float3 observed=texCUBElod(_RoadProbe,float4(ray+delta*(.009*weight),.55+.8*abs(bow))).rgb;
    float3 sky=tex2Dlod(_Daylight,float4(sphere(ray),0,1.05)).rgb;
    sky=lerp(sky,float3(.42,.51,.59),.67*_ChennaiWeather.z);
    sky*=lerp(float3(1,1,1),float3(.075,.115,.23),_Evening);
    float3 horizon=lerp(float3(.055,.084,.108),float3(.14,.18,.22),saturate(.6+ray.y));
    horizon*=1.-.81*_Evening;
    float3 farField=lerp(horizon,sky,smoothstep(-.05,.32,ray.y+p.y*.0025));
    float3 environment=lerp(farField,observed,weight*(.86-.35*smoothstep(.08,.58,ray.y)));
    float3 coating=lerp(float3(.73,.9,.97),float3(1,1,1),fresnel);
    return environment*coating*(.31+.62*fresnel)*(.94+.11*bow)+tint*.07;
  }
  #include "ChennaiWater.hlsl"
  Data vert(Attributes v){
   Data o;
   // Traffic pivots encode radius and fore/aft position for whole wheel parts.
   if(_AxleRoll>0. && v.axle.x>.08){
     float sn,cs;
     sincos(_AxleRoll/v.axle.x,sn,cs);
     float2x2 roll=float2x2(cs,-sn,sn,cs);
     v.p.yz=mul(roll,v.p.yz-v.axle)+v.axle;
     v.n.yz=mul(roll,v.n.yz);
   }
   o.uv=v.uv;
   o.p=TransformObjectToWorld(v.p);
   [branch] if(abs(v.c.a*255-45)<.25)o.p.y+=SeaElevation(o.p);
   o.h=TransformWorldToHClip(o.p);
   o.n=TransformObjectToWorldNormal(v.n);
   o.c=float4((abs(v.c.a*255-13)<.25||abs(v.c.a*255-19)<.25||abs(v.c.a*255-22)<.25||abs(v.c.a*255-26)<.25||abs(v.c.a*255-35)<.25)?v.c.rgb:pow(abs(v.c.rgb),2.2),v.c.a*255);
   return o;
  }
  #include "ChennaiSurface.hlsl"
  half4 frag(Data i,FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_Target{
   float3 p=i.p;
   float3 N=normalize(i.n)*IS_FRONT_VFACE(face,1.,-1.);
   float3 V=normalize(_WorldSpaceCameraPos-p);
   float dist=distance(p,_WorldSpaceCameraPos);
   int kind=(int)round(i.c.a);
   float3 base=i.c.rgb,extra=0;
   // The original UV islands keep lamps, pillars and glass separate across LODs.
   if(kind==44){
      base*=tex2D(_BaseMap,i.uv).rgb;
      kind=10;
   }
   // The interior stage has its own warm practical lights and skylight.
   if(p.y < -70 && _WorldSpaceCameraPos.y < -70){
     float3 q=p+float3(0,85,0);
     float3 light=float3(.35,.37,.44)*(.84+.24*N.y);
     float3 glint=0;
     [unroll] for(int j=0;j<6;j++){
       float3 l=float3(j%2==0?-2.85:2.85,3.87,(j/2-1)*5.15)-q;
       float3 tint=lerp(float3(1,.79,.61),float3(.62,.86,1),j%2==0?.12:.58);
       float3 energy=tint*7/(3+dot(l,l));
       light+=energy*(.18+.92*saturate(dot(N,normalize(l))));
       glint+=energy*pow(saturate(dot(reflect(-V,N),normalize(l))),36.);
     }
     if(kind==20)base=_Paint.rgb;
     float3 response=base*light*(.93+.09*noise(q.xz*48+q.y*23));
     response+=glint*((kind==11||kind==6)?.78:.105);
     if(kind==4)response+=base*3.4;
     if(kind==6||kind==11)response+=float3(.21,.32,.44)*pow(1-saturate(dot(V,N)),2);
     if(q.y<.06)response*=1-.41*exp(-dot(q.xz-float2(3.69,0),q.xz-float2(3.69,0))*3);
     return half4(response,1);
   }
   Light sun=GetMainLight(TransformWorldToShadowCoord(p));
   float vis=sun.shadowAttenuation;
   float gloss=0;
   float rough=0;
   float shine=50;
   float3 R=reflect(-V,N);
   float f=pow(1-saturate(dot(N,V)),4);
   if(kind==29){
      float slat=frac(p.y*13.);
      base*=.62+.29*slat+.16*noise(p.xz*13+p.y);
      base*=.58+.42*smoothstep(.08,.63,p.y);
      gloss=.17;
   }
   if(kind==27){
      float3 paving=tex2D(_Paving,p.xz*.24).rgb;
      float3 dry=tex2D(_Stone,p.xz*.12).rgb;
      float3 grass=tex2D(_Meadow,p.xz*.16).rgb;
      float stain=noise(p.xz*.071)+noise(p.xz*.61)*.21;
      base=lerp(paving*float3(.76,.66,.58),dry*float3(.85,.59,.37),smoothstep(.32,.8,stain));
      base=lerp(base,grass*float3(.83,.81,.51),smoothstep(.72,1.01,stain));
      // Map the local metre grid back to the north-up WorldCover window.
      float2 ll=p.xz/float2(108484.,110631.)+float2(.175,.15);
      float3 cover=SAMPLE_TEXTURE2D(_ChennaiCover,sampler_LinearClamp,ll/float2(.33,.385)).rgb;
      base=lerp(base,paving*float3(.79,.75,.69),cover.b*.82);
      base=lerp(base,grass*float3(.81,.85,.54),cover.g);
      base=lerp(base,grass*float3(.56,.69,.42),cover.r);
      base*=.65+.36*noise(p.xz*.235);
   }
   if(kind==24){
      float2 uv=float2(dot(p.xz,float2(-N.z,N.x)),p.y)*float2(3.8,9.25);
      uv.x+=.5*fmod(floor(uv.y),2.);
      float2 joint=min(frac(uv),1-frac(uv));
      float mortar=smoothstep(.0,.07,min(joint.x*2.,joint.y));
      float tile=hash(floor(uv));
      base=lerp(base*float3(1.18,2.1,2.1),base*(.8+.24*tile),mortar);
      base*=.88+.18*noise(uv*.18)+.10*noise(uv*2.9);
      base*=.64+.36*smoothstep(0.,1.4,p.y);
   }
   if(kind==25){
      // The sheet of swash reaches continuously from the water polygon to
      // the advancing edge on the beach, with the same colour and ripples.
      clip(p.x-WaterShore(p.z)+SwashLine(p.xz,_Time.y));
      kind=3;
      base=float3(.006,.13,.205);
   }
   if(kind==21||kind==30){
      // Render openings in facade space, including oblique streets.
      float along=dot(p.xz,float2(N.z,-N.x));
      // Stable per-paint proportions and pier spacing, independent of LOD.
      float family=hash(round(base.rg*255.));
      float2 uv=float2(along*lerp(.235,.37,family)+family,p.y/3.35);
      float2 pane=abs(frac(uv)-float2(.5,.53));
      float2 id=floor(uv);
      float w=hash(id);
      float2 halfPane=float2(.25+.108*family,.249+.063*step(.47,family));
      float2 edge=halfPane-pane;
      float aa=clamp(max(fwidth(uv.x),fwidth(uv.y))*.58,.004,.11);
      float rim=min(edge.x,edge.y);
      float recess=smoothstep(-aa,aa,rim)*step(.095,w);
      if(kind==30)recess*=smoothstep(102.,123.,dist);
      float bar=abs(pane.x-.106*step(.64,family));
      float frame=1.-smoothstep(.017-aa,.017+aa,min(bar,rim*.68));
      float shade=smoothstep(.02,.085,1-frac(uv.y));
      float2 plaster=float2(along,p.y);
      float3 render=tex2D(_Stone,plaster*.22).rgb;
      float2 relief=tex2D(_StoneSurface,plaster*.22).xy-.5;
      N=normalize(N+float3(N.z*relief.x,relief.y,-N.x*relief.x)*.3*(1.-recess));
      rough=lerp(.86,.39,recess);
      base*=(.76+.23*shade)*(.51+1.33*render);
      base*=.88+.15*noise(plaster*float2(4.,.34));
      float stain=noise(plaster*float2(1.64,.19));
      float damp=(1-smoothstep(.06,.45+stain,p.y))*(.37+.22*_ChennaiWeather.y);
      base*=1-damp;
      float hood=1.-smoothstep(.0,.09,abs(frac(uv.y)-(.53+halfPane.y)));
      base*=1-.23*hood*step(pane.x,halfPane.x+.045);
      base*=1-.13*_ChennaiWeather.y*(1-stain);
      float3 window=float3(.042,.066,.074)*(.5+w);
      float blinds=step(.73,w)*step(.48,frac(uv.y))*(.17+.09*sin(p.y*43)*(1.-smoothstep(9.,31.,dist)));
      window*=.65+.35*smoothstep(.02,.12,rim);
      base=lerp(base,lerp(window+blinds,float3(.085,.081,.067),saturate(frame)),recess);
      extra=recess*saturate(1-frame)*(reflection(R,p)*(.19+.42*f)*(.47+.53*vis)+
          lerp(float3(.98,.56,.26),float3(.6,.79,.84),step(.87,w))*step(.64,w)*_Evening*(.48+.36*frac(uv.y)+blinds));
   }
   // The teaching blocks share tile origins. Sample the storeys in world
   // space so the upper galleries also have lit windows after sunset.
   if(kind==42){
      // Office curtain walls. Keep the physical mullions and lightly vary
      // adjacent panes with blinds, reflected sky and occupied rooms.
      float2 cell=float2(dot(p.xz,float2(-N.z,N.x))/1.76,p.y/3.65);
      float2 id=floor(cell);
      float shade=hash(id), room=hash(float2(floor(id.x*.23),id.y));
      float blind=step(.73,shade)*smoothstep(.35,.44,frac(cell.y));
      float seam=smoothstep(.015,.06,abs(frac(cell.x)-.5));
      base*=lerp(.54,1.,seam)*(.72+.38*shade+.34*blind);
      // A recessed ceiling and blinds visible behind the coating. Slide
      // them with viewing angle, leaving the mullions on the outer skin.
      float2 oblique=float2(dot(V.xz,float2(-N.z,N.x)),V.y)/max(.32,dot(N,V));
      float2 inside=frac(cell-oblique*float2(.57,.29));
      float ceiling=smoothstep(.87,.91,inside.y)*(1.-smoothstep(.18,.23,abs(inside.x-.5)));
      float slats=blind*(.5+.5*cos(p.y*54.))*(1.-smoothstep(8.,44.,dist));
      base*=.53+.29*inside.y+.21*slats;
      extra=facadeReflection(R,p,cell,f,base)*(.79+.21*vis)*(.8+.2*seam);
      extra+=float3(.61,.77,.83)*ceiling*(.041+.24*_Evening)*step(.43,room);
      extra+=_Evening*seam*step(.61,room*.68+shade*.32)*lerp(float3(.88,.53,.23),float3(.42,.66,.84),step(.52,room))*(.5+blind*.3);
      gloss=.55;shine=174;
   }
   if(kind==40){
      float across=dot(p.xz,float2(-N.z,N.x));
      float seed=hash(float2(floor(across*.18),floor(p.y/3.6)));
      float blinds=.73+.12*sin(across*28.)+.15*smoothstep(.2,.9,frac(p.y/3.6));
      extra=facadeReflection(R,p,float2(across*.56,p.y/3.6),f,base)*(.74+.26*vis);
      extra+=float3(1.,.56,.21)*_Evening*blinds*step(.3,seed)*(.38+.54*seed);
      gloss=.31;shine=100;
   }
   if(kind==41){
      float spill=.14+.57*exp(-abs(p.y-1.4)*.29)+.38*exp(-abs(p.y-12.8)*.52);
      extra=base*float3(1.,.55,.16)*_Evening*spill;
   }
   if(kind==39){
      float3 local=TransformWorldToObject(p);
      float2 cut=local.xy+local.zx*float2(.72,.35);
      base*=.73+.19*noise(cut*11.)+.15*noise(cut*73.);
      extra=base*(.135+_Evening*.35)*(.8+.2*N.y);
      gloss=.075;shine=28;
   }
   if(kind==43)extra=base*(.24+1.35*_Evening);
   if(kind==38)extra=base*_Evening*1.86;
   if(kind==37){
      // Oxidation in the cast bronze and a warmer glint on exposed edges.
      float3 local=TransformWorldToObject(p);
      float2 surface=local.xy+local.zx*float2(.63,.41);
      float age=noise(surface*3.9)*.67+noise(surface*23.)*.33;
      float oxide=smoothstep(.49,.87,age+.07*N.y);
      float grain=noise(surface*97.);
      base=lerp(base,float3(.12,.19,.16),oxide*.47)*(.71+.22*age+.19*grain);
      gloss=.18+.22*grain;shine=26.+age*44.;
      extra=reflection(R,p)*(.052+.26*f)+base*(.18+_Evening*(.31+.61*saturate(dot(N,float3(-.44,-.72,.5)))));
   }
   if(kind==36){
      float3 local=TransformWorldToObject(p);
      float3 origin=TransformObjectToWorld(float3(0,0,0));
      float seed=hash(floor(origin.xz*1.5)+floor(origin.y*.4)+step(.0,local.x));
      float shade=smoothstep(.87,1.26,local.y)*(1.-smoothstep(2.32,2.59,local.y));
      float curtain=smoothstep(.21,.27,abs(frac(local.x*.47+.5)-.5));
      float folds=.67+.27*cos(local.x*36.);
      float3 glow=lerp(float3(1.,.59,.29),float3(.62,.81,.87),step(.73,seed));
      extra=facadeReflection(R,p,local.xy*.53,f,base)*(.67+.33*vis);
      extra+=glow*_Evening*step(.49,seed)*(.24+.46*shade)*lerp(1.,folds*.53,curtain);
      base*=.46+.36*shade;
      gloss=.25;shine=96;

   }
   if(kind==22){
      base=tex2D(_BaseMap,float2(i.c.x,1-(round(i.c.z*255)+i.c.y)/12.)).rgb;
      extra=base*(.23+.74*_Evening);
   }
   if(kind==23){
      float u=saturate((p.z-_ShoreRange.x)*_ShoreRange.y);
      float shore=SAMPLE_TEXTURE2D_LOD(_ShoreProfile,sampler_LinearClamp,float2(u,.5),0).r;
      float drift=noise(p.xz*.22);
      float reach=SwashLine(p.xz,_Time.y);
      float wash=(1.-smoothstep(.22,8.,abs(p.x-shore+reach)+drift))*step(5000.,shore);
      float micro=1.-smoothstep(3.,29.,dist);
      float folds=noise(p.xz*float2(1.3,2.9));
      float ridge=sin(dot(p.xz,float2(9.,15.))+drift*11.+folds*4.)*micro*folds;
      float2 grain=tex2D(_StoneSurface,p.xz*.48).xy-.5;
      float moisture=max(wash,.55*_ChennaiWeather.y);
      base*=.57+.22*drift+.18*noise(p.xz*1.4)+.025*ridge+.21*grain.x+.05*(folds-.5);
      base*=1.-.46*moisture;
      N=normalize(N+float3(grain.x*.28+ridge*.052,0,grain.y*.28));
      rough=.94-.56*moisture;
      extra=reflection(R,p)*wash*(.026+.25*f);
   }
   if(kind==20){
      base=_Paint.rgb*(.93+.085*noise(p.xz*105+p.y*41));
      gloss=.14;shine=18;
   }
   if(kind==1){
    float2 uv=float2(dot(p.xz,float2(N.z,-N.x)),p.y-1.51)/float2(1.82,3.5);
    float2 frame=abs(frac(uv)-.5);
    float2 id=floor(uv);
    float h=hash(id),fl=hash(float2(floor(id.x*.19),id.y));
    float glass=1-smoothstep(.453,.49,max(frame.x,frame.y*1.025));
    float2 room=frac(uv+float2(dot(V,float3(N.z,0,-N.x)),V.y)*.32);
    float shade=step(.82,h)*step(.84-h*.39,frac(uv.y));
    float blinds=shade*(.34+.36*step(.53,frac(uv.y*38)));
    float ceiling=step(.914,room.y)*step(.18,room.x)*step(room.x,.75);
    float3 tint=base;
    float3 glow=float3(.96,.6,.27);
    float lit=step(.87,fl*.4+h*.6);
    base*=lerp(.18,.155+.32*h+.54*blinds,glass);
    extra=reflection(R,p)*glass*(.18+.44*f)*(.39+.61*vis)*lerp(float3(1,1,1),tint,.38);
    if(_ChennaiClarity>.5)extra=facadeReflection(R,p,uv,f,tint)*glass*(.78+.22*vis);
    extra+=glow*(.14+ceiling*.95)*lit*glass;
    extra+=_Evening*glass*step(.6,h*.46+fl*.54)*lerp(float3(1,.55,.19),float3(.6,.77,1),step(.61,fl))*(.25+blinds*.5+.4*room.y+ceiling);
    extra+=glass*(1-lit)*ceiling*.071;
    extra+=blinds*.12*glass;
    gloss=.4*glass;
   }
   if(kind==14||kind==17||kind==15||(kind==0&&N.y>.91&&p.y<.21&&p.y>-.25)){
     float2 uv=abs(N.y)>.58?p.xz:float2(abs(N.x)>.65?p.z:p.x,p.y);
     uv*=kind==14 ? .23:.19;
     float3 stone=tex2D(_Stone,uv).rgb;
     float3 paving=tex2D(_Paving,uv).rgb;
     float2 bump=(kind==14?tex2D(_PavingSurface,uv):tex2D(_StoneSurface,uv)).xy-.5;
     if(abs(N.y)>.6)N=normalize(N+float3(bump.x,0,bump.y)*.68);
     else N=normalize(N+float3(N.z*bump.x,bump.y,-N.x*bump.x)*.66);
     base*=kind==14?(.18+paving*1.85):(.35+stone*1.42);
     if(kind==15)base*=.5+.56*noise(float2(p.y*18,p.x));
     if(kind==17)base*=.66+.29*smoothstep(0.,2.,p.y)+.12*noise(p.xz*4);
     gloss=.045;
   }
   if(kind==16){
      float tear=frac((p.x*.69+p.z*.83+p.y*.42)*12);
      clip(tear-.14);
      base*=.55+.44*tear+.41*noise(p.xz*3);
      extra=base*.31;
   }
   if(kind>=31 && kind<=35)ChennaiPavement(kind,p,N,base,i.c.xy,rough);
   if(kind==2||kind==26){
     float2 uv=p.xz*.149;
     float3 tar=tex2D(_Asphalt,uv).rgb;
     float2 bump=tex2D(_AsphaltSurface,uv).rg-.5;
     if(kind==26){
        // Rotate both the second sample and its tangent basis.
        float2 uv2=float2(-uv.y,uv.x)*1.71;
        float blend=.16+.53*noise(p.xz*.105);
        tar=lerp(tar,tex2D(_Asphalt,uv2).rgb,blend);
        float2 detail=tex2D(_AsphaltSurface,uv2).rg-.5;
        bump=lerp(bump,float2(detail.y,-detail.x),blend);
     }
     float patches=noise(p.xz*.48);
     float fine=noise(p.xz*5.4);
     float lateral=min(abs(frac(p.x*.01+.5)-.5),abs(frac(p.z*.01+.5)-.5))*100;
     if(p.z<0)lateral=abs(p.x);
     float wheel=abs(abs(frac(lateral/4.8)-.5)-.19);
     base=(.015+tar*.45)*float3(.86,.91,1.02)*(.67+.22*fine+.54*patches-.24*exp(-wheel*29));
     N=normalize(N+float3(bump.x,0,bump.y)*.32);
     gloss=.083+.135*patches;
     shine=28;
     extra=float3(.072,.089,.104)*f*(.5+.5*patches);
     float film=smoothstep(.27,.78,patches*.58+.23*fine+.26*noise(p.xz*.09));
     // Low patches fill first and hold water longest. Reuse the one road-probe sample.
     float wet=_ChennaiWeather.y;
     float pool=smoothstep(.9,1.53,film*.75+wet);
     film=lerp(film,wet*(.26+.74*pool),_ChennaiClarity);
     if(kind==26){
        float basin=noise(p.xz*.51)+.34*noise(p.xz*1.9)+.18*noise(p.xz*7.8);
        float edge=abs(i.c.r-.5)*2;
        film=wet*(.075+.925*smoothstep(.98,1.15,basin+.19*edge-.38*(1-wet)));
        rough=.91-.21*patches-.13*wet-.39*film;
     }
     float2 slope=bump*float2(.067,.074)*(1-.64*film*wet);
     if(_ChennaiWeather.x>.001 && dist<24){
        float2 cell=p.xz*1.8;
        float phase=frac(hash(floor(cell))+_Time.y*2.3);
        float2 center=frac(cell)-.5;
        float ring=1-smoothstep(.012,.065,abs(length(center)-phase*.42));
        slope+=center*ring*(1-phase)*.36*_ChennaiWeather.x*(1-smoothstep(12.,24.,dist));
     }
     float3 waterNormal=normalize(float3(slope.x,1,slope.y));
     float3 wetRay=reflect(-V,waterNormal);
     float3 reflected=texCUBElod(_RoadProbe,float4(wetRay,1.85+fine*1.18-1.5*film*wet)).rgb;
     // Keep the headlights readable even while a time-sliced probe still contains daylight.
     float peak=max(reflected.r,max(reflected.g,reflected.b));
     reflected/=1+peak*wet*(.28+_Evening*float3(21,17,12));
     extra=extra*(1-.93*_Evening)+min(reflected,2.5)*film*(.068+.33*f+.25*_Evening+wet*(.12+.24*f));
     base*=1-.37*film;
     float occlusion=1;
     for(int n=0;n<13;n++){
        float4 a=_Contact[n];
        float2 delta=p.xz-a.xy;
        float2 q=abs(float2(dot(delta,a.zw),dot(delta,float2(a.w,-a.z))));
        float d=length(max(0.,q-float2(1.68,.73)));
        if(_Evening>.002 || (n==0 && _ChennaiDriver.x>.5)){
           float forward=dot(delta,a.zw);
           float spread=q.y/(1.5+.23*q.x);
           float beam=smoothstep(1.,3.8,forward)*exp(-q.x*.079)*saturate(1.12-spread*spread);
           float tail=smoothstep(1.6,2.3,-forward)*exp(-q.x*.77)*saturate(1-q.y*.62);
           float lamps=_Evening;
           float brake=0;
           if(n==0&&_ChennaiDriver.w>.5){
              lamps=_ChennaiDriver.x*(.33+.67*_Evening)*(1-smoothstep(.6,1.8,abs(p.y-_ChennaiDriver.z)));
              float lobe=(q.y-.71)/(.58+.15*q.x);
              beam*=(.62+.82*exp(-lobe*lobe))*(1.-smoothstep(_BeamLimit-.4,_BeamLimit+1.,forward));
              brake=_ChennaiDriver.y;
           }
           extra+=(.27+film*(.34-.19*wet))*beam*float3(.88,.93,1)*lamps+
              float3(1,.026,.004)*tail*(.32*_Evening+.63*brake);
        }
        occlusion=min(occlusion,.21+.79*smoothstep(.01,.89,d));
     }
     base*=occlusion;extra*=occlusion;gloss*=occlusion;
     if(kind==26){
       float width=i.c.g*25.5;
       float offset=abs(i.c.r-.5)*width;
       float sideDist=width*.5-offset;
       float rut=abs(abs(offset-.23*width)-.76);
       float track=1.-smoothstep(.035,.37,rut+.08*(fine-.5));
       float dust=1.-smoothstep(.02,1.18,sideDist+.21*(fine-.5));
       float grain=lerp(noise(p.xz*44.),.48,smoothstep(5.,18.,dist));
       float repair=step(.72,hash(floor(p.xz*.31)))*smoothstep(.38,.49,patches+.12*fine);
       base=(.024+tar*.52)*float3(.96,.98,1.03)*(.79+.21*patches+.22*grain);
       // Faded repair seams and aggregate cavities at the same scale as the normal.
       float edgeNoise=noise(p.xz*1.25)+.062*grain+.058*fine;
       float split=(1-smoothstep(.002,.013+fwidth(edgeNoise),abs(edgeNoise-.58)));
       float damage=split*smoothstep(.46,.79,patches)*(1-smoothstep(7.,23.,dist));
       float cavity=saturate(dot(bump,bump)*3.8);
       base*=occlusion*(1-.24*repair-.42*damage)*(1.-.32*cavity);
       base*=.89+.23*noise(p.xz*.12);
       rough+=.13*damage+.075*cavity;
       rough=clamp(rough-.09*repair-.065*track,.2,.96);
       N=normalize(lerp(N,waterNormal,film));
       base*=1.-.18*track;
       base+=float3(.054,.041,.028)*dust*(.19+grain+.42*fine)*(1-.78*wet);
       gloss+=.09*track;
       extra+=float3(.041,.045,.053)*f*film*(1.-dust);
       base*=1-.43*wet;
       base*=1-.18*film;
     }
   }
   if(kind==13||kind==19){
     float4 branch=kind==13?tex2D(_Fir,i.c.xy):tex2D(_Broadleaf,i.c.xy);
     clip(branch.a-.38);
     base=branch.rgb*(.84+i.c.z*1.19);
     if(kind==19){
       float wood=1-smoothstep(.24,.54,i.c.y);
       base*=lerp(float3(1.02,1.27,1.03),float3(.18,.124,.086),wood);
     }
     N=float3(0.,1.,0.);
     extra=.055*base;
     if(kind==19){
        float canopy=smoothstep(.2,.86,i.c.y);
        N=normalize(float3((i.c.x-.5)*.7,1.,(i.c.y-.5)*.61));
        base*=lerp(.55,1.09,canopy)*(1-.19*_ChennaiWeather.y);
        extra+=base*float3(.38,.49,.15)*canopy*pow(saturate(dot(-V,sun.direction)),3.)*vis;
     }
   }
   if(kind==12||kind==18){
     float3 turf=tex2D(_Meadow,p.xz*.11).rgb;
     float3 rock=tex2D(_Ridge,p.xz*.052).rgb;
     float moss=noise(p.xz*.063);
     float cliffs=saturate((1-N.y)*3.3+(p.y-73)*.021+.22*moss);
     base=lerp(turf*float3(.71,1.14,.65)*(.73+.43*moss),rock,cliffs);
     if(kind==18)base*=float3(.48,.92,.44);
   }
   if(kind==3||kind==45){
     if(_ChennaiClarity>.5){
        // The coast polygon uses 0x19657c. Other water meshes have more red.
        float ocean=1.-step(.012,base.r);
        ChennaiWater(p,V,sun,dist,ocean,N,base,extra);
     }else{
        float2 ripples=float2(noise(p.xz*.73+_Time.y*.31),noise(p.zx*1.34-_Time.y*.42))-.5;
        N=normalize(float3(.17*ripples.x,1.,.21*ripples.y));
        extra=reflection(reflect(-V,N),p)*(.15+.56*f);
        gloss=.85;shine=148;
     }
   }
   if(kind==4){
      extra=base*(2.35+_Evening*5);
      if(_CarState.x>.5&&TransformWorldToObject(p).z>1.5){
         extra=base*(_CarState.y*4.6+.022);
         base*=.19+.68*_CarState.y;
      }else if(_CarState.w>.5&&TransformWorldToObject(p).z>1.5){
         extra=base*(.21+_Evening*3.);
         base*=.45;
      }
   }
   if(kind==5||kind==10||kind==6||kind==11){
     if(kind==5)base=_Paint.rgb;
     shine=kind==6?170:105;
     gloss=kind==6 ? .89 : .68;
     float3 seen=texCUBElod(_RoadProbe,float4(R,kind==6?1.2:1.6)).rgb;
     float3 env=max(.3*reflection(R,p),seen);
     extra=env*((kind==6 ? .235:.064)+.74*f);
     if(kind==5){
        base*=float3(.71,.64,.65);
        float clearcoat=smoothstep(.08,.18,R.y)*(1-smoothstep(.35,.54,R.y));
        extra+=clearcoat*float3(.133,.144,.165)*(.4+f)*(.34+vis*.66);
        extra+=base*(.14+.15*saturate(R.y));
        gloss=.98;shine=190;
        if(_ChennaiWeather.w>.5){
           float cover=_ChennaiWeather.z;
           extra=extra*(1-.36*cover)+seen*(.02+.068*_ChennaiWeather.y);
           base*=.72+.28*smoothstep(.07,.62,p.y);
           gloss=.83-.23*cover;
           shine=152.-61.*cover;
        }
     }
     if(kind==10&&_CarState.w>.5){
        // Imported clear coat reflects a broad horizon on curved panels.
        // A soft sky floor keeps dark paint legible under bridges.
        float tilt=saturate(R.y*.5+.5);
        float3 skyTint=lerp(float3(.026,.022,.021),float3(.32,.43,.54),tilt*tilt);
        float horizon=pow(saturate(1-abs(R.y-.22)),6);
        float3 coat=skyTint*(.048+.091*f)+float3(.043,.049,.057)*horizon;
        extra+=coat*(1-.8*_Evening)*(.66+.34*vis);
        extra+=base*.075;
        gloss=.56+.24*f;
        shine=78.;
     }
     if(kind==6&&_CarState.w>.5){
        // A tinted cabin viewed through the glazing. Project seats in car
        // space so headrests move relative to the pillars as the eye orbits.
        float3 local=TransformWorldToObject(p);
        float3 sight=TransformWorldToObjectDir(-V);
        float cabin=0;
        for(int row=0;row<2;row++){
           float3 d=local-float3(0,1.105,-.12-row*.73);
           float3 samplePos=d+sight*clamp(-dot(d,sight),0.,2.);
           float3 q=abs(float3(abs(samplePos.x)-.395,samplePos.y,samplePos.z));
           float head=length(max(q-float3(.094,.048,.041),0.));
           float back=length(max(float3(q.x,abs(samplePos.y+.294),q.z)-float3(.154,.12,.04),0.));
           cabin=max(cabin,1.-smoothstep(.034,.057,min(head,back)));
        }
        float wire=step(local.z,-.69)*step(.93,frac(local.y*24))*(1.-smoothstep(2.,5.,dist));
        base=lerp(float3(.015,.026,.03),float3(.009,.012,.014),cabin);
        extra=extra*(.84+.15*f)+wire*.022;
        extra+=float3(.005,.009,.012)*(1-cabin)*(1-_Evening);
     }
     if(kind==11)extra+=seen*.31;
   }
   if(kind==7){
      extra=base*(.85+_Brake*3.5);
      if(_CarState.x>.5)extra=base*(.17+.67*_CarState.y+3.4*_CarState.z)+float3(.19,.045,.014)*_CarState.z;
   }
   if(kind==8||kind==9)extra=base*(.38+step(0,sin(_Time.y*13+kind*3.14159))*6);
   float3 ambient=lerp(float3(.15,.115,.11),float3(.41,.512,.63),N.y*.5+.5);
   float ndl=saturate(dot(N,sun.direction));
   float spec=pow(saturate(dot(reflect(-sun.direction,N),V)),shine);
   if(kind==0&&p.y>.002&&p.y<.08)base*=.59+.39*noise(p.xz*62);
   ambient*=lerp(float3(1,1,1),float3(.19,.26,.44),_Evening);
   // Keep unlit Chennai streets and the shadowed sides of landmarks readable.
   ambient+=float3(.105,.105,.125)*(_ChennaiClarity*_Evening);
   float3 direct=base*ndl*.82+spec*gloss;
   if(rough>0)direct=RoadBRDF(base,N,V,sun.direction,rough);
   float3 result=base*ambient+sun.color*vis*direct+extra;
   // Enclosed Chennai rooms have overhead lights independent of street time.
   if(_ChennaiClarity>.5 && p.y>1400){
      if(kind==5||kind==6||kind==10||kind==11){
         // Reflect the ceiling light bars and the two side walls of the
         // indoor display hall, without sampling the outdoor road probe.
         float3 ray=R;
         float2 grid=p.xz+ray.xz*clamp((1508.8-p.y)/max(.025,ray.y),0.,95.);
         float2 uv=abs(frac(grid/float2(4.,3.))-.5);
         float strip=(1.-smoothstep(.29,.37,uv.x))*(1.-smoothstep(.025,.075,uv.y));
         float ceiling=smoothstep(.04,.33,ray.y);
         float edgeLight=pow(saturate(1.-abs(ray.y-.14)),9.);
         float3 chrome=float3(.26,.33,.41)*(.24+ceiling*.46+edgeLight)+strip*ceiling*1.22;
         extra=chrome*((kind==6?.29:kind==11?.55:.14)+.66*f);
         extra+=base*.22*saturate(dot(N,normalize(float3(-.6,.72,-.3))));
      }
      float2 q=frac(p.xz/float2(4,3))-.5;
      float pool=exp(-dot(q,q)*6.);
      float bounce=.49+.17*N.y+.06*N.x+.12*pool;
      float edge=.66+.34*smoothstep(0.,.52,p.y-1500.);
      result=base*float3(1.08,1.,.89)*bounce*(N.y>.9 ? 1. : edge)+extra+.009;
   }
   float night=_Evening;
   if(_ChennaiDriver.w>.5&&_ChennaiDriver.x>.5&&kind!=26&&kind!=2&&dist<52){
       float4 car=_Contact[0];
       float2 delta=p.xz-car.xy;
       float ahead=dot(delta,car.zw);
       float lateral=abs(dot(delta,float2(car.w,-car.z)));
       float spread=(lateral-.68)/(.71+.22*max(0.,ahead));
       float dy=p.y-_ChennaiDriver.z;
       float cutoff=(1.-smoothstep(1.05,1.8,dy))*smoothstep(-.9,-.1,dy);
       float shape=saturate(1.-spread*spread)*smoothstep(2.28,3.1,ahead)*(1.-smoothstep(_BeamLimit,_BeamLimit+1.,ahead));
       float exposure=saturate(.34+.59*N.y-.68*dot(N.xz,car.zw));
       result+=float3(.91,.94,1)*(.3+.7*night)*shape*cutoff*exposure*(.074+1.12*base)*exp(-.075*max(ahead,0.));
   }
   if(night>.01&&_ChennaiDriver.w>.5&&p.y<9&&dist<62){
      float pool=0.;
      [unroll] for(int m=0;m<8;m++){
          float4 lamp=_ChennaiLamps[m];
          float3 lightDir= float3(lamp.x,lamp.z,lamp.y)-p;
          float fall=saturate(1.-dot(lightDir.xz,lightDir.xz)/154.);
          pool+=lamp.w*fall*fall*saturate(.18+.82*dot(N,SafeNormalize(lightDir)));
      }
      result+=float3(1,.69,.39)*night*pool*(base*2.16+.035)*(1-smoothstep(43.,62.,dist));
   }
   if(night>.01&&_ChennaiDriver.w<.5&&p.y<10&&abs(p.x)<324&&p.z<530&&p.z>-320){
      float2 q=abs(frac(p.xz*.01)-.5)*100;
      float2 lamps=float2(abs(q.x-40.7),abs(q.y-round(q.y/24)*24));
      if(p.z<0)lamps=float2(abs(abs(p.x)-7.68),abs(frac((p.z+300)/36+.5)-.5)*36);
      float pool=exp(-dot(lamps,lamps)*.017);
      result+=float3(1,.59,.255)*night*pool*(base*1.9+.013)*saturate(.39+.61*N.y);
   }
   float sunward=pow(saturate(dot(-V,sun.direction)),14);
   float3 haze=float3(.64,.69,.72)+sunward*float3(1.4,.65,.19);
   float fog=1-exp(-max(0.,dist-16)*.00164);
   // Keep the nearby rooftops legible, retaining haze at the streaming limit.
   fog*=lerp(1.,.36+.64*smoothstep(290.,785.,dist),_ChennaiClarity);
   haze=lerp(haze,float3(.052,.086,.155)+sunward*float3(.18,.067,.036),night);
   if(kind==5||kind==10||kind==6||kind==11){
      float h=TransformWorldToObject(p).y;
      result*=.46+.54*smoothstep(.13,.87,h);
      float angle=atan2(R.x,R.z);
      float streak=pow(saturate(cos(angle*7.+p.x*.5)),24.);
      result+=streak*float3(.13,.15,.18)*(.12+f)*smoothstep(.07,.51,R.y);
   }
   // Lanterns on the awnings and warm spill around the boarding gates.
   if(p.z< -10&&p.z> -33&&p.x>18&&p.x<133&&p.y<9){
      float k=p.x<76?round((p.x-38)/9.5):round((p.x-95)/10);
      float stall=p.x<76?38+clamp(k,0.,2.)*9.5:95+clamp(k,0.,2.)*10;
      float2 under=(p.xz-float2(stall,-24.65))/float2(4.25,6.2);
      float2 gate=(p.xz-float2(76,-24.3))/float2(9.1,7.4);
      float market=exp(-dot(under,under))+.73*exp(-dot(gate,gate));
      float speckle=pow(.5+.5*cos(p.x*4.1),4.);
      result+=(.11+.89*night)*market*(float3(1,.46,.16)*(base*1.9+.038)+speckle*f*.094)*saturate(1.1-p.y*.14);
   }
   if(_Walker.z>0&&abs(p.y-_Walker.w)<.075&&N.y>.88){
      float2 q=(p.xz-_Walker.xy)/float2(.45,.41);
      result*=1-.58*exp(-dot(q,q)*1.22)*_Walker.z;
   }
   if(_ChennaiWeather.z>0 && p.y<1400){
      float3 mist=lerp(float3(.4,.47,.53),float3(.045,.065,.103),night);
      haze=lerp(haze,mist,_ChennaiWeather.z);
      fog=lerp(fog,1-exp(-max(0.,dist-8)*.0048),_ChennaiWeather.x);
   }
   if(_ChennaiWeather.w>.5 && p.y<1400){
      // Preserve linear midtones and roll off only the brightest outdoor highlights.
      float peak=max(result.r,max(result.g,result.b));
      float over=max(0.,peak-.71);
      result*=(peak-over+over/(1.+over/.29))/max(.0001,peak);
   }
   result=lerp(result,haze,fog);
   return half4(result,1);
  }
  ENDHLSL
 }
 Pass {
   Name "ShadowCaster"
   Tags {"LightMode"="ShadowCaster"}
   ZWrite On Cull Off ColorMask 0
   HLSLPROGRAM
   #pragma vertex shadowVert
   #pragma fragment shadowFrag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection;
   sampler2D _Fir;
   sampler2D _Broadleaf;
   struct Out {float4 h:SV_POSITION;float4 c:TEXCOORD0;};
   Out shadowVert(float4 pos:POSITION,float3 n:NORMAL,float4 c:COLOR){
     Out o;o.c=c;
     o.h=TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(pos.xyz),TransformObjectToWorldNormal(n),_LightDirection));
     return o;
   }
   half4 shadowFrag(Out i):SV_Target{
     if(abs(i.c.a*255-13)<.25)clip(tex2D(_Fir,i.c.xy).a-.36);
     if(abs(i.c.a*255-19)<.25)clip(tex2D(_Broadleaf,i.c.xy).a-.38);
     return 0;
   }
   ENDHLSL
 }

}
}
