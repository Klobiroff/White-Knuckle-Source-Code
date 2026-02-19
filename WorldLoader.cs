using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(HandholdManager))]
public class WorldLoader : MonoBehaviour
{
	public class SkyboxManager
	{
		public static List<GameObject> activeSkyboxes;

		public static void UnloadSkyboxes()
		{
			if (activeSkyboxes != null && activeSkyboxes.Count > 0)
			{
				for (int num = activeSkyboxes.Count - 1; num >= 0; num--)
				{
					UnityEngine.Object.Destroy(activeSkyboxes[num]);
				}
				activeSkyboxes.Clear();
			}
		}

		public static void AddSkybox(GameObject s)
		{
			if (activeSkyboxes == null)
			{
				activeSkyboxes = new List<GameObject>();
			}
			activeSkyboxes.Add(s);
		}
	}

	[Serializable]
	public class LevelInfo
	{
		public M_Level level;

		public GameObject spawnedLOD;

		[DoNotSerialize]
		public BranchInfo branch;

		public float lowBounds;

		public float highBounds;

		[HideInInspector]
		[DoNotSerialize]
		public List<LevelInfo> connectedLevels;

		public bool loaded;

		public bool adjacent;

		public bool stopLevel;

		public void DestroyLevelObject()
		{
			if (spawnedLOD != null)
			{
				UnityEngine.Object.Destroy(spawnedLOD);
			}
			UnityEngine.Object.Destroy(level.gameObject);
		}
	}

	[Serializable]
	public class BranchInfo
	{
		public class LevelId
		{
			public int id;

			public string level;

			public string region;

			public string subRegion;
		}

		public string id;

		[DoNotSerialize]
		public M_GenerationBranch generationBranch;

		[HideInInspector]
		[DoNotSerialize]
		public BranchInfo parent;

		[HideInInspector]
		[DoNotSerialize]
		public LevelInfo parentLevel;

		[HideInInspector]
		public List<BranchInfo> children;

		public Transform originTransform;

		[HideInInspector]
		public List<LevelInfo> levelTracker = new List<LevelInfo>();

		internal List<LevelId> levelIDs;

		internal List<LevelId> pausedLevelIDs;

		[HideInInspector]
		public LevelInfo currentLevel;

		private int currentLevelId;

		public List<LevelId> GetLevelIds()
		{
			return levelIDs;
		}

		public List<LevelId> GetLevelIdsAfterRegion(string regionName)
		{
			List<LevelId> list = new List<LevelId>();
			bool flag = false;
			for (int i = 0; i < levelIDs.Count; i++)
			{
				if (levelIDs[i].region == regionName && list.Count == 0)
				{
					flag = true;
				}
				else if (flag)
				{
					list.Add(levelIDs[i]);
				}
			}
			return list;
		}
	}

	[Serializable]
	public class GenerationParameters
	{
		public enum GenerationType
		{
			standard,
			continued,
			replace,
			generateUntilFound
		}

		public enum ReachEndType
		{
			restart,
			stop
		}

		public GenerationType generationType;

		public ReachEndType endType;

		public bool forceResetGeneratorToGamemode;

		public WorldGenerator generator;

		public float generationHeightOffset;

		public M_Region lastRegion;

		public M_Region startRegion;

		public List<M_Level> preloadLevels;

		public M_Level targetLevel;

		public bool removeLevelsBeforeTarget;

		public bool setPlayerPositionToTargetLevel = true;

		public bool setPlayerPositionToStartLevel;

		public List<M_Level.SaveData> levelData;

		public bool loadSavedEntities;

		public List<string> flags;

		public int seedOffset;
	}

	public bool active = true;

	public List<M_Level> introSegments;

	public List<M_Level> levels;

	[HideInInspector]
	public List<BranchInfo> branchTracker;

	[HideInInspector]
	public BranchInfo currentBranch;

	[HideInInspector]
	private List<BranchInfo> branches;

	private int idCounter;

	public static bool inNewLevel;

	private LevelInfo latestLevel;

	private Vector3 levelEntryPosition;

	private Vector3 levelExitPosition;

	private HandholdManager handholdManager;

	private float curLevelMinBounds;

	private float curLevelMaxBounds;

	private List<M_Level> previousLevels = new List<M_Level>();

	private List<M_Level> levelOrdering = new List<M_Level>();

	public List<M_Region> regions;

	private float heightTarget = 50f;

	private M_Region currentRegion;

	private M_Subregion currentSubregion;

	public static WorldLoader instance;

	private bool loading;

	public M_Level loadTestlevel;

	public M_Region loadTestRegion;

	public M_Subregion loadTestSubregion;

	public int seed;

	public int startingSeed;

	private static int presetSeed;

	public static bool customSeed;

	private ENT_Player.SaveData playerSave = new ENT_Player.SaveData();

	public static bool initialized;

	public static bool isLoaded;

	private Transform lodRoot;

	private WorldGenerator currentGenerator;

	private List<GameObject> visibleLODs = new List<GameObject>();

	internal static int safeAreaCount;

	private M_Chamber activeChamber;

	private static Transform currentNonLevelParent;

