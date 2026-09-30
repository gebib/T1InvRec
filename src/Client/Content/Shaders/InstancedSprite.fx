#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0
#define PS_SHADERMODEL ps_4_0
#endif

// InstancedSprite.fx — product 8k/10k unit path (DesktopGL / HiDef).
//
// Why OpenGL + atlas, not DX11 Texture2DArray / Vulkan:
//   This repo ships MonoGame DesktopGL. HiDef gives hardware instancing.
//   ps_3_0 cannot declare Texture2DArray, so each instance carries a source
//   rectangle in UV space and we sample one Texture2D atlas per draw call.
//   Dozens of atlas batches beat one SpriteBatch sprite per unit. A WindowsDX +
//   Texture2DArray path still lives in RtsInstancing.fx as an unused experiment.
//
// Stream 0 (per vertex):  POSITION0 + TEXCOORD0 — shared 0..1 quad.
// Stream 1 (per instance): TEXCOORD1 Transform, TEXCOORD2 SourceRect (UV),
//                          TEXCOORD3 Color, TEXCOORD4 SizeOrigin.
// C# InstanceData must stay 64-byte identical to this input.

float4x4 ViewProjection;
float3 Ambient = float3(1, 1, 1);

Texture2D SpriteTexture;
sampler2D SpriteSampler = sampler_state
{
    Texture = <SpriteTexture>;
    Filter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

struct VertexShaderInput
{
    float3 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float4 Transform : TEXCOORD1;
    float4 SourceRect : TEXCOORD2;
    float4 Color : TEXCOORD3;
    float4 SizeOrigin : TEXCOORD4;
};

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float2 TexCoord : TEXCOORD0;
    float4 Color : COLOR0;
};

VertexShaderOutput MainVS(VertexShaderInput input)
{
    VertexShaderOutput output;

    // SpriteBatch: dest = position + rotate(local * size - origin).
    float2 local = input.TexCoord;
    float2 pixel = local * input.SizeOrigin.xy - input.SizeOrigin.zw;
    float c = cos(input.Transform.z);
    float s = sin(input.Transform.z);
    float2 rotated = float2(pixel.x * c - pixel.y * s, pixel.x * s + pixel.y * c);
    float2 screen = input.Transform.xy + rotated;

    output.Position = mul(float4(screen, 0.0, 1.0), ViewProjection);
    output.TexCoord = input.SourceRect.xy + local * input.SourceRect.zw;
    output.Color = input.Color;
    return output;
}

float4 MainPS(VertexShaderOutput input) : COLOR
{
    float4 tex = tex2D(SpriteSampler, input.TexCoord);
    float4 tint = input.Color;
    float lum = tint.r + tint.g + tint.b;

    // Same contract as TeamColor.fx: cheap black shadow, then magenta team key.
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

technique InstancedSprite
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
