using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MGLib.Input;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using XnaMat = Microsoft.Xna.Framework.Matrix;
using XnaVec3 = Microsoft.Xna.Framework.Vector3;
using System;

namespace SpaceRace.Rendering;

public sealed class Camera(GraphicsDevice gd, float fovDegrees = 75f)
{
	public enum Mode { Chase, FirstPerson }

	public Mode CurrentMode { get; private set; } = Mode.Chase;
	public XnaMat View { get; private set; }
	public XnaMat Projection { get; private set; } = XnaMat.CreatePerspectiveFieldOfView(
					MathHelper.ToRadians(fovDegrees),
					gd.Viewport.AspectRatio,
					0.1f,
					2000f);
	public XnaVec3 Position { get; private set; }

	private XnaVec3 _smoothedEye;
	private XnaVec3 _smoothedTarget;
	private bool _smoothInitialized;

	public void HandleInput(InputManager input)
	{
		if (input.Keyboard.WasKeyJustPressed(Keys.C)) Toggle();
		if (input.Gamepads[0].IsConnected && input.Gamepads[0].WasButtonJustPressed(Buttons.Y)) Toggle();
	}

	public void Toggle()
	{
		CurrentMode = CurrentMode == Mode.Chase ? Mode.FirstPerson : Mode.Chase;
		_smoothInitialized = false;
	}

	public void Update(NumVec3 shipPosition, NumQuat shipOrientation, float dt)
	{
		XnaVec3 forward = MathHelpers.LocalForward(shipOrientation).ToXna();
		XnaVec3 up = MathHelpers.LocalUp(shipOrientation).ToXna();
		XnaVec3 shipPos = shipPosition.ToXna();

		XnaVec3 eye, target;
		if (CurrentMode == Mode.Chase)
		{
			eye = shipPos - forward * 6f + up * 3f;
			target = shipPos + forward * 30f + up * 2f;
		}
		else
		{
			eye = shipPos + forward * 3f + up * 0.3f;
			target = eye + forward * 10f;
		}

		if (!_smoothInitialized)
		{
			_smoothedEye = eye;
			_smoothedTarget = target;
			_smoothInitialized = true;
		}
		else
		{
			float smooth = CurrentMode == Mode.Chase ? 1f - MathF.Exp(-dt * 8f) : 1f;
			_smoothedEye = XnaVec3.Lerp(_smoothedEye, eye, smooth);
			_smoothedTarget = XnaVec3.Lerp(_smoothedTarget, target, smooth);
		}

		Position = _smoothedEye;
		View = XnaMat.CreateLookAt(_smoothedEye, _smoothedTarget, up);
	}

	public void OnResize(GraphicsDevice gd, float fovDegrees = 75f)
	{
		Projection = XnaMat.CreatePerspectiveFieldOfView(
				MathHelper.ToRadians(fovDegrees),
				gd.Viewport.AspectRatio,
				0.1f,
				2000f);
	}
}
