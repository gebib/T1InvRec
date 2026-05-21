#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0_level_9_1
#define PS_SHADERMODEL ps_4_0_level_9_1
#endif

// Engine team-color remap. Must stay in lockstep with TeamColorKey.cs.
// SpriteBatch does not write MatrixTransform on custom effects — TeamColorPass
// sets the ortho projection each BeginOwned. Vertex COLOR0 is the player color.

Texture2D SpriteTexture;
sampler2D SpriteTextureSampler = sampler_state
{
    Texture = <SpriteTexture>;
    Filter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

float4x4 MatrixTransform;
float3 Ambient = float3(1, 1, 1);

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

float4 MainPS(VertexShaderOutput input) : COLOR
{
    float4 tex = tex2D(SpriteTextureSampler, input.TexCoord);
    float4 tint = input.Color;
    float lum = tint.r + tint.g + tint.b;

    if (tint.a < 0.5 && lum < 0.35)
    {
        return float4(0, 0, 0, tex.a * tint.a);
    }

    float key = step(0.28, tex.r) * step(0.28, tex.b) * step(tex.g, 0.155) * step(abs(tex.r - tex.b), 0.16);
    float shade = max(tex.r, tex.b);
    float3 team = tint.rgb * shade;
    float3 rgb = lerp(tex.rgb, team, key) * Ambient;
    return float4(rgb, tex.a * tint.a);
}

technique TeamColor
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
