using System.Collections.Generic;
using UnityEngine;

public class UT_PerkHolder : MonoBehaviour
{
	public List<Perk> stashedPerks;

	public void StashAllPlayerPerks()
	{
		stashedPerks.AddRange(ENT_Player.GetPlayer().perks);
		ENT_Player.GetPlayer().RemoveAllPerks();
	}

	public void RestoreAllPlayerPerks()
	{
		foreach (Perk stashedPerk in stashedPerks)
		{
			ENT_Player.playerObject.AddPerk(stashedPerk, stashedPerk.stackAmount);
		}
		stashedPerks.Clear();
	}
}
