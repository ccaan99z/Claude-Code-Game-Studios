Shader "Astra/Land" {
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
 
 float2 uv=.012+.476*abs(frac(i.p.xz/430)*2-1);
 float h=i.p.y;
 float3 grass=tex2D(_MainTex,uv+float2(0,.5)).rgb;
 float3 woods=tex2D(_MainTex,uv+.5).rgb;
 float3 rock=tex2D(_MainTex,uv).rgb;
 float3 snow=tex2D(_MainTex,uv+float2(.5,0)).rgb;
 float3 c=lerp(grass,woods,smoothstep(55,160,h));
 c=lerp(c,rock,saturate(smoothstep(235,390,h)+(1-normalize(i.n).y)*2));
 c=lerp(c,snow,smoothstep(520,660,h));
 c=lerp(rock,c,smoothstep(0,18,h));
 Light sun=GetMainLight();
 c*=.34+.76*sun.color*saturate(dot(normalize(i.n),sun.direction));
 return half4(lerp(MixFog(c,i.f),c,unity_OrthoParams.w),1);
 }
 ENDHLSL
 }
 }
}