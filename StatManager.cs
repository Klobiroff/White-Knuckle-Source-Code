using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;

public class StatManager : MonoBehaviour
{
	[Serializable]
	public class Statistic
	{
		public enum DataType
		{
			Int,
			String,
			Float
		}

		public enum ModType
		{
			Set,
			Add,
			Max,
			Min,
			None
		}

		public enum DisplayType
		{
			Default,
			Meters,
			Speed,
			Rounded,
			Time
		}

		public string id;

		public string value;

		public DataType type;

		public ModType defaultModType = ModType.Add;

		public DisplayType displayType;

		public object GetValue()
		{
			switch (type)
			{
			case DataType.Int:
			{
				int result2 = 0;
				if (int.TryParse(value, out result2))
				{
					return result2;
				}
				return 0;
			}
			case DataType.String:
				return value;
			case DataType.Float:
			{
				float result = 0f;
				if (value.Contains(","))
				{
					value = value.Replace(',', '.');
				}
				if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
				{
					return result;
				}
				return 0;
			}
			default:
			{
				float result = 0f;
				if (value.Contains(","))
				{
					value = value.Replace(',', '.');
				}
				if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
				{
					return result;
				}
				return 0;
			}
			}
		}

		public void SetValue(object newValue)
		{
			switch (type)
			{
			case DataType.Int:
				value = ((int)newValue).ToString();
				break;
			case DataType.String:
				value = (string)newValue;
				break;
			case DataType.Float:
				value = ((float)newValue).ToString(CultureInfo.InvariantCulture);
				break;
			}
		}

		public void AddValue(object newValue)
		{
			switch (type)
			{
			case DataType.Int:
				value = ((int)GetValue() + (int)newValue).ToString();
				break;
			case DataType.String:
				value += (string)newValue;
				break;
			case DataType.Float:
				value = ((float)GetValue() + (float)newValue).ToString(CultureInfo.InvariantCulture);
				break;
			}
		}

		public string GetString()
		{
			string text = "";
			switch (displayType)
			{
			case DisplayType.Meters:
				return Math.Round((float)GetValue(), 2).ToString(CultureInfo.InvariantCulture) + " Meters";
			case DisplayType.Rounded:
				return Math.Round((float)GetValue()).ToString(CultureInfo.InvariantCulture);
			case DisplayType.Speed:
				return Math.Round((float)GetValue(), 2).ToString(CultureInfo.InvariantCulture) + " m/s";
			case DisplayType.Time:
			{
				TimeSpan timeSpan = TimeSpan.FromSeconds((float)GetValue());
				if (timeSpan.TotalHours < 1.0)
				{
					return timeSpan.ToString("mm\\:ss\\:ff");
				}
				if (timeSpan.TotalDays < 1.0)
				{
					return string.Format($"H:{timeSpan.Hours} M:{timeSpan.Minutes} S:{timeSpan.Seconds}.{timeSpan.Milliseconds}");
				}
				return string.Format($"D:{timeSpan.Days} H:{timeSpan.Hours} M:{timeSpan.Minutes} S:{timeSpan.Seconds}.{timeSpan.Milliseconds}");
			}
			default:
				return value;
			}
		}
	}

	[Serializable]
	public class GameStats
	{
		public List<Statistic> statistics = new List<Statistic>();

		[NonSerialized]
		public Dictionary<string, Statistic> statsDictionary = new Dictionary<string, Statistic>();

		public int xp;

		public void InitializeDictionary()
		{
			statsDictionary = new Dictionary<string, Statistic>();
			foreach (Statistic statistic in statistics)
			{
				statsDictionary[statistic.id] = statistic;
			}
		}

		public Statistic GetStatistic(string id)
		{
			if (statsDictionary.TryGetValue(id, out var value))
			{
				return value;
			}
			return new Statistic
			{
				value = ""
			};
		}

