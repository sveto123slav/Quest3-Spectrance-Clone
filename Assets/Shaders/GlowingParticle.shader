Shader "Custom/GlowingParticle"
{
    Properties
    {
        _GlowIntensity ("Glow Intensity", Float) = 3.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend One One
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Particle
            {
                float3 position;
                float3 velocity;
                float4 color;
            };

            StructuredBuffer<Particle> _Particles;
            float _ParticleSize;
            float _GlowIntensity;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                uint instanceID : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                Particle p = _Particles[input.instanceID];
                float3 worldPos = input.positionOS.xyz * _ParticleSize + p.position;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv;
                output.color = p.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float dist = length(input.uv - 0.5) * 2.0;
                float alpha = saturate(1.0 - dist);
                alpha = pow(alpha, 2.0);
                return input.color * _GlowIntensity * alpha;
            }
            ENDHLSL
        }
    }
}
