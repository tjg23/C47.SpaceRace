using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace SpaceRace.UI;

public sealed class Hud(ContentManager content)
{
	private readonly SpriteFont _font = content.Load<SpriteFont>("HudFont");

	public void Draw(SpriteBatch batch, RaceState state, Course.Course course)
	{
		batch.Begin();

		string timeText = $"TIME  {FormatTime(state.Elapsed)}";
		string hitText = $"HIT   {course.RingsHit} / {course.Rings.Count}";
		string missText = $"MISS  {course.RingsMissed}";
		string targetText = course.IsFinished
				? "FINISHED"
				: $"NEXT  RING {course.CurrentIndex + 1}";

		DrawShadowed(batch, timeText, new Vector2(20, 20), Color.White);
		DrawShadowed(batch, hitText, new Vector2(20, 48), Color.LightGreen);
		DrawShadowed(batch, missText, new Vector2(20, 72), course.RingsMissed > 0 ? Color.OrangeRed : Color.LightGray);
		DrawShadowed(batch, targetText, new Vector2(20, 100), Color.Gold);

		if (state.Finished)
		{
			string line1 = "RACE COMPLETE";
			string line2 = $"SCORE  {state.FinalScore}";
			string line3 = $"TIME   {FormatTime(state.Elapsed)}";
			string line4 = $"HITS   {course.RingsHit}    MISS  {course.RingsMissed}";

			Vector2 centre = new(batch.GraphicsDevice.Viewport.Width * 0.5f,
													 batch.GraphicsDevice.Viewport.Height * 0.5f - 40);

			DrawCentered(batch, line1, centre + new Vector2(0, 0), Color.Cyan, 1.4f);
			DrawCentered(batch, line2, centre + new Vector2(0, 40), Color.Gold, 1.2f);
			DrawCentered(batch, line3, centre + new Vector2(0, 74), Color.White, 1f);
			DrawCentered(batch, line4, centre + new Vector2(0, 100), Color.White, 1f);
			DrawCentered(batch, "Press R to restart, Esc to quit",
					centre + new Vector2(0, 140), Color.LightGray, 0.8f);
		}

		batch.End();
	}

	private void DrawShadowed(SpriteBatch batch, string text, Vector2 pos, Color color)
	{
		batch.DrawString(_font, text, pos + new Vector2(2, 2), Color.Black * 0.7f);
		batch.DrawString(_font, text, pos, color);
	}

	private void DrawCentered(SpriteBatch batch, string text, Vector2 pos, Color color, float scale)
	{
		Vector2 size = _font.MeasureString(text) * scale;
		Vector2 origin = size * 0.5f;
		batch.DrawString(_font, text, pos + new Vector2(2, 2), Color.Black * 0.7f,
				0f, _font.MeasureString(text) * 0.5f, scale, SpriteEffects.None, 0f);
		batch.DrawString(_font, text, pos, color,
				0f, _font.MeasureString(text) * 0.5f, scale, SpriteEffects.None, 0f);
	}

	private static string FormatTime(TimeSpan t)
	{
		int minutes = (int)t.TotalMinutes;
		int seconds = t.Seconds;
		int millis = t.Milliseconds;
		return $"{minutes:D2}:{seconds:D2}.{millis / 10:D2}";
	}
}
