using System.Collections.Generic;
using UnityEngine;

public class PerkModule_RoachBanker : PerkModule
{
	public string itemTag;

	public bool bagOnly;

	public AudioClip bankClip;

	public GameObject removeEffect;

	public override void Initialize(Perk p)
	{
		base.Initialize(p);
	}

	public override void Update()
	{
		base.Update();
		List<Item> itemsByTag = Inventory.instance.GetItemsByTag(itemTag, checkBag: true, !bagOnly);
		if (!((float)itemsByTag.Count > 0f))
		{
			return;
		}
		foreach (Item item in itemsByTag)
		{
			if (item.inBag)
			{
				int result = 1;
				int.TryParse(itemsByTag[0].data[0], out result);
				CL_GameManager.AddRoaches(result);
				item.inBag = false;
			}
		}
		Inventory.instance.ClearItemFromInventory(itemsByTag[0]);
		if (bankClip != null)
		{
			AudioManager.PlaySound(bankClip, perk.player.transform.position, 0.5f, 1f, 0.3f);
		}
	}
}
