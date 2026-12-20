// Original color and sharpening effects for the Skibidi Madagascar preset.
texture BackBuffer : COLOR;
sampler Scene { Texture = BackBuffer; AddressU = CLAMP; AddressV = CLAMP; };

uniform float Saturation = 1.10;
uniform float Contrast = 1.04;
uniform float Warmth = 0.02;
uniform float Sharpness = 0.25;
uniform float Vignette = 0.08;
uniform float EdgeAA = 1.0;
uniform float Filmic = 0.0;
uniform float Exposure = 0.0;
uniform float Brightness = 0.0;
uniform float Gamma = 1.0;
uniform float Bloom = 0.12;
uniform float Temperature = 0.0;
uniform float Vibrance = 0.15;
uniform float ShadowLift = 0.0;
uniform float HighlightRoll = 0.10;
uniform float Clarity = 0.15;
uniform float BloomRadius = 5.0;
uniform float Grain = 0.0;
uniform float AAStrength = 0.65;
uniform float SharpenLimit = 0.75;
uniform float BloomThreshold = 0.65;
uniform float BloomSoftness = 0.25;
uniform float BlackPoint = 0.0;
uniform float WhitePoint = 1.0;
uniform float Tint = 0.0;
uniform float Dither = 1.0;
uniform float Timer < source = "timer"; >;

float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

void VS(uint id : SV_VertexID, out float4 position : SV_Position, out float2 uv : TEXCOORD)
{
    uv.x = (id == 2) ? 2.0 : 0.0;
    uv.y = (id == 1) ? 2.0 : 0.0;
    position = float4(uv * float2(2.0, -2.0) + float2(-1.0, 1.0), 0.0, 1.0);
}

float4 PS(float4 position : SV_Position, float2 uv : TEXCOORD) : SV_Target
{
    float2 px = float2(1.0 / BUFFER_WIDTH, 1.0 / BUFFER_HEIGHT);
    float3 c = tex2D(Scene, uv).rgb;
    float3 east = tex2D(Scene, uv + float2(px.x, 0)).rgb;
    float3 west = tex2D(Scene, uv - float2(px.x, 0)).rgb;
    float3 south = tex2D(Scene, uv + float2(0, px.y)).rgb;
    float3 north = tex2D(Scene, uv - float2(0, px.y)).rgb;
    float3 blur = (east + west + south + north) * 0.25;
    float3 broad = c;
    if (Bloom > 0.0 || Clarity > 0.0)
    {
        float2 spread = px * max(BloomRadius, 1.0);
        broad = (tex2D(Scene, uv + spread).rgb +
                 tex2D(Scene, uv - spread).rgb +
                 tex2D(Scene, uv + float2(spread.x, -spread.y)).rgb +
                 tex2D(Scene, uv + float2(-spread.x, spread.y)).rgb) * 0.25;
    }
    if (EdgeAA > 0.5)
    {
        float nw = Luma(tex2D(Scene, uv - px).rgb);
        float ne = Luma(tex2D(Scene, uv + float2(px.x, -px.y)).rgb);
        float sw = Luma(tex2D(Scene, uv + float2(-px.x, px.y)).rgb);
        float se = Luma(tex2D(Scene, uv + px).rgb);
        float center = Luma(c);
        float lo = min(center, min(min(nw, ne), min(sw, se)));
        float hi = max(center, max(max(nw, ne), max(sw, se)));
        if (hi - lo > max(0.0312, hi * 0.125))
        {
            float2 dir = float2(-(nw + ne - sw - se), nw + sw - ne - se);
            float reduce = max((nw + ne + sw + se) * 0.03125, 0.0078125);
            dir = clamp(dir / (min(abs(dir.x), abs(dir.y)) + reduce), -4.0, 4.0) * px;
            float3 a = 0.5 * (tex2D(Scene, uv - dir / 6.0).rgb + tex2D(Scene, uv + dir / 6.0).rgb);
            float3 b = a * 0.5 + 0.25 * (tex2D(Scene, uv - dir * 0.5).rgb + tex2D(Scene, uv + dir * 0.5).rgb);
            float lb = Luma(b);
            c = lerp(c, (lb < lo || lb > hi) ? a : b, saturate(AAStrength));
        }
    }
    float3 detail = (c - blur) * Sharpness + (c - broad) * Clarity * 0.35;
    float3 localMin = min(min(east, west), min(north, south));
    float3 localMax = max(max(east, west), max(north, south));
    float3 limit = (localMax - localMin) * saturate(SharpenLimit) + 0.003;
    c += clamp(detail, -limit, limit);
    float luma = dot(c, float3(0.2126, 0.7152, 0.0722));
    float chroma = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
    c = lerp(luma.xxx, c, 1.0 + Vibrance * (1.0 - saturate(chroma)));
    c = lerp(luma.xxx, c, Saturation);
    c = (c - 0.5) * Contrast + 0.5;
    c += float3(Warmth, 0, -Warmth);
    c += float3(Temperature, 0, -Temperature);
    c += float3(-Tint * 0.5, Tint, -Tint * 0.5);
    float peak = max(broad.r, max(broad.g, broad.b));
    float knee = max(BloomSoftness, 0.001);
    float soft = clamp(peak - BloomThreshold + knee, 0.0, 2.0 * knee);
    soft = soft * soft / (4.0 * knee);
    float bloomWeight = max(peak - BloomThreshold, soft) / max(peak, 0.0001);
    c += max(broad, 0.0) * bloomWeight * Bloom;
    float3 dark = 1.0 - saturate(c);
    c += ShadowLift * dark * dark;
    c *= exp2(Exposure);
    c = pow(max(c + Brightness, 0.0), 1.0 / max(Gamma, 0.1));
    c = (c - BlackPoint) / max(WhitePoint - BlackPoint, 0.1);
    c /= 1.0 + max(c - 0.7, 0.0) * HighlightRoll;
    if (Filmic > 0.5)
    {
        c = max(c, 0.0);
        c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
    }
    float2 edge = uv * 2.0 - 1.0;
    c *= 1.0 - Vignette * saturate(dot(edge, edge) * 0.5);
    if (Grain > 0.0)
    {
        float noise = frac(sin(dot(uv * float2(BUFFER_WIDTH, BUFFER_HEIGHT) + frac(Timer * 0.001),
                                  float2(12.9898, 78.233))) * 43758.5453);
        c += (noise - 0.5) * Grain * 0.08;
    }
    if (Dither > 0.0)
    {
        float2 pixel = floor(uv * float2(BUFFER_WIDTH, BUFFER_HEIGHT));
        float noise = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
        c += (noise - 0.5) * saturate(Dither) / 255.0;
    }
    return float4(saturate(c), 1.0);
}

technique Skibidi
{
    pass
    {
        VertexShader = VS;
        PixelShader = PS;
    }
}
