// Shared by the sea mesh, flat distant sea, rivers, canals and temple tanks.
// All phases are in city coordinates and remain continuous at tile boundaries.
TEXTURE2D(_ChennaiDepth);
TEXTURE2D(_ChennaiSlopes);
TEXTURE2D(_ChennaiRiverView);
float4x4 _ChennaiRiverMatrix;
float _ChennaiRiverActive;
float4 _ChennaiSky;

float WaterSounding(float2 xz,float fallback){
    float2 uv=(xz-_ChennaiDepthRect.xy)*_ChennaiDepthRect.z;
    float2 edge=abs(uv-.5);
    float valid=1.-smoothstep(.37,.49,max(edge.x,edge.y));
    float metres=SAMPLE_TEXTURE2D_LOD(_ChennaiDepth,sampler_LinearClamp,uv,0).r*25.5;
    return lerp(fallback,metres,valid);
}

float WaterShore(float z){
    float u=saturate((z-_ShoreRange.x)*_ShoreRange.y);
    return SAMPLE_TEXTURE2D_LOD(_ShoreProfile,sampler_LinearClamp,float2(u,.5),0).r;
}

// Deep-water dispersion, omega ~= sqrt(g*k). The dominant wave travels west
// towards the beaches, with two weaker, oblique trains crossing its crests.
float3 SeaPhase(float2 xz,float time){
    return xz.x*float3(.59,.88,1.46)+xz.y*float3(.052,-.326,.74)
        +time*float3(2.41,3.04,4.01);
}

float SeaElevation(float3 p){
    float depth=WaterSounding(p.xz,0);
    float d=p.x-WaterShore(p.z);
    float blend=smoothstep(1.8,8.,d)*smoothstep(.34,1.56,depth);
    blend*=1.-smoothstep(54.,83.,distance(p.xz,_WorldSpaceCameraPos.xz));
    float3 phases=SeaPhase(p.xz,_Time.y);
    float rise=.198+dot(sin(phases),float3(.119,.046,.025));
    // Sink the edges into the existing sea plane. Dry areas remain below
    // ground even when the grid reaches across the edge of a harbour.
    return lerp(-.14,rise*(1.+.31*_ChennaiWeather.x),blend);
}

float SwashLine(float2 xz,float time){
    return 1.52+1.01*sin(1.41*time+.069*xz.y+noise(xz*.076)*2.2)
           +.29*sin(1.89*time-.31*xz.y)+.43*(noise(xz*1.61+time*.26)-.5);
}

float4 WaterField(float2 uv,float level){
    return SAMPLE_TEXTURE2D_LOD(_ChennaiSlopes,sampler_TrilinearRepeat,uv,max(0.,level))-.5;
}

float2 RainRipples(float2 xz,float time){
    float2 uv=xz*1.67;
    float2 cell=floor(uv);
    float seed=hash(cell);
    float age=frac(time*(1.36+.91*seed)+seed);
    float2 radius=frac(uv)-.5+.24*(float2(seed,hash(cell+34.7))-.5);
    float delta=length(radius)-.38*age;
    float envelope=saturate(1.-abs(delta)*8.)*saturate(1.-age);
    return radius*(envelope*sin(72.*delta)*.61);
}

