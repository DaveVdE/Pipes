using System.Numerics;

namespace Pipes.Simulation;

internal static class PipePalette
{
    public static readonly Vector4[] Colors =
    {
        new(0.85f, 0.15f, 0.15f, 1f), // red
        new(0.15f, 0.70f, 0.20f, 1f), // green
        new(0.15f, 0.35f, 0.90f, 1f), // blue
        new(0.90f, 0.80f, 0.10f, 1f), // yellow
        new(0.80f, 0.15f, 0.75f, 1f), // magenta
        new(0.15f, 0.75f, 0.80f, 1f), // cyan
        new(0.90f, 0.50f, 0.10f, 1f), // orange
        new(0.55f, 0.20f, 0.85f, 1f), // purple
    };

    public static Vector4 Random(Random rng) => Colors[rng.Next(Colors.Length)];
}
