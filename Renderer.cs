using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.D3DCompiler;
using Vortice.DXGI;
using Vortice.Mathematics;
using Pipes.Geometry;

namespace Pipes;

[StructLayout(LayoutKind.Sequential)]
internal struct FrameConstants
{
    public Matrix4x4 ViewProjection;
    public Matrix4x4 LightViewProjection;
    public Vector3 LightPos;
    private float _pad0;
    public Vector3 LightDir1;
    private float _pad1;
    public Vector3 CameraPos;
    public float ShadowsEnabled;
}

internal sealed class Renderer : IDisposable
{
    private readonly IDXGIFactory2 _factory;
    private readonly IDXGISwapChain1 _swapChain;

    private ID3D11RenderTargetView? _renderTargetView;
    private ID3D11DepthStencilView? _depthStencilView;
    private ID3D11Texture2D? _depthTexture;

    private int _width;
    private int _height;

    private ID3D11VertexShader _vertexShader = null!;
    private ID3D11PixelShader _pixelShader = null!;
    private ID3D11InputLayout _inputLayout = null!;
    private ID3D11RasterizerState _rasterizerState = null!;
    private ID3D11Buffer _frameConstantBuffer = null!;
    private ID3D11Buffer _instanceBuffer = null!;
    private int _instanceCapacity;

    private const int ShadowMapSize = 2048;
    private ID3D11Texture2D _shadowMapTexture = null!;
    private ID3D11DepthStencilView _shadowDepthStencilView = null!;
    private ID3D11ShaderResourceView _shadowShaderResourceView = null!;
    private ID3D11VertexShader _shadowVertexShader = null!;
    private ID3D11InputLayout _shadowInputLayout = null!;
    private ID3D11RasterizerState _shadowRasterizerState = null!;
    private ID3D11SamplerState _shadowSamplerState = null!;

    private static readonly int InstanceStride = Marshal.SizeOf<InstanceData>();
    private static readonly int VertexStride = Marshal.SizeOf<VertexPositionNormal>();

    public ID3D11Device Device { get; }
    public ID3D11Device1 Device1 { get; }
    public ID3D11DeviceContext Context { get; }
    public ID3D11DeviceContext1 Context1 { get; }

    public GpuMesh CylinderMesh { get; private set; } = null!;
    public GpuMesh SphereMesh { get; private set; } = null!;

    public int Width => _width;
    public int Height => _height;

    public Renderer(IntPtr hwnd, int width, int height)
    {
        _width = Math.Max(1, width);
        _height = Math.Max(1, height);

        _factory = DXGI.CreateDXGIFactory1<IDXGIFactory2>();

        IDXGIAdapter1? adapter = null;
        for (uint i = 0; _factory.EnumAdapters1(i, out IDXGIAdapter1 candidate).Success; i++)
        {
            AdapterDescription1 desc = candidate.Description1;
            if ((desc.Flags & AdapterFlags.Software) != 0)
            {
                candidate.Dispose();
                continue;
            }

            adapter = candidate;
            break;
        }

        FeatureLevel[] featureLevels =
        {
            FeatureLevel.Level_11_1,
            FeatureLevel.Level_11_0,
        };

        DeviceCreationFlags creationFlags = DeviceCreationFlags.BgraSupport;
#if DEBUG
        if (Vortice.Direct3D11.D3D11.SdkLayersAvailable())
        {
            creationFlags |= DeviceCreationFlags.Debug;
        }
#endif

        Vortice.Direct3D11.D3D11.D3D11CreateDevice(
            adapter,
            adapter is null ? DriverType.Hardware : DriverType.Unknown,
            creationFlags,
            featureLevels,
            out ID3D11Device device,
            out _,
            out ID3D11DeviceContext context).CheckError();

        adapter?.Dispose();

        Device = device;
        Context = context;
        Device1 = device.QueryInterface<ID3D11Device1>();
        Context1 = context.QueryInterface<ID3D11DeviceContext1>();

        SwapChainDescription1 swapChainDesc = new()
        {
            Width = (uint)_width,
            Height = (uint)_height,
            Format = Format.B8G8R8A8_UNorm,
            BufferCount = 2,
            BufferUsage = Usage.RenderTargetOutput,
            SampleDescription = new SampleDescription(1, 0),
            SwapEffect = SwapEffect.FlipDiscard,
            AlphaMode = Vortice.DXGI.AlphaMode.Ignore,
        };

        SwapChainFullscreenDescription fullscreenDesc = new()
        {
            Windowed = true,
        };

        _swapChain = _factory.CreateSwapChainForHwnd(Device1, hwnd, swapChainDesc, fullscreenDesc);
        _factory.MakeWindowAssociation(hwnd, WindowAssociationFlags.IgnoreAltEnter);

        CreateBackBufferViews();
        LoadPipeline();
    }

