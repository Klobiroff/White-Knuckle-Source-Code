using System.Collections.Generic;
using UnityEngine;

public class UI_Perk_List : MonoBehaviour
{
	public bool showAllPerks;

	public UI_Perk_Icon perkIconAsset;

	private List<UI_Perk_Icon> spawnedIcons = new List<UI_Perk_Icon>();

	private void Start()
	{
		List<Perk> list = new List<Perk>();
		if (showAllPerks)
		{
			list.AddRange(ENT_Player.GetPlayer().GetOldPerks());
		}
		else
		{
			list.AddRange(ENT_Player.GetPlayer().perks);
		}
		foreach (Perk item in list)
		{
			UI_Perk_Icon uI_Perk_Icon = Object.Instantiate(perkIconAsset, base.transform);
			uI_Perk_Icon.SetPerk(item);
			spawnedIcons.Add(uI_Perk_Icon);
		}
	}
}
