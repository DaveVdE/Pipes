using System.Numerics;

namespace Pipes.Simulation;

internal sealed class GridOccupancy
{
    private readonly bool[,,] _occupied;

    public int SizeX { get; }
    public int SizeY { get; }
    public int SizeZ { get; }
    public float CellSize { get; }

    public GridOccupancy(int sizeX, int sizeY, int sizeZ, float cellSize)
    {
        SizeX = sizeX;
        SizeY = sizeY;
        SizeZ = sizeZ;
        CellSize = cellSize;
        _occupied = new bool[sizeX, sizeY, sizeZ];
    }

    public bool IsInBounds(GridCell cell) =>
        cell.X >= 0 && cell.X < SizeX &&
        cell.Y >= 0 && cell.Y < SizeY &&
        cell.Z >= 0 && cell.Z < SizeZ;

    public bool IsOccupied(GridCell cell) => _occupied[cell.X, cell.Y, cell.Z];

    public void Occupy(GridCell cell) => _occupied[cell.X, cell.Y, cell.Z] = true;

    public void Clear() => Array.Clear(_occupied);

    public Vector3 CellToWorld(GridCell cell)
    {
        float x = (cell.X - (SizeX - 1) / 2f) * CellSize;
        float y = (cell.Y - (SizeY - 1) / 2f) * CellSize;
        float z = (cell.Z - (SizeZ - 1) / 2f) * CellSize;
        return new Vector3(x, y, z);
    }

    public GridCell RandomCell(Random rng) =>
        new(rng.Next(SizeX), rng.Next(SizeY), rng.Next(SizeZ));
}
