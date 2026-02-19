using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sirenix.Utilities;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

[CreateAssetMenu(fileName = "New Gamemode", menuName = "White Knuckle/Gamemode")]
public class M_Gamemode : ScriptableObject, WorldGenerator
{
	[Serializable]
	public class SpawnItem
	{
		public string itemid;

		public Vector2 position;
	}

	public enum GameType
	{
		standard,
		playlist,
		shuffledPlaylist,
		endlessPlaylist,
		single
	}

	public enum TimeScoreMeasure
	{
		milliseconds,
		seconds,
		minutes,
		hours
	}

	public string gamemodeName;

	public bool useCustomCapsuleName;

	public string capsuleName;

	[SerializeReference]
	public GamemodeModule gamemodeModule;

	public GameType modeType;

	public string introText;

	[TextArea(8, 10)]
	public string modeDescription;

	[Header("Mode Customization")]
	public List<GameObject> gamemodeObjects;

	public List<SpawnItem> startItems;

	public bool timeGoal;

	public bool allowAchievements = true;

	public bool allowHeightAchievements = true;

	private List<GameObject> spawnedObjects;

	public string gamemodeScene = "Game-Main";

	[Space(5f)]
	public bool isEndless;

	public bool hasRevives = true;

	public bool hasPerks = true;

	public bool baseGamemode = true;

	[Space(5f)]
	public bool allowCheats = true;

	public bool allowCheatedScores;

	public bool saveRoaches = true;

	public bool forceStartingRoaches;

	public int startingRoaches;

	public int competitiveStartingRoaches = 50;

	[Header("Gamemode Flags")]
	public string roachBankID = "standard-bank";

	public bool showBankAmount = true;

	public List<string> modeTags;

	public List<M_Level> playlistLevels;

	public List<M_Region> regions;

	public int levelsToGenerate = 4;

	public bool allowHardmode = true;

	public bool allowIronKnuckle = true;

	public bool allowCompetitive;

	public float gooSpeedMult = 1f;

	public float gooSpeedIncreaseMult = 1f;

	public Sprite capsuleArt;

	public Sprite screenArt;

	public UnityEngine.Color gamemodeColor;

	public UI_GamemodeScreen_Panel gamemodePanel;

	public Sprite roachEndSprite;

	public AudioClip startSound;

	public float startSoundVolume = 0.4f;

	public string unlockAchievement;

	public string unlockHint;

	public bool hiddenUntilUnlocked;

	public bool devOnly;

	public UI_ScoreScreen winScreen;

	public UI_ScoreScreen loseScreen;

	public bool allowLeaderboardScoring = true;

	public string steamLeaderboardName;

	public bool useGlobalSteamLeaderboardVersion = true;

	public bool scoreLeaderboardTime = true;

	public TimeScoreMeasure timeMeasure = TimeScoreMeasure.seconds;

	public bool scoreLeaderboardScore = true;

	public bool scoreLeaderboardHard = true;

	public bool scoreLeaderboardIronKnuckle = true;

	private bool hasSavedPlayerInfo;

	private float savedPlayerAscent;

	private float savedPlayerTravelDistance;

