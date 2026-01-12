#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0_level_9_1
#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

// SpriteBatch-compatible SDF / MSDF text.
// Stream layout is the MonoGame sprite vertex: POSITION0, COLOR0, TEXCOORD0.
// MatrixTransform is written by SpriteBatch.Begin(effect).
// UseSdf = 0 keeps ordinary bitmap/SpriteFont alpha. UseSdf = 1 treats RGB as MSDF.

Texture2D SpriteTexture;
sampler2D SpriteTextureSampler = sampler_state
{
    Texture = <SpriteTexture>;
    Filter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

float4x4 MatrixTransform;
float PxRange = 8.0;
float UseSdf = 0.0;

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

VertexShaderOutput MainVS(float4 position : POSITION0, float4 color : COLOR0, float2 texCoord : TEXCOORD0)
{
    VertexShaderOutput output;
    output.Position = mul(position, MatrixTransform);
    output.Color = color;
    output.TexCoord = texCoord;
    return output;
}

float Median(float r, float g, float b)
{
    return max(min(r, g), min(max(r, g), b));
}

float4 MainPS(VertexShaderOutput input) : COLOR
{
    float4 sampleColor = tex2D(SpriteTextureSampler, input.TexCoord);
    float sdf = Median(sampleColor.r, sampleColor.g, sampleColor.b);
    float screenPx = PxRange * (sdf - 0.5);
    float sdfAlpha = saturate(screenPx + 0.5);
    float alpha = lerp(sampleColor.a, sdfAlpha, UseSdf);
    return float4(input.Color.rgb, input.Color.a * alpha);
}

technique UiSdf
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
