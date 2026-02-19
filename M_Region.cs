using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Region", menuName = "White Knuckle/Region")]
public class M_Region : ScriptableObject
{
	public enum RegionOrder
	{
		shuffle,
		playlist,
		shuffleAfterGameStart,
		shuffleAfterFirst
	}

	[Serializable]
	public class TransitionLevels
	{
		public string name;

		public string fromRegion;

		public List<M_Level> levels;
	}

	[Serializable]
	public class SubregionGroup
	{
		public string name;

		public List<M_Subregion> subregions;

		public M_Subregion GetSubregion()
		{
			List<M_Subregion> list = new List<M_Subregion>();
			foreach (M_Subregion subregion in subregions)
			{
				if (subregion.CanSpawn())
				{
					list.Add(subregion);
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			return list[UnityEngine.Random.Range(0, list.Count)];
		}
	}

	public string regionName;

	public string introText;

	public bool useRegionHeight = true;

	public float regionHeight = 500f;

	public RegionOrder regionOrder;

	[Space]
	[Tooltip("Force the start level to always spawn.")]
	public bool forceStartLevel;

	[Tooltip("Start Level for the region, used if there are no prior regions. Chosen at random.")]
	public List<M_Level> startLevels;

	public List<SubregionGroup> subregionGroups;

	[Space]
	public M_Region nextRegion;

	public List<SessionEventList> sessionEventLists;

	private List<M_Level> levelOrdering = new List<M_Level>();

	private List<M_Level> allLevels = new List<M_Level>();

	public bool useCustomFXSettings = true;

	public FXManager.FXData fxData = new FXManager.FXData();

	public Color fogColor;

	public int ditherLevels = 36;

	public List<TransitionLevels> transitionLevels;

	private Dictionary<string, TransitionLevels> transitionLevelDictionary;

	public List<M_Level> GetLevels(M_Region lastRegion, M_Subregion lastSubregion = null)
	{
		List<M_Subregion> list = new List<M_Subregion>();
		List<M_Subregion> list2 = new List<M_Subregion>();
		foreach (SubregionGroup subregionGroup in subregionGroups)
		{
			M_Subregion subregion = subregionGroup.GetSubregion();
			if (!(subregion == null))
			{
				list2.Add(subregion);
			}
		}
		Queue<M_Subregion> subregionQueue = GetSubregionQueue(list2, lastSubregion, lastRegion);
		for (int i = 0; i < list2.Count + 1; i++)
		{
			if (subregionQueue.Count == 0)
			{
				subregionQueue = GetSubregionQueue(list2, list[i - 1], lastRegion);
			}
			list.Add(subregionQueue.Dequeue());
		}
		allLevels = new List<M_Level>();
		foreach (M_Subregion item in list)
		{
			foreach (M_Level level in item.levels)
			{
				if (item.levels.Count > 1)
				{
					if (level.spawnSettings.GetEffectiveSpawnChance() > UnityEngine.Random.value)
					{
						allLevels.Add(level);
						if (!level.setCustomRegionInfo)
						{
							level.region = this;
							level.subRegion = item;
						}
					}
				}
				else
				{
					allLevels.Add(level);
					if (!level.setCustomRegionInfo)
					{
						level.region = this;
						level.subRegion = item;
					}
				}
			}
		}
		List<M_Level> list3 = new List<M_Level>();
		bool flag = false;
		float num = 0f;
		int num2 = UnityEngine.Random.Range(list[0].subregionMinLength, list[0].subregionMaxLength);
		float num3 = 0f;
		int num4 = 0;
		int num5 = 0;
		RefillLevelList(list[0]);
		if (lastRegion == null || forceStartLevel)
		{
			if (startLevels.Count > 0)
			{
				list3.Add(startLevels[UnityEngine.Random.Range(0, startLevels.Count)]);
				if (!list3[0].setCustomRegionInfo)
				{
					list3[0].region = this;
					list3[0].subRegion = list[num5];
				}
			}
		}
		else if (transitionLevels.Count > 0)
		{
			M_Level transitionLevel = GetTransitionLevel(lastRegion);
			if (transitionLevel != null)
			{
				list3.Add(transitionLevel);
			}
		}
		bool flag2 = false;
		while (!flag)
		{
			M_Subregion m_Subregion = list[num5];
			if (levelOrdering.Count == 0)
			{
				RefillLevelList(list[num5], list3[list3.Count - 1]);
			}
			M_Level m_Level = null;
			if (m_Subregion.subregionOrder != M_Subregion.SubregionOrder.playlist)
			{
				m_Level = GetRandomLevel();
			}
			else
			{
				m_Level = levelOrdering[0];
				levelOrdering.RemoveAt(0);
			}
			list3.Add(m_Level);
			num += m_Level.GetLength();
			m_Level.region = this;
			if (num > regionHeight && useRegionHeight)
			{
				flag = true;
				return list3;
			}
			bool flag3 = false;
			if (m_Subregion.subregionOrder == M_Subregion.SubregionOrder.single)
			{
				flag3 = true;
			}
			else if (!m_Subregion.useLevelCount && num3 >= list[num5].subregionHeight)
			{
				flag3 = true;
			}
			else if (m_Subregion.useLevelCount && num4 + 1 >= num2)
			{
				flag3 = true;
			}
			if (flag3)
			{
				num4 = 0;
				num3 = 0f;
				if (list2.Count > 1)
				{
					if (list == null || list.Count <= num5 + 1 || !(list[num5] != list[num5 + 1]))
					{
						Debug.LogError("Error: Not enough subregions in the order, refill not complete. " + list2.Count);
						flag = true;
						return list3;
					}
					RefillLevelList(list[num5 + 1], list3[list3.Count - 1]);
				}
				else
				{
					RefillLevelList(list[num5], list3[list3.Count - 1]);
				}
				num5++;
				if (num5 > list2.Count - 1)
				{
					flag2 = true;
					num5 = 0;
				}
				num2 = UnityEngine.Random.Range(list[num5].subregionMinLength, list[num5].subregionMaxLength);
			}
			if (!useRegionHeight && flag2)
			{
				return list3;
			}
			num4++;
			num3 += m_Level.GetLength();
			num2 = UnityEngine.Random.Range(list[num5].subregionMinLength, list[num5].subregionMaxLength);
		}
		return list3;
	}

	private M_Level GetRandomLevel()
	{
		M_Level m_Level = levelOrdering[UnityEngine.Random.Range(0, levelOrdering.Count)];
		levelOrdering.Remove(m_Level);
		return m_Level;
	}

	private void RefillLevelList(M_Subregion currentSubRegion, M_Level lastLevel = null)
	{
		levelOrdering = new List<M_Level>();
		foreach (M_Level allLevel in allLevels)
		{
			if (!levelOrdering.Contains(allLevel) && currentSubRegion.levels.Contains(allLevel))
			{
				allLevel.region = this;
				levelOrdering.Add(allLevel);
			}
		}
		if (levelOrdering.Count > 1 && lastLevel != null && levelOrdering.Contains(lastLevel))
		{
			levelOrdering.Remove(lastLevel);
		}
	}

	private Queue<M_Subregion> GetSubregionQueue(List<M_Subregion> subregions, M_Subregion lastSubregion = null, M_Region lastRegion = null)
	{
		List<M_Subregion> list = new List<M_Subregion>();
		list.AddRange(subregions);
		Queue<M_Subregion> queue = new Queue<M_Subregion>();
		bool flag = regionOrder == RegionOrder.shuffleAfterGameStart || regionOrder == RegionOrder.shuffleAfterFirst || regionOrder == RegionOrder.shuffle;
		if (regionOrder == RegionOrder.shuffleAfterGameStart || regionOrder == RegionOrder.shuffleAfterFirst)
		{
			if (regionOrder == RegionOrder.shuffleAfterFirst)
			{
				if (list.Count > 1 && list.Contains(subregions[0]))
				{
					list.Remove(subregions[0]);
				}
				queue.Enqueue(subregions[0]);
			}
			else
			{
				if (lastSubregion != null && list.Count > 1 && list.Contains(lastSubregion))
				{
					list.Remove(lastSubregion);
				}
				if (lastRegion == null)
				{
					queue.Enqueue(subregions[0]);
				}
			}
		}
		else if (regionOrder == RegionOrder.playlist)
		{
			for (int i = 0; i < subregions.Count; i++)
			{
				queue.Enqueue(subregions[i]);
			}
		}
		while (list.Count > 0)
		{
			M_Subregion item = ((!flag) ? list[list.Count - 1] : ((!(lastRegion == null) || list.Count <= 1 || regionOrder == RegionOrder.shuffle) ? list[UnityEngine.Random.Range(0, list.Count)] : list[UnityEngine.Random.Range(1, list.Count)]));
			queue.Enqueue(item);
			list.Remove(item);
		}
		return queue;
	}

	public M_Level GetTransitionLevel(M_Region regionFrom)
	{
		if (transitionLevelDictionary == null)
		{
			transitionLevelDictionary = new Dictionary<string, TransitionLevels>();
			foreach (TransitionLevels transitionLevel in transitionLevels)
			{
				transitionLevelDictionary.Add(transitionLevel.fromRegion, transitionLevel);
			}
		}
		if (!transitionLevelDictionary.ContainsKey(regionFrom.regionName))
		{
			return null;
		}
		return transitionLevelDictionary[regionFrom.regionName].levels[UnityEngine.Random.Range(0, transitionLevelDictionary[regionFrom.regionName].levels.Count)];
	}
}
