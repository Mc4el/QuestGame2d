Shader "UI/FlashlightCircle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Darkness", Color) = (0, 0, 0, 1)
        _LightCenter ("Light Center", Vector) = (0.5, 0.5, 0, 0)
        _Aspect ("Aspect Ratio", Float) = 1.777778
        _Radius ("Light Radius", Range(0.05, 1)) = 0.3
        _Softness ("Edge Softness", Range(0.001, 0.5)) = 0.3
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 screenUV : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _LightCenter;
            float _Aspect;
            float _Radius;
            float _Softness;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.screenUV = o.vertex.xy / o.vertex.w * 0.5 + 0.5;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 delta = i.screenUV - _LightCenter.xy;
                delta.x *= _Aspect;
                float distanceFromCenter = length(delta);
                float darkness = smoothstep(_Radius, _Radius + _Softness, distanceFromCenter);
                fixed textureAlpha = tex2D(_MainTex, i.uv).a;
                return fixed4(_Color.rgb, _Color.a * darkness * textureAlpha);
            }
            ENDCG
        }
    }
}