		public void UpdateStatistic(string id, object value, Statistic.DataType type, Statistic.ModType modType = Statistic.ModType.Set, Statistic.DisplayType displayType = Statistic.DisplayType.Default, Statistic.ModType globalMod = Statistic.ModType.Add)
		{
			if (statsDictionary.TryGetValue(id, out var value2))
			{
				switch (modType)
				{
				case Statistic.ModType.Set:
					value2.SetValue(value);
					break;
				case Statistic.ModType.Add:
					value2.AddValue(value);
					break;
				default:
					if (type == Statistic.DataType.Float && modType == Statistic.ModType.Max)
					{
						value2.SetValue(Mathf.Max((float)value, (float)value2.GetValue()));
						break;
					}
					if (type == Statistic.DataType.Float && modType == Statistic.ModType.Min)
					{
						value2.SetValue(Mathf.Min((float)value, (float)value2.GetValue()));
						break;
					}
					if (type == Statistic.DataType.Int && modType == Statistic.ModType.Max)
					{
						value2.SetValue(Mathf.Max((int)value, (int)value2.GetValue()));
						break;
					}
					if (type == Statistic.DataType.Int && modType == Statistic.ModType.Min)
					{
						value2.SetValue(Mathf.Min((int)value, (int)value2.GetValue()));
						break;
					}
					Debug.LogError("Unable to apply statistic " + id + " Returning.");
					return;
				}
			}
			else
			{
				value2 = new Statistic
				{
					id = id,
					type = type,
					displayType = displayType,
					defaultModType = globalMod
				};
				if (statsDictionary.ContainsKey(id))
				{
					statsDictionary[id] = value2;
					statsDictionary[id].SetValue(value);
				}
				else
				{
					value2.SetValue(value);
					statistics.Add(value2);
				}
			}
			InitializeDictionary();
		}

		public void UpdateStatistic(string id, object value, Statistic.DataType type, Statistic.DisplayType displayType = Statistic.DisplayType.Default)
		{
			UpdateStatistic(id, value, type, Statistic.ModType.Set, displayType);
		}

		public void UpdateStatistic(string id, object value, Statistic.DataType type)
		{
			UpdateStatistic(id, value, type, Statistic.ModType.Set, Statistic.DisplayType.Default, Statistic.ModType.Add);
		}

		public void SetStatistic(string id, object value, Statistic.DataType type)
		{
			UpdateStatistic(id, value, type, Statistic.ModType.Set, Statistic.DisplayType.Default, Statistic.ModType.Set);
		}

		public bool HasStatistic(string id)
		{
			if (statsDictionary.Count == 0)
			{
				InitializeDictionary();
			}
			return statsDictionary.ContainsKey(id);
		}
	}

	[Serializable]
	public class SaveData
	{
		[Serializable]
		public class GameModeData
		{
			public string name;

			public GameStats stats;
		}

		[Serializable]
		public class SaveFlags
		{
			public string name;

			public bool value;

			public string data;
		}

		[Serializable]
		public class RoachBank
		{
			public string id;

			public int value;
		}

		public int version = 4;

		public GameStats gameStats;

		public List<GameModeData> gameModes;

		public List<SaveFlags> flags;

		public List<RoachBank> banks;

		public List<LevelStat> levelStats;

		public int xp;

		public GameModeData GetGameMode(string gameModeName)
		{
			if (gameModes == null)
			{
				return null;
			}
			foreach (GameModeData gameMode in gameModes)
			{
				if (gameMode.name == gameModeName)
				{
					return gameMode;
				}
			}
			return null;
		}

		public void UpdateGamemodeStats(string gameModeName, GameStats stats)
		{
			if (gameModes == null)
			{
				gameModes = new List<GameModeData>();
			}
			foreach (GameModeData gameMode in gameModes)
			{
				if (!(gameMode.name == gameModeName))
				{
					continue;
				}
				foreach (Statistic statistic in stats.statistics)
				{
					gameMode.stats.UpdateStatistic(statistic.id, statistic.GetValue(), statistic.type, statistic.defaultModType, statistic.displayType);
				}
				CommandConsole.Log("Saving stats in " + gameMode.name);
				return;
			}
			CommandConsole.Log("Attempted to store data in gamemode :" + gameModeName + ", Gamemode not found, creating new one.");
			GameModeData gameModeData = new GameModeData();
			gameModeData.name = gameModeName;
			gameModeData.stats = stats;
			gameModeData.stats.InitializeDictionary();
			gameModes.Add(gameModeData);
		}

		public void SaveFlag(string name, bool flagged, string data = "")
		{
			if (flags == null)
			{
				flags = new List<SaveFlags>();
			}
			foreach (SaveFlags flag in flags)
			{
				if (flag.name == name)
				{
					flag.value = flagged;
					flag.data = data;
					return;
				}
			}
			SaveFlags saveFlags = new SaveFlags();
			saveFlags.name = name;
			saveFlags.value = flagged;
			saveFlags.data = data;
			flags.Add(saveFlags);
		}

