Shader "Unlit/Hold Plane"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _LeftOffset ("Left Offset", Float) = 0
        _RightOffset ("Right Offset", Float) = 0
        _LeftPeriod ("Left Period", Float) = 1
        _RightPeriod ("Right Period", Float) = 1
        _LeftAmplitude ("Left Amplitude", Float) = 1
        _RightAmplitude ("Right Amplitude", Float) = 1
        _SamplePointCount ("Sample Point Count", Integer) = 100
        _LeftBorderPixels ("Left Border Pixels", Float) = 40
        _RightBorderPixels ("Right Border Pixels", Float) = 40
        _PixelsPerUnit ("Pixels Per Unit", Float) = 256
        _ClipY ("Clip Y", Float) = -100000
        _ChunkOffsetY ("Chunk Offset Y", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent" "RenderType" = "Transparent"
        }
        LOD 100

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float uvY : TEXCOORD0;
                float2 localPos : TEXCOORD1;
                float2 edgeX : TEXCOORD2;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _LeftOffset;
            float _RightOffset;
            float _LeftPeriod;
            float _RightPeriod;
            float _LeftAmplitude;
            float _RightAmplitude;
            float4 _LeftSamplePointArray[50];
            float4 _RightSamplePointArray[50];
            int _SamplePointCount;
            float _LeftBorderPixels;
            float _RightBorderPixels;
            float _PixelsPerUnit;
            float _ClipY;
            float _ChunkOffsetY;

            float2 GetLeftPoint(int index)
            {
                float4 raw = _LeftSamplePointArray[index >> 1];
                return (index & 1) == 0 ? raw.xy : raw.zw;
            }

            float2 GetRightPoint(int index)
            {
                float4 raw = _RightSamplePointArray[index >> 1];
                return (index & 1) == 0 ? raw.xy : raw.zw;
            }

            float BinarySearchInterpolateLeft(float x)
            {
                if (x <= GetLeftPoint(0).x) return GetLeftPoint(0).y;
                if (x >= GetLeftPoint(_SamplePointCount - 1).x) return GetLeftPoint(_SamplePointCount - 1).y;

                int low = 0;
                int high = _SamplePointCount - 1;
                [unroll(8)]
                while (low <= high)
                {
                    int mid = (low + high) / 2;
                    float midX = GetLeftPoint(mid).x;

                    if (midX < x)
                        low = mid + 1;
                    else
                        high = mid - 1;
                }

                float2 pLeft = GetLeftPoint(high);
                float2 pRight = GetLeftPoint(low);
                float t = (x - pLeft.x) / (pRight.x - pLeft.x);
                return lerp(pLeft.y, pRight.y, t);
            }

            float BinarySearchInterpolateRight(float x)
            {
                if (x <= GetRightPoint(0).x) return GetRightPoint(0).y;
                if (x >= GetRightPoint(_SamplePointCount - 1).x) return GetRightPoint(_SamplePointCount - 1).y;

                int low = 0;
                int high = _SamplePointCount - 1;
                [unroll(8)]
                while (low <= high)
                {
                    int mid = (low + high) / 2;
                    float midX = GetRightPoint(mid).x;

                    if (midX < x)
                        low = mid + 1;
                    else
                        high = mid - 1;
                }

                float2 pLeft = GetRightPoint(high);
                float2 pRight = GetRightPoint(low);
                float t = (x - pLeft.x) / (pRight.x - pLeft.x);
                return lerp(pLeft.y, pRight.y, t);
            }

            inline float2 GetLeftCurvedPoint(float x)
            {
                return float2(x, BinarySearchInterpolateLeft(x)) * float2(_LeftAmplitude, _LeftPeriod) + float2(0, _LeftOffset);
            }

            inline float2 GetRightCurvedPoint(float x)
            {
                return float2(x, BinarySearchInterpolateRight(x)) * float2(_RightAmplitude, _RightPeriod) + float2(0, _RightOffset);
            }

            v2f vert(appdata v)
            {
                v2f o;
                float2 leftPoint = GetLeftCurvedPoint(v.vertex.y);
                float2 rightPoint = GetRightCurvedPoint(v.vertex.y);

                bool swapped = leftPoint.y > rightPoint.y;
                float minX = swapped ? rightPoint.y : leftPoint.y;
                float maxX = swapped ? leftPoint.y : rightPoint.y;
                float2 chosen = v.vertex.x > 0
                    ? (swapped ? leftPoint : rightPoint)
                    : (swapped ? rightPoint : leftPoint);

                v.vertex.yx = chosen;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.localPos = v.vertex.xy;
                o.edgeX = float2(minX, maxX);
                o.uvY = TRANSFORM_TEX(v.uv, _MainTex).y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float holdLocalY = i.localPos.y + _ChunkOffsetY;
                clip(holdLocalY - _ClipY);

                float leftX = i.edgeX.x;
                float rightX = i.edgeX.y;
                float width = max(rightX - leftX, 1e-5);
                float distFromLeft = clamp(i.localPos.x - leftX, 0.0, width);
                float distFromRight = width - distFromLeft;

                float ppu = max(_PixelsPerUnit, 1e-5);
                float leftBorderW = max(_LeftBorderPixels, 0.0) / ppu;
                float rightBorderW = max(_RightBorderPixels, 0.0) / ppu;
                float totalBorderW = leftBorderW + rightBorderW;
                if (width < totalBorderW && totalBorderW > 1e-5)
                {
                    float scale = width / totalBorderW;
                    leftBorderW *= scale;
                    rightBorderW *= scale;
                }

                float leftBorderUV = max(_LeftBorderPixels, 0.0) * _MainTex_TexelSize.x;
                float rightBorderUV = max(_RightBorderPixels, 0.0) * _MainTex_TexelSize.x;
                float midBorderUV = max(1.0 - leftBorderUV - rightBorderUV, 0.0);

                float u;
                if (distFromLeft < leftBorderW && leftBorderW > 1e-5)
                {
                    u = (distFromLeft / leftBorderW) * leftBorderUV;
                }
                else if (distFromRight < rightBorderW && rightBorderW > 1e-5)
                {
                    u = 1.0 - (distFromRight / rightBorderW) * rightBorderUV;
                }
                else
                {
                    float midWidth = max(width - leftBorderW - rightBorderW, 1e-5);
                    float midT = (distFromLeft - leftBorderW) / midWidth;
                    u = leftBorderUV + midT * midBorderUV;
                }

                return tex2D(_MainTex, float2(u, i.uvY)) * _Color;
            }
            ENDCG
        }
    }
}