	private void Awake()
	{
		instance = this;
		if (presetSeed != 0)
		{
			Debug.Log("Using custom seed: " + presetSeed);
			customSeed = true;
		}
	}

	public void Initialize()
	{
		safeAreaCount = 0;
		handholdManager = GetComponent<HandholdManager>();
		branches = new List<BranchInfo>();
		currentBranch = new BranchInfo();
		currentBranch.id = "branch-root";
		currentBranch.levelTracker = new List<LevelInfo>();
		currentBranch.children = new List<BranchInfo>();
		branches.Add(currentBranch);
		if (!active || !base.gameObject.activeSelf)
		{
			return;
		}
		lodRoot = new GameObject("LOD Root").transform;
		lodRoot.parent = base.transform;
		StopAllCoroutines();
		if (presetSeed != 0)
		{
			Debug.Log("Using custom seed: " + presetSeed);
			seed = presetSeed;
			customSeed = true;
			presetSeed = 0;
		}
		else
		{
			customSeed = false;
			if (seed == 0 || seed == -1)
			{
				seed = UnityEngine.Random.Range(0, 10000000);
			}
		}
		if (!CL_SaveManager.loadSessionSaveOnLoad)
		{
			StartCoroutine(GenerateLevels(GetCurrentBranch()));
			if (currentBranch.levelTracker != null && currentBranch.levelTracker.Count > 0)
			{
				currentBranch.currentLevel = currentBranch.levelTracker[0];
				if (currentBranch.currentLevel.level.spawnPosition != null)
				{
					ENT_Player.playerObject.Teleport(currentBranch.currentLevel.level.spawnPosition.position, currentBranch.currentLevel.level.spawnPosition.rotation);
				}
			}
			else
			{
				isLoaded = true;
			}
		}
		initialized = true;
		CommandConsole.AddCommand("teleportplayertolevel", TeleportPlayerToTargetLevel);
		CommandConsole.AddCommand("listloadedlevels", ListLoadedLevels);
		CommandConsole.AddCommand("getgenerationseed", GetSeed);
		CommandConsole.AddCommand("setgenerationseed", ReloadWithSeed);
		startingSeed = seed;
	}

	public BranchInfo GetNewBranch(string id)
	{
		BranchInfo branchInfo = new BranchInfo();
		branchInfo.id = id;
		branchInfo.levelTracker = new List<LevelInfo>();
		branchInfo.children = new List<BranchInfo>();
		branches.Add(branchInfo);
		return branchInfo;
	}

	private void Update()
	{
		if (currentBranch.levelTracker == null || currentBranch.levelTracker.Count == 0 || !isLoaded)
		{
			return;
		}
		LoadUnload(CL_GameManager.gMan.localPlayer.transform.position.y);
		if (FXManager.fxMan != null && currentBranch != null && currentBranch.currentLevel.level != null && currentBranch.currentLevel.level.region != null)
		{
			float num = 0.1f;
			FXManager.defaultData.ditherLevels = Mathf.Lerp(FXManager.defaultData.ditherLevels, currentBranch.currentLevel.level.region.ditherLevels, Time.fixedDeltaTime * num);
			FXManager.defaultData.fog = Color.Lerp(FXManager.defaultData.fog, currentBranch.currentLevel.level.region.fogColor, Time.fixedDeltaTime * num);
			if (currentBranch.currentLevel != null && currentBranch.currentLevel.level.subRegion != null)
			{
				currentBranch.currentLevel.level.subRegion.Update();
			}
		}
	}

	private void OnDestroy()
	{
		if (instance == this)
		{
			initialized = false;
			instance = null;
		}
	}