		public SaveFlags GetFlag(string name)
		{
			if (flags == null)
			{
				return null;
			}
			foreach (SaveFlags flag in flags)
			{
				if (flag.name == name)
				{
					return flag;
				}
			}
			return null;
		}

		public bool GetFlagState(string name)
		{
			if (flags == null)
			{
				return false;
			}
			foreach (SaveFlags flag in flags)
			{
				if (flag.name == name)
				{
					return flag.value;
				}
			}
			return false;
		}

		public RoachBank GetRoachBankByID(string id)
		{
			if (banks == null)
			{
				banks = new List<RoachBank>();
			}
			foreach (RoachBank bank in banks)
			{
				if (bank.id == id)
				{
					return bank;
				}
			}
			Debug.Log("No bank found, creating new one: " + id);
			RoachBank roachBank = new RoachBank();
			roachBank.id = id;
			banks.Add(roachBank);
			return roachBank;
		}
	}

	private const int saveVersion = 4;

	public static GameStats sessionStats;

	private bool hasSaved;

	public static SaveData saveData;

	public static StatManager instance;

	public static bool initialized;

	public static Action refreshStatText;

	public static bool showUpgradeDialogue;

	private string filePath;

	private static int loadAttempts;

	private UI_ScoreScreen winScreen;

	private UI_ScoreScreen loseScreen;

	private void Awake()
	{
		instance = this;
		sessionStats = new GameStats();
		saveData = null;
		filePath = Path.Combine(Application.persistentDataPath, "save.json");
		LoadStats();
		saveData.gameStats.InitializeDictionary();
		sessionStats.InitializeDictionary();
		if (saveData.gameModes != null)
		{
			foreach (SaveData.GameModeData gameMode in saveData.gameModes)
			{
				gameMode.stats.InitializeDictionary();
			}
		}
		CommandConsole.AddCommand("erasesavedata", EraseStats);
		initialized = true;
	}

	private void Start()
	{
		if (CL_GameManager.gamemode != null)
		{
			winScreen = UnityEngine.Object.Instantiate(CL_GameManager.gamemode.winScreen, base.transform);
			loseScreen = UnityEngine.Object.Instantiate(CL_GameManager.gamemode.loseScreen, base.transform);
			winScreen.gameObject.SetActive(value: false);
			loseScreen.gameObject.SetActive(value: false);
		}
	}

	private void OnDestroy()
	{
		if (!hasSaved)
		{
			SaveStats();
		}
		sessionStats = new GameStats();
		initialized = false;
	}

	private void OnApplicationQuit()
	{
		Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Backups"));
		try
		{
			File.Copy(filePath, Path.Combine(Path.Combine(Application.persistentDataPath, "Backups"), "save-backup-quit.json"), overwrite: true);
		}
		catch (Exception)
		{
			throw;
		}
		if (!CL_GameManager.safeExit)
		{
			File.Copy(filePath, Path.Combine(Path.Combine(Application.persistentDataPath, "Backups"), "save-backup-crash.json"), overwrite: true);
		}
		if (!hasSaved)
		{
			SaveStats();
		}
		sessionStats = new GameStats();
		initialized = false;
	}

	public void SaveStats()
	{
		if (CommandConsole.hasCheated && !CL_GameManager.gamemode.allowCheatedScores)
		{
			return;
		}
		if (CL_GameManager.gMan.allowScores)
		{
			SaveData.RoachBank roachBankByID = saveData.GetRoachBankByID(CL_GameManager.GetBaseGamemode().GetRoachBankID());
			if (!SettingsManager.settings.g_iron && CL_GameManager.GetBaseGamemode() != null && !CL_GameManager.GetBaseGamemode().IsCompetitive())
			{
				roachBankByID.value = CL_GameManager.roaches;
			}
			foreach (Statistic statistic in sessionStats.statistics)
			{
				saveData.gameStats.UpdateStatistic(statistic.id, statistic.GetValue(), statistic.type, statistic.defaultModType, statistic.displayType);
			}
			if (CL_GameManager.gamemode != null)
			{
				saveData.UpdateGamemodeStats(CL_GameManager.GetGamemodeName(), sessionStats);
			}
		}
		CL_AchievementManager.SaveAchievements();
		string contents = JsonUtility.ToJson(saveData, prettyPrint: true);
		File.WriteAllText(filePath, contents);
		UpdateUI();
		hasSaved = true;
	}

