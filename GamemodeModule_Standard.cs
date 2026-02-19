using System;

[Serializable]
public class GamemodeModule_Standard : GamemodeModule
{
	public float winScoreMultiplier = 5f;

	public override void OnFinish(bool hasFinished)
	{
	}

	public override float GetScore(bool hasFinished = false)
	{
		float num = CL_GameManager.gMan.GetPlayerBestTravelDistance() * CL_GameManager.gMan.GetPlayerTravelSpeed();
		if (hasFinished)
		{
			num *= winScoreMultiplier;
		}
		return (float)Math.Round(num, 2, MidpointRounding.AwayFromZero);
	}
}