	private IEnumerator GenerateLevels(BranchInfo branch, GenerationParameters genParams = null)
	{
		isLoaded = false;
		int startingLevel = branch.levelTracker.Count;
		int worldPreloadStartID = branch.levelTracker.Count;
		if (genParams == null)
		{
			genParams = new GenerationParameters();
		}
		if (genParams.forceResetGeneratorToGamemode)
		{
			genParams.generator = CL_GameManager.gamemode;
		}
		if (genParams.generator == null)
		{
			if (currentGenerator == null)
			{
				genParams.generator = CL_GameManager.gamemode;
			}
			else
			{
				genParams.generator = currentGenerator;
			}
		}
		currentGenerator = genParams.generator;
		Debug.Log("Generation Seed: " + seed);
		if (seed != -1)
		{
			seed += genParams.seedOffset;
			UnityEngine.Random.InitState(seed);
		}
		loading = true;
		CL_GameManager.SetLoading(b: true);
		List<M_Level> levelGenerationList = new List<M_Level>();
		List<M_Level> list = null;
		int playerStartLevel = startingLevel;
		if (branch.pausedLevelIDs != null && branch.pausedLevelIDs.Count > 0)
		{
			Debug.Log("Spawning from Paused Levels");
			list = new List<M_Level>();
			foreach (BranchInfo.LevelId pausedLevelID in branch.pausedLevelIDs)
			{
				M_Level levelAsset = CL_AssetManager.GetLevelAsset(pausedLevelID.level);
				if (pausedLevelID.region != "")
				{
					levelAsset.region = CL_AssetManager.GetRegionAsset(pausedLevelID.region);
				}
				if (pausedLevelID.subRegion != "")
				{
					levelAsset.subRegion = CL_AssetManager.GetSubregionAsset(pausedLevelID.subRegion);
				}
				Debug.Log(pausedLevelID.id + " LID " + pausedLevelID.level + " R: " + pausedLevelID.region + " SR: " + pausedLevelID.subRegion);
				if (levelAsset.region == null)
				{
					Debug.Log("No region found for " + pausedLevelID.level);
				}
				if (levelAsset.subRegion == null)
				{
					Debug.Log("No subregion found for " + pausedLevelID.level);
				}
				list.Add(levelAsset);
			}
			Debug.Log("Generation List Size: " + list.Count);
			branch.pausedLevelIDs.Clear();
		}
		else if (genParams.preloadLevels == null || genParams.generationType != GenerationParameters.GenerationType.generateUntilFound)
		{
			list = ((genParams.preloadLevels == null || genParams.generationType != GenerationParameters.GenerationType.replace) ? genParams.generator.GetGenerationList(genParams.lastRegion, genParams.startRegion) : genParams.preloadLevels);
		}
		else
		{
			Debug.Log("Preload levels!!");
			bool flag = false;
			Debug.Log(CL_GameManager.gamemode);
			int num = 0;
			while (!flag)
			{
				num++;
				List<M_Level> generationList = genParams.generator.GetGenerationList();
				for (int i = 0; i < generationList.Count; i++)
				{
					if (generationList[i].name == genParams.preloadLevels[0].name)
					{
						flag = true;
						if (genParams.preloadLevels.Count > 1)
						{
							generationList.InsertRange(i, genParams.preloadLevels.GetRange(1, genParams.preloadLevels.Count - 1));
						}
						playerStartLevel = i;
						list = generationList;
						worldPreloadStartID += i;
						Debug.Log($"Preload ID : {worldPreloadStartID} I: {i} Start ID: {startingLevel}");
						break;
					}
				}
				if (flag)
				{
					break;
				}
				if (num > 1000)
				{
					Debug.LogError("ERROR: COULD NOT FIND LEVEL " + genParams.preloadLevels[0].name + " IN GENERATION STEP. EXITING GAME.");
					CL_GameManager.gMan.LoadScene("Main-Menu");
					yield break;
				}
			}
		}
		levelGenerationList.AddRange(list);
		Vector3 positionOffset = Vector3.up * genParams.generationHeightOffset;
		bool isPausingGeneration = false;
		List<LevelInfo> tempLevelInfoList = new List<LevelInfo>();
		for (int j = 0; j < levelGenerationList.Count; j++)
		{
			M_Level m_Level = levelGenerationList[j];
			BranchInfo.LevelId levelId = new BranchInfo.LevelId();
			levelId.id = idCounter++;
			levelId.level = m_Level.name;
			if (m_Level.region != null)
			{
				levelId.region = m_Level.region.name;
			}
			if (m_Level.subRegion != null)
			{
				levelId.subRegion = m_Level.subRegion.name;
			}
			if (branch.levelIDs == null)
			{
				branch.levelIDs = new List<BranchInfo.LevelId>();
			}
			if (branch.pausedLevelIDs == null)
			{
				branch.pausedLevelIDs = new List<BranchInfo.LevelId>();
			}
			branch.levelIDs.Add(levelId);
			if (isPausingGeneration)
			{
				branch.pausedLevelIDs.Add(levelId);
			}
			if (isPausingGeneration)
			{
				if (m_Level.IsLastLevel())
				{
					break;
				}
				continue;
			}
			M_Level m_Level2 = UnityEngine.Object.Instantiate(m_Level, Vector3.zero, Quaternion.identity, base.transform);
			m_Level2.OnSpawn();
			if (j > 0)
			{
				if (UnityEngine.Random.value > 0.5f && m_Level2.canFlip)
				{
					m_Level2.transform.localScale = new Vector3(-1f, 1f, 1f);
					m_Level2.SetFlipped(b: true);
				}
				else
				{
					m_Level2.SetFlipped(b: false);
				}
			}
			if (branch.levelTracker.Count > 0 || branch.parentLevel != null)
			{
				Transform transform;
				if (branch.levelTracker.Count > 0)
				{
					transform = branch.levelTracker[j - 1 + startingLevel].level.GetLevelExit();
				}
				else
				{
					_ = branch.parentLevel;
					transform = branch.originTransform;
				}
				levelExitPosition = transform.position;
				Quaternion quaternion = transform.rotation * Quaternion.Inverse(m_Level2.GetLevelEntrance().rotation);
				m_Level2.transform.rotation = quaternion * m_Level2.transform.rotation;
				m_Level2.transform.position += transform.position - m_Level2.GetLevelEntrance().position;
			}
			else
			{
				levelExitPosition = positionOffset;
				m_Level2.transform.position = positionOffset;
			}
			handholdManager.LoadHandholds(m_Level2.gameObject);
			LevelInfo levelInfo = new LevelInfo();
			levelInfo.level = m_Level2;
			levelInfo.connectedLevels = new List<LevelInfo>();
			levelInfo.branch = branch;
			if (levelInfo.level.lodAsset != null)
			{
				levelInfo.spawnedLOD = UnityEngine.Object.Instantiate(levelInfo.level.lodAsset, m_Level2.transform.position, m_Level2.transform.rotation, lodRoot);
				levelInfo.spawnedLOD.transform.localScale = levelInfo.level.transform.localScale;
				levelInfo.spawnedLOD.gameObject.SetActive(value: false);
			}
			if (branch.levelTracker.Count > 0 || branch.parentLevel != null)
			{
				if (branch.levelTracker.Count > 0)
				{
					levelInfo.connectedLevels.Add(branch.levelTracker[j - 1 + startingLevel]);
					branch.levelTracker[j - 1 + startingLevel].connectedLevels.Add(levelInfo);
				}
				else
				{
					levelInfo.connectedLevels.Add(branch.parentLevel);
					branch.parentLevel.connectedLevels.Add(levelInfo);
				}
			}
			levelInfo.lowBounds = levelInfo.level.GetLevelEntrance().transform.position.y - 1f;
			levelInfo.highBounds = levelInfo.level.GetLevelExit().transform.position.y + 1f;
			branch.levelTracker.Add(levelInfo);
			tempLevelInfoList.Add(levelInfo);
			if (branch.levelTracker[j] != branch.currentLevel)
			{
				branch.levelTracker[j].level.gameObject.SetActive(value: false);
			}
			if (playerStartLevel <= j && (m_Level2.IsLastLevel() || m_Level2.DoesPauseGeneration() || m_Level2.IsPausingGeneration()))
			{
				isPausingGeneration = true;
				branch.levelTracker[j].stopLevel = true;
				branch.levelTracker[j].level.isPausingGeneration = true;
			}
			m_Level2.gameObject.SetActive(value: false);
			if (m_Level2.IsLastLevel())
			{
				break;
			}
			if (Mathf.Repeat(j, 2f) == 0f)
			{
				yield return null;
			}
		}
		yield return null;
		if (genParams.endType == GenerationParameters.ReachEndType.stop)
		{
			branch.levelTracker[branch.levelTracker.Count - 1].stopLevel = true;
		}
		if (genParams.setPlayerPositionToStartLevel)
		{
			if (branch.levelTracker[0].level.spawnPosition != null)
			{
				ENT_Player.playerObject.Teleport(branch.levelTracker[0].level.spawnPosition.position, branch.levelTracker[0].level.spawnPosition.rotation);
			}
			else
			{
				ENT_Player.playerObject.Teleport(branch.levelTracker[0].level.transform.position, Quaternion.identity);
			}
		}
		CL_GameManager.SetLoading(b: true);
		for (int k = 0; k < tempLevelInfoList.Count; k++)
		{
			if (tempLevelInfoList[k] != branch.currentLevel)
			{
				tempLevelInfoList[k].level.gameObject.SetActive(value: true);
			}
			tempLevelInfoList[k].level.Initialize(seed + k * 999);
			if (tempLevelInfoList[k] != branch.currentLevel)
			{
				tempLevelInfoList[k].level.gameObject.SetActive(value: false);
			}
		}
		branch.currentLevel = tempLevelInfoList[0];
		loading = false;
		LevelInfo closestLevelToPosition = GetClosestLevelToPosition(ENT_Player.playerObject.transform.position);
		int num2 = branch.levelTracker.IndexOf(closestLevelToPosition);
		if (genParams.levelData != null)
		{
			for (int l = 0; l < genParams.levelData.Count; l++)
			{
				Debug.Log("Attempting to load " + genParams.levelData[l].levelName + " is it equal to " + branch.levelTracker[worldPreloadStartID + l].level.levelName);
				if (genParams.levelData[l].levelName == branch.levelTracker[worldPreloadStartID + l].level.levelName)
				{
					M_Level.SaveData.LoadDataIntoLevel(genParams.levelData[l], branch.levelTracker[worldPreloadStartID + l].level, genParams.setPlayerPositionToTargetLevel, genParams.loadSavedEntities, genParams.flags);
				}
			}
		}
		if (!CL_GameManager.gMan.IsReviving() && isLoaded && num2 > 10)
		{
			UnloadLevelRange(0, num2 - 10);
		}
		if (closestLevelToPosition != null && closestLevelToPosition.level != null)
		{
			closestLevelToPosition.level.gameObject.SetActive(value: true);
		}
		yield return new WaitForSecondsRealtime(0.1f);
		CL_GameManager.SetLoading(b: false);
		isLoaded = true;
	}

