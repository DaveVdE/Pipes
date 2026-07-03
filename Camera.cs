using System.Numerics;

namespace Pipes;

internal sealed class Camera
{
    /// <summary>The point the camera looks at (typically the pipe grid's center).</summary>
    public Vector3 Center { get; set; } = Vector3.Zero;

    /// <summary>Elliptical orbit radii along the two in-plane axes, before tilting.</summary>
    public float RadiusX { get; set; } = 20f;
    public float RadiusZ { get; set; } = 20f;

    /// <summary>
    /// Mean elevation of the orbit above <see cref="Center"/>. Since the tilted orbit swings
    /// <c>Β±RadiusX * sin(TiltDegrees)</c> above/below this value, keep it smaller than that swing
    /// so the camera actually dips below the horizon (Center.Y) for part of every orbit.
    /// </summary>
    public float Elevation { get; set; } = 4f;

    /// <summary>How much the orbit plane is tilted (around Z), in degrees. 0 = flat/level orbit.</summary>
    public float TiltDegrees { get; set; } = 18f;

    /// <summary>Shifts the orbit's center away from <see cref="Center"/> so it isn't perfectly centered on the scene.</summary>
    public Vector3 OrbitOffset { get; set; } = Vector3.Zero;

    public float OrbitSpeedRadiansPerSecond { get; set; } = 0.08f;

    private float _elapsedSeconds;

    public Vector3 Eye { get; private set; }

    public void Update(float deltaTime)
    {
        _elapsedSeconds += deltaTime;

        float angle = _elapsedSeconds * OrbitSpeedRadiansPerSecond;
        Vector3 local = new(MathF.Sin(angle) * RadiusX, 0f, MathF.Cos(angle) * RadiusZ);

        // Tilting the ellipse around Z bleeds part of the X displacement into Y,
        // producing a slanted orbit plane instead of a flat, level one.
        float tiltRadians = TiltDegrees * MathF.PI / 180f;
        Vector3 tilted = Vector3.Transform(local, Matrix4x4.CreateRotationZ(tiltRadians));

        Vector3 orbitCenter = Center + OrbitOffset;
        Eye = orbitCenter + tilted + new Vector3(0f, Elevation, 0f);
    }

    public Matrix4x4 GetViewProjection(float aspectRatio)
    {
        Matrix4x4 view = Matrix4x4.CreateLookAt(Eye, Center, Vector3.UnitY);
        Matrix4x4 proj = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4, aspectRatio, 0.1f, 500f);
        return view * proj;
    }
}
