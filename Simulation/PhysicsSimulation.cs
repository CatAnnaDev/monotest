using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MinimalGame.Simulation;

public sealed class PhysicsSimulation : GameComponent
{
    private const float LinearDamping = 0.9992f;
    private const float TangentFriction = 0.97f;
    private const float MinimumSeparation = 1e-6f;

    private Body[] _bodies = new Body[256];
    private float[] _sweepKeys = new float[256];
    private int[] _sweepOrder = new int[256];
    private int _count;

    public PhysicsSimulation(Game game)
        : base(game) { }

    public Vector2 Gravity = new(0f, 1600f);
    public BoundingBox Bounds;

    public int Count => _count;

    public int StepCount { get; private set; }

    public ReadOnlySpan<Body> Bodies => _bodies.AsSpan(0, _count);

    public void Clear()
    {
        _count = 0;
        StepCount = 0;
    }

    public void ResetStepCount() => StepCount = 0;

    public void Add(in Body body)
    {
        if (_count == _bodies.Length)
        {
            int capacity = _bodies.Length * 2;
            Array.Resize(ref _bodies, capacity);
            _sweepKeys = new float[capacity];
            _sweepOrder = new int[capacity];
        }

        _bodies[_count++] = body;
    }

    public void SetBounds(Viewport viewport) =>
        Bounds = new BoundingBox(Vector3.Zero, new Vector3(viewport.Width, viewport.Height, 0f));

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Integrate(dt);
        ResolveContacts();
        ResolveBounds();
        StepCount++;
    }

    public void ApplyRadialAcceleration(Vector2 center, float radius, float strength, GameTime gameTime)
    {
        float velocityChange = strength * (float)gameTime.ElapsedGameTime.TotalSeconds;
        BoundingSphere influence = new(new Vector3(center, 0f), radius);

        for (int i = 0; i < _count; i++)
        {
            ref Body body = ref _bodies[i];
            if (body.IsStatic || !influence.Intersects(body.Bounds))
                continue;

            Vector2 delta = center - body.Position;
            float distance = delta.Length();
            if (distance <= MinimumSeparation)
                continue;

            float falloff = 1f - MathHelper.Clamp(distance / radius, 0f, 1f);
            body.Velocity += delta * (velocityChange * falloff / distance);
        }
    }

    private void Integrate(float dt)
    {
        Vector2 gravityStep = Gravity * dt;

        for (int i = 0; i < _count; i++)
        {
            ref Body body = ref _bodies[i];
            if (body.IsStatic)
                continue;

            body.Velocity = (body.Velocity + gravityStep) * LinearDamping;
            body.Position += body.Velocity * dt;
        }
    }

    private void ResolveContacts()
    {
        if (_count < 2)
            return;

        for (int i = 0; i < _count; i++)
        {
            _sweepKeys[i] = _bodies[i].Position.X - _bodies[i].Radius;
            _sweepOrder[i] = i;
        }

        Array.Sort(_sweepKeys, _sweepOrder, 0, _count);

        for (int a = 0; a < _count; a++)
        {
            int indexA = _sweepOrder[a];
            float sweepEnd = _bodies[indexA].Position.X + _bodies[indexA].Radius;

            for (int b = a + 1; b < _count && _sweepKeys[b] <= sweepEnd; b++)
                ResolvePair(indexA, _sweepOrder[b]);
        }
    }

    private void ResolvePair(int indexA, int indexB)
    {
        ref Body a = ref _bodies[indexA];
        ref Body b = ref _bodies[indexB];

        float inverseMassSum = a.InverseMass + b.InverseMass;
        if (inverseMassSum <= 0f || !a.Bounds.Intersects(b.Bounds))
            return;

        Vector2 delta = b.Position - a.Position;
        float distance = delta.Length();
        if (distance <= MinimumSeparation)
            return;

        Vector2 normal = delta / distance;

        Vector2 correction = normal * ((a.Radius + b.Radius - distance) / inverseMassSum);
        a.Position -= correction * a.InverseMass;
        b.Position += correction * b.InverseMass;

        float normalVelocity = Vector2.Dot(b.Velocity - a.Velocity, normal);
        if (normalVelocity >= 0f)
            return;

        float restitution = MathF.Min(a.Restitution, b.Restitution);
        Vector2 impulse = normal * (-(1f + restitution) * normalVelocity / inverseMassSum);
        a.Velocity -= impulse * a.InverseMass;
        b.Velocity += impulse * b.InverseMass;
    }

    private void ResolveBounds()
    {
        Vector3 min = Bounds.Min;
        Vector3 max = Bounds.Max;

        for (int i = 0; i < _count; i++)
        {
            ref Body body = ref _bodies[i];
            if (body.IsStatic)
                continue;

            float radius = body.Radius;
            Vector2 clamped = new(
                MathHelper.Clamp(body.Position.X, min.X + radius, max.X - radius),
                MathHelper.Clamp(body.Position.Y, min.Y + radius, max.Y - radius)
            );

            if (clamped.X != body.Position.X)
                Bounce(ref body, clamped.X < body.Position.X ? Vector2.UnitX : -Vector2.UnitX);

            if (clamped.Y != body.Position.Y)
                Bounce(ref body, clamped.Y < body.Position.Y ? Vector2.UnitY : -Vector2.UnitY);

            body.Position = clamped;
        }
    }

    private static void Bounce(ref Body body, Vector2 outwardNormal)
    {
        float outwardSpeed = Vector2.Dot(body.Velocity, outwardNormal);
        if (outwardSpeed <= 0f)
            return;

        Vector2 normalVelocity = outwardNormal * outwardSpeed;
        Vector2 tangentVelocity = body.Velocity - normalVelocity;
        body.Velocity = tangentVelocity * TangentFriction - normalVelocity * body.Restitution;
    }
}