	public void Initialize(string[] args)
	{
		hasSavedPlayerInfo = false;
		savedPlayerAscent = 0f;
		GameObject gameObject = new GameObject(gamemodeName + "-root");
		if (ENT_Player.GetPlayer() == null)
		{
			return;
		}
		foreach (GameObject gamemodeObject in gamemodeObjects)
		{
			UnityEngine.Object.Instantiate(gamemodeObject, gameObject.transform);
		}
		List<Item> list = new List<Item>();
		foreach (SpawnItem startItem in startItems)
		{
			Item clone = CL_AssetManager.GetAssetGameObject(startItem.itemid).GetComponent<Item_Object>().itemData.GetClone();
			clone.bagPosition = new Vector3(startItem.position.x, startItem.position.y, 1f).normalized;
			clone.bagRotation = Quaternion.LookRotation(-ENT_Player.GetPlayer().transform.forward + Vector3.up * 0.5f) * Quaternion.LookRotation(clone.upDirection);
			list.Add(clone);
		}
		if (list.Count > 0)
		{
			ENT_Player.GetInventory().LoadItemsIntoBag(list);
		}
		ENT_Player.GetInventory().RescanInventory();
		if (playlistLevels == null)
		{
			playlistLevels = new List<M_Level>();
		}
		if (args.Length != 0)
		{
			playlistLevels = new List<M_Level>();
		}
		for (int i = 0; i < args.Length; i++)
		{
			string text = args[i];
			M_Level levelAsset = CL_AssetManager.GetLevelAsset(text);
			if (levelAsset != null)
			{
				CommandConsole.Log("Loaded Level Into List: " + levelAsset);
				playlistLevels.Add(levelAsset);
				if (i == args.Length - 1)
				{
					playlistLevels.Add(CL_AssetManager.GetLevelAsset("MX_Level_Null"));
				}
			}
			else
			{
				CommandConsole.Log("Error: Level does not exist - " + text);
			}
		}
		if (gamemodeModule == null)
		{
			GamemodeModule_Standard gamemodeModule_Standard = new GamemodeModule_Standard();
			gamemodeModule_Standard.winScoreMultiplier = 5f;
			gamemodeModule = gamemodeModule_Standard;
		}
		gamemodeModule.Initialize(this);
		if (forceStartingRoaches)
		{
			CL_GameManager.roaches = startingRoaches;
		}
		if (IsCompetitive())
		{
			CL_GameManager.roaches = competitiveStartingRoaches;
		}
	}

	public void Remove()
	{
	}

	public void Reset()
	{
	}

	public virtual async Task Finish(float time, bool hasFinished = false)
	{
		gamemodeModule.OnFinish(hasFinished);
		if (saveRoaches && !IsIronKnuckle() && hasFinished)
		{
			int num = 0;
			foreach (Item item in Inventory.instance.GetItemsByTag("roach"))
			{
				if (item.data != null && item.data.Count > 0)
				{
					string s = item.data[0];
					int result = 0;
					int.TryParse(s, out result);
					num += result;
				}
			}
			if (num > 0)
			{
				CL_ProgressionManager.ShowUnlockProgress(roachEndSprite, "ROACHES BANKED", $"Banked {num} from your inventory.");
				CL_GameManager.AddRoaches(num);
			}
		}
		if ((!allowCheatedScores && CommandConsole.hasCheated) || (!allowCheatedScores && !CL_GameManager.AreAchievementsAllowed()) || WorldLoader.customSeed || !CL_GameManager.gMan.allowScores || !allowLeaderboardScoring || Leaderboard.WK_Leaderboard_Core.disableLeaderboards)
		{
			return;
		}
		float score = GetPlayerScore(hasFinished);
		Debug.Log(GetPlayerScore(hasFinished));
		float leaderboardTime = time;
		switch (timeMeasure)
		{
		case TimeScoreMeasure.milliseconds:
			leaderboardTime *= 100f;
			break;
		case TimeScoreMeasure.minutes:
			leaderboardTime /= 10f;
			break;
		}
		if (!(steamLeaderboardName != ""))
		{
			return;
		}
		string gametypeAffix = "";
		string leaderboardID = (useGlobalSteamLeaderboardVersion ? "ea-v05-" : "") + CL_GameManager.GetBaseGamemode().steamLeaderboardName;
		bool isIK = scoreLeaderboardIronKnuckle && SettingsManager.settings.g_iron;
		bool isHard = scoreLeaderboardHard && CL_GameManager.IsHardmode();
		int runType = DarkMachineFunctions.PackBools(new bool[4]
		{
			isIK,
			isHard,
			CL_GameManager.GetBaseGamemode().IsCompetitive(),
			false
		});
		if (IsCompetitive())
		{
			await ScoreOnLeaderboard(leaderboardID + "-competitive", (int)score, (int)leaderboardTime, runType);
		}
		else
		{
			await ScoreOnLeaderboard(leaderboardID + gametypeAffix, (int)score, (int)leaderboardTime, runType);
			if (isHard)
			{
				gametypeAffix += "-hard";
				await ScoreOnLeaderboard(leaderboardID + gametypeAffix, (int)score, (int)leaderboardTime, runType);
			}
			if (isIK)
			{
				gametypeAffix += "-ik";
				await ScoreOnLeaderboard(leaderboardID + "-ik", (int)score, (int)leaderboardTime, runType);
				await ScoreOnLeaderboard(leaderboardID + gametypeAffix, (int)score, (int)leaderboardTime, runType);
			}
		}
		_ = leaderboardID + gametypeAffix;
		async Task ScoreOnLeaderboard(string boardID, int boardScore, int boardTime, int num2)
		{
			int[] runData = new int[3] { num2, boardScore, boardTime };
			if (scoreLeaderboardScore)
			{
				Steamworks.Data.Leaderboard? leaderboard = await SteamUserStats.FindLeaderboardAsync(boardID + "-score");
				if (leaderboard.HasValue)
				{
					leaderboard.Value.SubmitScoreAsync(boardScore, runData);
				}
			}
			if (scoreLeaderboardTime && hasFinished)
			{
				Steamworks.Data.Leaderboard? leaderboard2 = await SteamUserStats.FindLeaderboardAsync(boardID + "-time");
				if (leaderboard2.HasValue)
				{
					leaderboard2.Value.SubmitScoreAsync(boardTime, runData);
				}
			}
			Debug.Log("Saving on Leaderboard: " + boardID);
		}
	}

