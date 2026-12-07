Shader "TLN/VFX/SnowParticle"
{
    // Soft, hand-painted style snow in the spirit of The Long Dark:
    // round feathered flakes that stretch into streaks when the wind is strong
    // and pick up the colour of the world light (dark & blue at night).
    Properties
    {
        _Color("Tint", Color) = (1, 1, 1, 1)
        _Softness("Softness", Range(0, 1)) = 0.6
        _SparkleIntensity("Sparkle (unused)", Range(0, 1)) = 0
        _DepthFade("Depth Fade", Range(0, 1)) = 0.4
        _FadeDistance("Fade Distance", Range(8, 120)) = 18
        _LightTint("Light Tint", Color) = (1, 1, 1, 1)
        _StreakLength("Streak Length", Range(0, 8)) = 3
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent"
        }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Forward"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Particle
            {
                float3 position;
                float seed;
                float3 velocity;
                float size;
            };

            StructuredBuffer<Particle> _SnowParticles;

            float4 _Color;
            float4 _LightTint;
            float _Softness, _DepthFade, _FadeDistance, _StreakLength;

            float Hash(float s)
            {
                return frac(sin(s) * 43758.5453);
            }

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                uint instanceID : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                Particle particle = _SnowParticles[input.instanceID];

                float3 toCamera = _WorldSpaceCameraPos.xyz - particle.position;
                float dist = max(length(toCamera), 0.0001);

                float3 right = normalize(UNITY_MATRIX_V[0].xyz);
                float3 up = normalize(UNITY_MATRIX_V[1].xyz);

                // Motion in the view plane -> stretch the quad along it (wind streaks).
                float3 velView = mul((float3x3)UNITY_MATRIX_V, particle.velocity);
                float planeSpeed = length(velView.xy);
                float2 axis = planeSpeed > 0.0001 ? velView.xy / planeSpeed : float2(0, -1);
                float2 perp = float2(-axis.y, axis.x);
                float stretch = 1.0 + saturate((planeSpeed - 1.0) / 4.0) * _StreakLength;

                float2 q = input.vertex.xy;
                float2 offset = perp * q.x + axis * q.y * stretch;

                float halfSize = particle.size * 0.5;
                float3 worldPos = particle.position + (right * offset.x + up * offset.y) * halfSize;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;

                // Never pop at the edge of the volume, never blot out the lens up close.
                float farFade = 1.0 - smoothstep(0.55, 1.0, dist / max(_FadeDistance, 1.0));
                float nearFade = smoothstep(0.35, 1.6, dist);
                float variation = 0.55 + Hash(particle.seed) * 0.45;
                output.alpha = farFade * nearFade * variation;
                return output;
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float d = saturate(length(p));
                float falloff = lerp(3.2, 1.1, _Softness);
                float shape = pow(1.0 - d, falloff);
                shape = shape * shape * (3.0 - 2.0 * shape);

                float alpha = saturate(shape * input.alpha * _Color.a * 0.85);
                float3 color = _Color.rgb * _LightTint.rgb;
                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
}
