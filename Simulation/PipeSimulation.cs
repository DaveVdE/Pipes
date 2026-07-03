using Pipes.Geometry;

namespace Pipes.Simulation;

internal sealed class PipeSimulation
{
    private const float BaseGrowthInterval = 0.06f;
    private const float RespawnDelayMin = 0.3f;
    private const float RespawnDelayMax = 1.0f;
    private const float ResetInterval = 60f;
    private const int MinSegments = 40;
    private const int MaxSegments = 140;
    private const int MaxSpawnAttempts = 64;

    private readonly GridOccupancy _grid;
    private readonly Random _rng = new();
    private readonly float _pipeRadius;
    private readonly int _targetPipeCount;
    private readonly float _growthInterval;

    private readonly List<Pipe> _pipes = new();
    private readonly List<float> _pendingRespawnDelays = new();

    private float _growthTimer;
    private float _resetTimer;

    public List<InstanceData> CylinderInstances { get; private set; } = new();
    public List<InstanceData> SphereInstances { get; private set; } = new();

    /// <param name="growthSpeedPercent">100 = default pace, 50 = half speed, 300 = 3x speed.</param>
    public PipeSimulation(GridOccupancy grid, float pipeRadius, int targetPipeCount, int growthSpeedPercent = 100)
    {
        _grid = grid;
        _pipeRadius = pipeRadius;
        _targetPipeCount = targetPipeCount;
        _growthInterval = BaseGrowthInterval / (growthSpeedPercent / 100f);

        for (int i = 0; i < _targetPipeCount; i++)
        {
            SpawnPipe();
        }
    }

    public void Update(float deltaTime)
    {
        _resetTimer += deltaTime;
        if (_resetTimer >= ResetInterval)
        {
            ResetScene();
            return;
        }

        for (int i = _pendingRespawnDelays.Count - 1; i >= 0; i--)
        {
            float remaining = _pendingRespawnDelays[i] - deltaTime;
            if (remaining <= 0f)
            {
                _pendingRespawnDelays.RemoveAt(i);
                SpawnPipe();
            }
            else
            {
                _pendingRespawnDelays[i] = remaining;
            }
        }

        _growthTimer += deltaTime;
        while (_growthTimer >= _growthInterval)
        {
            _growthTimer -= _growthInterval;
            GrowAllPipes();
        }
    }

    private void GrowAllPipes()
    {
        for (int i = _pipes.Count - 1; i >= 0; i--)
        {
            Pipe pipe = _pipes[i];
            bool stillAlive = pipe.TryGrow(_grid, _rng, CylinderInstances, SphereInstances);
            if (!stillAlive)
            {
                _pipes.RemoveAt(i);
                float delay = RespawnDelayMin + (float)_rng.NextDouble() * (RespawnDelayMax - RespawnDelayMin);
                _pendingRespawnDelays.Add(delay);
            }
        }
    }

    private void SpawnPipe()
    {
        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            GridCell cell = _grid.RandomCell(_rng);
            if (_grid.IsOccupied(cell))
            {
                continue;
            }

            Direction3 direction = Direction3Extensions.All[_rng.Next(Direction3Extensions.All.Length)];
            int maxSegments = _rng.Next(MinSegments, MaxSegments + 1);
            var pipe = new Pipe(cell, direction, PipePalette.Random(_rng), maxSegments, _pipeRadius, _grid, SphereInstances);
            _pipes.Add(pipe);
            return;
        }
    }

    private void ResetScene()
    {
        _resetTimer = 0f;
        _growthTimer = 0f;
        _pipes.Clear();
        _pendingRespawnDelays.Clear();
        _grid.Clear();
        CylinderInstances = new List<InstanceData>();
        SphereInstances = new List<InstanceData>();

        for (int i = 0; i < _targetPipeCount; i++)
        {
            SpawnPipe();
        }
    }
}