	public void LoadStats()
	{
		if (File.Exists(filePath))
		{
			string text = File.ReadAllText(filePath);
			if (text.Length > 15)
			{
				SaveData saveData;
				try
				{
					saveData = JsonUtility.FromJson<SaveData>(text);
				}
				catch (Exception ex)
				{
					Debug.LogError("Warning! Unable to load. Checking Backup: " + ex);
					File.Copy(filePath, Path.Combine(Application.persistentDataPath, "save-error-backup.json"), overwrite: true);
					File.Delete(filePath);
					AttemptLoadBackup();
					return;
				}
				DateTime date = DateTime.UtcNow.Date;
				if (PlayerPrefs.HasKey("backup-date"))
				{
					string s = PlayerPrefs.GetString("backup-date");
					Debug.Log("Checking Daily Backup: Last Save = " + date);
					if (DateTime.TryParse(s, out var result))
					{
						result = result.Date;
						if ((date - result).Days != 0)
						{
							File.Copy(filePath, Path.Combine(Application.persistentDataPath, "save-backup.json"), overwrite: true);
							PlayerPrefs.SetString("backup-date", date.ToString("yyyy-MM-dd"));
							PlayerPrefs.Save();
						}
					}
				}
				else
				{
					File.Copy(filePath, Path.Combine(Application.persistentDataPath, "save-backup.json"), overwrite: true);
					Debug.Log("Checking Daily Backup: No Last Date. Creating new Backup. " + date);
					PlayerPrefs.SetString("backup-date", date.ToString("yyyy-MM-dd"));
					PlayerPrefs.Save();
				}
				int version = saveData.version;
				if (version != 4)
				{
					Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Backups"));
					File.Copy(filePath, Path.Combine(Path.Combine(Application.persistentDataPath, "Backups"), "save-backup-v" + version + ".json"), overwrite: true);
				}
				if (version < 3)
				{
					foreach (SaveData.GameModeData gameMode in saveData.gameModes)
					{
						int statisticInt = GetStatisticInt(gameMode.stats, "bank-roaches");
						string[] array = gameMode.name.Split('-');
						bool flag = false;
						if (array.Length > 1)
						{
							Debug.Log("Converting Gamemode: " + array[0] + " as " + array[1]);
							if (array[1] == "Hardmode")
							{
								flag = true;
							}
						}
						else
						{
							Debug.Log("Converting Gamemode: " + array[0]);
						}
						M_Gamemode gamemodeAsset = CL_AssetManager.GetGamemodeAsset(array[0]);
						if (gamemodeAsset != null)
						{
							string text2 = gamemodeAsset.roachBankID;
							if (flag)
							{
								text2 += "-hard";
							}
							saveData.GetRoachBankByID(text2).value += statisticInt;
							Debug.Log($"Roaches added to Bank {text2}. Total Value: {saveData.GetRoachBankByID(text2).value}, from {statisticInt}");
						}
					}
				}
				if (version <= 3)
				{
					saveData.gameStats.InitializeDictionary();
					float.TryParse(saveData.gameStats.GetStatistic("player-ascent").value, out var result2);
					float.TryParse(saveData.gameStats.GetStatistic("highest-ascent").value, out var result3);
					float.TryParse(saveData.gameStats.GetStatistic("ascent-rate").value, out var result4);
					float.TryParse(saveData.gameStats.GetStatistic("combined-ascent-rate").value, out var result5);
					float.TryParse(saveData.gameStats.GetStatistic("average-ascent-rate").value, out var result6);
					saveData.gameStats.UpdateStatistic("travel-distance", result2, Statistic.DataType.Float, Statistic.DisplayType.Meters);
					saveData.gameStats.UpdateStatistic("best-travel-distance", result3, Statistic.DataType.Float, Statistic.ModType.Max, Statistic.DisplayType.Meters, Statistic.ModType.Max);
					saveData.gameStats.UpdateStatistic("travel-speed", result4, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed, Statistic.ModType.Max);
					saveData.gameStats.UpdateStatistic("combined-travel-speed", result5, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed);
					saveData.gameStats.UpdateStatistic("average-travel-speed", result6, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed, Statistic.ModType.Set);
					foreach (SaveData.GameModeData gameMode2 in saveData.gameModes)
					{
						string[] array2 = gameMode2.name.Split('-');
						result2 = 0f;
						result3 = 0f;
						result4 = 0f;
						result5 = 0f;
						result6 = 0f;
						float.TryParse(gameMode2.stats.GetStatistic("player-ascent").value, out result2);
						float.TryParse(gameMode2.stats.GetStatistic("highest-ascent").value, out result3);
						float.TryParse(gameMode2.stats.GetStatistic("ascent-rate").value, out result4);
						float.TryParse(gameMode2.stats.GetStatistic("combined-ascent-rate").value, out result5);
						float.TryParse(gameMode2.stats.GetStatistic("average-ascent-rate").value, out result6);
						if (array2.Length > 1)
						{
							Debug.Log("Converting Gamemode: " + array2[0] + " as " + array2[1]);
						}
						else
						{
							Debug.Log("Converting Gamemode: " + array2[0]);
						}
						gameMode2.stats.UpdateStatistic("travel-distance", result2, Statistic.DataType.Float, Statistic.DisplayType.Meters);
						gameMode2.stats.UpdateStatistic("best-travel-distance", result3, Statistic.DataType.Float, Statistic.ModType.Max, Statistic.DisplayType.Meters, Statistic.ModType.Max);
						gameMode2.stats.UpdateStatistic("travel-speed", result4, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed, Statistic.ModType.Max);
						gameMode2.stats.UpdateStatistic("combined-travel-speed", result5, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed);
						gameMode2.stats.UpdateStatistic("average-travel-speed", result6, Statistic.DataType.Float, Statistic.ModType.Set, Statistic.DisplayType.Speed, Statistic.ModType.Set);
					}
				}
				if (version == 4)
				{
					StatManager.saveData = saveData;
					if (StatManager.saveData.gameStats != null)
					{
						StatManager.saveData.gameStats.InitializeDictionary();
					}
					else
					{
						StatManager.saveData.gameStats = new GameStats();
					}
					return;
				}
				if (saveData.flags != null)
				{
					foreach (SaveData.SaveFlags flag2 in saveData.flags)
					{
						if (flag2.name == "ACH_HABITATION")
						{
							StatManager.saveData = saveData;
							StatManager.saveData.version = 4;
							if (StatManager.saveData.gameStats != null)
							{
								StatManager.saveData.gameStats.InitializeDictionary();
							}
							else
							{
								StatManager.saveData.gameStats = new GameStats();
							}
							StartCoroutine(WaitOneFrameForXPCalc());
							SettingsManager.WipeSettings();
							return;
						}
					}
				}
				showUpgradeDialogue = true;
				File.Copy(filePath, Path.Combine(Application.persistentDataPath, "save-backup.json"), overwrite: true);
				File.Copy(filePath, Path.Combine(Application.persistentDataPath, "save-demo.json"), overwrite: true);
				StatManager.saveData = saveData;
				StatManager.saveData.version = 4;
				if (StatManager.saveData.gameStats != null)
				{
					StatManager.saveData.gameStats.InitializeDictionary();
				}
				else
				{
					StatManager.saveData.gameStats = new GameStats();
				}
				if (version <= 1)
				{
					SettingsManager.WipeSettings();
				}
				StartCoroutine(WaitOneFrameForXPCalc());
			}
			else
			{
				StatManager.saveData = new SaveData();
				StatManager.saveData.gameStats = new GameStats();
			}
		}
		else
		{
			StatManager.saveData = new SaveData();
			StatManager.saveData.gameStats = new GameStats();
		}
		static IEnumerator WaitOneFrameForXPCalc()
		{
			yield return new WaitForSeconds(0.5f);
			StatManager.saveData.gameStats.SetStatistic("progression-experience", CL_AchievementManager.GetCalculatedXP(), Statistic.DataType.Int);
		}
	}

