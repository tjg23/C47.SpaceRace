using Microsoft.Xna.Framework;

namespace MGLib.Input;

public class InputManager
{
	/// <summary>
	/// Gets the state information of keyboard input.
	/// </summary>
	public KeyboardInfo Keyboard { get; private set; }

	/// <summary>
	/// Gets the state information of mouse input.
	/// </summary>
	public MouseInfo Mouse { get; private set; }

	/// <summary>
	/// Gets the state information of a gamepad.
	/// </summary>
	public GamepadInfo[] Gamepads { get; private set; }

	/// <summary>
	/// Creates a new InputManager.
	/// </summary>
	public InputManager()
	{
		Keyboard = new KeyboardInfo();
		Mouse = new MouseInfo();

		Gamepads = new GamepadInfo[4];
		for (int i = 0; i < 4; i++)
		{
			Gamepads[i] = new GamepadInfo((PlayerIndex)i);
		}
	}

	/// <summary>
	/// Updates the state information for the keyboard and mouse inputs.
	/// </summary>
	/// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
	public void Update(GameTime gameTime)
	{
		Keyboard.Update();
		Mouse.Update();

		for (int i = 0; i < 4; i++)
		{
			Gamepads[i].Update(gameTime);
		}
	}
}

