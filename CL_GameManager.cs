using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-9)]
public class CL_GameManager : MonoBehaviour
{
	[Serializable]
	public class DeathType
	{
		public string name;

		public string deathText = "Died";

		public TipList tipList;
	}

	[Serializable]
	public class SessionFlag
	{
		public string name;

		public bool state;

		public string data;

		public void SetState(bool b)
		{
			state = b;
		}
	}

	[Header("Managers")]
	public static CL_GameManager gMan;

	public FXManager fxMan;

	public StatManager statManager;

	public CL_ProgressionManager progressionManager;

	public ENT_Player localPlayer;

	public Transform playerSpawn;

	private Transform playerTransform;

	public CL_UIManager uiMan;

	public float tickRate = 15f;

	[Header("Map Info")]
	public CL_CameraControl levelCam;

	public float gravity = -9f;

	[Header("Pause Vars")]
	public bool isPaused;

	public bool canPause;

	[Header("GUI Win & Death")]
	public GameObject pauseMenu;

	public GameObject settingsMenu;

	public GameObject loadScreen;

	public List<DeathType> deathTypes;

	public static DeathType curDeathType;

	public TipList generalTips;

	[Header("Audio")]
	public AudioManager audMan;

	public bool lockPlayer;

	public bool freecam;

	public bool lockPlayerInput;

	private float loadTimer = 0.5f;

	private static bool dead = false;

	private bool reviving;

	public List<GameEntity> gameEntityPrefabs;

	private Dictionary<string, GameEntity> entityPrefabDictionary;

	public static string gameType = "campaign";

	public static bool safeExit = false;

	private float currentWorldOffset;

	private float playerAscent;

	private float ascentRate;

	private float playerLastTravelDistance;

	private float bestPlayerTravelDistance;

	private float currentBestPlayerTravelDistance;

	private float playerTravelSpeed;

	private Vector3 lastPlayerDistanceCheckPosition;

	private float playerCheckDistance;

	private float checkpointSpacewarp = 1f;

	private float gameTime;

	private bool runTimer = true;

	public AudioClip highScoreClip;

	private float previousHighScore;

	private bool achievedHighScore;

	private float highScoreCooldown;

	public static bool noTarget = false;

	public bool allowScores;

	private bool isSafe;

	public static M_Gamemode gamemode;

	public M_Gamemode defaultGamemode;

	private M_Gamemode baseGamemode;

	private CL_SaveManager.SessionSave saveToLoadOnStart;

	public List<SessionFlag> sessionFlags = new List<SessionFlag>();

	public static List<SessionFlag> presessionFlags;

	public static int roaches = 0;

	public static float currentDifficulty = 0f;

	private static bool m_showCursor = true;

	public static uint fixedFrameCounter;

	private bool loading;

	private static List<string> gamemodeArgs = new List<string>();

	public static Action _onPlayerDeath;

	private static float timeScale = 1f;

	private static float timeScaleMult = 1f;

	private static float tempTimeScaleMult = 1f;

	private Coroutine freezeFrameCoroutine;

	public static bool showCursor
	{
		get
		{
			return m_showCursor;
		}
		set
		{
			m_showCursor = value;
			InputManager.UpdateCursorVisibility();
		}
	}

	private void Awake()
	{
		CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
		CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
		ResetTimescale();
		gMan = this;
		dead = false;
		noTarget = false;
		CL_AssetManager.InitializeAssetManager();
		CL_CosmeticManager.Initialize();
		if (gamemode == null)
		{
			baseGamemode = defaultGamemode;
			gamemode = defaultGamemode;
		}
		else
		{
			baseGamemode = gamemode;
		}
		GrabSavedRoaches();
		CommandConsole.Log("CURRENT GAMEMODE: " + gamemode);
		if ((bool)localPlayer)
		{
			playerTransform = localPlayer.transform;
		}
		_ = ENT_Player.playerObject == null;
		if (progressionManager != null)
		{
			progressionManager.Initialize();
		}
		baseGamemode.Initialize(gamemodeArgs.ToArray());
		if (WorldLoader.instance != null && WorldLoader.instance.enabled)
		{
			WorldLoader.instance.Initialize();
		}
		gamemodeArgs.Clear();
		if (IsHardmode())
		{
			currentDifficulty += 1f;
		}
	}

