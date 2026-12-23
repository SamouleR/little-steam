// Silhouette d'Anis quand elle passe derrière un mur.
Shader "PetiteVapeur/Ghost"
{
    Properties { _BaseColor ("Couleur", Color) = (1,0.45,0.4,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+100" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag() : SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
