using System.Numerics;

namespace Pipes.Simulation;

internal enum Direction3
{
    PlusX,
    MinusX,
    PlusY,
    MinusY,
    PlusZ,
    MinusZ,
}

internal static class Direction3Extensions
{
    public static readonly Direction3[] All =
    {
        Direction3.PlusX, Direction3.MinusX,
        Direction3.PlusY, Direction3.MinusY,
        Direction3.PlusZ, Direction3.MinusZ,
    };

    public static GridCell ToOffset(this Direction3 direction) => direction switch
    {
        Direction3.PlusX => new GridCell(1, 0, 0),
        Direction3.MinusX => new GridCell(-1, 0, 0),
        Direction3.PlusY => new GridCell(0, 1, 0),
        Direction3.MinusY => new GridCell(0, -1, 0),
        Direction3.PlusZ => new GridCell(0, 0, 1),
        Direction3.MinusZ => new GridCell(0, 0, -1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static Direction3 Opposite(this Direction3 direction) => direction switch
    {
        Direction3.PlusX => Direction3.MinusX,
        Direction3.MinusX => Direction3.PlusX,
        Direction3.PlusY => Direction3.MinusY,
        Direction3.MinusY => Direction3.PlusY,
        Direction3.PlusZ => Direction3.MinusZ,
        Direction3.MinusZ => Direction3.PlusZ,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    /// <summary>
    /// The 4 directions perpendicular to the given direction (excludes itself and its opposite).
    /// </summary>
    public static IEnumerable<Direction3> Perpendicular(this Direction3 direction)
    {
        Direction3 opposite = direction.Opposite();
        foreach (Direction3 candidate in All)
        {
            if (candidate != direction && candidate != opposite)
            {
                yield return candidate;
            }
        }
    }

    /// <summary>
    /// Rotation that maps the local +Z axis (the unit cylinder's axis) onto this direction.
    /// </summary>
    public static Matrix4x4 GetRotation(this Direction3 direction) => direction switch
    {
        Direction3.PlusZ => Matrix4x4.Identity,
        Direction3.MinusZ => Matrix4x4.CreateRotationY(MathF.PI),
        Direction3.PlusX => Matrix4x4.CreateRotationY(MathF.PI / 2f),
        Direction3.MinusX => Matrix4x4.CreateRotationY(-MathF.PI / 2f),
        Direction3.PlusY => Matrix4x4.CreateRotationX(-MathF.PI / 2f),
        Direction3.MinusY => Matrix4x4.CreateRotationX(MathF.PI / 2f),
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };
}
