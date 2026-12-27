Shader "Vroom/Harbour" {
Properties {
_Asphalt("Asphalt",2D)="white"{}
_AsphaltSurface("AsphaltSurface",2D)="white"{}
_Stone("Stone",2D)="white"{}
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
  float4 _Paint;
  float _ChennaiClarity;
  float4 _ChennaiWake, _ChennaiHeading;
  CBUFFER_END
  sampler2D _Asphalt;
  sampler2D _AsphaltSurface;
  sampler2D _Stone;
  sampler2D _ChennaiCover;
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
  float _Brake;
  float _Evening;
  float4 _ChennaiWeather; // rain, surface water, cloud cover
  float4 _Walker;
  float4 _Contact[13];
  struct Attributes {float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
  struct Data {float4 h:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:TEXCOORD2;};
  Data vert(Attributes v){
   Data o;
   o.p=TransformObjectToWorld(v.p);
   o.h=TransformWorldToHClip(o.p);
   o.n=TransformObjectToWorldNormal(v.n);
   o.c=float4((abs(v.c.a*255-13)<.25||abs(v.c.a*255-19)<.25||abs(v.c.a*255-22)<.25||abs(v.c.a*255-26)<.25)?v.c.rgb:pow(abs(v.c.rgb),2.2),v.c.a*255);
   return o;
  }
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
  half4 frag(Data i,FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_Target{
   float3 p=i.p;
   float3 N=normalize(i.n)*IS_FRONT_VFACE(face,1.,-1.);
   float3 V=normalize(_WorldSpaceCameraPos-p);
   float dist=distance(p,_WorldSpaceCameraPos);
   int kind=(int)round(i.c.a);
   float3 base=i.c.rgb,extra=0;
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
      float3 cover=tex2D(_ChennaiCover,ll/float2(.33,.385)).rgb;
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
      float breaker=frac(i.c.r*1.86+_Time.y*.17+.23*noise(p.xz*.37)+.032*sin(p.z*4));
      float foam=1-smoothstep(.045,.39,breaker);
      clip(foam*.67+noise(p.xz*2.62)*.71-.75);
      base=float3(.82,.9,.86);
   }
   if(kind==21||kind==30){
      // Render openings in facade space, including oblique streets.
      float along=dot(p.xz,float2(N.z,-N.x));
      float2 uv=float2(along*.31,p.y/3.35);
      float2 pane=abs(frac(uv)-float2(.5,.53));
      float2 id=floor(uv);
      float w=hash(id);
      float recess=step(pane.x,.319)*step(pane.y,.323)*step(.095,w);
      if(kind==30)recess*=smoothstep(115.,139.,dist);
      float frame=step(.281,max(pane.x,pane.y)) + step(pane.x,.014);
      float shade=smoothstep(.02,.085,1-frac(uv.y));
      float2 plaster=float2(along,p.y);
      float3 render=tex2D(_Stone,plaster*.22).rgb;
      base*=(.76+.23*shade)*(.51+1.33*render);
      base*=.88+.15*noise(plaster*float2(4.,.34));
      base*=.66+.34*smoothstep(0.,1.2,p.y);
      float3 window=float3(.042,.066,.074)*(.5+w);
      float blinds=step(.73,w)*step(.48,frac(uv.y))*(.17+.09*sin(p.y*43));
      base=lerp(base,lerp(window+blinds,float3(.085,.081,.067),saturate(frame)),recess);
      extra=recess*saturate(1-frame)*(reflection(R,p)*(.19+.42*f)*(.47+.53*vis)+
          float3(.92,.52,.23)*step(.64,w)*_Evening);
   }
   if(kind==22){
      base=tex2D(_BaseMap,float2(i.c.x,1-(round(i.c.z*255)+i.c.y)/12.)).rgb;
      extra=base*(.23+.74*_Evening);
   }
   if(kind==23){
      base*=.74+.26*noise(p.xz*87)+.17*noise(p.xz*3.);
      N=normalize(N+float3(.11*noise(p.xz*37),0,.13*noise(p.xz*32)));
   }
   if(kind==20){
      base=_Paint.rgb*(.93+.085*noise(p.xz*105+p.y*41));
      gloss=.14;shine=18;
   }
   if(kind==1){
    float2 uv=float2(abs(N.x)>.7?p.z:p.x,p.y-1.51)/float2(1.82,3.5);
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
    float lit=step(.81,fl*.4+h*.6);
    base*=lerp(.18,.155+.32*h+.54*blinds,glass);
    extra=reflection(R,p)*glass*(.18+.44*f)*(.39+.61*vis)*lerp(float3(1,1,1),tint,.38);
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
   if(kind==2||kind==26){
     float2 uv=p.xz*.149;
     float3 tar=tex2D(_Asphalt,uv).rgb;
     float2 bump=tex2D(_AsphaltSurface,uv).rg-.5;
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
     float2 slope=bump*float2(.067,.074)*(1-.64*film*wet);
     if(_ChennaiWeather.x>.001 && dist<24){
        float2 cell=p.xz*1.8;
        float phase=frac(hash(floor(cell))+_Time.y*2.3);
        float2 center=frac(cell)-.5;
        float ring=1-smoothstep(.012,.065,abs(length(center)-phase*.42));
        slope+=center*ring*(1-phase)*.36*_ChennaiWeather.x*(1-smoothstep(12.,24.,dist));
     }
     float3 wetRay=reflect(-V,normalize(float3(slope.x,1,slope.y)));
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
        if(_Evening>.002){
           float forward=dot(delta,a.zw);
           float spread=q.y/(1.5+.23*q.x);
           float beam=smoothstep(1.,3.8,forward)*exp(-q.x*.079)*saturate(1.12-spread*spread);
           float tail=smoothstep(1.6,2.3,-forward)*exp(-q.x*.77)*saturate(1-q.y*.62);
           extra+=_Evening*((.18+film*(.46-.28*wet))*beam*float3(.81,.9,1)+float3(1,.026,.004)*tail);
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
       base+=float3(.046,.049,.054)*(.81+.21*patches+.22*grain);
       base*=1.-.18*track;
       base+=float3(.065,.046,.029)*dust*(.19+grain+.42*fine);
       gloss+=.09*track;
       extra+=float3(.041,.045,.053)*f*film*(1.-dust);
       base*=1-.43*wet;
       gloss+=.35*film*occlusion;
       shine+=65*wet;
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
   }
   if(kind==12||kind==18){
     float3 turf=tex2D(_Meadow,p.xz*.11).rgb;
     float3 rock=tex2D(_Ridge,p.xz*.052).rgb;
     float moss=noise(p.xz*.063);
     float cliffs=saturate((1-N.y)*3.3+(p.y-73)*.021+.22*moss);
     base=lerp(turf*float3(.71,1.14,.65)*(.73+.43*moss),rock,cliffs);
     if(kind==18)base*=float3(.48,.92,.44);
   }
   if(kind==3){
     float t=_Time.y;
     float swell=sin(dot(p.xz,float2(.76,.24))-1.28*t)+.65*sin(dot(p.xz,float2(-.39,1.37))+.95*t);
     float ripple=noise(p.xz*float2(.63,2.35)+float2(.12,.38)*t+swell*.19);
     float2 q=p.xz-_ChennaiWake.xy;
     float astern=-dot(q,_ChennaiHeading.xy)*_ChennaiHeading.z;
     float crosswake=abs(dot(q,_ChennaiHeading.yx*float2(-1,1)));
     float wake=exp(-abs(crosswake-1.05-max(0,astern)*.39)*3.7)*smoothstep(-2.,0.,astern)*(1-smoothstep(1.,14.,astern));
     float ring=abs(length(q)-2.25-.27*sin(4*t));
     float foam=saturate(wake+exp(-ring*4.))*_ChennaiWake.z;
     N=normalize(float3(swell*.085+.043*sin(p.x*4+t),1.,(ripple-.5)*.33+foam*.24));
     float3 ray=reflect(-V,N);
     float fresnel=pow(1-saturate(dot(V,N)),4.);
     base*=.64+.23*noise(p.xz*.027)+.26*ripple;
     extra=lerp(reflection(ray,p),texCUBElod(_RoadProbe,float4(ray,2)).rgb,.37*_ChennaiClarity)*(.21+.66*fresnel);
     extra+=foam*(.45+.7*ripple);
     gloss=1.9;shine=128;
   }
   if(kind==4)extra=base*(2.35+_Evening*5);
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
     }
     if(kind==11)extra+=seen*.31;
   }
   if(kind==7)extra=base*(.85+_Brake*3.5);
   if(kind==8||kind==9)extra=base*(.38+step(0,sin(_Time.y*13+kind*3.14159))*6);
   float3 ambient=lerp(float3(.15,.115,.11),float3(.41,.512,.63),N.y*.5+.5);
   float ndl=saturate(dot(N,sun.direction));
   float spec=pow(saturate(dot(reflect(-sun.direction,N),V)),shine);
   if(kind==0&&p.y>.002&&p.y<.08)base*=.59+.39*noise(p.xz*62);
   ambient*=lerp(float3(1,1,1),float3(.19,.26,.44),_Evening);
   // Keep unlit Chennai streets and the shadowed sides of landmarks readable.
   ambient+=float3(.105,.105,.125)*(_ChennaiClarity*_Evening);
   float3 result=base*ambient+sun.color*vis*(base*ndl*.82+spec*gloss)+extra;
   // Enclosed Chennai rooms have overhead lights independent of street time.
   if(_ChennaiClarity>.5 && p.y>1400){
      float2 q=frac(p.xz/float2(4,3))-.5;
      float pool=exp(-dot(q,q)*6.);
      float bounce=.49+.17*N.y+.06*N.x+.12*pool;
      float edge=.66+.34*smoothstep(0.,.52,p.y-1500.);
      result=base*float3(1.08,1.,.89)*bounce*(N.y>.9 ? 1. : edge)+extra;
   }
   float night=_Evening;
   if(night>.01&&p.y<10&&abs(p.x)<324&&p.z<530&&p.z>-320){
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
      fog=lerp(fog,1-exp(-max(0.,dist-8)*.0065),_ChennaiWeather.x);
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