    private void LoadPipeline()
    {
        string shaderPath = Path.Combine(AppContext.BaseDirectory, "Shaders", "Pipe.hlsl");
        var vsBlob = Compiler.CompileFromFile(shaderPath, "VSMain", "vs_5_0");
        var psBlob = Compiler.CompileFromFile(shaderPath, "PSMain", "ps_5_0");

        _vertexShader = Device.CreateVertexShader(vsBlob.Span);
        _pixelShader = Device.CreatePixelShader(psBlob.Span);

        InputElementDescription[] inputElements =
            VertexPositionNormal.InputElements.Concat(InstanceData.InputElements).ToArray();
        _inputLayout = Device.CreateInputLayout(inputElements, vsBlob.Span);

        RasterizerDescription rasterDesc = RasterizerDescription.CullNone;
        _rasterizerState = Device.CreateRasterizerState(rasterDesc);

        BufferDescription frameCbDesc = new()
        {
            ByteWidth = (uint)Marshal.SizeOf<FrameConstants>(),
            BindFlags = BindFlags.ConstantBuffer,
            Usage = ResourceUsage.Dynamic,
            CPUAccessFlags = CpuAccessFlags.Write,
        };
        _frameConstantBuffer = Device.CreateBuffer(frameCbDesc);

        CylinderMesh = CreateMesh(MeshFactory.CreateCylinder());
        SphereMesh = CreateMesh(MeshFactory.CreateSphere());

        EnsureInstanceCapacity(256);

        LoadShadowPipeline();
    }

    private void LoadShadowPipeline()
    {
        string shaderPath = Path.Combine(AppContext.BaseDirectory, "Shaders", "ShadowDepth.hlsl");
        var vsBlob = Compiler.CompileFromFile(shaderPath, "VSMain", "vs_5_0");
        _shadowVertexShader = Device.CreateVertexShader(vsBlob.Span);

        InputElementDescription[] shadowInputElements =
        {
            VertexPositionNormal.InputElements[0], // POSITION
            InstanceData.InputElements[0],
            InstanceData.InputElements[1],
            InstanceData.InputElements[2],
            InstanceData.InputElements[3],
        };
        _shadowInputLayout = Device.CreateInputLayout(shadowInputElements, vsBlob.Span);

        // Render back faces into the shadow map instead of biasing the depth buffer -
        // a simple, robust way to avoid self-shadowing acne on convex geometry.
        RasterizerDescription shadowRasterDesc = new(CullMode.Front, FillMode.Solid);
        _shadowRasterizerState = Device.CreateRasterizerState(shadowRasterDesc);

        Texture2DDescription shadowTextureDesc = new()
        {
            Width = ShadowMapSize,
            Height = ShadowMapSize,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R32_Typeless,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.DepthStencil | BindFlags.ShaderResource,
        };
        _shadowMapTexture = Device.CreateTexture2D(shadowTextureDesc);

        DepthStencilViewDescription dsvDesc = new()
        {
            Format = Format.D32_Float,
            ViewDimension = DepthStencilViewDimension.Texture2D,
        };
        _shadowDepthStencilView = Device.CreateDepthStencilView(_shadowMapTexture, dsvDesc);

        ShaderResourceViewDescription srvDesc = new()
        {
            Format = Format.R32_Float,
            ViewDimension = ShaderResourceViewDimension.Texture2D,
            Texture2D = new Texture2DShaderResourceView { MipLevels = 1, MostDetailedMip = 0 },
        };
        _shadowShaderResourceView = Device.CreateShaderResourceView(_shadowMapTexture, srvDesc);

        SamplerDescription samplerDesc = new()
        {
            Filter = Filter.ComparisonMinMagMipPoint,
            AddressU = TextureAddressMode.Border,
            AddressV = TextureAddressMode.Border,
            AddressW = TextureAddressMode.Border,
            BorderColor = new Color4(1f, 1f, 1f, 1f),
            ComparisonFunc = ComparisonFunction.LessEqual,
            MinLOD = 0,
            MaxLOD = 0,
        };
        _shadowSamplerState = Device.CreateSamplerState(samplerDesc);
    }

