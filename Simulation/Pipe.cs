using System.Linq;
using System.Numerics;
using Pipes.Geometry;

namespace Pipes.Simulation;

internal sealed class Pipe
{
    private readonly float _radius;
    private readonly int _maxSegments;
    private readonly Vector4 _color;

    public GridCell CurrentCell { get; private set; }
    public Direction3 CurrentDirection { get; private set; }
    public int SegmentsGrown { get; private set; }
    public bool IsAlive { get; private set; } = true;

    public Pipe(GridCell startCell, Direction3 startDirection, Vector4 color, int maxSegments, float radius,
        GridOccupancy grid, List<InstanceData> sphereInstances)
    {
        CurrentCell = startCell;
        CurrentDirection = startDirection;
        _color = color;
        _maxSegments = maxSegments;
        _radius = radius;

        grid.Occupy(startCell);
        sphereInstances.Add(CreateSphereInstance(grid.CellToWorld(startCell)));
    }

    /// <summary>
    /// Attempts to grow one segment. Returns false once the pipe has stopped (stuck or reached
    /// its max length) so the caller can schedule a respawn.
    /// </summary>
    public bool TryGrow(GridOccupancy grid, Random rng, List<InstanceData> cylinderInstances, List<InstanceData> sphereInstances)
    {
        if (!IsAlive)
        {
            return false;
        }

        if (SegmentsGrown >= _maxSegments)
        {
            IsAlive = false;
            return false;
        }

        const float turnProbability = 0.2f;
        bool wantsTurn = rng.NextDouble() < turnProbability;

        Direction3? chosen = null;

        if (wantsTurn)
        {
            chosen = TryPerpendicular(grid, rng) ?? TryStraight(grid);
        }
        else
        {
            chosen = TryStraight(grid) ?? TryPerpendicular(grid, rng);
        }

        if (chosen is null)
        {
            IsAlive = false;
            sphereInstances.Add(CreateSphereInstance(grid.CellToWorld(CurrentCell)));
            return false;
        }

        Direction3 nextDirection = chosen.Value;
        GridCell nextCell = CurrentCell + nextDirection.ToOffset();

        grid.Occupy(nextCell);

        Vector3 startWorld = grid.CellToWorld(CurrentCell);
        Vector3 endWorld = grid.CellToWorld(nextCell);
        cylinderInstances.Add(CreateCylinderInstance(startWorld, nextDirection, grid.CellSize));

        if (nextDirection != CurrentDirection)
        {
            sphereInstances.Add(CreateSphereInstance(startWorld));
        }

        CurrentCell = nextCell;
        CurrentDirection = nextDirection;
        SegmentsGrown++;

        if (SegmentsGrown >= _maxSegments)
        {
            IsAlive = false;
            sphereInstances.Add(CreateSphereInstance(endWorld));
        }

        return IsAlive;
    }

    private Direction3? TryStraight(GridOccupancy grid)
    {
        GridCell candidateCell = CurrentCell + CurrentDirection.ToOffset();
        if (grid.IsInBounds(candidateCell) && !grid.IsOccupied(candidateCell))
        {
            return CurrentDirection;
        }

        return null;
    }

    private Direction3? TryPerpendicular(GridOccupancy grid, Random rng)
    {
        var candidates = CurrentDirection.Perpendicular().OrderBy(_ => rng.Next());
        foreach (Direction3 candidate in candidates)
        {
            GridCell candidateCell = CurrentCell + candidate.ToOffset();
            if (grid.IsInBounds(candidateCell) && !grid.IsOccupied(candidateCell))
            {
                return candidate;
            }
        }

        return null;
    }

    private InstanceData CreateCylinderInstance(Vector3 startWorld, Direction3 direction, float length)
    {
        Matrix4x4 world =
            Matrix4x4.CreateScale(_radius, _radius, length) *
            direction.GetRotation() *
            Matrix4x4.CreateTranslation(startWorld);
        return new InstanceData(world, _color);
    }

    private InstanceData CreateSphereInstance(Vector3 worldPosition)
    {
        Matrix4x4 world = Matrix4x4.CreateScale(_radius) * Matrix4x4.CreateTranslation(worldPosition);
        return new InstanceData(world, _color);
    }
}
