using UnityEngine;

[CreateAssetMenu(fileName = "New Unlock", menuName = "White Knuckle/Progression/Unlock")]
public class ProgressionUnlock : ScriptableObject
{
	public enum RequirementType
	{
		experience,
		achievement,
		stat,
		flag,
		gamemodeCompletion
	}

	public string id;

	public RequirementType requirement;

	public int unlockExperience;

	public string unlockAchievement;

	public string unlockFlag;

	public string statName;

	public bool upgradeOldStat;

	public string upgradeOldStatID;

	public M_Gamemode completionCheckGamemode;

	public int statRequirement;

	public bool state;

	[Header("Unlock Details")]
	public Sprite unlockIcon;

	public string unlockTitle;

	[TextArea]
	public string unlockDescription;

	[TextArea]
	public string unlockLogDescription;

	public string unlockHint;

	public Color glowColor = Color.clear;

	public bool showProgression;

	public string progressionString = "used";

	private float lastProgress;

	public AudioClip unlockClip;

	public bool CheckUnlock()
	{
		if (SettingsManager.settings.unlockAll || CL_GameManager.gamemode.IsCompetitive())
		{
			return true;
		}
		if (requirement == RequirementType.experience)
		{
			if (CL_ProgressionManager.playerExperience >= unlockExperience)
			{
				state = CL_ProgressionManager.playerExperience >= unlockExperience;
			}
		}
		else if (requirement == RequirementType.achievement)
		{
			state = CL_AchievementManager.GetAchievementValue(unlockAchievement);
		}
		else if (requirement == RequirementType.stat)
		{
			state = StatManager.GetTotalStatisticInt(statName) >= statRequirement;
		}
		else if (requirement == RequirementType.flag)
		{
			state = StatManager.saveData.GetFlagState(unlockFlag);
		}
		else if (requirement == RequirementType.gamemodeCompletion)
		{
			state = completionCheckGamemode.HasBeatGamemode();
		}
		if (CL_GameManager.gMan != null)
		{
			CL_GameManager.SetGameFlag("unlock_" + base.name, state);
		}
		return state;
	}

	public void TryUpgrade()
	{
		if (upgradeOldStat && !StatManager.HasGlobalStat(statName))
		{
			if (StatManager.GetTotalStatisticInt(upgradeOldStatID) > 0)
			{
				Debug.Log("Upgrading an old stat!");
				StatManager.saveData.gameStats.UpdateStatistic(statName, StatManager.GetTotalStatisticInt(upgradeOldStatID), StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Add);
			}
			else
			{
				StatManager.saveData.gameStats.UpdateStatistic(statName, 0, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Add);
			}
		}
	}

	public float GetLastProgress()
	{
		return lastProgress;
	}

	public float GetProgress()
	{
		if (requirement == RequirementType.stat)
		{
			lastProgress = (float)StatManager.GetTotalStatisticInt(statName) / (float)statRequirement;
			return lastProgress;
		}
		return 1f;
	}

	public string GetProgressString()
	{
		return $"{StatManager.GetTotalStatisticInt(statName)}/{statRequirement}";
	}
}
