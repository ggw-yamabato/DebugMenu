Shader "Game Debug/Vale"
{
    Properties
    {
        _Dye ("Dye", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            // Vertex colors are an sRGB palette. Alpha identifies sky, water and luminous details.
            float4 _Dye, _Sun, _LightTint, _Climate;
            struct Pixel
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 color : COLOR;
            };

            Pixel Vert(float4 vertex : POSITION, float3 normal : NORMAL, float4 color : COLOR)
            {
                Pixel o;
                o.clip = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                float direct = saturate(dot(UnityObjectToWorldNormal(normal), _Sun.xyz));
                float3 ambient = lerp(float3(.26,.34,.55), float3(.63,.72,.81), _Climate.x);
                float3 light = ambient + direct * _Sun.w * float3(.58,.49,.36);
                float3 lit = color.rgb * light * _LightTint.rgb * _Dye.rgb;
                o.color = float4(color.a > .8 ? lit : color.rgb, color.a);
                return o;
            }

            float4 Frag(Pixel i) : SV_Target
            {
                float day = _Climate.x;
                float3 mist = lerp(float3(.23,.25,.48),float3(1,.89,.7),day);
                float3 sky = lerp(float3(.05,.08,.23),float3(.26,.71,.9),day);
                float3 ray = i.world - _WorldSpaceCameraPos;
                float3 col = i.color.rgb;
                if (i.color.a < .1)
                {
                    float3 dir = normalize(ray);
                    col = lerp(mist, sky, smoothstep(-.09,.15,dir.y));
                    float dist = length(dir - normalize(float3(-.22,.055,1)));
                    col = lerp(col, float3(1,.97,.74), (1-smoothstep(.027,.031,dist)) * day);
                    col += float3(.24,.15,.03) * day * exp(-10*dist);
                }
                else
                {
                    if (i.color.a < .4)
                    {
                        float2 p = i.world.xz;
                        float wave = sin(9*p.y + _Climate.w + sin(3*p.x)) + sin(13*p.y + p.x);
                        col = (col + .3 * smoothstep(1.55,1.97,wave)) * (.3+.7*day);
                    }
                    float haze = saturate((length(ray)-11)*_Climate.y);
                    col = lerp(col, mist, haze * .90);
                }
                col = lerp(col, float3(.46,.57,.68), _Climate.z * .35);
                #ifndef UNITY_COLORSPACE_GAMMA
                    col = GammaToLinearSpace(saturate(col));
                #endif
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
