using Microsoft.Xna.Framework;

namespace MinimalGame.Simulation;

public struct Body
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Radius;
    public float InverseMass;
    public float Restitution;
    public Color Tint;

    public readonly BoundingSphere Bounds => new(new Vector3(Position, 0f), Radius);

    public readonly bool IsStatic => InverseMass <= 0f;

    public static Body Circle(
        Vector2 position,
        Vector2 velocity,
        float radius,
        float density,
        float restitution,
        Color tint
    ) =>
        new()
        {
            Position = position,
            Velocity = velocity,
            Radius = radius,
            InverseMass = 1f / (density * MathHelper.Pi * radius * radius),
            Restitution = restitution,
            Tint = tint,
        };

    public static Body Static(Vector2 position, float radius, float restitution, Color tint) =>
        new()
        {
            Position = position,
            Radius = radius,
            InverseMass = 0f,
            Restitution = restitution,
            Tint = tint,
        };
}
