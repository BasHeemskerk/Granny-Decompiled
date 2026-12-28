// Furry toon look for the player characters: textured base with fur speckle,
// soft rim light, a pale outline and a few alpha-clipped fur shells.
Shader "GTM/Fur Character"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FurDensity ("Fur density", Float) = 220
        _FurLength ("Fur length", Range(0, 0.03)) = 0.012
        _FurShade ("Fur contrast", Range(0, 1)) = 0.35
        _RimColor ("Rim colour", Color) = (1, 0.93, 0.8, 0.8)
        _RimPower ("Rim power", Range(0.5, 8)) = 2.5
        _OutlineColor ("Outline colour", Color) = (1, 0.95, 0.85, 1)
        _OutlineWidth ("Outline width", Range(0, 0.02)) = 0.004
        _ShadeFloor ("Shade floor", Range(0, 1)) = 0.55
        _LightDir ("Soft light direction", Vector) = (0.35, 0.8, 0.45, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        // pale outline, drawn as a slightly fattened back-face hull
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #include "GTMFurCommon.cginc"

            v2f vertOutline(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz + normalize(v.normal) * _OutlineWidth;
                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.uv = v.uv;
                o.nrm = v.normal;
                o.viewDir = float3(0, 0, 1);
                return o;
            }

            fixed4 fragOutline(v2f i) : SV_Target
            {
                return fixed4(_OutlineColor.rgb, 1.0);
            }
            ENDCG
        }

        // base skin
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vertBase
            #pragma fragment fragBase
            #include "GTMFurCommon.cginc"

            v2f vertBase(appdata v) { return vertFur(v, 0.0); }
            fixed4 fragBase(v2f i) : SV_Target { return fragFur(i, 0.0); }
            ENDCG
        }

        // fur shells
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vertShell
            #pragma fragment fragShell
            #include "GTMFurCommon.cginc"
            v2f vertShell(appdata v) { return vertFur(v, 0.25); }
            fixed4 fragShell(v2f i) : SV_Target { return fragFur(i, 0.25); }
            ENDCG
        }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vertShell
            #pragma fragment fragShell
            #include "GTMFurCommon.cginc"
            v2f vertShell(appdata v) { return vertFur(v, 0.5); }
            fixed4 fragShell(v2f i) : SV_Target { return fragFur(i, 0.5); }
            ENDCG
        }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma vertex vertShell
            #pragma fragment fragShell
            #include "GTMFurCommon.cginc"
            v2f vertShell(appdata v) { return vertFur(v, 0.75); }
            fixed4 fragShell(v2f i) : SV_Target { return fragFur(i, 0.75); }
            ENDCG
        }
    }

    Fallback "Mobile/Diffuse"
}
