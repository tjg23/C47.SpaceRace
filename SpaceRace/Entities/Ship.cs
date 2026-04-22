using BepuPhysics;
using BepuPhysics.Collidables;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MGLib.Input;
using SpaceRace.Physics;
using SpaceRace.Rendering;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using Mesh = SpaceRace.Rendering.Mesh;
using System;

namespace SpaceRace.Entities;

public sealed class Ship : IDisposable
{
	private readonly PhysicsWorld _physics;
	private readonly BodyHandle _handle;
	private readonly Mesh _mesh;
	private readonly BasicEffect _effect;

	// Per-second force magnitudes (converted to per-frame impulse by scaling by dt).
	private const float ThrustForward = 2400f;
	private const float ThrustReverse = 1800f;
	private const float TorqueYaw = 1400f;
	private const float TorquePitch = 1400f;
	private const float TorqueRoll = 1400f;

	public const float ShipMass = 300f;
	public static readonly Vector3 ShipSize = new(3f, 2f, 6f);

	public BodyHandle Handle => _handle;
	public RigidPose Pose => _physics.Simulation.Bodies[_handle].Pose;

	public Ship(PhysicsWorld physics, GraphicsDevice gd, NumVec3 initialPosition, NumQuat initialOrientation)
	{
		_physics = physics;

		var box = new Box(ShipSize.X, ShipSize.Y, ShipSize.Z);
		var inertia = box.ComputeInertia(ShipMass);
		var shapeIndex = physics.Simulation.Shapes.Add(box);

		var desc = BodyDescription.CreateDynamic(
				new RigidPose(initialPosition, initialOrientation),
				inertia,
				new CollidableDescription(shapeIndex, 0.1f),
				new BodyActivityDescription(0.01f));

		_handle = physics.Simulation.Bodies.Add(desc);
		physics.Tags.Allocate(_handle) = new RingTag(RingKind.None, 0);

		_mesh = Primitives.BuildBox(gd, ShipSize.X, ShipSize.Y, ShipSize.Z, Color.LightSteelBlue);
		_effect = new BasicEffect(gd)
		{
			VertexColorEnabled = true,
			LightingEnabled = true,
			PreferPerPixelLighting = false,
		};
		_effect.EnableDefaultLighting();
	}

	public void ApplyControls(InputManager input, float dt)
	{
		KeyboardInfo kb = input.Keyboard;
		GamepadInfo gp = input.Gamepads[0];

		float thrust = 0f;
		if (kb.IsKeyDown(Keys.Up)) thrust += 1f;
		if (kb.IsKeyDown(Keys.Down)) thrust -= 1f;
		if (gp.IsConnected) thrust += gp.RightTrigger - gp.LeftTrigger;
		thrust = MathHelper.Clamp(thrust, -1f, 1f);

		float yaw = 0f, pitch = 0f, roll = 0f;
		if (kb.IsKeyDown(Keys.A)) yaw -= 1f;
		if (kb.IsKeyDown(Keys.D)) yaw += 1f;
		if (kb.IsKeyDown(Keys.W)) pitch += 1f;
		if (kb.IsKeyDown(Keys.S)) pitch -= 1f;
		if (kb.IsKeyDown(Keys.Q)) roll -= 1f;
		if (kb.IsKeyDown(Keys.E)) roll += 1f;

		if (gp.IsConnected)
		{
			yaw += gp.LeftThumbStick.X;
			pitch += gp.LeftThumbStick.Y;
			roll += gp.RightThumbStick.X;
		}

		yaw = MathHelper.Clamp(yaw, -1f, 1f);
		pitch = MathHelper.Clamp(pitch, -1f, 1f);
		roll = MathHelper.Clamp(roll, -1f, 1f);

		var bodyRef = _physics.Simulation.Bodies[_handle];
		var orientation = bodyRef.Pose.Orientation;
		NumVec3 forward = MathHelpers.LocalForward(orientation);
		NumVec3 up = MathHelpers.LocalUp(orientation);
		NumVec3 right = MathHelpers.LocalRight(orientation);

		float magnitude = thrust >= 0f ? ThrustForward : ThrustReverse;
		NumVec3 linearImpulse = forward * (thrust * magnitude * dt);

		NumVec3 torque =
				up * (yaw * TorqueYaw * dt) +
				right * (pitch * TorquePitch * dt) +
				forward * (-roll * TorqueRoll * dt);

		if (linearImpulse.LengthSquared() > 0f || torque.LengthSquared() > 0f)
		{
			bodyRef.Awake = true;
		}
		if (linearImpulse.LengthSquared() > 0f)
		{
			bodyRef.ApplyLinearImpulse(in linearImpulse);
		}
		if (torque.LengthSquared() > 0f)
		{
			bodyRef.ApplyAngularImpulse(in torque);
		}
	}

	public void Draw(Matrix view, Matrix projection)
	{
		var pose = Pose;
		_effect.World = MathHelpers.WorldMatrix(pose.Position, pose.Orientation);
		_effect.View = view;
		_effect.Projection = projection;
		_mesh.Draw(_effect.GraphicsDevice, _effect);
	}

	public void Dispose()
	{
		_mesh.Dispose();
		_effect.Dispose();
	}
}