	private void Start()
	{
		fixedFrameCounter = 0u;
		SpeedrunManager.Initialize();
		Steering.Initialize();
		Application.targetFrameRate = SettingsManager.settings.targetFramerate;
		if ((bool)localPlayer)
		{
			StartCoroutine(LoadIn());
			StatManager.sessionStats.UpdateStatistic("player-ascent", 0f, StatManager.Statistic.DataType.Float, StatManager.Statistic.DisplayType.Meters);
			StatManager.sessionStats.UpdateStatistic("travel-distance", 0f, StatManager.Statistic.DataType.Float, StatManager.Statistic.DisplayType.Meters);
			previousHighScore = 0f;
			try
			{
				if (gamemode == null)
				{
					previousHighScore = (float)StatManager.saveData.gameStats.GetStatistic("score").GetValue();
				}
				else
				{
					previousHighScore = (float)StatManager.saveData.GetGameMode(GetGamemodeName()).stats.GetStatistic("score").GetValue();
				}
			}
			catch
			{
			}
			entityPrefabDictionary = new Dictionary<string, GameEntity>();
			foreach (GameEntity gameEntityPrefab in gameEntityPrefabs)
			{
				entityPrefabDictionary.Add(gameEntityPrefab.name.ToLower(), gameEntityPrefab);
			}
			CommandConsole.AddCommand("targetframerate", SetTargetFramerate, cheat: false);
			CommandConsole.AddCommand("load", LoadScene);
			CommandConsole.AddCommand("loadlevels", LoadLevels);
			CommandConsole.AddCommand("listentityprefabs", ListEntities);
			CommandConsole.AddCommand("listlevels", ListLevels);
			CommandConsole.AddCommand("spawnentity", SpawnEntity);
			CommandConsole.AddCommand("notarget", NoTarget);
			CommandConsole.AddCommand("teleportplayer", TeleportPlayer);
			CommandConsole.AddCommand("setroaches", SetRoaches);
			CommandConsole.AddCommand("listflags", ListFlags);
			CommandConsole.AddCommand("offsetworld", OffsetWorldCommand);
			CommandConsole.AddCommand("timescale", TimescaleCommand);
			CommandConsole.AddCommand("loadhandcosmetic", CL_CosmeticManager.LoadHandCosmetic);
			CommandConsole.AddCommand("listhandcosmetics", CL_CosmeticManager.ListHandCosmetics);
			CommandConsole.AddCommand("refreshcosmetics", CL_CosmeticManager.RefreshCosmetics);
			AudioListener.pause = false;
			SetPlayerDistanceCheckPosition(localPlayer.transform.position, 1f);
			StatManager.sessionStats.UpdateStatistic("runs", 1, StatManager.Statistic.DataType.Int);
		}
		if (StatManager.saveData != null)
		{
			if (StatManager.saveData.flags == null)
			{
				StatManager.saveData.flags = new List<StatManager.SaveData.SaveFlags>();
			}
			foreach (StatManager.SaveData.SaveFlags flag in StatManager.saveData.flags)
			{
				SessionFlag item = new SessionFlag
				{
					name = flag.name,
					state = flag.value,
					data = flag.data
				};
				sessionFlags.Add(item);
			}
			SetupFlags();
		}
		if (presessionFlags != null)
		{
			foreach (SessionFlag presessionFlag in presessionFlags)
			{
				Debug.Log("Activating Presession Flag: " + presessionFlag.name + " :: " + presessionFlag.state);
				SetGameFlag(presessionFlag.name, presessionFlag.state, presessionFlag.data);
			}
			presessionFlags = new List<SessionFlag>();
		}
		if (HasActiveFlag("jackkill"))
		{
			CommandConsole.AddCommand("punishme", SpawnJack);
		}
		AudioSource component = GetComponent<AudioSource>();
		if (GetCurrentGamemode() != null && GetCurrentGamemode().startSound != null && component != null)
		{
			component.clip = GetCurrentGamemode().startSound;
			component.volume = GetCurrentGamemode().startSoundVolume;
		}
		if (component != null)
		{
			component.Play();
		}
	}

	private void OnEnable()
	{
		gMan = this;
	}

	private void OnDisable()
	{
		isPaused = false;
		showCursor = true;
	}

	private IEnumerator LoadIn()
	{
		isPaused = true;
		SetTimescale(0f);
		SetLoading(b: true);
		uiMan.SetFadeAmount(1f);
		showCursor = false;
		yield return new WaitForSecondsRealtime(loadTimer);
		if (WorldLoader.instance != null && WorldLoader.instance.gameObject.activeInHierarchy && WorldLoader.instance.enabled)
		{
			while (!WorldLoader.isLoaded)
			{
				yield return null;
			}
		}
		else
		{
			yield return new WaitForSecondsRealtime(0.2f);
			SetTimescale(1f);
			SetLoading(b: false);
		}
		uiMan.FadeIn();
		yield return new WaitForSecondsRealtime(1f);
		if (gamemode == null)
		{
			uiMan.header.ShowText("ASCEND");
		}
		else if (IsHardmode())
		{
			uiMan.header.ShowText("<color=red>" + gamemode.introText);
		}
		else
		{
			uiMan.header.ShowText(gamemode.introText);
		}
	}

