using Vortice.Direct3D11;

namespace Pipes.Geometry;

internal sealed class GpuMesh : IDisposable
{
    public ID3D11Buffer VertexBuffer { get; }
    public ID3D11Buffer IndexBuffer { get; }
    public int IndexCount { get; }

    public GpuMesh(ID3D11Buffer vertexBuffer, ID3D11Buffer indexBuffer, int indexCount)
    {
        VertexBuffer = vertexBuffer;
        IndexBuffer = indexBuffer;
        IndexCount = indexCount;
    }

    public void Dispose()
    {
        VertexBuffer.Dispose();
        IndexBuffer.Dispose();
    }
}