	private void UnloadLevelRange(int start, int end)
	{
		for (int i = start; i < end; i++)
		{
			currentBranch.levelTracker[i].DestroyLevelObject();
		}
		currentBranch.levelTracker.RemoveRange(start, end);
	}

	public void UnloadPreviousLevels(int offset = 1)
	{
		int num = currentBranch.levelTracker.IndexOf(currentBranch.currentLevel) - offset;
		if (num >= 0)
		{
			UnloadLevelRange(0, num);
		}
	}

	private void UnloadLevelsAfterTargetLevel(M_Level level)
	{
		LevelInfo levelInfoFromLevel = GetLevelInfoFromLevel(level);
		if (levelInfoFromLevel != null)
		{
			int num = currentBranch.levelTracker.IndexOf(levelInfoFromLevel);
			for (int num2 = currentBranch.levelTracker.Count - 1; num2 > num; num2--)
			{
				currentBranch.levelTracker[num2].DestroyLevelObject();
				currentBranch.levelTracker.RemoveAt(num2);
			}
		}
	}

	private void UnloadAllLevels()
	{
		for (int num = branches.Count - 1; num >= 0; num--)
		{
			UnloadLevelsFromBranch(branches[num]);
		}
		if (currentBranch != null)
		{
			UnloadLevelsFromBranch(currentBranch);
		}
		branches.Clear();
		currentBranch = GetNewBranch("branch-root");
	}