	private bool AttemptLoadBackup()
	{
		if (loadAttempts < 2 && File.Exists(Path.Combine(Application.persistentDataPath, "save-backup.json")) && File.ReadAllText(Path.Combine(Application.persistentDataPath, "save-backup.json")).Length > 5)
		{
			Debug.LogError("Error! Failed to load save file. Attempting to load backup.");
			File.Copy(Path.Combine(Application.persistentDataPath, "save-backup.json"), filePath, overwrite: true);
			loadAttempts++;
			LoadStats();
			return true;
		}
		return false;
	}

	private void UpgradeVersion(string json, SaveData newSaveData)
	{
	}

	public void EraseStats(string[] args = null)
	{
		EraseStats();
	}

	public void EraseStats()
	{
		CL_AchievementManager.ResetAchievements();
		if (filePath != null)
		{
			File.Delete(filePath);
		}
		LoadStats();
		CommandConsole.Log("Erased all saved statistics and scores.");
		CL_GameManager.gMan.RestartScene();
		SettingsManager.SetSetting(new string[2] { "g_hard", "false" });
	}

	public void UpdateUI()
	{
		TMP_Text[] componentsInChildren = GetComponentsInChildren<TMP_Text>();
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			if (tMP_Text.name.StartsWith("session-stat:"))
			{
				string key = tMP_Text.name.Substring("session-stat:".Length);
				if (sessionStats.statsDictionary.TryGetValue(key, out var value))
				{
					tMP_Text.text = ReplaceTextAfterColon(tMP_Text.text, value.GetString());
				}
			}
			else if (tMP_Text.name.StartsWith("global-stat:"))
			{
				string key2 = tMP_Text.name.Substring("global-stat:".Length);
				if (saveData.gameStats.statsDictionary.TryGetValue(key2, out var value2))
				{
					tMP_Text.text = ReplaceTextAfterColon(tMP_Text.text, value2.GetString());
				}
			}
			else if (tMP_Text.name.StartsWith("gamemode-stat:") && CL_GameManager.gamemode != null)
			{
				string key3 = tMP_Text.name.Substring("gamemode-stat:".Length);
				if (saveData.GetGameMode(CL_GameManager.GetGamemodeName()) != null && saveData.GetGameMode(CL_GameManager.GetGamemodeName()).stats.statsDictionary.TryGetValue(key3, out var value3))
				{
					tMP_Text.text = ReplaceTextAfterColon(tMP_Text.text, value3.GetString());
				}
			}
		}
	}

	private string ReplaceTextAfterColon(string originalText, string newValue)
	{
		int num = originalText.IndexOf(':');
		if (num != -1)
		{
			return originalText.Substring(0, num + 1) + " " + newValue;
		}
		return originalText;
	}

	public static object GetStatisticValue(GameStats stats, string statName)
	{
		if (stats == null)
		{
			Debug.LogWarning("Warning! No stats variable found for " + statName);
		}
		if (!stats.HasStatistic(statName))
		{
			return null;
		}
		return stats.GetStatistic(statName).GetValue();
	}

	public static int GetStatisticInt(GameStats stats, string statName)
	{
		if (!stats.HasStatistic(statName))
		{
			return 0;
		}
		return (int)stats.GetStatistic(statName).GetValue();
	}

	public static float GetStatisticFloat(GameStats stats, string statName)
	{
		if (!stats.HasStatistic(statName))
		{
			return 0f;
		}
		return (float)stats.GetStatistic(statName).GetValue();
	}

	public static int GetTotalStatisticInt(string statName)
	{
		return (int)saveData.gameStats.GetStatistic(statName).GetValue() + (int)sessionStats.GetStatistic(statName).GetValue();
	}

	public static bool HasGlobalStat(string statName)
	{
		return saveData.gameStats.HasStatistic(statName);
	}

	public LevelStat GetLevelStat(string id)
	{
		foreach (LevelStat levelStat in saveData.levelStats)
		{
			if (levelStat.levelId == id)
			{
				return levelStat;
			}
		}
		return new LevelStat
		{
			levelId = id,
			bestTime = -1f
		};
	}

	public void SaveLevelStat(LevelStat s)
	{
		if (saveData.levelStats == null)
		{
			saveData.levelStats = new List<LevelStat>();
		}
		saveData.levelStats.Add(s);
	}

	public UI_ScoreScreen GetScoreScreen(bool win = false)
	{
		if (win)
		{
			return winScreen;
		}
		return loseScreen;
	}

	public void ShowScoreScreen(bool win = false)
	{
		SaveStats();
		UI_ScoreScreen uI_ScoreScreen = null;
		if (win)
		{
			uI_ScoreScreen = winScreen;
			winScreen.gameObject.SetActive(value: true);
		}
		else
		{
			uI_ScoreScreen = loseScreen;
			loseScreen.gameObject.SetActive(value: true);
		}
		uI_ScoreScreen.ShowScreen();
		UpdateUI();
	}
}
