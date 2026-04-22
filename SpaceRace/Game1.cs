using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MGLib;
using SpaceRace.Entities;
using SpaceRace.Physics;
using SpaceRace.Rendering;
using SpaceRace.UI;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;

namespace SpaceRace;

public class Game1 : Core
{
    private PhysicsWorld _physics = null!;
    private Ship _ship = null!;
    private Course.Course _course = null!;
    private Camera _camera = null!;
    private Skybox _skybox = null!;
    private Hud _hud = null!;
    private RaceState _race = null!;

    public Game1() : base("The Great Space Race", 1280, 720, fullScreen: false)
    {
    }

    protected override void Initialize()
    {
        base.Initialize();
        Graphics.PreferredBackBufferWidth = 1280;
        Graphics.PreferredBackBufferHeight = 720;
        Graphics.ApplyChanges();

        IsMouseVisible = true;

        _physics = new PhysicsWorld();
        _ship = new Ship(_physics, GraphicsDevice,
            initialPosition: new NumVec3(0, 0, 0),
            initialOrientation: NumQuat.Identity);
        _course = new Course.Course(_physics, GraphicsDevice);
        _camera = new Camera(GraphicsDevice);
        _race = new RaceState();
    }

    protected override void LoadContent()
    {
        _skybox = new Skybox(GraphicsDevice);
        _hud = new Hud(Content);
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _camera.HandleInput(Input);

        if (Input.Keyboard.WasKeyJustPressed(Keys.R))
        {
            Restart();
            return;
        }

        if (!_race.Finished)
        {
            _ship.ApplyControls(Input, dt);
        }

        _physics.Step(dt);

        var shipPose = _ship.Pose;
        _course.Update(shipPose.Position.ToXna(), _physics);

        if (!_race.Finished)
        {
            _race.Update(gameTime.ElapsedGameTime);
            if (_course.IsFinished)
                _race.Finish(_course.RingsHit, _course.RingsMissed);
        }

        _camera.Update(shipPose.Position, shipPose.Orientation, dt);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        _skybox.Draw(GraphicsDevice, _camera.View, _camera.Projection, _camera.Position);

        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        GraphicsDevice.BlendState = BlendState.Opaque;

        _course.Draw(_camera.View, _camera.Projection);
        _ship.Draw(_camera.View, _camera.Projection);

        _hud.Draw(SpriteBatch, _race, _course);

        // SpriteBatch leaves these on states that break 3D drawing. Restore.
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        GraphicsDevice.BlendState = BlendState.Opaque;

        base.Draw(gameTime);
    }

    private void Restart()
    {
        _ship.Dispose();
        _course.Dispose();
        _skybox.Dispose();
        _physics.Dispose();

        _physics = new PhysicsWorld();
        _ship = new Ship(_physics, GraphicsDevice,
            initialPosition: new NumVec3(0, 0, 0),
            initialOrientation: NumQuat.Identity);
        _course = new Course.Course(_physics, GraphicsDevice);
        _skybox = new Skybox(GraphicsDevice);
        _race = new RaceState();
        _camera.Toggle(); _camera.Toggle(); // reset smoothing via toggle twice
    }

    protected override void UnloadContent()
    {
        _ship.Dispose();
        _course.Dispose();
        _skybox.Dispose();
        _physics.Dispose();
        base.UnloadContent();
    }
}