void ChennaiWater(float3 p,float3 view,Light sun,float dist,float ocean,
                  inout float3 n,inout float3 colour,out float3 radiance){
    float2 xz=p.xz;
    float t=_Time.y;
    float rain=_ChennaiWeather.x;
    float cloud=_ChennaiWeather.z;
    float depth=WaterSounding(xz,lerp(3.6,10.,ocean));
    float bank=1.-smoothstep(.08,1.48,depth);
    float2 footprint=fwidth(xz);
    float lod=log2(max(.001,max(footprint.x,footprint.y))*128.);
    float2 axis=float2(dot(xz,float2(.91,.414)),dot(xz,float2(-.414,.91)));
    // Advect at different speeds and scales. Explicit mip levels prevent
    // sparkling on the horizon without losing small wind streaks up close.
    float4 wind=WaterField((axis+float2(.78,-.16)*t)/15.7,lod-3.97);
    float4 fine=WaterField((xz*float2(1.,-.82)+float2(.36,.18)*t)/4.34+wind.xy*.029,lod-2.11);
    float2 slopes=float2(.91*wind.x-.414*wind.y,.414*wind.x+.91*wind.y);
    slopes=(slopes*.155+fine.xy*float2(.134,-.104))*(.49+.51*ocean+.55*rain);
    float3 phase=SeaPhase(xz,t);
    float3 amps=cos(phase)*float3(.119,.046,.025);
    float2 swell=float2(dot(amps,float3(.59,.88,1.46)),dot(amps,float3(.052,-.326,.74)));
    slopes+=swell*ocean*(1.-.68*bank)*(1.+.31*rain)*(1.-smoothstep(140.,490.,dist));
    if(rain>.003 && dist<37. && _ChennaiDepthRect.w>.5){
        slopes+=RainRipples(xz,t)*rain*(1.-smoothstep(13.,37.,dist));
    }

    float foam=0.;
    float froth=saturate(.5+.77*wind.a+.56*fine.b);
    if(ocean>.5){
        float shore=WaterShore(p.z);
        float offshore=p.x-shore;
        float wash=1.-smoothstep(2.,22.,abs(offshore));
        // Broken lines of surf follow the coastline rather than tile axes.
        float crest=offshore*.102+.383*t+.113*sin(p.z*.32+t*.71)+.24*wind.z;
        float lip=abs(frac(crest)-.5);
        foam=wash*(1.-smoothstep(.018,.137,lip))*smoothstep(.22,.73,froth);
        float swash=offshore+SwashLine(xz,t);
        float lace=smoothstep(.13,.85,froth+fine.w*.41);
        float edge=(1.-smoothstep(.028,.29,abs(swash)))*(.53+.46*lace);
        foam+=wash*(edge+.51*lace*(1.-smoothstep(.22,1.22,abs(swash))));
        foam+=smoothstep(.95,1.32,sin(phase.x)+.31*sin(phase.y))*smoothstep(.61,.84,froth)*.38;
        foam*=1.-smoothstep(86.,260.,dist);
    }else{
        foam=bank*(1.-smoothstep(.09,.41,depth))*smoothstep(.66,.94,froth)*.35;
    }
    // Bow wave and diverging wake, aligned with the current direction of travel.
    if(_ChennaiWake.z>.001){
        float2 q=xz-_ChennaiWake.xy;
        float2 heading=_ChennaiHeading.xy*_ChennaiHeading.z;
        float2 side=float2(-heading.y,heading.x);
        float behind=-dot(q,heading);
        float across=dot(q,side);
        float trail=clamp(_ChennaiHeading.w*1.4,3.,19.);
        float flank=abs(across)-1.02-max(0.,behind)*.365;
        float ridge=exp(-abs(flank)*3.18)*smoothstep(-2.4,-.56,behind)*(1.-smoothstep(1.,trail,behind));
        float bow=exp(-abs(length(q)-2.09-.14*sin(t*4.6))*3.9);
        float wake=saturate(ridge+bow)*_ChennaiWake.z;
        slopes+=.34*wake*side*sign(across)*sin(flank*7.4);
        foam+=wake*(.49+froth);
    }
    n=normalize(float3(-slopes.x,1.,-slopes.y));
    float incidence=saturate(dot(view,n));
    float fresnel=.0204+.9796*pow(1.-incidence,5.);
    float3 ray=reflect(-view,n);
    ray.y=abs(ray.y);
    float2 skyUV=sphere(ray);
    skyUV.y=max(.506,skyUV.y);
    float3 sky=tex2Dlod(_Daylight,float4(skyUV,0,1.15+cloud+rain)).rgb;
    float facing=saturate(dot(ray,sun.direction));
    // Carry the same horizon, dusk glow and moonlit transition as CoastalSky.
    sky=lerp(float3(.77,.79,.82),sky*1.06,smoothstep(-.04,.11,ray.y));
    float3 moon=sky*float3(.022,.045,.108)+float3(.023,.036,.055)*saturate(1.-ray.y*5.);
    float3 dusk=sky*float3(.058,.084,.178)+float3(.52,.177,.053)*exp(-ray.y*11.)*(.24+facing);
    sky=lerp(sky,dusk,_Evening)*lerp(float3(1.,1.,1.),float3(1.19,.76,.56),_ChennaiSky.y);
    sky=lerp(sky,moon,_ChennaiSky.x);
    sky=lerp(sky,float3(.33,.411,.471)*(1.-.81*_Evening),.78*cloud);
    // Retain the reflected skyline at shallow angles. A bounded parallax
    // correction keeps local banks and bridge piers close to their bases.
    float3 delta=p-_ChennaiProbe.xyz;
    float local=1.-smoothstep(23.,143.,length(delta));
    float3 observed=texCUBElod(_RoadProbe,float4(ray+delta*(.012*local),.91+1.9*rain)).rgb;
    float probeWeight=local*(.89-.51*ocean)*(1.-.54*smoothstep(.12,.64,ray.y));
    float3 environment=lerp(sky,observed,probeWeight*smoothstep(.002,.055,dot(observed,float3(1.,1.,1.))));
    [branch] if(ocean<.5 && _ChennaiRiverActive>.5){
        float4 projected=mul(_ChennaiRiverMatrix,float4(p,1.));
        float2 uv=projected.xy*(.5/max(.001,projected.w))+.5;
        // Break up vertical silhouettes more than the lateral position of
        // a pier. The projection already accounts for the viewer's height.
        float2 bends=float2(dot(n.xz,float2(view.z,-view.x)),dot(n.xz,view.xz));
        uv+=bends*float2(.083,.31)+fine.zw*float2(.002,.006);
        float2 safe=min(uv,1.-uv);
        float weight=step(.01,projected.w)*smoothstep(.005,.05,min(safe.x,safe.y));
        float3 bankView=SAMPLE_TEXTURE2D_LOD(_ChennaiRiverView,sampler_LinearClamp,uv,0).rgb;
        environment=lerp(environment,bankView,weight*.97);
    }

    // Turbid green estuaries and tanks absorb red differently from the bay.
    // At low depth the bed tint shows through and bends with the ripples.
    float3 water=lerp(float3(.019,.071,.069),float3(.008,.081,.134),ocean);
    float3 bottom=lerp(float3(.154,.146,.081),float3(.288,.265,.159),ocean);
    float3 absorb=lerp(float3(1.35,.68,.85),float3(.92,.38,.28),ocean);
    float3 transmit=exp(-absorb*depth/max(.61,incidence));
    float caustic=1.-smoothstep(.012,.077,abs(wind.z+fine.z*.5));
    float bed=saturate(.54+wind.w*.36+fine.w*.24+.31*caustic*(1.-cloud));
    colour=lerp(water,bottom*bed,transmit);
    colour+=ocean*float3(.013,.092,.064)*(1.-smoothstep(1.,7.,depth));
    colour*=.95+.18*wind.z;
    float backlight=pow(saturate(dot(-view,sun.direction)),4.);
    colour+=ocean*backlight*float3(.009,.076,.055)*saturate(.5+.5*sin(phase.x));
    float reflectance=saturate(.055+fresnel*.84+.054*rain);
    radiance=environment*reflectance;
    colour*=1.-reflectance;
    float sunPath=pow(facing,lerp(96.,42.,rain))*.19+pow(facing,lerp(1300.,245.,rain))*2.16;
    radiance+=sun.color*sunPath*sun.shadowAttenuation;
    float white=saturate(foam)*(.64+.36*froth);
    colour=lerp(colour,float3(.71,.82,.806),white);
    radiance*=1.-white*.76;
}
