using System;

namespace SpaceRace;

public sealed class RaceState
{
	public TimeSpan Elapsed { get; private set; }
	public bool Finished { get; private set; }
	public int FinalScore { get; private set; }

	// Scoring constants — tuned so skipping a ring never scores higher than flying through it.
	public const float ParTimeSeconds = 90f;
	public const int PerRingBonus = 1000;
	public const int MissPenalty = 1500;
	public const int TimeBonusPerSecond = 10;

	public void Update(TimeSpan elapsedGameTime)
	{
		if (!Finished) Elapsed += elapsedGameTime;
	}

	public void Finish(int ringsHit, int ringsMissed)
	{
		if (Finished) return;
		Finished = true;

		float seconds = MathF.Min((float)Elapsed.TotalSeconds, ParTimeSeconds * 2f);
		int timeBonus = (int)(MathF.Max(0f, ParTimeSeconds - seconds) * TimeBonusPerSecond);
		FinalScore = ringsHit * PerRingBonus + timeBonus - ringsMissed * MissPenalty;
	}
}
