using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.DXGI;
using Vortice.Direct3D11;

namespace Pipes.Geometry;

[StructLayout(LayoutKind.Sequential)]
internal struct InstanceData
{
    public Matrix4x4 World;
    public Vector4 Color;

    public InstanceData(Matrix4x4 world, Vector4 color)
    {
        World = world;
        Color = color;
    }

    public static readonly InputElementDescription[] InputElements =
    {
        new("TEXCOORD", 4, Format.R32G32B32A32_Float, 0, 1, InputClassification.PerInstanceData, 1),
        new("TEXCOORD", 5, Format.R32G32B32A32_Float, 16, 1, InputClassification.PerInstanceData, 1),
        new("TEXCOORD", 6, Format.R32G32B32A32_Float, 32, 1, InputClassification.PerInstanceData, 1),
        new("TEXCOORD", 7, Format.R32G32B32A32_Float, 48, 1, InputClassification.PerInstanceData, 1),
        new("TEXCOORD", 8, Format.R32G32B32A32_Float, 64, 1, InputClassification.PerInstanceData, 1),
    };
}