    private GpuMesh CreateMesh(MeshData data)
    {
        ID3D11Buffer vb = Device.CreateBuffer(data.Vertices, BindFlags.VertexBuffer);
        ID3D11Buffer ib = Device.CreateBuffer(data.Indices, BindFlags.IndexBuffer);
        return new GpuMesh(vb, ib, data.Indices.Length);
    }

    private void EnsureInstanceCapacity(int requiredCapacity)
    {
        if (_instanceBuffer is not null && requiredCapacity <= _instanceCapacity)
        {
            return;
        }

        _instanceBuffer?.Dispose();

        _instanceCapacity = Math.Max(requiredCapacity, Math.Max(256, _instanceCapacity * 2));

        BufferDescription desc = new()
        {
            ByteWidth = (uint)(_instanceCapacity * InstanceStride),
            BindFlags = BindFlags.VertexBuffer,
            Usage = ResourceUsage.Dynamic,
            CPUAccessFlags = CpuAccessFlags.Write,
        };
        _instanceBuffer = Device.CreateBuffer(desc);
    }

    public void SetFrameConstants(Matrix4x4 viewProjection, Matrix4x4 lightViewProjection, Vector3 lightPos, Vector3 lightDir1, Vector3 cameraPos, bool shadowsEnabled)
    {
        FrameConstants constants = new()
        {
            ViewProjection = viewProjection,
            LightViewProjection = lightViewProjection,
            LightPos = lightPos,
            LightDir1 = Vector3.Normalize(lightDir1),
            CameraPos = cameraPos,
            ShadowsEnabled = shadowsEnabled ? 1f : 0f,
        };

        MappedSubresource mapped = Context.Map(_frameConstantBuffer, 0, MapMode.WriteDiscard);
        Marshal.StructureToPtr(constants, mapped.DataPointer, false);
        Context.Unmap(_frameConstantBuffer, 0);

        Context.VSSetConstantBuffer(0, _frameConstantBuffer);
        Context.PSSetConstantBuffer(0, _frameConstantBuffer);
        Context.PSSetShaderResource(0, _shadowShaderResourceView);
        Context.PSSetSampler(0, _shadowSamplerState);
    }

    public void DrawInstances(GpuMesh mesh, ReadOnlySpan<InstanceData> instances)
    {
        if (instances.IsEmpty)
        {
            return;
        }

        UploadInstances(instances);

        Context.IASetInputLayout(_inputLayout);
        Context.IASetPrimitiveTopology(Vortice.Direct3D.PrimitiveTopology.TriangleList);
        Context.IASetVertexBuffer(0, mesh.VertexBuffer, (uint)VertexStride);
        Context.IASetVertexBuffer(1, _instanceBuffer, (uint)InstanceStride);
        Context.IASetIndexBuffer(mesh.IndexBuffer, Format.R16_UInt, 0);
        Context.VSSetShader(_vertexShader);
        Context.PSSetShader(_pixelShader);
        Context.RSSetState(_rasterizerState);
        Context.DrawIndexedInstanced((uint)mesh.IndexCount, (uint)instances.Length, 0, 0, 0);
    }

    /// <summary>Renders scene depth from the light's point of view into the shadow map. Call once per frame, before <see cref="BeginFrame"/>.</summary>
    public void BeginShadowPass()
    {
        Context.OMSetRenderTargets((ID3D11RenderTargetView)null!, _shadowDepthStencilView);
        Context.ClearDepthStencilView(_shadowDepthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);
        Context.RSSetViewport(new Viewport(0, 0, ShadowMapSize, ShadowMapSize));
        Context.IASetInputLayout(_shadowInputLayout);
        Context.IASetPrimitiveTopology(Vortice.Direct3D.PrimitiveTopology.TriangleList);
        Context.VSSetShader(_shadowVertexShader);
        Context.VSSetConstantBuffer(0, _frameConstantBuffer);
        Context.PSSetShader(null);
        Context.RSSetState(_shadowRasterizerState);
    }

