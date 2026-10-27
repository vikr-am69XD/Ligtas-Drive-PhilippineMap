Shader "Ligtas Drive/Driver Mirror"
{
    Properties { _ReflectionTex("Reflection",2D)="black"{} _MirrorYFlip("Flip",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_ReflectionTex);SAMPLER(sampler_ReflectionTex);
            float4x4 _MirrorVP;float _MirrorYFlip;
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;float4 mirror:TEXCOORD0;};
            Varyings vert(Attributes input){Varyings o;float3 world=TransformObjectToWorld(input.positionOS.xyz);o.positionCS=TransformWorldToHClip(world);o.mirror=mul(_MirrorVP,float4(world,1));return o;}
            half4 frag(Varyings input):SV_Target{float2 uv=input.mirror.xy/input.mirror.w*.5+.5;if(_MirrorYFlip>.5)uv.y=1-uv.y;return half4(SAMPLE_TEXTURE2D(_ReflectionTex,sampler_ReflectionTex,saturate(uv)).rgb,1);}
            ENDHLSL
        }
    }
}