	public void UnloadLevelsFromBranch(BranchInfo branch, bool ignoreCurrentLevel = false)
	{
		for (int num = branch.levelTracker.Count - 1; num >= 0; num--)
		{
			if (ignoreCurrentLevel && GetCurrentLevel() == branch.levelTracker[num])
			{
				branch.levelTracker[num].stopLevel = true;
			}
			else
			{
				branch.levelTracker[num].DestroyLevelObject();
				branch.levelTracker.RemoveAt(num);
			}
		}
	}

	public void GenerateBranchFromLevel(M_Level level, Transform startTransform, WorldGenerator generator, M_GenerationBranch branch)
	{
		BranchInfo branchInfo = new BranchInfo();
		branchInfo.id = branch.id;
		branchInfo.generationBranch = branch;
		branchInfo.parent = currentBranch;
		branchInfo.parentLevel = GetLevelInfoFromLevel(level);
		branchInfo.originTransform = startTransform;
		branches.Add(branchInfo);
		if (currentBranch.children == null)
		{
			currentBranch.children = new List<BranchInfo>();
		}
		currentBranch.children.Add(branchInfo);
		GenerationParameters genParams = new GenerationParameters
		{
			lastRegion = level.region,
			startRegion = null,
			generator = generator
		};
		StartCoroutine(GenerateLevels(branchInfo, genParams));
	}

	public void ChangeBranch(BranchInfo branch)
	{
		foreach (LevelInfo item in currentBranch.levelTracker)
		{
			if (item != currentBranch.currentLevel)
			{
				item.level.gameObject.SetActive(value: false);
			}
		}
		if (currentBranch.parentLevel != null)
		{
			currentBranch.parentLevel.level.gameObject.SetActive(value: false);
		}
		currentBranch = branch;
		if (branch.currentLevel == null)
		{
			branch.currentLevel = branch.levelTracker[0];
		}
	}

	public void ChangeBranch(string id)
	{
		foreach (BranchInfo branch in branches)
		{
			if (branch.id == id)
			{
				ChangeBranch(branch);
				break;
			}
		}
	}

	public void DeleteBranch(BranchInfo b, bool ignoreCurrentLevel = false)
	{
		if (branches.Contains(b))
		{
			if (ignoreCurrentLevel && GetCurrentLevel().branch != b)
			{
				UnloadLevelsFromBranch(b);
				branches.Remove(b);
			}
			else
			{
				UnloadLevelsFromBranch(b, ignoreCurrentLevel);
			}
		}
	}

	public void DeleteOtherBranches(string id)
	{
		foreach (BranchInfo branch in branches)
		{
			if (branch.id != id)
			{
				DeleteBranch(branch, ignoreCurrentLevel: true);
				break;
			}
		}
	}

	public void RestartGenerationFromLevelList(GenerationParameters generationParameters = null)
	{
		UnloadAllLevels();
		StartCoroutine(GenerateLevels(GetCurrentBranch(), generationParameters));
	}

	public void RestartGenerationFromLevel(M_Level level, M_Region region, M_Subregion subregion, List<M_Level.SaveData> levelData = null)
	{
		GenerationParameters generationParameters = new GenerationParameters
		{
			levelData = levelData,
			preloadLevels = new List<M_Level> { level },
			lastRegion = region,
			startRegion = region
		};
		RestartGenerationFromLevelList(generationParameters);
	}

