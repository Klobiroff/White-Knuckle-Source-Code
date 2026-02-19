using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CL_AssetManager
{
	public class WKDatabaseHolder
	{
		public string id;

		public WKAssetDatabase database;

		private Dictionary<string, GameObject> assetDictionary;

		public void RefreshDictionary()
		{
			assetDictionary = new Dictionary<string, GameObject>();
			FillObjectDictionaryFromList(database.itemPrefabs);
			FillObjectDictionaryFromList(database.levelPrefabs);
			FillObjectDictionaryFromList(database.entityPrefabs);
			void FillObjectDictionaryFromList(List<GameObject> objectList)
			{
				foreach (GameObject @object in objectList)
				{
					if (!assetDictionary.ContainsKey(@object.name))
					{
						assetDictionary.Add(@object.name, @object);
					}
				}
			}
		}

		public GameObject GetAssetFromDictionary(string id)
		{
			return assetDictionary[id];
		}

		public bool HasAssetInDictionary(string id)
		{
			if (assetDictionary == null)
			{
				RefreshDictionary();
			}
			if (assetDictionary == null || id == null || id == "")
			{
				return false;
			}
			return assetDictionary.ContainsKey(id);
		}
	}

	private static List<WKDatabaseHolder> databases;

	private static Dictionary<string, WKDatabaseHolder> activeDatabases;

	public List<M_Level> levelPrefabs;

	public static CL_AssetManager instance;

	private bool initialized;

	public void Initialize()
	{
		if (!initialized)
		{
			initialized = true;
			instance = this;
		}
	}

	public static GameObject GetAssetGameObject(string name, string database = "")
	{
		if (instance == null || databases == null)
		{
			InitializeAssetManager();
		}
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if ((!flag || !(database2.id != database)) && database2.HasAssetInDictionary(name))
			{
				return database2.GetAssetFromDictionary(name);
			}
		}
		Debug.LogWarning("Entity Not Found in Asset Database: " + name);
		return null;
	}

	public static M_Region GetRegionAsset(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (M_Region regionAsset in database2.database.regionAssets)
			{
				if (regionAsset.name == name)
				{
					return regionAsset;
				}
			}
		}
		return null;
	}

	public static M_Subregion GetSubregionAsset(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (M_Subregion subRegionAsset in database2.database.subRegionAssets)
			{
				if (subRegionAsset.name == name)
				{
					return subRegionAsset;
				}
			}
		}
		return null;
	}

	public static M_Level GetLevelAsset(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (GameObject levelPrefab in database2.database.levelPrefabs)
			{
				if (levelPrefab.name.ToLower() == name.ToLower())
				{
					return levelPrefab.GetComponent<M_Level>();
				}
			}
		}
		return null;
	}

	public static M_Gamemode GetGamemodeAsset(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (M_Gamemode gamemodeAsset in database2.database.gamemodeAssets)
			{
				if (gamemodeAsset.gamemodeName == name || gamemodeAsset.name == name)
				{
					return gamemodeAsset;
				}
			}
		}
		return null;
	}

	public static OS_DiskData GetDiskDataAsset(string id, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (OS_DiskData diskDatum in database2.database.diskData)
			{
				if (diskDatum.id == id)
				{
					return diskDatum;
				}
			}
		}
		return null;
	}

	public static Sprite GetSpriteAsset(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (Sprite spriteAsset in database2.database.spriteAssets)
			{
				if (spriteAsset.name == name)
				{
					return spriteAsset;
				}
			}
		}
		return null;
	}

	public static Perk GetPerkAsset(string id, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (Perk perkAsset in database2.database.perkAssets)
			{
				if (perkAsset.id.ToLower().Contains(id.ToLower()))
				{
					return perkAsset;
				}
			}
		}
		return null;
	}

	public static SessionEvent GetSessionEvent(string name, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (SessionEvent sessionEvent in database2.database.sessionEvents)
			{
				if (sessionEvent.name == name || sessionEvent.name == name)
				{
					return sessionEvent;
				}
			}
		}
		return null;
	}

	public static Cosmetic_Item GetCosmeticItemAsset(string id, string database = "")
	{
		bool flag = database != "" && database != null;
		foreach (WKDatabaseHolder database2 in databases)
		{
			if (flag && database2.id != database)
			{
				continue;
			}
			foreach (Cosmetic_Item cosmeticItem in database2.database.cosmeticItems)
			{
				if (cosmeticItem.cosmeticInfo.id == id)
				{
					return cosmeticItem;
				}
			}
		}
		return null;
	}

	public static GameObject GetNullItemObject()
	{
		return databases[0].database.nullItemObject;
	}

	public static void InitializeDatabases()
	{
		if (databases == null)
		{
			databases = new List<WKDatabaseHolder>();
			activeDatabases = new Dictionary<string, WKDatabaseHolder>();
			WKAssetDatabase wKAssetDatabase = Resources.Load<WKAssetDatabase>("WK_AssetDatabase");
			AddNewDatabase(wKAssetDatabase.id, wKAssetDatabase);
		}
	}

	public static void AddNewDatabase(string id, WKAssetDatabase database)
	{
		if (databases == null || databases.Count == 0)
		{
			InitializeDatabases();
		}
		if (!activeDatabases.ContainsKey(id))
		{
			WKDatabaseHolder wKDatabaseHolder = new WKDatabaseHolder
			{
				id = id,
				database = database
			};
			wKDatabaseHolder.RefreshDictionary();
			CommandConsole.Log("Initialized Asset Database: " + id);
			activeDatabases.Add(id, wKDatabaseHolder);
			databases.Add(wKDatabaseHolder);
		}
	}

	public static WKAssetDatabase GetDatabase(string id)
	{
		if (databases == null)
		{
			Debug.LogError("No databases found. Initialize databases before you attempt to call.");
			return null;
		}
		if (activeDatabases.ContainsKey(id))
		{
			return activeDatabases[id].database;
		}
		Debug.LogError("Error: No database of " + id + " found in database.");
		return null;
	}

	public static void RemoveDatabase(string id)
	{
		if (activeDatabases.ContainsKey(id))
		{
			WKDatabaseHolder item = activeDatabases[id];
			activeDatabases.Remove(id);
			databases.Remove(item);
			CommandConsole.Log("Database " + id + " Removed.");
		}
	}

	public static void InitializeAssetManager()
	{
		if (instance == null || databases == null)
		{
			InitializeDatabases();
			instance = new CL_AssetManager();
			instance.Initialize();
		}
	}

	private static WKAssetDatabase GetStandardDatabaseAssetFromResources()
	{
		return Resources.Load<WKAssetDatabase>("WK_AssetDatabase");
	}

	public static CL_AssetManager GetAssetManager()
	{
		if (instance != null)
		{
			return instance;
		}
		InitializeAssetManager();
		return instance;
	}

	public static WKAssetDatabase GetBaseAssetDatabase()
	{
		return databases[0].database;
	}

	public static void RefreshDatabaseList()
	{
		foreach (WKDatabaseHolder database in databases)
		{
			database.RefreshDictionary();
		}
	}

	public static WKAssetDatabase GetFullCombinedAssetDatabase()
	{
		WKAssetDatabase wKAssetDatabase = new WKAssetDatabase
		{
			denizenPrefabs = new List<GameObject>(),
			entityPrefabs = new List<GameObject>(),
			itemPrefabs = new List<GameObject>(),
			levelPrefabs = new List<GameObject>(),
			regionAssets = new List<M_Region>(),
			subRegionAssets = new List<M_Subregion>(),
			gamemodeAssets = new List<M_Gamemode>(),
			perkAssets = new List<Perk>(),
			diskData = new List<OS_DiskData>(),
			sessionEvents = new List<SessionEvent>(),
			spriteAssets = new List<Sprite>()
		};
		foreach (WKDatabaseHolder database in databases)
		{
			wKAssetDatabase.denizenPrefabs.AddRange(database.database.denizenPrefabs);
			wKAssetDatabase.entityPrefabs.AddRange(database.database.entityPrefabs);
			wKAssetDatabase.itemPrefabs.AddRange(database.database.itemPrefabs);
			wKAssetDatabase.levelPrefabs.AddRange(database.database.levelPrefabs);
			wKAssetDatabase.regionAssets.AddRange(database.database.regionAssets);
			wKAssetDatabase.subRegionAssets.AddRange(database.database.subRegionAssets);
			wKAssetDatabase.gamemodeAssets.AddRange(database.database.gamemodeAssets);
			wKAssetDatabase.perkAssets.AddRange(database.database.perkAssets);
			wKAssetDatabase.diskData.AddRange(database.database.diskData);
			wKAssetDatabase.sessionEvents.AddRange(database.database.sessionEvents);
			wKAssetDatabase.spriteAssets.AddRange(database.database.spriteAssets);
			wKAssetDatabase.cosmeticHands.AddRange(database.database.cosmeticHands);
			wKAssetDatabase.cosmeticItems.AddRange(database.database.cosmeticItems);
		}
		return wKAssetDatabase;
	}
}
