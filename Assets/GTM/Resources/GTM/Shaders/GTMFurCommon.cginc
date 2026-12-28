#ifndef GTM_FUR_COMMON
#define GTM_FUR_COMMON

#include "UnityCG.cginc"

sampler2D _MainTex;
float4 _MainTex_ST;
fixed4 _Color;
float _FurDensity;
float _FurLength;
float _FurShade;
fixed4 _RimColor;
float _RimPower;
fixed4 _OutlineColor;
float _OutlineWidth;
float _ShadeFloor;
float4 _LightDir;

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
};

struct v2f
{
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 nrm : TEXCOORD1;
    float3 viewDir : TEXCOORD2;
};

// cheap per-cell random number, one per fur strand
float strandNoise(float2 cell)
{
    return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
}

// soft fake light so the hands never go black in dark rooms
fixed3 shadeColor(fixed3 albedo, float3 n, float3 v)
{
    float ndl = dot(n, normalize(_LightDir.xyz)) * 0.5 + 0.5;
    float shade = lerp(_ShadeFloor, 1.0, ndl * ndl);
    float rim = pow(1.0 - saturate(dot(n, v)), _RimPower);
    return albedo * shade + _RimColor.rgb * rim * _RimColor.a;
}

v2f vertFur(appdata v, float shellT)
{
    v2f o;
    float3 p = v.vertex.xyz + v.normal * _FurLength * shellT;
    o.pos = UnityObjectToClipPos(float4(p, 1.0));
    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    o.nrm = UnityObjectToWorldNormal(v.normal);
    o.viewDir = normalize(WorldSpaceViewDir(float4(p, 1.0)));
    return o;
}

fixed4 fragFur(v2f i, float shellT)
{
    float2 grid = i.uv * _FurDensity;
    float n = strandNoise(floor(grid));
    float2 local = frac(grid) - 0.5;
    float radial = length(local) * 2.0;

    if (shellT > 0.0)
    {
        // strands get thinner and fewer toward the tip
        clip(n - shellT - radial * 0.45 * shellT);
    }

    fixed4 tex = tex2D(_MainTex, i.uv) * _Color;
    float variation = 1.0 + (n - 0.5) * _FurShade;
    float root = lerp(0.72, 1.0, shellT);
    fixed3 albedo = tex.rgb * variation * root;
    fixed3 col = shadeColor(albedo, normalize(i.nrm), normalize(i.viewDir));
    return fixed4(col, 1.0);
}

#endif
