using System.Numerics;

namespace Pipes.Geometry;

internal readonly record struct MeshData(VertexPositionNormal[] Vertices, ushort[] Indices);

internal static class MeshFactory
{
    /// <summary>
    /// Unit cylinder: radius 1, axis +Z, spanning Z=0 (start) to Z=1 (end). No end caps
    /// (caps are hidden by the sphere joints/tips placed at pipe endpoints).
    /// </summary>
    public static MeshData CreateCylinder(int segments = 16)
    {
        var vertices = new List<VertexPositionNormal>();
        var indices = new List<ushort>();

        for (int ring = 0; ring < 2; ring++)
        {
            float z = ring;
            for (int i = 0; i < segments; i++)
            {
                float angle = MathF.Tau * i / segments;
                float x = MathF.Cos(angle);
                float y = MathF.Sin(angle);
                var normal = new Vector3(x, y, 0);
                vertices.Add(new VertexPositionNormal(new Vector3(x, y, z), normal));
            }
        }

        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;

            ushort bottomA = (ushort)i;
            ushort bottomB = (ushort)next;
            ushort topA = (ushort)(segments + i);
            ushort topB = (ushort)(segments + next);

            indices.Add(bottomA);
            indices.Add(topA);
            indices.Add(bottomB);

            indices.Add(bottomB);
            indices.Add(topA);
            indices.Add(topB);
        }

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }

    /// <summary>
    /// Unit UV-sphere, radius 1, centered at origin.
    /// </summary>
    public static MeshData CreateSphere(int latSegments = 12, int lonSegments = 16)
    {
        var vertices = new List<VertexPositionNormal>();
        var indices = new List<ushort>();

        for (int lat = 0; lat <= latSegments; lat++)
        {
            float theta = MathF.PI * lat / latSegments; // 0 (top) .. PI (bottom)
            float sinTheta = MathF.Sin(theta);
            float cosTheta = MathF.Cos(theta);

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float phi = MathF.Tau * lon / lonSegments;
                float sinPhi = MathF.Sin(phi);
                float cosPhi = MathF.Cos(phi);

                var normal = new Vector3(sinTheta * cosPhi, cosTheta, sinTheta * sinPhi);
                vertices.Add(new VertexPositionNormal(normal, normal));
            }
        }

        int rowStride = lonSegments + 1;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                ushort a = (ushort)(lat * rowStride + lon);
                ushort b = (ushort)(a + rowStride);
                ushort c = (ushort)(a + 1);
                ushort d = (ushort)(b + 1);

                indices.Add(a);
                indices.Add(b);
                indices.Add(c);

                indices.Add(c);
                indices.Add(b);
                indices.Add(d);
            }
        }

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }
}
