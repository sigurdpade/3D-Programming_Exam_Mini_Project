Shader "DissolverShader/DissolveShader" {
	Properties {
		_Color ("Color", Color) = (1,1,1,1)
		_MainTex ("Albedo (RGB)", 2D) = "white" {}
		_NormalMap ("Normal Map", 2D) = "bump" {}
		_NormalStrenght ("Normal Strength", Range(0, 1.5)) = 0.5
		_DissolveMap ("Dissolve Map", 2D) = "white" {}
		_DissolveAmount ("DissolveAmount", Range(0,1)) = 0
		_DissolveColor ("DissolveColor", Color) = (1,1,1,1)
		_DissolveEmission ("DissolveEmission", Range(0,1)) = 1
		_DissolveWidth ("DissolveWidth", Range(0,0.1)) = 0.05
		_Glossiness ("Smoothness", Range(0,1)) = 0.5
		_Metallic ("Metallic", Range(0,1)) = 0.0
	}
	SubShader {
		Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
		Pass {
			Tags { "LightMode"="UniversalForwardOnly" }

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			TEXTURE2D(_DissolveMap);
			SAMPLER(sampler_DissolveMap);

			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float4 _DissolveMap_ST;
				half4 _Color;
				half4 _DissolveColor;
				half _DissolveAmount;
				half _DissolveEmission;
				half _DissolveWidth;
			CBUFFER_END

			struct Attributes {
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float2 uv : TEXCOORD0;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				half3 normalWS : TEXCOORD0;
				float2 uv : TEXCOORD1;
			};

			Varyings Vert(Attributes input) {
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.uv = input.uv;
				return output;
			}

			half4 Frag(Varyings input) : SV_Target {
				half mask = SAMPLE_TEXTURE2D(_DissolveMap, sampler_DissolveMap,
					TRANSFORM_TEX(input.uv, _DissolveMap)).r;
				clip(mask - _DissolveAmount);
				half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
					TRANSFORM_TEX(input.uv, _MainTex)).rgb * _Color.rgb;
				Light light = GetMainLight();
				half diffuse = saturate(dot(normalize(input.normalWS), light.direction));
				half edge = 1.0h - step(_DissolveAmount + _DissolveWidth, mask);
				half3 litColor = albedo * (0.32h + diffuse * light.color);
				return half4(lerp(litColor, _DissolveColor.rgb * (1.0h + _DissolveEmission), edge), 1.0h);
			}
			ENDHLSL
		}
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0

		sampler2D _MainTex;
		sampler2D _NormalMap;
		sampler2D _DissolveMap;

		struct Input {
			float2 uv_MainTex;
			float2 uv_NormalMap;
			float2 uv_DissolveMap;
		};

		half _DissolveAmount;
		half _NormalStrenght;
		half _Glossiness;
		half _Metallic;
		half _DissolveEmission;
		half _DissolveWidth;
		fixed4 _Color;
		fixed4 _DissolveColor;

		void surf (Input IN, inout SurfaceOutputStandard o) {

			fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;			
			fixed4 mask = tex2D (_DissolveMap, IN.uv_DissolveMap);

			if(mask.r < _DissolveAmount)
				discard;

			o.Albedo = c.rgb;

			if(mask.r < _DissolveAmount + _DissolveWidth) {
				o.Albedo = _DissolveColor;
				o.Emission = _DissolveColor * _DissolveEmission;
			}
			
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
			o.Alpha = c.a;
			o.Normal = UnpackScaleNormal(tex2D(_NormalMap, IN.uv_NormalMap), _NormalStrenght);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
