using System.Numerics;
using System.Runtime.InteropServices;
using Pipes.Simulation;

namespace Pipes;

internal static class Program
{
    private enum LaunchMode
    {
        Windowed,
        Screensaver,
        Preview,
        Config,
    }

    private readonly record struct LaunchOptions(LaunchMode Mode, IntPtr TargetHwnd);

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        LaunchOptions options = ParseArgs(args);

        if (options.Mode == LaunchMode.Config)
        {
            RunConfigDialog(options.TargetHwnd);
            return;
        }

        ScreensaverSettings settings = ScreensaverSettings.Load();

        WindowMode windowMode = options.Mode switch
        {
            LaunchMode.Screensaver => WindowMode.Screensaver,
            LaunchMode.Preview => WindowMode.Preview,
            _ => WindowMode.Windowed,
        };

        using var window = new AppWindow(windowMode, options.TargetHwnd);
        window.Show();

        using var renderer = new Renderer(window.Handle, window.ClientSize.Width, window.ClientSize.Height);
        window.ClientSizeChangedPx += (w, h) => renderer.Resize(w, h);

        const float cellSize = 1.5f;
        var grid = new GridOccupancy(20, 14, 20, cellSize);
        float radius = cellSize * 0.25f;

        var camera = new Camera
        {
            Center = Vector3.Zero,
            RadiusX = grid.SizeX * cellSize * 1.3f,
            RadiusZ = grid.SizeZ * cellSize * 0.95f,
            TiltDegrees = 24f,
            Elevation = grid.SizeY * cellSize * 0.2f,
            OrbitOffset = new Vector3(grid.SizeX * cellSize * 0.48f, 0f, -grid.SizeZ * cellSize * 0.34f),
        };

        // A strong overhead point light, fixed high above the grid, drives the shadow map and specular.
        Vector3 lightPos = new(0f, 55f, 0f);
        Matrix4x4 lightView = Matrix4x4.CreateLookAt(lightPos, Vector3.Zero, Vector3.UnitZ);
        Matrix4x4 lightProjection = Matrix4x4.CreatePerspectiveFieldOfView(70f * MathF.PI / 180f, 1f, 1f, 120f);
        Matrix4x4 lightViewProjection = lightView * lightProjection;
        Vector3 fillLightDir = new(0.6f, 0.2f, -0.4f);

        var simulation = new PipeSimulation(grid, radius, settings.PipeCount, settings.GrowthSpeedPercent);

        RenderLoop.Run(window, deltaTime =>
        {
            camera.Update(deltaTime);
            simulation.Update(deltaTime);

            Matrix4x4 viewProjection = camera.GetViewProjection(renderer.AspectRatio);
            var cylinderInstances = CollectionsMarshal.AsSpan(simulation.CylinderInstances);
            var sphereInstances = CollectionsMarshal.AsSpan(simulation.SphereInstances);

            if (settings.ShadowsEnabled)
            {
                renderer.BeginShadowPass();
                renderer.DrawShadowInstances(renderer.CylinderMesh, cylinderInstances);
                renderer.DrawShadowInstances(renderer.SphereMesh, sphereInstances);
                renderer.EndShadowPass();
            }

            renderer.BeginFrame();
            renderer.SetFrameConstants(viewProjection, lightViewProjection, lightPos, fillLightDir, camera.Eye, settings.ShadowsEnabled);
            renderer.DrawInstances(renderer.CylinderMesh, cylinderInstances);
            renderer.DrawInstances(renderer.SphereMesh, sphereInstances);
            renderer.EndFrame();
        });
    }

    private static void RunConfigDialog(IntPtr ownerHwnd)
    {
        ScreensaverSettings settings = ScreensaverSettings.Load();
        using var dialog = new SettingsDialog(settings);

        DialogResult result = ownerHwnd != IntPtr.Zero
            ? dialog.ShowDialog(new Win32WindowHandle(ownerHwnd))
            : dialog.ShowDialog();

        if (result == DialogResult.OK)
        {
            dialog.Settings.Save();
        }
    }

    private static LaunchOptions ParseArgs(string[] args)
    {
        if (args.Length == 0)
        {
            return new LaunchOptions(LaunchMode.Windowed, IntPtr.Zero);
        }

        string first = args[0].Trim();
        string flag = first;
        string? inlineValue = null;

        int colonIndex = first.IndexOf(':');
        if (colonIndex >= 0)
        {
            flag = first[..colonIndex];
            inlineValue = first[(colonIndex + 1)..];
        }

        flag = flag.TrimStart('/', '-').ToLowerInvariant();

        switch (flag)
        {
            case "s":
                return new LaunchOptions(LaunchMode.Screensaver, IntPtr.Zero);

            case "p":
            {
                string? hwndText = inlineValue ?? (args.Length > 1 ? args[1] : null);
                return new LaunchOptions(LaunchMode.Preview, ParseHwnd(hwndText));
            }

            case "c":
            {
                string? hwndText = inlineValue ?? (args.Length > 1 ? args[1] : null);
                return new LaunchOptions(LaunchMode.Config, ParseHwnd(hwndText));
            }

            default:
                return new LaunchOptions(LaunchMode.Windowed, IntPtr.Zero);
        }
    }

    private static IntPtr ParseHwnd(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text) && long.TryParse(text, out long value))
        {
            return new IntPtr(value);
        }

        return IntPtr.Zero;
    }
}
