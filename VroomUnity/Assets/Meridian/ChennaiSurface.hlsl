// GGX with Schlick Fresnel and Smith visibility, matched to the existing sun.
float3 RoadBRDF(float3 colour,float3 n,float3 v,float3 l,float roughness){
    float3 h=SafeNormalize(l+v);
    float nl=saturate(dot(n,l)),nv=max(.04,saturate(dot(n,v)));
    float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
    float a=roughness*roughness,a2=a*a;
    float denom=nh*nh*(a2-1)+1;
    float D=a2/max(1e-5,3.141593*denom*denom);
    float k=(roughness+1)*(roughness+1)*.125;
    float visibility=.25/(lerp(nv,1,k)*lerp(nl,1,k));
    float fresnel=.035+.965*pow(1-vh,5);
    return nl*(colour*(1-fresnel)*.82+min(1.6,D*visibility*fresnel));
}

void ChennaiPavement(int kind,float3 p,inout float3 n,inout float3 colour,float2 coord,out float rough){
    float2 uv=p.xz*.39;
    float2 grit=tex2D(_PavingSurface,uv).xy-.5;
    float3 paving=tex2D(_Paving,uv).rgb;
    float wet=_ChennaiWeather.y;
    float variation=noise(p.xz*.85);
    rough=.88-.19*wet-.12*variation;
    if(kind==35){
        float2 edge=min(coord,1-coord);
        float frame=step(.055,edge.x)*step(.12,edge.y);
        float gap=frame*step(.31,frac(coord.x*13.));
        colour=lerp(float3(.078,.069,.057),.006,gap);
        rough=.54;
    }else if(kind==33){
        float chips=noise(p.xz*17.)+.38*variation;
        float worn=smoothstep(.31,.57,chips);
        colour=lerp(.078,colour,.28+.66*worn);
        colour*=.75+.24*variation;
        rough=.65-.18*wet;
    }else if(kind==34){
        float3 stone=tex2D(_Stone,p.xz*.24).rgb;
        colour*=(.26+stone*1.75)*(.71+.41*variation+.13*noise(p.xz*22.));
        // Small contact pool under vehicles parked off the carriageway.
        for(int j=0;j<3;j++){
            float4 car=_Contact[j];float2 d=p.xz-car.xy;
            float2 q=abs(float2(dot(d,car.zw),dot(d,float2(car.w,-car.z))));
            colour*=.21+.79*smoothstep(.03,.84,length(max(0.,q-float2(1.86,.75))));
        }
    }else{
        float2 cell=frac(p.xz*(kind==31?1.67:.95));
        float joint=min(min(cell.x,1-cell.x),min(cell.y,1-cell.y));
        float seam=1-smoothstep(.004,.013+fwidth(joint),joint);
        colour*=(.53+paving*1.44)*(.81+.23*variation)*(1-.36*seam);
        if(kind==32)colour*=.72+.27*smoothstep(.0,.12,p.y);
    }
    colour*=1-.34*wet;
    n=normalize(n+float3(grit.x,0,grit.y)*.56);
}
