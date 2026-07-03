#pragma pack_matrix(row_major)

// Layout must match the Frame cbuffer in Pipe.hlsl exactly, since both shaders
// bind the same GPU buffer to b0 and this one only reads LightViewProjection.
cbuffer Frame : register(b0)
{
    float4x4 ViewProjection;
    float4x4 LightViewProjection;
    float3 LightPos;
    float _pad0;
    float3 LightDir1;
    float _pad1;
    float3 CameraPos;
    float ShadowsEnabled;
};

struct VSInput
{
    float3 Position : POSITION;
    float4 InstanceWorld0 : TEXCOORD4;
    float4 InstanceWorld1 : TEXCOORD5;
    float4 InstanceWorld2 : TEXCOORD6;
    float4 InstanceWorld3 : TEXCOORD7;
};

float4 VSMain(VSInput input) : SV_POSITION
{
    float4x4 world = float4x4(input.InstanceWorld0, input.InstanceWorld1, input.InstanceWorld2, input.InstanceWorld3);
    float4 worldPos = mul(float4(input.Position, 1.0), world);
    return mul(worldPos, LightViewProjection);
}
