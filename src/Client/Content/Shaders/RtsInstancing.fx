#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0
#define PS_SHADERMODEL ps_4_0
#endif

// Dual-stream unit instancing.
// Stream 0 (per vertex):  POSITION0 + TEXCOORD0  — shared 1x1 quad.
// Stream 1 (per instance): TEXCOORD1–4 world rows, COLOR0 tint, TEXCOORD5 slice.
// C# RtsInstanceData / QuadVertex must stay byte-identical to this input layout.
//
// DirectX (ps_4_0) samples Texture2DArray by instance slice.
// DesktopGL compiles to ps_3_0, which cannot declare Texture2DArray — it samples
// the bound Texture2D (typically slice 0 of the same C# Texture2DArray object).

float4x4 ViewProjection;

#if OPENGL
Texture2D UnitTextures;
sampler2D UnitSampler = sampler_state
{
    Texture = <UnitTextures>;
    Filter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
#else
Texture2DArray UnitTextures;
SamplerState UnitSampler
{
    Filter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
#endif

struct VertexShaderInput
{
    float3 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float4 World0 : TEXCOORD1;
    float4 World1 : TEXCOORD2;
    float4 World2 : TEXCOORD3;
    float4 World3 : TEXCOORD4;
    float4 Tint : COLOR0;
    float4 Slice : TEXCOORD5;
};

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float2 TexCoord : TEXCOORD0;
    float4 Tint : COLOR0;
    float Slice : TEXCOORD1;
};

VertexShaderOutput MainVS(VertexShaderInput input)
{
    float4x4 world = float4x4(input.World0, input.World1, input.World2, input.World3);
    VertexShaderOutput output;
    float4 worldPos = mul(float4(input.Position, 1.0), world);
    output.Position = mul(worldPos, ViewProjection);
    output.TexCoord = input.TexCoord;
    output.Tint = input.Tint;
    output.Slice = input.Slice.x;
    return output;
}

float4 MainPS(VertexShaderOutput input) : COLOR
{
#if OPENGL
    float4 texel = tex2D(UnitSampler, input.TexCoord);
    texel = lerp(texel, texel, saturate(input.Slice));
#else
    float4 texel = UnitTextures.Sample(UnitSampler, float3(input.TexCoord, input.Slice));
#endif
    float key = step(0.28, texel.r) * step(0.28, texel.b) * step(texel.g, 0.155) * step(abs(texel.r - texel.b), 0.16);
    float shade = max(texel.r, texel.b);
    float3 rgb = lerp(texel.rgb, input.Tint.rgb * shade, key);
    return float4(rgb, texel.a * input.Tint.a);
}

technique RtsInstancing
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