	internal void SavePlayerTempInfo(float playerAscent, float playerTravelDistance)
	{
		savedPlayerAscent = playerAscent;
		savedPlayerTravelDistance = playerTravelDistance;
		hasSavedPlayerInfo = true;
	}

	internal bool HasSavedPlayerInfo()
	{
		return hasSavedPlayerInfo;
	}

	internal float GetSavedPlayerAscent()
	{
		return savedPlayerAscent;
	}

	internal float GetSavedPlayerTravelDistance()
	{
		return savedPlayerTravelDistance;
	}

	public string GetRoachBankID()
	{
		if (CL_GameManager.IsHardmode())
		{
			return roachBankID + "-hard";
		}
		return roachBankID;
	}

	public float GetPlayerScore(bool hasFinished = false)
	{
		return gamemodeModule.GetScore(hasFinished);
	}

	public bool HasBeatGamemode()
	{
		int num = 0;
		if (GetGamemodeSaveData() == null)
		{
			if (!IsCurrentGamemode())
			{
				return false;
			}
		}
		else
		{
			num = StatManager.GetStatisticInt(GetGamemodeSaveData().stats, "wins");
		}
		if (IsCurrentGamemode() && StatManager.sessionStats != null)
		{
			num = Mathf.Max(num, StatManager.GetStatisticInt(StatManager.sessionStats, "wins"));
		}
		if (num > 0)
		{
			return true;
		}
		return false;
	}

	public bool IsCurrentBaseGamemode()
	{
		if (CL_GameManager.GetBaseGamemode() == this)
		{
			return true;
		}
		return false;
	}

	public bool IsCurrentGamemode()
	{
		if (CL_GameManager.GetCurrentGamemode() == this)
		{
			return true;
		}
		return false;
	}

