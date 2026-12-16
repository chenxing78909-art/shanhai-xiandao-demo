// SPDX-License-Identifier: Apache-2.0
Shader "Voyage/Sea"
{
    Properties { _Dusk("Dusk", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 world : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float _Dusk;
            CBUFFER_END
            Varyings vert(float4 p : POSITION)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(p.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.world = w.xz;
                return o;
            }
            float hash(float2 p)
            {
                float3 p3 = frac(p.xyx * float3(.1031,.1030,.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p), u=frac(p);
                u=u*u*(3.-2.*u);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),
                            lerp(hash(i+float2(0,1)),hash(i+1.),u.x),u.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.world;
                float d = length(p * float2(.66,1.0));
                float2 uv = p*float2(.38,1.5) + float2(t*.35,0);
                float n = noise(uv + noise(uv*.45-t*.22))*.64 + noise(uv*2.8+t*.6)*.36;
                float depth = smoothstep(4.,23.,d+noise(p*.22)*7.);
                float3 c = lerp(float3(.035,.57,.50),float3(.006,.17,.265),depth);
                c *= .68+.55*noise(p*.22 + t*.08)+.26*n;
                float sunset = exp(-abs(p.x + 8.+n*4.)*.24)*smoothstep(-4.,18.,p.y);
                c = lerp(c,float3(.016,.047,.14)+c*.26,_Dusk);
                float3 sun = lerp(float3(1.,.92,.61),float3(1.,.39,.12),_Dusk);
                c += sun*sunset*(.1 + .3*n + smoothstep(.55,.74,n)*1.5);
                float wake = abs(frac((d + n*.48 - t*.58)*.8)-.5);
                float foam = (1.-smoothstep(.015,.065,wake))*smoothstep(.37,.61,n)
                           * (1.-smoothstep(1.,4.,abs(d-7.)));
                c += float3(.52,.88,.83)*(foam*.6+smoothstep(.74,.85,n)*.76)*(1.-.55*_Dusk);
                return half4(c,1.);
            }
            ENDHLSL
        }
    }
}
