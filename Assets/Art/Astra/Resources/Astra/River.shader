Shader "Astra/River" {
 Properties {
 _MainTex ("Atlas", 2D) = "white" {}
 _Dusk ("Evening", Float) = 0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Pass {
 Cull Back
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
 
 float2 p=i.p.xz;
 float t=_Time.y;
 float a=sin(p.x*.12+p.y*.33+t*2+sin(p.x*.23-t));
 float b=sin(p.y*.62-p.x*.14+t*3+sin(p.y*.17));
 float3 n=normalize(float3(.14*a,1,.19*b));
 float3 v=GetWorldSpaceNormalizeViewDir(i.p);
 Light sun=GetMainLight();
 float3 c=lerp(float3(.016,.12,.15),float3(.31,.57,.63),pow(1-saturate(dot(v,n)),3));
 c+=.015*(a+b)+sun.color*pow(saturate(dot(reflect(-sun.direction,n),v)),90)*2;
 return half4(lerp(MixFog(c,i.f),c,unity_OrthoParams.w),1);
 }
 ENDHLSL
 }
 }
}