    public void DrawShadowInstances(GpuMesh mesh, ReadOnlySpan<InstanceData> instances)
    {
        if (instances.IsEmpty)
        {
            return;
        }

        UploadInstances(instances);

        Context.IASetVertexBuffer(0, mesh.VertexBuffer, (uint)VertexStride);
        Context.IASetVertexBuffer(1, _instanceBuffer, (uint)InstanceStride);
        Context.IASetIndexBuffer(mesh.IndexBuffer, Format.R16_UInt, 0);
        Context.DrawIndexedInstanced((uint)mesh.IndexCount, (uint)instances.Length, 0, 0, 0);
    }

    public void EndShadowPass()
    {
        Context.OMSetRenderTargets((ID3D11RenderTargetView)null!, null);
    }

    private void UploadInstances(ReadOnlySpan<InstanceData> instances)
    {
        EnsureInstanceCapacity(instances.Length);

        MappedSubresource mapped = Context.Map(_instanceBuffer, 0, MapMode.WriteDiscard);
        unsafe
        {
            fixed (InstanceData* src = instances)
            {
                Buffer.MemoryCopy(src, (void*)mapped.DataPointer, (long)_instanceCapacity * InstanceStride, (long)instances.Length * InstanceStride);
            }
        }
        Context.Unmap(_instanceBuffer, 0);
    }

    private void CreateBackBufferViews()
    {
        using ID3D11Texture2D backBuffer = _swapChain.GetBuffer<ID3D11Texture2D>(0);
        _renderTargetView = Device.CreateRenderTargetView(backBuffer);

        Texture2DDescription depthDesc = new()
        {
            Width = (uint)_width,
            Height = (uint)_height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.D32_Float,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.DepthStencil,
        };
        _depthTexture = Device.CreateTexture2D(depthDesc);
        _depthStencilView = Device.CreateDepthStencilView(_depthTexture);
    }

    private void ReleaseBackBufferViews()
    {
        _renderTargetView?.Dispose();
        _renderTargetView = null;
        _depthStencilView?.Dispose();
        _depthStencilView = null;
        _depthTexture?.Dispose();
        _depthTexture = null;
    }

    public void Resize(int width, int height)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        if (width == _width && height == _height)
        {
            return;
        }

        _width = width;
        _height = height;

        ReleaseBackBufferViews();
        _swapChain.ResizeBuffers(0, (uint)_width, (uint)_height, Format.Unknown, SwapChainFlags.None);
        CreateBackBufferViews();
    }

    public float AspectRatio => _height > 0 ? (float)_width / _height : 1.0f;

    public void BeginFrame()
    {
        if (_renderTargetView is null || _depthStencilView is null)
        {
            return;
        }

        Context.ClearRenderTargetView(_renderTargetView, new Color4(0, 0, 0, 1));
        Context.ClearDepthStencilView(_depthStencilView, DepthStencilClearFlags.Depth, 1.0f, 0);
        Context.OMSetRenderTargets(_renderTargetView, _depthStencilView);
        Context.RSSetViewport(new Viewport(0, 0, _width, _height));
    }

    public void EndFrame()
    {
        _swapChain.Present(1, PresentFlags.None);
    }

    public void Dispose()
    {
        CylinderMesh?.Dispose();
        SphereMesh?.Dispose();
        _instanceBuffer?.Dispose();
        _frameConstantBuffer?.Dispose();
        _rasterizerState?.Dispose();
        _inputLayout?.Dispose();
        _pixelShader?.Dispose();
        _vertexShader?.Dispose();
        _shadowSamplerState?.Dispose();
        _shadowRasterizerState?.Dispose();
        _shadowInputLayout?.Dispose();
        _shadowVertexShader?.Dispose();
        _shadowShaderResourceView?.Dispose();
        _shadowDepthStencilView?.Dispose();
        _shadowMapTexture?.Dispose();
        ReleaseBackBufferViews();
        _swapChain.Dispose();
        Context1.Dispose();
        Device1.Dispose();
        Context.Dispose();
        Device.Dispose();
        _factory.Dispose();
    }
}
