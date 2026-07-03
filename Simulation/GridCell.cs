namespace Pipes.Simulation;

internal readonly record struct GridCell(int X, int Y, int Z)
{
    public static GridCell operator +(GridCell a, GridCell b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
}