	public List<M_Level> GetGenerationList(M_Region lastRegion = null, M_Region regionToGenerate = null, M_Subregion startAfterSubregion = null)
	{
		List<M_Level> levelGenerationList = new List<M_Level>();
		if (modeType == GameType.single)
		{
			levelGenerationList = new List<M_Level>();
			levelGenerationList.Add(playlistLevels[0]);
			FinalizeLevelList(ref levelGenerationList);
			return levelGenerationList;
		}
		if (modeType == GameType.playlist)
		{
			levelGenerationList.AddRange(playlistLevels);
			FinalizeLevelList(ref levelGenerationList);
			return levelGenerationList;
		}
		if (regionToGenerate != null)
		{
			List<M_Level> regionLevels = GetRegionLevels(regionToGenerate, lastRegion, startAfterSubregion);
			levelGenerationList.AddRange(regionLevels);
			lastRegion = regionToGenerate;
			if (levelGenerationList.Count > levelsToGenerate)
			{
				levelGenerationList.SetLength(levelsToGenerate);
				FinalizeLevelList(ref levelGenerationList);
				return levelGenerationList;
			}
		}
		List<M_Region> list = new List<M_Region>();
		if (lastRegion == null || regions.Count == 1 || lastRegion == regions[regions.Count - 1])
		{
			list.AddRange(regions);
		}
		else
		{
			bool flag = false;
			for (int i = 0; i < regions.Count; i++)
			{
				if (flag)
				{
					list.Add(regions[i]);
				}
				else if (!flag && regions[i] == lastRegion)
				{
					flag = true;
				}
				if (i == regions.Count - 1)
				{
					list.AddRange(regions);
				}
			}
		}
		while (levelGenerationList.Count < levelsToGenerate)
		{
			for (int j = 0; j < list.Count; j++)
			{
				M_Region m_Region = list[j];
				if (list.Count <= 1 || !(m_Region == lastRegion))
				{
					List<M_Level> regionLevels2 = GetRegionLevels(m_Region, lastRegion, startAfterSubregion);
					levelGenerationList.AddRange(regionLevels2);
					lastRegion = m_Region;
					if (levelGenerationList.Count > levelsToGenerate)
					{
						FinalizeLevelList(ref levelGenerationList);
						return levelGenerationList;
					}
					if (j == list.Count - 1)
					{
						list = regions;
					}
				}
			}
		}
		FinalizeLevelList(ref levelGenerationList);
		return levelGenerationList;
	}

	private void FinalizeLevelList(ref List<M_Level> levelGenerationList)
	{
		if (modeType == GameType.single)
		{
			levelGenerationList[levelGenerationList.Count - 1].isPausingGeneration = true;
		}
		else if (!levelGenerationList[levelGenerationList.Count - 1].pauseGeneration)
		{
			levelGenerationList[levelGenerationList.Count - 1].isPausingGeneration = false;
		}
	}

	private List<M_Level> GetRegionLevels(M_Region region, M_Region lastRegion = null, M_Subregion lastSubregion = null)
	{
		List<M_Level> levels = region.GetLevels(lastRegion, lastSubregion);
		foreach (M_Level item in levels)
		{
			if (!(item == null))
			{
				item.region = region;
			}
		}
		for (int num = levels.Count - 1; num >= 0; num--)
		{
			if (levels[num] == null)
			{
				levels.RemoveAt(num);
			}
		}
		return levels;
	}

	public string GetGamemodeName(bool includeOptions = true)
	{
		string text = gamemodeName;
		if (includeOptions)
		{
			if (allowHardmode && CL_GameManager.IsHardmode())
			{
				text += "-Hardmode";
			}
			if (allowIronKnuckle && SettingsManager.settings.g_iron)
			{
				text += "-Iron";
			}
			if (IsCompetitive())
			{
				text += "-Competitive";
			}
		}
		return text;
	}

	public bool HasWonGamemode()
	{
		if (GetGamemodeSaveData() == null)
		{
			return false;
		}
		return Mathf.Max(StatManager.GetStatisticInt(GetGamemodeSaveData().stats, "wins"), StatManager.GetStatisticInt(StatManager.sessionStats, "wins")) > 0;
	}

	public StatManager.SaveData.GameModeData GetGamemodeSaveData()
	{
		return StatManager.saveData.GetGameMode(gamemodeName);
	}

	public bool HasTag(string s)
	{
		return modeTags.Contains(s);
	}

	public bool HasAnyTag(List<string> strings)
	{
		foreach (string @string in strings)
		{
			if (HasTag(@string))
			{
				return true;
			}
		}
		return false;
	}

	public bool IsCompetitive()
	{
		if (allowCompetitive)
		{
			return SettingsManager.settings.g_competitive;
		}
		return false;
	}

	public bool IsIronKnuckle()
	{
		if (allowIronKnuckle)
		{
			return SettingsManager.settings.g_iron;
		}
		return false;
	}
}
