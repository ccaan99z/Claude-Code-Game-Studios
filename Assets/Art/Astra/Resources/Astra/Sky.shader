Shader "Astra/Sky" {
 Properties {
 _MainTex ("Atlas", 2D) = "white" {}
 _Dusk ("Evening", Float) = 0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
 Pass {
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 // Core.hlsl must come before Lighting.hlsl in URP 17 (the package shipped without it and failed to compile).
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 sampler2D _MainTex;
 CBUFFER_START(UnityPerMaterial)
 float _Dusk;
 CBUFFER_END
 struct A { float4 pos:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; half4 col:COLOR; };
 struct V { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float f:TEXCOORD2; float3 dir:TEXCOORD3; float2 uv:TEXCOORD4; half4 col:COLOR; };
 V vert(A a){
 V o;
 o.p=TransformObjectToWorld(a.pos.xyz);
 o.clip=TransformObjectToHClip(a.pos.xyz);
 o.n=TransformObjectToWorldNormal(a.n);
 o.f=ComputeFogFactor(o.clip.z);
 o.dir=a.pos.xyz;
 o.uv=a.uv;
 o.col=a.col;
 return o;
 }
 half4 frag(V i):SV_Target {
 
 float3 d=normalize(i.dir);
 Light sun=GetMainLight();
 float u=saturate(dot(d,sun.direction));
 float3 horizon=lerp(float3(.58,.77,.87),float3(1,.37,.15),_Dusk);
 float3 c=lerp(horizon,lerp(float3(.04,.21,.45),float3(.024,.042,.13),_Dusk),pow(saturate(d.y),.46));
 return half4(c+sun.color*(pow(u,64)*.5+pow(u,4096)*4),1);
 }
 ENDHLSL
 }
 }
}