	private void Update()
	{
		if (!Application.isFocused)
		{
			if (!SettingsManager.settings.vsync)
			{
				Application.targetFrameRate = 25;
			}
		}
		else if (!SettingsManager.settings.vsync)
		{
			Application.targetFrameRate = SettingsManager.GetTargetFramerate();
		}
		if (loadTimer > 0f)
		{
			loadTimer -= Time.deltaTime;
			return;
		}
		if (canPause && !OS_Manager.inUse && !loading && !reviving && InputManager.GetButton("Pause").Down)
		{
			if (!isPaused)
			{
				Pause();
			}
			else
			{
				UnPause();
			}
		}
		if (CL_UIManager.debug && DebugMenu.initialized)
		{
			DebugMenu.UpdateDebugText("player-experience", "<color=yellow>Player Experience: " + CL_ProgressionManager.playerExperience);
			DebugMenu.UpdateDebugText("gametimer", "Game Timer: " + Math.Round(gameTime, 1) + " :: Real Time: " + Math.Round(Time.unscaledDeltaTime, 1) + " :: Current Warp: " + checkpointSpacewarp);
		}
		if ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && Input.GetKeyDown(KeyCode.F12))
		{
			Screenshot.TakeScreenshot(3);
		}
		if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.Semicolon))
		{
			RestartScene();
		}
		if (dead)
		{
			SetTimescale(Mathf.Lerp(timeScale, 0f, Time.unscaledDeltaTime * 1f));
			return;
		}
		float num = GetPlayerBestTravelDistance() * playerTravelSpeed;
		if (uiMan != null && uiMan.scoreTracker != null)
		{
			uiMan.scoreTracker.text = $"Score: {Mathf.RoundToInt(num)}";
			uiMan.ascentTracker.text = $"Climb Distance: {Math.Round(GetPlayerBestTravelDistance(), 2)}";
			uiMan.ascentRateTracker.text = $"Climb Speed: {Math.Round(playerTravelSpeed, 2)}";
			if (previousHighScore > num)
			{
				uiMan.highScoreTracker.text = $"High Score: {Mathf.RoundToInt(previousHighScore)}";
			}
			else
			{
				uiMan.highScoreTracker.text = $"High Score: {Mathf.RoundToInt(num)}";
			}
		}
		if (isPaused || loading)
		{
			return;
		}
		if (allowScores)
		{
			float playerCorrectedHeight = GetPlayerCorrectedHeight();
			if (playerCorrectedHeight > playerAscent)
			{
				playerAscent = GetPlayerCorrectedHeight();
				StatManager.sessionStats.UpdateStatistic("player-ascent", playerAscent, StatManager.Statistic.DataType.Float, StatManager.Statistic.DisplayType.Meters);
			}
			if (WorldLoader.IsInNewLevel())
			{
				playerCheckDistance = Mathf.Max(GetPlayerDistanceFromCheck(), playerCheckDistance);
			}
			if (GetPlayerTravelDistance() > bestPlayerTravelDistance)
			{
				bestPlayerTravelDistance = GetPlayerTravelDistance();
				StatManager.sessionStats.UpdateStatistic("travel-distance", bestPlayerTravelDistance, StatManager.Statistic.DataType.Float, StatManager.Statistic.DisplayType.Meters);
			}
			playerCheckDistance = GetPlayerDistanceFromCheck();
			if (!GetBaseGamemode().HasTag("hideascenttracker"))
			{
				if (highScoreCooldown <= 0f && num > previousHighScore && !achievedHighScore && previousHighScore > 50f && playerCorrectedHeight > 50f)
				{
					achievedHighScore = true;
					AudioManager.PlaySound(highScoreClip, base.transform.position, 0.5f, 1f, 0f);
					uiMan.highscoreHeader.ShowText("BEST CLIMB - " + Mathf.Round(bestPlayerTravelDistance) + " METERS AT " + Math.Round(playerTravelSpeed, 2) + "M/S");
					highScoreCooldown = 5f;
				}
				if (highScoreCooldown > 0f)
				{
					highScoreCooldown -= Time.deltaTime;
				}
			}
			StatManager.sessionStats.UpdateStatistic("ascent-rate", ascentRate, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Max);
			StatManager.sessionStats.UpdateStatistic("travel-speed", playerTravelSpeed, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Max);
			StatManager.sessionStats.UpdateStatistic("game-time", gameTime, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Time);
			DebugMenu.UpdateDebugText("ascentRate", "Travel Speed: " + playerTravelSpeed);
		}
		gameTime += Time.deltaTime * checkpointSpacewarp;
		if (runTimer)
		{
			ascentRate = playerAscent / gameTime;
			playerTravelSpeed = bestPlayerTravelDistance / gameTime;
		}
	}

	private void FixedUpdate()
	{
		fixedFrameCounter++;
	}

	public void UnPause()
	{
		if (!dead)
		{
			Cursor.lockState = CursorLockMode.Locked;
			showCursor = false;
			SetTimescale(1f);
			isPaused = false;
		}
		pauseMenu.SetActive(value: false);
		AudioListener.pause = false;
		CommandConsole.HideConsole();
	}

	public void Pause()
	{
		Cursor.lockState = CursorLockMode.None;
		showCursor = true;
		pauseMenu.SetActive(value: true);
		isPaused = true;
		AudioListener.pause = true;
		SetTimescale(0f);
	}

	public void Die(string type = "")
	{
		if (dead)
		{
			return;
		}
		dead = true;
		_onPlayerDeath?.Invoke();
		StatManager.sessionStats.UpdateStatistic("deaths", 1, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add);
		CL_SaveManager.SaveState save = CL_SaveManager.GetMostRecentSaveStateByType(CL_SaveManager.SaveState.SaveType.disk);
		if (save != null)
		{
			StartCoroutine(ReviveSequence());
			return;
		}
		curDeathType = deathTypes[0];
		foreach (DeathType deathType in deathTypes)
		{
			if (type == deathType.name)
			{
				curDeathType = deathType;
			}
		}
		statManager.GetScoreScreen().SetDeathText(curDeathType.deathText);
		statManager.GetScoreScreen().SetTip(GetReleventTip());
		StartCoroutine(EndGameSequence());
		localPlayer.KillEffects(type);
		IEnumerator ReviveSequence()
		{
			CL_EventManager.StopAllEvents();
			reviving = true;
			localPlayer.clipHandler.GetGroup("player").GetSet("death").Play(1f);
			SetTimescale(0.1f);
			uiMan.reviveGroup.gameObject.SetActive(value: true);
			if (WorldLoader.instance != null)
			{
				WorldLoader.instance.ClearCurrentGenerator();
			}
			localPlayer.SetGravityMult(1f);
			localPlayer.SetGravity(b: true);
			yield return new WaitForSecondsRealtime(1f);
			float fadeSpeed = 0.2f;
			AudioSource reviveAudio = CL_UIManager.instance.reviveGroup.GetComponent<AudioSource>();
			localPlayer.Lock();
			while (uiMan.reviveGroup.alpha < 1f)
			{
				reviveAudio.volume += Time.unscaledDeltaTime * fadeSpeed * 0.5f;
				uiMan.reviveGroup.alpha += Time.unscaledDeltaTime * fadeSpeed;
				yield return null;
			}
			GetComponent<AudioSource>().Play();
			save.UpdatePlayerData(localPlayer);
			CL_SaveManager.LoadSave(save);
			yield return new WaitForSecondsRealtime(2f);
			localPlayer.SetGravityMult(1f);
			localPlayer.SetGravity(b: true);
			dead = false;
			SetTimescale(1f);
			localPlayer.UnLock();
			localPlayer.AddGripStrength(20f);
			yield return new WaitForSecondsRealtime(0.5f);
			if (WorldLoader.initialized)
			{
				while (!WorldLoader.isLoaded)
				{
					yield return null;
				}
			}
			yield return new WaitForSecondsRealtime(0.5f);
			reviving = false;
			while (uiMan.reviveGroup.alpha > 0f)
			{
				uiMan.reviveGroup.alpha -= Time.unscaledDeltaTime;
				reviveAudio.volume -= Time.unscaledDeltaTime * 1f;
				yield return null;
			}
			uiMan.reviveGroup.alpha = 0f;
			reviveAudio.volume = 0f;
			reviving = false;
			lockPlayer = false;
			localPlayer.SetGravityMult(1f);
			localPlayer.SetGravity(b: true);
			CL_UIManager.instance.SetVignetteTarget("bloodied", 0f);
			uiMan.reviveGroup.gameObject.SetActive(value: false);
			uiMan.ResetVignettes();
			CL_AchievementManager.SetAchievementValue("ACH_REVIVE", b: true);
			yield return new WaitForSecondsRealtime(1f);
			localPlayer.SetGravity(b: true);
			CL_UIManager.instance.SetVignetteTarget("bloodied", 0f);
			uiMan.reviveGroup.alpha = 0f;
			uiMan.reviveGroup.gameObject.SetActive(value: false);
		}
	}

	public void Win()
	{
		StartCoroutine(EndGameSequence(win: true));
	}

	private IEnumerator EndGameSequence(bool win = false)
	{
		dead = true;
		SetTimescale(0.1f);
		gameTime = (float)Math.Round(gameTime, 2, MidpointRounding.AwayFromZero);
		float timeDifference = 0f;
		if (gamemode.GetGamemodeSaveData() != null && gamemode.GetGamemodeSaveData().stats.HasStatistic("best-time"))
		{
			float statisticFloat = StatManager.GetStatisticFloat(gamemode.GetGamemodeSaveData().stats, "best-time");
			timeDifference = gameTime - statisticFloat;
		}
		Debug.Log("Gametime: " + gameTime);
		uiMan.SetFadeTarget(1f);
		yield return new WaitForSecondsRealtime(1f);
		isPaused = true;
		gamemode.Finish(gameTime, win);
		EndGameStatUpdate(win);
		CL_ProgressionManager.UpdateUnlocks(showPopups: true);
		yield return null;
		statManager.ShowScoreScreen(win);
		if (win && timeDifference < 0f && gamemode.timeGoal)
		{
			statManager.GetScoreScreen(win).PlayTimeReductionAnimation(timeDifference);
		}
		CL_GameTracker.SaveSession();
		Cursor.lockState = CursorLockMode.None;
		showCursor = true;
		yield return new WaitForSecondsRealtime(0.5f);
		CL_ProgressionManager.instance?.deathList?.Check();
		float fadeOut = 1f;
		AudioManager.FadeOutMusic();
		AudioManager.instance.gameMixer.audioMixer.GetFloat("MasterVolume", out fadeOut);
		while (fadeOut > -80f)
		{
			fadeOut -= Time.unscaledDeltaTime * 10f;
			AudioManager.instance.gameMixer.audioMixer.SetFloat("MasterVolume", fadeOut);
			AudioManager.instance.gameMixer.audioMixer.SetFloat("AmbienceVolume", fadeOut);
			AudioManager.instance.gameMixer.audioMixer.SetFloat("EffectsVolume", fadeOut);
			yield return null;
		}
		Cursor.lockState = CursorLockMode.None;
	}

	private void EndGameStatUpdate(bool win = false)
	{
		StatManager.sessionStats.UpdateStatistic("death-height", GetPlayerCorrectedHeight(), StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Max, StatManager.Statistic.DisplayType.Meters, StatManager.Statistic.ModType.Max);
		float playerScore = gamemode.GetPlayerScore(win);
		StatManager.sessionStats.UpdateStatistic("score", playerScore, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Max);
		StatManager.sessionStats.UpdateStatistic("highest-ascent", playerAscent, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Max, StatManager.Statistic.DisplayType.Meters, StatManager.Statistic.ModType.Max);
		StatManager.sessionStats.UpdateStatistic("combined-ascent-rate", ascentRate, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed);
		StatManager.sessionStats.UpdateStatistic("best-travel-distance", bestPlayerTravelDistance, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Max, StatManager.Statistic.DisplayType.Meters, StatManager.Statistic.ModType.Max);
		StatManager.sessionStats.UpdateStatistic("combined-travel-speed", playerTravelSpeed, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed);
		if (StatManager.saveData.gameStats.HasStatistic("combined-ascent-rate") && StatManager.saveData.gameStats.HasStatistic("runs"))
		{
			float num = ((float)StatManager.saveData.gameStats.GetStatistic("combined-ascent-rate").GetValue() + ascentRate) / (float)((int)StatManager.saveData.gameStats.GetStatistic("runs").GetValue() + 1);
			StatManager.sessionStats.UpdateStatistic("average-ascent-rate", num, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Set);
			float num2 = ((float)StatManager.saveData.gameStats.GetStatistic("combined-travel-speed").GetValue() + playerTravelSpeed) / (float)((int)StatManager.saveData.gameStats.GetStatistic("runs").GetValue() + 1);
			StatManager.sessionStats.UpdateStatistic("average-travel-speed", num2, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Set);
		}
		else
		{
			StatManager.sessionStats.UpdateStatistic("average-ascent-rate", ascentRate, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Set);
			StatManager.sessionStats.UpdateStatistic("average-travel-speed", playerTravelSpeed, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Speed, StatManager.Statistic.ModType.Set);
		}
		StatManager.sessionStats.UpdateStatistic("game-time", gameTime, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Time);
		if (win)
		{
			StatManager.sessionStats.UpdateStatistic("wins", 1, StatManager.Statistic.DataType.Int);
			if (gamemode.timeGoal)
			{
				StatManager.sessionStats.UpdateStatistic("best-time", gameTime, StatManager.Statistic.DataType.Float, StatManager.Statistic.ModType.Min, StatManager.Statistic.DisplayType.Time, StatManager.Statistic.ModType.Min);
			}
		}
	}

	public static bool isDead()
	{
		return dead;
	}

	public void SetGamemode(M_Gamemode mode)
	{
		Debug.Log("Gamemode Set to " + mode);
		gamemode.SavePlayerTempInfo(playerAscent, bestPlayerTravelDistance);
		gamemode = mode;
		if (mode.HasSavedPlayerInfo())
		{
			playerAscent = mode.GetSavedPlayerAscent();
			bestPlayerTravelDistance = mode.GetSavedPlayerTravelDistance();
		}
		if (baseGamemode == null || mode.baseGamemode)
		{
			baseGamemode = gamemode;
		}
	}

	public void LoadScene(string l, bool async = false)
	{
		if (async)
		{
			SceneManager.LoadSceneAsync(l);
		}
		else
		{
			SceneManager.LoadScene(l);
		}
	}

	public void LoadScene(string[] args)
	{
		SceneManager.LoadScene(args[0]);
	}

	public void LoadLevels(string[] args)
	{
		if (args.Length == 0)
		{
			CommandConsole.Log("Error: Incorrect Formatting. Use level names as arguments, one for each level.");
			return;
		}
		gamemodeArgs.AddRange(args);
		M_Gamemode gamemodeAsset = CL_AssetManager.GetGamemodeAsset("GM_Level_Tester");
		SetGamemode(gamemodeAsset);
		baseGamemode = gamemodeAsset;
		SceneManager.LoadScene("Game-Main");
	}

	public void RestartScene()
	{
		dead = false;
		gamemode = baseGamemode;
		SceneManager.LoadScene(SceneManager.GetActiveScene().name);
	}

	public static void SetLoading(bool b)
	{
		CL_UIManager.SetLoading(b);
		gMan.loading = b;
		if (b)
		{
			SetTimescale(0f);
			gMan.isPaused = true;
		}
		else
		{
			SetTimescale(1f);
			gMan.isPaused = false;
		}
	}

	public static void SetGameFlag(string name, bool state, string data = "", bool save = false, bool presession = false)
	{
		if (presession)
		{
			if (presessionFlags == null)
			{
				presessionFlags = new List<SessionFlag>();
			}
			bool flag = false;
			foreach (SessionFlag presessionFlag in presessionFlags)
			{
				if (presessionFlag.name == name)
				{
					flag = true;
					presessionFlag.state = state;
					presessionFlag.data = data;
				}
			}
			if (!flag)
			{
				presessionFlags.Add(new SessionFlag
				{
					name = name,
					state = state,
					data = data
				});
			}
		}
		foreach (SessionFlag sessionFlag in gMan.sessionFlags)
		{
			if (sessionFlag.name == name)
			{
				sessionFlag.state = state;
				sessionFlag.data = data;
				if (save)
				{
					StatManager.saveData.SaveFlag(name, state, data);
				}
				return;
			}
		}
		gMan.sessionFlags.Add(new SessionFlag
		{
			name = name,
			state = state,
			data = data
		});
		if (save)
		{
			StatManager.saveData.SaveFlag(name, state, data);
		}
	}

	public static SessionFlag GetGameFlag(string name)
	{
		foreach (SessionFlag sessionFlag in gMan.sessionFlags)
		{
			if (sessionFlag.name == name)
			{
				return sessionFlag;
			}
		}
		return null;
	}

	public static bool HasActiveFlag(string name)
	{
		foreach (SessionFlag sessionFlag in gMan.sessionFlags)
		{
			if (sessionFlag.name == name)
			{
				return sessionFlag.state;
			}
		}
		if (StatManager.saveData == null)
		{
			return false;
		}
		if (StatManager.saveData != null)
		{
			foreach (StatManager.SaveData.SaveFlags flag in StatManager.saveData.flags)
			{
				if (flag.name == name)
				{
					return flag.value;
				}
			}
		}
		return false;
	}

	public static void ChangeState(string s)
	{
		CommandConsole.Log("State Change: " + s);
		switch (s)
		{
		case "die":
			gMan.Die();
			break;
		case "win":
			gMan.Win();
			CommandConsole.Log("Game Ended");
			break;
		case "restart":
			gMan.RestartScene();
			break;
		}
	}

	public static void AddRoaches(int i)
	{
		roaches = Mathf.Clamp(roaches + i, 0, 999);
		if (!gamemode.IsCompetitive())
		{
			StatManager.GetStatisticInt(StatManager.sessionStats, "total-banked-roaches");
			_ = 0;
			if (!SettingsManager.settings.g_iron && !gamemode.IsCompetitive())
			{
				StatManager.sessionStats.UpdateStatistic("bank-roaches", roaches, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Set, StatManager.Statistic.DisplayType.Default, StatManager.Statistic.ModType.Set);
			}
			if (i > 0)
			{
				StatManager.sessionStats.UpdateStatistic("total-banked-roaches", i, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add);
			}
		}
	}

	private void GrabSavedRoaches()
	{
		if (baseGamemode != null)
		{
			int num = 0;
			if (SettingsManager.settings != null && !SettingsManager.settings.g_iron && !gamemode.IsCompetitive() && baseGamemode.saveRoaches)
			{
				num = StatManager.saveData.GetRoachBankByID(IsHardmode() ? (gamemode.roachBankID + "-hard") : gamemode.roachBankID).value;
			}
			Debug.Log("Pulling roaches: " + num);
			roaches = num;
		}
		else
		{
			Debug.Log("No base gamemode found. Resetting roaches.");
			roaches = 0;
		}
	}

	public void SetTargetFramerate(int fps)
	{
		SettingsManager.settings.targetFramerate = fps;
		Application.targetFrameRate = fps;
	}

	public void SetTargetFramerate(string[] args)
	{
		if (args.Length == 0)
		{
			CommandConsole.Log("Current Framerate is " + Application.targetFrameRate);
			return;
		}
		int result = Application.targetFrameRate;
		if (int.TryParse(args[0], out result))
		{
			Application.targetFrameRate = result;
		}
		else
		{
			CommandConsole.Log("Error: Framerate needs to be an integer");
		}
	}

	public FXManager GetFXManager()
	{
		return fxMan;
	}

	public void TransitionFade(float waitTime)
	{
		StartCoroutine("TransitionCoroutine", waitTime);
	}

	private IEnumerator TransitionCoroutine(float waitTime)
	{
		lockPlayer = true;
		uiMan.FadeOut();
		yield return new WaitForSeconds(waitTime);
		uiMan.FadeIn();
		lockPlayer = false;
	}

	public float PlayerDistance(Vector3 location)
	{
		if (localPlayer == null)
		{
			return float.PositiveInfinity;
		}
		return Vector3.Distance(localPlayer.transform.position, location);
	}

	public float PlayerHeightDistance(Vector3 location)
	{
		if (!localPlayer)
		{
			return 0f;
		}
		return Mathf.Abs(localPlayer.transform.position.y - location.y);
	}

	public float GetPlayerHeight()
	{
		if (!localPlayer)
		{
			return 0f;
		}
		return localPlayer.transform.position.y;
	}

	public float GetPlayerCorrectedHeight()
	{
		if (!localPlayer)
		{
			return 0f;
		}
		return localPlayer.transform.position.y - currentWorldOffset;
	}

	public void SetPlayerDistanceCheckPosition(Vector3 p, float warp)
	{
		lastPlayerDistanceCheckPosition = p;
		playerLastTravelDistance += playerCheckDistance;
		playerCheckDistance = 0f;
		checkpointSpacewarp = warp;
	}

	public void ResetPlayerDistanceCheckPosition(Vector3 p, float setLastTravelDistance, float setCheckDistance, float warp, float bestTravelDistance)
	{
		lastPlayerDistanceCheckPosition = p;
		playerLastTravelDistance = setLastTravelDistance;
		playerCheckDistance = setCheckDistance;
		checkpointSpacewarp = warp;
	}

	public void SetPlayerLastTravelDistance(float f)
	{
		playerLastTravelDistance = f;
	}

	public void SetPlayerBestTravelDistance(float f)
	{
		bestPlayerTravelDistance = f;
	}

	public Vector3 GetPlayerOffsetFromLastCheck()
	{
		return lastPlayerDistanceCheckPosition - localPlayer.transform.position;
	}

	public Vector3 GetPlayerDistanceCheckPosition()
	{
		return lastPlayerDistanceCheckPosition;
	}

	public float GetPlayerDistanceFromCheck()
	{
		return Vector3.Distance(localPlayer.transform.position, lastPlayerDistanceCheckPosition) * checkpointSpacewarp;
	}

	public static float GetPlayerTravelDistance()
	{
		return gMan.playerLastTravelDistance + gMan.playerCheckDistance;
	}

	public static float GetPlayerLastTravelDistance()
	{
		return gMan.playerLastTravelDistance;
	}

	public void TimescaleCommand(string[] args)
	{
		if (args.Length < 1)
		{
			SetTimescaleMult(1f);
		}
		else
		{
			SetTimescaleMult(float.Parse(args[0]));
		}
	}

	private void OffsetWorldCommand(string[] args)
	{
		if (args.Length < 1)
		{
			CommandConsole.Log("Error: Incorrect Formatting. Height Required.");
		}
		else
		{
			SetWorldOffset(float.Parse(args[0]));
		}
	}

	public void SetWorldOffset(float amount)
	{
		if (WorldLoader.initialized)
		{
			WorldLoader.instance.SetOffset(amount);
		}
		if ((UnityEngine.Object)(object)AstarPath.active != null)
		{
			AstarPath.active.Scan();
		}
		GameEntity.OffsetEntities(amount);
		if (DarkMachineFunctions.offsetAction != null)
		{
			DarkMachineFunctions.offsetAction(amount);
		}
		SetPlayerDistanceCheckPosition(ENT_Player.playerObject.transform.position, 1f);
		currentWorldOffset += amount;
	}

	public void ShakeCam(float amount)
	{
		localPlayer.camRoot.ShakeCamera(amount);
	}

	public void TeleportPlayer(Vector3 pos)
	{
		localPlayer.Teleport(pos);
	}

	public void TeleportPlayer(Vector3 pos, Quaternion rot)
	{
		localPlayer.Teleport(pos, rot);
	}

	public void TeleportPlayer(string[] args)
	{
		if (args.Length < 3)
		{
			CommandConsole.Log("Error: Incorrect Formatting. Use teleportplayer x y z.");
		}
		else
		{
			localPlayer.Teleport(new Vector3(float.Parse(args[0]), float.Parse(args[1]), float.Parse(args[2])));
		}
	}

	public void SetRoaches(string[] args)
	{
		if (args.Length < 1)
		{
			CommandConsole.Log("Error: Incorrect Formatting. Use setroaches X");
		}
		else
		{
			roaches = int.Parse(args[0]);
		}
	}

	public float GetGameTime()
	{
		return gameTime;
	}

	public static string GetGamemodeName(bool includeOptions = true, bool mainMode = false)
	{
		string gamemodeName = gamemode.GetGamemodeName(includeOptions);
		if (mainMode)
		{
			gamemodeName = gMan.baseGamemode.GetGamemodeName(includeOptions);
			Debug.Log("Getting the main mode: " + gamemodeName);
		}
		return gamemodeName;
	}

	public static M_Gamemode GetCurrentGamemode()
	{
		return gamemode;
	}

	public static M_Gamemode GetBaseGamemode()
	{
		return gMan.baseGamemode;
	}

	public void SetTimerState(bool b)
	{
		runTimer = b;
	}

	public float GetPlayerAscent()
	{
		return playerAscent;
	}

	public float GetPlayerBestTravelDistance()
	{
		return bestPlayerTravelDistance;
	}

	public float GetPlayerTravelSpeed()
	{
		return playerTravelSpeed;
	}

	public static bool IsLoading()
	{
		return gMan.loading;
	}

	public void ListEntities(string[] args)
	{
		foreach (GameEntity gameEntityPrefab in gameEntityPrefabs)
		{
			Item_Object component = gameEntityPrefab.GetComponent<Item_Object>();
			if (!(component != null) || component.itemData.IsUnlocked())
			{
				CommandConsole.Log("Game Entity : " + gameEntityPrefab.name.ToLower());
			}
		}
	}

	public void ListLevels(string[] args)
	{
		foreach (GameObject levelPrefab in CL_AssetManager.GetFullCombinedAssetDatabase().levelPrefabs)
		{
			M_Level component = levelPrefab.GetComponent<M_Level>();
			if (!(component != null) || component.showInLevelList)
			{
				CommandConsole.Log("Level : " + levelPrefab.name.ToLower());
			}
		}
	}

	public void NoTarget(string[] args)
	{
		if (args.Length == 0)
		{
			noTarget = !noTarget;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false/0/1).");
				return;
			}
			noTarget = Convert.ToBoolean(args[0]);
		}
		CommandConsole.Log("Notarget set to " + noTarget);
	}

	private void ListFlags(string[] obj)
	{
		foreach (SessionFlag sessionFlag in sessionFlags)
		{
			CommandConsole.Log($"Flag: {sessionFlag.name} -- {sessionFlag.state}");
		}
	}

	public void SpawnEntity(string[] args)
	{
		if (args.Length == 0)
		{
			CommandConsole.Log("Entity Must Have Name.");
			return;
		}
		if (!entityPrefabDictionary.ContainsKey(args[0]))
		{
			CommandConsole.Log("No entity with the name '" + args[0] + "' exists.");
			return;
		}
		Vector3 position = Camera.main.transform.position + Camera.main.transform.forward;
		Quaternion identity = Quaternion.identity;
		if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out var hitInfo, float.PositiveInfinity))
		{
			position = hitInfo.point;
			identity = Quaternion.LookRotation(hitInfo.normal);
			GameEntity gameEntity = UnityEngine.Object.Instantiate(entityPrefabDictionary[args[0].ToLower()], position, identity);
			if (gameEntity.spawnWithBounds)
			{
				Collider component = gameEntity.GetComponent<Collider>();
				if (component != null)
				{
					Bounds bounds = component.bounds;
					Vector3 vector = hitInfo.normal * bounds.extents.magnitude;
					gameEntity.transform.position += vector;
				}
			}
		}
		else
		{
			UnityEngine.Object.Instantiate(entityPrefabDictionary[args[0].ToLower()].gameObject, position, identity);
		}
	}

	public void SpawnJack(string[] args)
	{
		if (args.Length == 0 || args[0] == "")
		{
			CommandConsole.Log("Incorrect Format, include difficulty:\n<color=green>0 (EASY)</color>, 1 (NORMAL), <color=yellow>2 (HARD)</color>, <color=red>3 (NIGHTMARE)</color>. \nExample: punishme 3");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(CL_AssetManager.GetAssetGameObject("DEN_Jack"), ENT_Player.playerObject.transform.position + Vector3.up * -40f, Quaternion.identity);
		int num = int.Parse(args[0]);
		DEN_SimpleChaseKiller component = gameObject.GetComponent<DEN_SimpleChaseKiller>();
		if (num < 5)
		{
			switch (num)
			{
			case 0:
				component.speedIncreaseRate = 0f;
				component.speed = 3f;
				CommandConsole.Log("Jack Difficulty: <color=green>EASY</color>");
				break;
			case 1:
				component.speedIncreaseRate = 0.005f;
				component.speed = 5f;
				CommandConsole.Log("Jack Difficulty: MEDIUM");
				break;
			case 2:
				component.speedIncreaseRate = 0.01f;
				component.speed = 7f;
				CommandConsole.Log("Jack Difficulty: <color=yellow>HARD</color>");
				break;
			case 3:
				component.speedIncreaseRate = 0.03f;
				component.speed = 7f;
				component.ignoreCollisions = true;
				CommandConsole.Log("Jack Difficulty: <color=red>NIGHTMARE</color>");
				break;
			case 4:
				component.speedIncreaseRate = 0.06f;
				component.speed = 10f;
				component.ignoreCollisions = true;
				CommandConsole.Log("Jack <color=purple>SECRET</color> Difficulty: <color=purple>ULTRA-NIGHTMARE</color>\n<color=red>Good Luck. You will need it.</color>");
				break;
			}
			CommandConsole.Log("<color=grey>Spawned the little freaky guy.</color> <color=red>Run.</color>");
		}
		else
		{
			UnityEngine.Object.Destroy(gameObject);
			CommandConsole.Log("<color=purple>NO. WHY.</color> Go seek help. Please.");
		}
	}

	public bool IsReviving()
	{
		return reviving;
	}

	public string GetReleventTip()
	{
		List<TipList> list = new List<TipList>();
		list.Add(generalTips);
		if (curDeathType != null && curDeathType.tipList != null)
		{
			list.Add(curDeathType.tipList);
		}
		if (localPlayer != null && curDeathType != null && localPlayer.GetLastHitSource() != curDeathType.name)
		{
			foreach (DeathType deathType in deathTypes)
			{
				if (localPlayer.GetLastHitSource() == deathType.name && deathType.tipList != null)
				{
					list.Add(deathType.tipList);
					break;
				}
			}
		}
		if (WorldLoader.initialized && WorldLoader.instance.GetCurrentLevel() != null)
		{
			if (WorldLoader.instance.GetCurrentLevel().level.subRegion != null && WorldLoader.instance.GetCurrentLevel().level.subRegion.tips != null)
			{
				list.AddRange(WorldLoader.instance.GetCurrentLevel().level.subRegion.tips);
			}
			if (WorldLoader.instance.GetCurrentLevel().level.tips != null)
			{
				list.AddRange(WorldLoader.instance.GetCurrentLevel().level.tips);
			}
		}
		return list[UnityEngine.Random.Range(0, list.Count)].GetTip();
	}

	public float GetPlayerAscentRate()
	{
		return ascentRate;
	}

	internal void SetGameTime(float f)
	{
		gameTime = f;
	}

	public static bool IsSafe()
	{
		if (gMan != null && gMan.isSafe && ENT_Player.playerObject != null)
		{
			return true;
		}
		return false;
	}

	public static void SetSafe(bool b)
	{
		if (gMan != null)
		{
			gMan.isSafe = b;
		}
		if (gMan.isSafe)
		{
			CL_UIManager.instance.safeAreaText.Show();
		}
		else
		{
			CL_UIManager.instance.safeAreaText.Hide();
		}
	}

	public static bool AreAchievementsAllowed()
	{
		if (gamemode.allowAchievements && gMan.baseGamemode.allowAchievements)
		{
			return true;
		}
		return false;
	}

	public static bool IsHardmode()
	{
		if (GetCurrentGamemode() == null)
		{
			return SettingsManager.settings.g_hard;
		}
		if (GetCurrentGamemode().allowHardmode)
		{
			return SettingsManager.settings.g_hard;
		}
		return false;
	}

	public static bool IsIronKnuckle()
	{
		if (GetCurrentGamemode() == null)
		{
			return SettingsManager.settings.g_iron;
		}
		if (GetCurrentGamemode().allowIronKnuckle)
		{
			return SettingsManager.settings.g_iron;
		}
		return false;
	}

	public static void ResetTimescale()
	{
		timeScale = 1f;
		timeScaleMult = 1f;
		tempTimeScaleMult = 1f;
		RefreshTimescale();
	}

	public static void SetTimescale(float m)
	{
		timeScale = m;
		RefreshTimescale();
	}

	public static float GetBaseTimescale()
	{
		return timeScale;
	}

	public static void SetTimescaleMult(float mult)
	{
		timeScaleMult = mult;
		RefreshTimescale();
	}

	public static void RefreshTimescale()
	{
		Time.timeScale = timeScale * timeScaleMult * tempTimeScaleMult;
	}

	public void FreezeForTime(float seconds = 0.1f, float scale = 0f)
	{
		if (freezeFrameCoroutine != null)
		{
			StopCoroutine(freezeFrameCoroutine);
		}
		freezeFrameCoroutine = StartCoroutine(FreezeFrame());
		IEnumerator FreezeFrame()
		{
			tempTimeScaleMult = scale;
			RefreshTimescale();
			yield return new WaitForSecondsRealtime(seconds);
			tempTimeScaleMult = 1f;
			RefreshTimescale();
		}
	}

	private void SetupFlags(bool regenerate = false)
	{
		if (GetGameFlag("sinkcode") == null || string.IsNullOrEmpty(GetGameFlag("sinkcode").data) || regenerate)
		{
			SetGameFlag("sinkcode", state: true, UnityEngine.Random.Range(1000, 9999).ToString(), save: true);
		}
		if (GetGameFlag("chutecode") == null || string.IsNullOrEmpty(GetGameFlag("chutecode").data) || regenerate)
		{
			SetGameFlag("chutecode", state: true, UnityEngine.Random.Range(1000, 9999).ToString(), save: true);
		}
	}

	public static float GetGametime()
	{
		return gMan.gameTime;
	}
}
