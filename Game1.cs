using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MinimalGame.Rendering;
using MinimalGame.Simulation;

namespace MinimalGame;

public class Game1 : Game
{
    private static readonly TimeSpan PhysicsStep = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);
    private static readonly TimeSpan SpawnInterval = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan StatsInterval = TimeSpan.FromSeconds(1);

    private const float PointerRadius = 220f;
    private const float PointerStrength = 5200f;
    private const float MinSpawnRadius = 7f;
    private const float MaxSpawnRadius = 20f;
    private const int InitialBodyCount = 160;

    private static readonly Color[] Palette =
    [
        new Color(244, 128, 116),
        new Color(246, 189, 96),
        new Color(126, 214, 160),
        new Color(112, 178, 245),
        new Color(186, 148, 250),
        new Color(240, 240, 245),
    ];

    private readonly GraphicsDeviceManager _graphics;
    private readonly PhysicsSimulation _simulation;
    private readonly WorldRenderer _renderer;
    private readonly Random _random = new(1337);

    private KeyboardState _previousKeyboard;
    private Vector2 _previousMousePosition;
    private TimeSpan _nextSpawnTime;
    private TimeSpan _nextStatsTime;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            SynchronizeWithVerticalRetrace = true,
        };

        IsFixedTimeStep = true;
        TargetElapsedTime = PhysicsStep;

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "MinimalGame";
        Window.AllowUserResizing = true;

        _simulation = new PhysicsSimulation(this);
        _renderer = new WorldRenderer(this, _simulation) { PointerRadius = PointerRadius };
        Components.Add(_simulation);
        Components.Add(_renderer);
        Services.AddService(_simulation);
    }

    protected override void Initialize()
    {
        Window.ClientSizeChanged += (_, _) => _simulation.SetBounds(GraphicsDevice.Viewport);
        _simulation.SetBounds(GraphicsDevice.Viewport);
        Reset();
        base.Initialize();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        Vector2 mousePosition = new(mouse.X, mouse.Y);

        if (
            GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed
            || keyboard.IsKeyDown(Keys.Escape)
        )
            Exit();

        if (WasPressed(keyboard, Keys.Space))
            _simulation.Enabled = !_simulation.Enabled;

        if (WasPressed(keyboard, Keys.R))
            Reset();

        if (mouse.LeftButton == ButtonState.Pressed && gameTime.TotalGameTime >= _nextSpawnTime)
        {
            Spawn(mousePosition, (mousePosition - _previousMousePosition) / (float)PhysicsStep.TotalSeconds);
            _nextSpawnTime = gameTime.TotalGameTime + SpawnInterval;
        }

        _renderer.PointerActive = mouse.RightButton == ButtonState.Pressed;
        _renderer.PointerPosition = mousePosition;

        if (_renderer.PointerActive)
        {
            bool repel = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            _simulation.ApplyRadialAcceleration(
                mousePosition,
                PointerRadius,
                repel ? -PointerStrength : PointerStrength,
                gameTime
            );
        }

        if (!_simulation.Enabled && WasPressed(keyboard, Keys.Right))
            _simulation.Update(gameTime);

        UpdateStats(gameTime);

        _previousKeyboard = keyboard;
        _previousMousePosition = mousePosition;
        base.Update(gameTime);
    }

    private void UpdateStats(GameTime gameTime)
    {
        if (gameTime.TotalGameTime < _nextStatsTime)
            return;

        Window.Title =
            $"MinimalGame | {_renderer.DrawCount} draws/s | {_simulation.StepCount} steps/s | {_simulation.Count} bodies"
            + (_simulation.Enabled ? string.Empty : " | paused")
            + (gameTime.IsRunningSlowly ? " | slow" : string.Empty);

        _renderer.ResetDrawCount();
        _simulation.ResetStepCount();
        _nextStatsTime = gameTime.TotalGameTime + StatsInterval;
    }

    private void Reset()
    {
        _simulation.Clear();

        Viewport viewport = GraphicsDevice.Viewport;
        float pegSpacing = viewport.Width / 6f;

        for (int row = 0; row < 2; row++)
        {
            float y = viewport.Height * (0.45f + row * 0.18f);
            float offset = row % 2 == 0 ? 0f : pegSpacing * 0.5f;

            for (float x = pegSpacing * 0.5f + offset; x < viewport.Width; x += pegSpacing)
                _simulation.Add(Body.Static(new Vector2(x, y), 26f, 0.6f, new Color(52, 58, 76)));
        }

        for (int i = 0; i < InitialBodyCount; i++)
        {
            float x = MathHelper.Lerp(40f, viewport.Width - 40f, _random.NextSingle());
            float y = MathHelper.Lerp(40f, viewport.Height * 0.3f, _random.NextSingle());
            Spawn(new Vector2(x, y), Vector2.Zero);
        }
    }

    private void Spawn(Vector2 position, Vector2 velocity)
    {
        float radius = MathHelper.Lerp(MinSpawnRadius, MaxSpawnRadius, _random.NextSingle());
        Color tint = Palette[_random.Next(Palette.Length)];
        _simulation.Add(Body.Circle(position, velocity, radius, 0.001f, 0.55f, tint));
    }

    private bool WasPressed(KeyboardState keyboard, Keys key) =>
        keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
}
