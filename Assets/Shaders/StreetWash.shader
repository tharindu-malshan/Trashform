Shader "Trashform/StreetWash" {
 Properties { _MainTex ("Surface",2D)="white"{} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 Varyings vert(float3 pos:POSITION){
     Varyings o;
     o.pos=TransformObjectToHClip(pos);
     float3 offset=TransformObjectToWorld(pos)-TransformObjectToWorld(float3(0,0,0));
     o.uv=offset.xz/float2(3.6,2.4)+.5;
     return o;
 }
 half4 frag(Varyings i):SV_Target{return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);}
 ENDHLSL
 }
 }
}
