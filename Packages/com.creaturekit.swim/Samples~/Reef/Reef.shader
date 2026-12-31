Shader "CreatureKit/Sample Ink"
{
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct O { float4 p : SV_POSITION; float3 n : TEXCOORD0; float4 color : COLOR; };
            O vert(V v)
            {
                O o;
                o.p = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }
            fixed4 frag(O o) : SV_Target
            {
                float3 n = normalize(o.n);
                float k = abs(dot(n,normalize(float3(.4,.8,-.52))));
                return float4(o.color.rgb * (.62 + .38 * k),1);
            }
            ENDCG
        }
    }
}