	private void LoadUnload(float playerHeight, bool force = false)
	{
		ref LevelInfo currentLevel = ref GetCurrentBranch().currentLevel;
		if (loading || currentBranch.levelTracker.Count == 0)
		{
			return;
		}
		if (force)
		{
			currentLevel = currentBranch.levelTracker[0];
		}
		if (currentBranch != null)
		{
			DebugMenu.UpdateDebugText("current-branch", "<color=red>Current Branch: " + currentBranch.id);
		}
		else
		{
			DebugMenu.UpdateDebugText("current-branch", "<color=red>Current Branch: N/A");
		}
		if (currentLevel != null && currentLevel.level != null)
		{
			if (currentLevel.level.region != null && currentLevel.level.subRegion != null)
			{
				DebugMenu.UpdateDebugText("current-level", "<color=red>Current Level: " + currentLevel.level.name + " : " + currentLevel.level.region.name + "/" + currentLevel.level.subRegion.name);
			}
			else
			{
				DebugMenu.UpdateDebugText("current-level", "<color=red>Current Level: " + currentLevel.level.name + " : inter_region");
			}
		}
		if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > heightTarget && !CL_GameManager.GetBaseGamemode().HasTag("hideascenttracker"))
		{
			heightTarget += 50f;
			CL_GameManager.gMan.uiMan.ascentHeader.ShowText("CLIMBED " + Mathf.RoundToInt(CL_GameManager.gMan.GetPlayerBestTravelDistance()) + " METERS");
		}
		if (ENT_Player.GetPlayer() == null)
		{
			return;
		}
		LevelInfo closestLevelToPosition = GetClosestLevelToPosition(ENT_Player.GetPlayer().transform.position);
		bool firstTimeEnteringCurrentLevel = false;
		if (currentLevel != closestLevelToPosition)
		{
			if (currentLevel != null && currentLevel.level != null)
			{
				currentLevel.level.OnExit();
			}
			if (closestLevelToPosition != null && closestLevelToPosition.level != null)
			{
				Debug.Log(currentLevel.level.name + " :: " + currentBranch.currentLevel.level.name);
				if (currentLevel.branch != null && currentLevel.branch != closestLevelToPosition.branch)
				{
					ChangeBranch(closestLevelToPosition.branch);
				}
				currentLevel = closestLevelToPosition;
				currentLevel.level.CycleColliders();
				if (!currentLevel.level.HasEntered())
				{
					firstTimeEnteringCurrentLevel = true;
					inNewLevel = true;
					latestLevel = currentLevel;
				}
				else if (currentLevel == latestLevel)
				{
					inNewLevel = true;
				}
				else
				{
					inNewLevel = false;
				}
				currentLevel.level.OnEnter();
			}
			CL_GameManager.SetSafe(b: false);
		}
		if (currentBranch.parentLevel != null)
		{
			CheckLevelLoad(currentBranch.parentLevel, currentLevel, currentBranch.levelTracker[0], currentBranch, lastLevelCheck: false);
		}
		for (int i = 0; i < currentBranch.levelTracker.Count; i++)
		{
			LevelInfo info = currentBranch.levelTracker[i];
			LevelInfo nextLevel = null;
			if (currentBranch.levelTracker.Count > i + 1)
			{
				nextLevel = currentBranch.levelTracker[i + 1];
			}
			if (!CheckLevelLoad(info, currentLevel, nextLevel, currentBranch, i == currentBranch.levelTracker.Count - 1))
			{
				return;
			}
		}
		if (!(currentLevel.spawnedLOD != null) && !currentLevel.level.isLODGap)
		{
			return;
		}
		HashSet<LevelInfo> hashSet = new HashSet<LevelInfo>();
		List<LevelInfo> list = new List<LevelInfo> { currentLevel };
		HashSet<GameObject> hashSet2 = new HashSet<GameObject>();
		while (list.Count > 0)
		{
			LevelInfo levelInfo = list[0];
			hashSet.Add(levelInfo);
			list.Remove(levelInfo);
			if (levelInfo == null)
			{
				continue;
			}
			if (levelInfo.spawnedLOD != null)
			{
				bool flag = !levelInfo.loaded;
				if (!flag && visibleLODs.Contains(levelInfo.spawnedLOD))
				{
					visibleLODs.Remove(levelInfo.spawnedLOD);
				}
				else if (flag && !visibleLODs.Contains(levelInfo.spawnedLOD))
				{
					visibleLODs.Add(levelInfo.spawnedLOD);
				}
				if (flag)
				{
					hashSet2.Add(levelInfo.spawnedLOD);
				}
				levelInfo.spawnedLOD.gameObject.SetActive(flag);
			}
			for (int j = 0; j < levelInfo.connectedLevels.Count; j++)
			{
				if (!hashSet.Contains(levelInfo.connectedLevels[j]))
				{
					list.Add(levelInfo.connectedLevels[j]);
				}
			}
		}
		for (int num = visibleLODs.Count - 1; num >= 0; num--)
		{
			if (!hashSet2.Contains(visibleLODs[num]) && !(visibleLODs[num] == null))
			{
				visibleLODs[num].gameObject.SetActive(value: false);
				visibleLODs.RemoveAt(num);
			}
		}
		bool CheckLevelLoad(LevelInfo levelInfo2, LevelInfo levelInfo3, LevelInfo item, BranchInfo currentBranch, bool lastLevelCheck)
		{
			bool loaded = levelInfo2.loaded;
			if (levelInfo2 == levelInfo3)
			{
				if (CL_UIManager.debug)
				{
					CL_DebugView.draw.WireBox(levelInfo2.level.GetBounds(), Color.green);
				}
				levelInfo2.level.gameObject.SetActive(value: true);
				if (levelInfo2.level.subRegion != null && levelInfo2.level.region != null)
				{
					if ((levelInfo2.level.region != currentRegion || levelInfo2.level.subRegion != currentSubregion) && firstTimeEnteringCurrentLevel && levelInfo2.level.showIntroText)
					{
						if (levelInfo2.level.introText != "")
						{
							CL_GameManager.gMan.uiMan.header.ShowText(levelInfo2.level.introText);
						}
						else if (levelInfo2.level.subRegion.showIntroText)
						{
							if (CL_GameManager.IsHardmode())
							{
								CL_GameManager.gMan.uiMan.header.ShowText("<size=40><color=red>" + levelInfo2.level.region.introText + "</size></color>\n<color=grey>" + levelInfo2.level.subRegion.introText);
							}
							else
							{
								CL_GameManager.gMan.uiMan.header.ShowText("<size=40>" + levelInfo2.level.region.introText + "</size>\n<color=grey>" + levelInfo2.level.subRegion.introText);
							}
						}
					}
					currentRegion = levelInfo2.level.region;
					currentSubregion = levelInfo2.level.subRegion;
				}
				if (!levelInfo2.level.HasEntered())
				{
					levelInfo2.level.OnEnter();
				}
				if (levelInfo2.connectedLevels != null)
				{
					foreach (LevelInfo connectedLevel in levelInfo2.connectedLevels)
					{
						if (connectedLevel != null && !(connectedLevel.level == null) && !connectedLevel.level.gameObject.activeSelf)
						{
							connectedLevel.level.gameObject.SetActive(value: true);
						}
					}
				}
				levelInfo2.loaded = true;
				levelInfo2.adjacent = false;
				if (lastLevelCheck && !levelInfo2.level.IsPausingGeneration() && !levelInfo2.stopLevel)
				{
					GenerationParameters genParams = new GenerationParameters
					{
						lastRegion = currentBranch.levelTracker[currentBranch.levelTracker.Count - 1].level.region,
						seedOffset = 1
					};
					if (levelInfo2.level.transform.position.y > 10000f)
					{
						CL_GameManager.gMan.SetWorldOffset(0f - levelInfo2.level.transform.position.y + 500f);
					}
					UnloadPreviousLevels(5);
					StartCoroutine(GenerateLevels(GetCurrentBranch(), genParams));
					levelInfo2.connectedLevels.Add(item);
					foreach (LevelInfo connectedLevel2 in levelInfo2.connectedLevels)
					{
						if (connectedLevel2 != null && !(connectedLevel2.level == null) && !connectedLevel2.level.gameObject.activeSelf)
						{
							connectedLevel2.level.gameObject.SetActive(value: true);
						}
					}
					if (!loaded && levelInfo2.loaded)
					{
						levelInfo2.level.OnLevelActivate();
					}
					return false;
				}
			}
			else if (levelInfo3.connectedLevels != null && levelInfo3.connectedLevels.Count > 0 && !levelInfo3.connectedLevels.Contains(levelInfo2))
			{
				levelInfo2.adjacent = false;
				bool flag2 = false;
				foreach (LevelInfo connectedLevel3 in levelInfo2.connectedLevels)
				{
					if (connectedLevel3 != null && connectedLevel3.level.loadAdjacent && connectedLevel3.loaded && connectedLevel3.adjacent)
					{
						levelInfo2.loaded = true;
						flag2 = true;
						levelInfo2.level.gameObject.SetActive(value: true);
						if (CL_UIManager.debug)
						{
							CL_DebugView.draw.WireBox(levelInfo2.level.GetBounds(), Color.magenta);
						}
						break;
					}
				}
				if (!flag2 && levelInfo2.level != null)
				{
					levelInfo2.level.gameObject.SetActive(value: false);
					if (CL_UIManager.debug)
					{
						CL_DebugView.draw.WireBox(levelInfo2.level.GetBounds(), Color.red);
					}
					levelInfo2.loaded = false;
				}
			}
			else
			{
				levelInfo2.loaded = true;
				levelInfo2.adjacent = true;
				if (CL_UIManager.debug)
				{
					CL_DebugView.draw.WireBox(levelInfo2.level.GetBounds(), Color.yellow);
				}
			}
			if (!loaded && levelInfo2.loaded)
			{
				levelInfo2.level.OnLevelActivate();
			}
			return true;
		}
	}

	private M_Level GetRandomLevel(int i = 0)
	{
		M_Level m_Level = levelOrdering[UnityEngine.Random.Range(0, levelOrdering.Count)];
		if (i == 0)
		{
			m_Level = introSegments[UnityEngine.Random.Range(0, introSegments.Count)];
		}
		levelOrdering.Remove(m_Level);
		return m_Level;
	}

	private void RefillLevelList()
	{
		levelOrdering = new List<M_Level>();
		foreach (M_Level level in levels)
		{
			levelOrdering.Add(level);
		}
	}

	public static LevelInfo GetClosestLevelToPosition(Vector3 position)
	{
		if (instance == null || instance.GetCurrentBranch().levelTracker == null || instance.GetCurrentBranch().levelTracker.Count == 0)
		{
			return null;
		}
		LevelInfo item = instance.GetCurrentBranch().levelTracker[0];
		if (instance.GetCurrentBranch().currentLevel != null && instance.GetCurrentBranch().levelTracker.Contains(instance.GetCurrentBranch().currentLevel))
		{
			item = instance.GetCurrentBranch().currentLevel;
		}
		Queue<LevelInfo> queue = new Queue<LevelInfo>();
		HashSet<LevelInfo> hashSet = new HashSet<LevelInfo>();
		queue.Enqueue(item);
		hashSet.Add(item);
		while (queue.Count > 0)
		{
			LevelInfo levelInfo = queue.Dequeue();
			if (levelInfo.level.GetBounds().Contains(position))
			{
				return levelInfo;
			}
			foreach (LevelInfo connectedLevel in levelInfo.connectedLevels)
			{
				if (connectedLevel != null && !hashSet.Contains(connectedLevel) && levelInfo.branch == instance.GetCurrentBranch())
				{
					hashSet.Add(connectedLevel);
					queue.Enqueue(connectedLevel);
				}
			}
		}
		float num = float.PositiveInfinity;
		LevelInfo result = null;
		foreach (LevelInfo item2 in instance.GetCurrentBranch().levelTracker)
		{
			float num2 = item2.level.GetBounds().SqrDistance(position);
			if (num2 < num)
			{
				num = num2;
				result = item2;
			}
		}
		return result;
	}

	public static LevelInfo GetCurrentLevelFromBounds()
	{
		if (instance != null)
		{
			return instance.GetCurrentBranch().currentLevel;
		}
		return null;
	}

	public void TeleportPlayerToTargetLevel(string[] args)
	{
		foreach (LevelInfo item in GetCurrentBranch().levelTracker)
		{
			if (item.level.name.ToLower().Replace("(clone)", "").Contains(args[0].ToLower()))
			{
				if (item.level.spawnPosition != null)
				{
					ENT_Player.playerObject.Teleport(item.level.spawnPosition.position);
				}
				else
				{
					ENT_Player.playerObject.Teleport(item.level.GetLevelEntrance().position + Vector3.up * 5f);
				}
				if (DEN_DeathFloor.instance != null && DEN_DeathFloor.instance.transform.position.y > ENT_Player.playerObject.transform.position.y)
				{
					DEN_DeathFloor.instance.Teleport(ENT_Player.playerObject.transform.position - Vector3.up * 20f);
				}
				break;
			}
		}
	}

	public void ListLoadedLevels(string[] args)
	{
		foreach (LevelInfo item in GetCurrentBranch().levelTracker)
		{
			CommandConsole.Log(item.level.name.ToLower().Replace("(clone)", "") + " : " + item.level.transform.position.ToString());
		}
	}

	public void GetSeed(string[] args)
	{
		CommandConsole.Log(seed.ToString() ?? "");
	}

	public static void ReloadWithSeed(string[] args)
	{
		presetSeed = int.Parse(args[0]);
		CL_GameManager.gMan.RestartScene();
	}

	public static void SetPresetSeed(string s)
	{
		presetSeed = int.Parse(s);
	}

	public static Transform GetCurrentLevelParentRoot()
	{
		if (currentNonLevelParent != null && currentNonLevelParent.gameObject.activeInHierarchy)
		{
			return currentNonLevelParent;
		}
		if (initialized && instance != null && instance.GetCurrentBranch().currentLevel != null)
		{
			return instance.GetCurrentBranch().currentLevel.level.GetParentRoot();
		}
		return null;
	}

	public static void SetCurrentNonLevelParent(Transform t)
	{
		currentNonLevelParent = t;
	}

	internal static void IncrementSeed(int v)
	{
		instance.seed += v;
	}

	internal void SetCurrentLevel(M_Level level)
	{
		foreach (LevelInfo item in GetCurrentBranch().levelTracker)
		{
			if (item.level == level)
			{
				GetCurrentBranch().currentLevel = item;
				break;
			}
		}
	}

	private LevelInfo GetLevelInfoFromLevel(M_Level level)
	{
		foreach (LevelInfo item in GetCurrentBranch().levelTracker)
		{
			if (item.level == level)
			{
				return item;
			}
		}
		return null;
	}

	public void ClearCurrentGenerator()
	{
		currentGenerator = null;
	}

	public BranchInfo GetCurrentBranch()
	{
		return currentBranch;
	}

	public LevelInfo GetCurrentLevel()
	{
		return currentBranch.currentLevel;
	}

	public void ResumeGeneration()
	{
		currentBranch.currentLevel.stopLevel = false;
	}

	internal void SetOffset(float amount)
	{
		foreach (BranchInfo branch in branches)
		{
			foreach (LevelInfo item in branch.levelTracker)
			{
				item.level.transform.position += Vector3.up * amount;
				item.level.ResetBounds();
			}
		}
	}

	public HandholdManager GetHandholdManager()
	{
		return handholdManager;
	}

	public static float GetPlayerLevelDistance()
	{
		return Vector3.Distance(ENT_Player.playerObject.transform.position, instance.levelEntryPosition);
	}

	public static bool IsInNewLevel()
	{
		return inNewLevel;
	}

	internal static void HideWorld()
	{
		instance?.gameObject.SetActive(value: false);
	}

	internal static void ShowWorld()
	{
		instance?.gameObject.SetActive(value: true);
		instance?.GetCurrentLevel()?.level?.CycleColliders();
	}

	internal bool IsWorldActive()
	{
		return base.gameObject.activeSelf;
	}

	public M_Chamber GetActiveChamber()
	{
		return activeChamber;
	}

	public void SetActiveChamber(M_Chamber c)
	{
		activeChamber = c;
	}

	public void ClearActiveChamber()
	{
		activeChamber = null;
	}
}
