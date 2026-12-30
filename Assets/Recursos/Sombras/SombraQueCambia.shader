// Una sombra pegada a la pared que se deforma en una cara. La textura guarda dos siluetas como
// distancia al borde (R = la sombra normal, G = la cara): mezclar las distancias deforma una en
// otra. Alrededor queda un resto de luz fría, para que lo negro se note con el cuarto a oscuras.
Shader "Lumbre/SombraQueCambia"
{
    Properties
    {
        _Formas ("Siluetas (R normal, G cara)", 2D) = "black" {}
        _Cambio ("0 = normal, 1 = cara", Range(0, 1)) = 0
        _Fuerza ("Cuanto se ve", Range(0, 1)) = 0
        _Halo ("Resto de luz", Color) = (0.075, 0.095, 0.14, 1)
        _Brillo ("Cuanto brilla el resto de luz", Range(0, 1)) = 1
        _Semilla ("Semilla", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Formas;
            float _Cambio, _Fuerza, _Brillo, _Semilla;
            float4 _Halo;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float t = _Time.y + _Semilla;
                // Ondula poco cuando está quieta y mucho a mitad del cambio.
                float amp = 0.004 + 0.02 * _Cambio * (1 - _Cambio) * 4 + 0.003 * _Cambio;
                float2 uv = i.uv + amp * float2(sin(i.uv.y * 17 + t * 1.9) + sin(i.uv.y * 41 - t * 2.7) * 0.4,
                                                sin(i.uv.x * 13 - t * 1.6) + sin(i.uv.x * 37 + t * 2.3) * 0.4);
                float2 formas = tex2D(_Formas, uv).rg;
                // No cambia toda a la vez: unas partes van antes que otras.
                float parte = 0.5 + 0.5 * sin(uv.x * 9 + _Semilla) * sin(uv.y * 7 + _Semilla * 1.7);
                float d = lerp(formas.r, formas.g, smoothstep(0, 1, saturate(_Cambio * 1.5 - parte * 0.5)));

                float negro = smoothstep(0.39, 0.61, d) * _Fuerza;
                float2 c = i.uv * 2 - 1;
                float borde = saturate(1 - dot(c, c)); // se deshace antes del borde de la hoja
                float halo = borde * borde * _Brillo * _Fuerza * (0.3 + 0.7 * _Cambio);
                return float4(_Halo.rgb * halo * (1 - negro), negro * 0.94);
            }
            ENDCG
        }
    }
}
