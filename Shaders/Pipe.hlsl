#pragma pack_matrix(row_major)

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

Texture2D ShadowMap : register(t0);
SamplerComparisonState ShadowSampler : register(s0);

struct VSInput
{
    float3 Position : POSITION;
    float3 Normal : NORMAL;
    float4 InstanceWorld0 : TEXCOORD4;
    float4 InstanceWorld1 : TEXCOORD5;
    float4 InstanceWorld2 : TEXCOORD6;
    float4 InstanceWorld3 : TEXCOORD7;
    float4 InstanceColor : TEXCOORD8;
};

struct PSInput
{
    float4 Position : SV_POSITION;
    float3 WorldPos : TEXCOORD0;
    float3 Normal : NORMAL;
    float4 Color : COLOR0;
};

PSInput VSMain(VSInput input)
{
    float4x4 world = float4x4(input.InstanceWorld0, input.InstanceWorld1, input.InstanceWorld2, input.InstanceWorld3);

    PSInput output;
    float4 worldPos = mul(float4(input.Position, 1.0), world);
    output.Position = mul(worldPos, ViewProjection);
    output.WorldPos = worldPos.xyz;
    output.Normal = mul(input.Normal, (float3x3)world);
    output.Color = input.InstanceColor;
    return output;
}

// Hard-edged shadow test: a single point-filtered comparison sample, no PCF softening.
float SampleShadow(float3 worldPos)
{
    float4 lightClip = mul(float4(worldPos, 1.0), LightViewProjection);
    lightClip.xyz /= lightClip.w;

    float2 uv = float2(lightClip.x * 0.5 + 0.5, 1.0 - (lightClip.y * 0.5 + 0.5));
    float currentDepth = lightClip.z;

    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0 || currentDepth > 1.0 || currentDepth < 0.0)
    {
        return 1.0;
    }

    const float bias = 0.0015;
    return ShadowMap.SampleCmpLevelZero(ShadowSampler, uv, currentDepth - bias);
}

float4 PSMain(PSInput input) : SV_TARGET
{
    float3 n = normalize(input.Normal);
    float3 viewDir = normalize(CameraPos - input.WorldPos);

    float3 toLight = LightPos - input.WorldPos;
    float lightDist = length(toLight);
    float3 l0 = toLight / max(lightDist, 0.0001);
    float3 l1 = normalize(-LightDir1);

    float ndl0 = saturate(dot(n, l0));
    float ndl1 = saturate(dot(n, l1));

    const float lightRange = 100.0;
    const float lightIntensity = 1.6;
    float attenuation = saturate(1.0 - (lightDist * lightDist) / (lightRange * lightRange)) * lightIntensity;

    float shadow = ShadowsEnabled > 0.5 ? SampleShadow(input.WorldPos) : 1.0;

    // Hemisphere ambient: cool sky tint from above, warm dark bounce from below.
    float hemi = n.y * 0.5 + 0.5;
    float3 ambient = lerp(float3(0.16, 0.15, 0.16), float3(0.38, 0.40, 0.47), hemi);

    float3 diffuse = input.Color.rgb * (ambient + ndl0 * attenuation * shadow + ndl1 * 0.3);

    // Glossy plastic-style specular highlight (Blinn-Phong) from the real point-light position.
    float3 h0 = normalize(l0 + viewDir);
    float spec0 = pow(saturate(dot(n, h0)), 64.0) * ndl0 * attenuation * shadow;
    float3 specColor = lerp(float3(1, 1, 1), input.Color.rgb, 0.15);
    float3 specular = specColor * spec0 * 1.5;

    return float4(saturate(diffuse + specular), 1.0);
}
