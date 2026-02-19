using System.Collections.Generic;
using Sirenix.Utilities;
using UnityEngine;

[CreateAssetMenu(fileName = "New Generation Branch", menuName = "White Knuckle/World/Generation Branch", order = 0)]
public class M_GenerationBranch : ScriptableObject, WorldGenerator
{
	public enum GenerationType
	{
		standard,
		levelPlaylist,
		shuffledLevelPlaylist,
		endlessLevelPlaylist,
		singleLevel,
		singleRegion,
		shuffledRegionPlaylist
	}

	public enum BranchEnd
	{
		skipRegion,
		continueRegion,
		repeatBranch,
		otherBranch,
		end
	}

	public string id;

	public string desc;

	public BranchEnd branchEnd;

	public List<M_Level> nextBranch;

	public int levelsToGenerate = 4;

	public GenerationType generationType;

	public List<M_Level> playlistLevels;

	public List<M_Region> regions;

	public List<M_Level> GetGenerationList(M_Region lastRegion = null, M_Region regionToGenerate = null, M_Subregion startAfterSubregion = null)
	{
		List<M_Level> levelGenerationList = new List<M_Level>();
		if (generationType == GenerationType.singleLevel)
		{
			levelGenerationList = new List<M_Level>();
			levelGenerationList.Add(playlistLevels[0]);
		}
		else if (generationType == GenerationType.levelPlaylist)
		{
			levelGenerationList.AddRange(playlistLevels);
		}
		else
		{
			if (regionToGenerate != null)
			{
				List<M_Level> regionLevels = GetRegionLevels(regionToGenerate, lastRegion, startAfterSubregion);
				levelGenerationList.AddRange(regionLevels);
				if (levelGenerationList.Count > levelsToGenerate)
				{
					levelGenerationList.SetLength(levelsToGenerate);
					FinalizeLevelList(ref levelGenerationList, lastRegion, regionToGenerate);
					return levelGenerationList;
				}
				lastRegion = regionToGenerate;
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
						if (levelGenerationList.Count > levelsToGenerate || generationType == GenerationType.singleRegion)
						{
							FinalizeLevelList(ref levelGenerationList, lastRegion, m_Region);
							return levelGenerationList;
						}
						lastRegion = m_Region;
						if (j == list.Count - 1)
						{
							list = regions;
						}
					}
				}
			}
		}
		FinalizeLevelList(ref levelGenerationList, lastRegion);
		return levelGenerationList;
	}

	private void FinalizeLevelList(ref List<M_Level> levelGenerationList, M_Region lastRegion = null, M_Region currentRegion = null)
	{
		if (branchEnd == BranchEnd.skipRegion)
		{
			List<WorldLoader.BranchInfo.LevelId> levelIdsAfterRegion = WorldLoader.instance.currentBranch.GetLevelIdsAfterRegion(lastRegion.name);
			for (int i = 0; i < levelIdsAfterRegion.Count; i++)
			{
				WorldLoader.BranchInfo.LevelId levelId = levelIdsAfterRegion[i];
				M_Level m_Level = CL_AssetManager.GetLevelAsset(levelId.level);
				if (m_Level != null)
				{
					Debug.Log(m_Level.name);
					if (i == 0 && m_Level.HasTag("transition") && currentRegion != null)
					{
						m_Level = CL_AssetManager.GetRegionAsset(levelId.region).GetTransitionLevel(currentRegion);
					}
					else if (i < 2 && m_Level.HasTag("saferoom"))
					{
						continue;
					}
					m_Level.region = CL_AssetManager.GetRegionAsset(levelId.region);
					m_Level.subRegion = CL_AssetManager.GetSubregionAsset(levelId.subRegion);
					levelGenerationList.Add(m_Level);
				}
			}
		}
		if (branchEnd == BranchEnd.end)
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
}
