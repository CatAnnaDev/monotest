using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MinimalGame.Simulation;

namespace MinimalGame.Rendering;

public sealed class WorldRenderer : DrawableGameComponent
{
    private const int CircleTextureDiameter = 128;
    private const float TextureRadius = CircleTextureDiameter * 0.5f;

    private static readonly Color Background = new(18, 20, 28);
    private static readonly Color PauseOverlay = new(0, 0, 0, 90);
    private static readonly Color PointerRingTint = new(120, 200, 255, 70);
    private static readonly Vector2 Origin = new(TextureRadius, TextureRadius);

    private readonly PhysicsSimulation _simulation;

    private SpriteBatch _spriteBatch;
    private Texture2D _circle;
    private Texture2D _ring;
    private Texture2D _pixel;

    public WorldRenderer(Game game, PhysicsSimulation simulation)
        : base(game) => _simulation = simulation;

    public Vector2 PointerPosition;
    public float PointerRadius;
    public bool PointerActive;

    public int DrawCount { get; private set; }

    public void ResetDrawCount() => DrawCount = 0;

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _circle = Textures.CreateCircle(GraphicsDevice, CircleTextureDiameter);
        _ring = Textures.CreateRing(GraphicsDevice, CircleTextureDiameter, 2.5f);
        _pixel = Textures.CreatePixel(GraphicsDevice);
        base.LoadContent();
    }

    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Background);
        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);

        foreach (ref readonly Body body in _simulation.Bodies)
            _spriteBatch.Draw(
                _circle,
                body.Position,
                null,
                body.Tint,
                0f,
                Origin,
                body.Radius / TextureRadius,
                SpriteEffects.None,
                0f
            );

        if (PointerActive)
            _spriteBatch.Draw(
                _ring,
                PointerPosition,
                null,
                PointerRingTint,
                0f,
                Origin,
                PointerRadius / TextureRadius,
                SpriteEffects.None,
                0f
            );

        if (!_simulation.Enabled)
        {
            Viewport viewport = GraphicsDevice.Viewport;
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), PauseOverlay);
            _spriteBatch.Draw(_pixel, new Rectangle(24, 24, 8, 28), Color.White);
            _spriteBatch.Draw(_pixel, new Rectangle(40, 24, 8, 28), Color.White);
        }

        _spriteBatch.End();
        DrawCount++;
        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _spriteBatch?.Dispose();
            _circle?.Dispose();
            _ring?.Dispose();
            _pixel?.Dispose();
        }

        base.Dispose(disposing);
    }
}
