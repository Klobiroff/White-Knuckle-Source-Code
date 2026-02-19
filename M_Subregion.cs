using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Sub-Region", menuName = "White Knuckle/Sub-Region")]
public class M_Subregion : ScriptableObject
{
	public enum SubregionOrder
	{
		standard,
		single,
		playlist
	}

	public string subregionName;

	public bool showIntroText = true;

	public string introText;

	public SubregionOrder subregionOrder;

	public List<M_Level> levels;

	public bool useLevelCount;

	public int subregionMinLength = 2;

	public int subregionMaxLength = 5;

	public float subregionHeight = 250f;

	public List<SessionEventList> sessionEventLists;

	[Range(0f, 1f)]
	public float difficulty;

	[Range(0f, 2f)]
	public float chance = 1f;

	[Header("Generation Flags")]
	[Tooltip("World flags required before this will generate.")]
	public List<string> flagWhitelist;

	[Tooltip("World flags that will prevent this from generating.")]
	public List<string> flagBlacklist;

	public float massSpeedMult = 1f;

	public List<AnnouncementGroup> announcementGroups;

	public float spaceCompression = 1f;

	public List<TipList> tips;

	public float announcementTimerMult = 1f;

	public void EnterSubregion()
	{
	}

	public void ExitSubregion()
	{
	}

	public void Update()
	{
	}

	public AnnouncementGroup GetRandomAnnouncementGroup()
	{
		if (announcementGroups == null || announcementGroups.Count == 0)
		{
			return null;
		}
		float num = 0f;
		foreach (AnnouncementGroup announcementGroup in announcementGroups)
		{
			num += (float)announcementGroup.announcements.Count;
		}
		float num2 = Random.Range(0f, num);
		float num3 = 0f;
		foreach (AnnouncementGroup announcementGroup2 in announcementGroups)
		{
			num3 += (float)announcementGroup2.announcements.Count;
			if (num2 <= num3)
			{
				return announcementGroup2;
			}
		}
		return null;
	}

	public bool CanSpawn()
	{
		if (flagWhitelist.Count > 0)
		{
			foreach (string item in flagWhitelist)
			{
				if (!CL_GameManager.HasActiveFlag(item))
				{
					return false;
				}
			}
		}
		if (flagBlacklist.Count > 0)
		{
			foreach (string item2 in flagBlacklist)
			{
				if (CL_GameManager.HasActiveFlag(item2))
				{
					return false;
				}
			}
		}
		return true;
	}
}
