using System.Collections.Generic;
using UnityEngine;

public class PerkModule_AutoConsumer : PerkModule
{
	public enum ConsumptionReason
	{
		stamina,
		health,
		death
	}

	public ConsumptionReason consumptionReason;

	public string itemTag;

	public BuffContainer buff;

	public float restoreGrip;

	private BuffContainer currentBuff;

	private float currentMultiplier;

	public float buffDecayRate = 1f;

	public AudioClip consumeAudio;

	public float consumeShake;

	public bool invokeOnEat = true;

	public override void Initialize(Perk p)
	{
		base.Initialize(p);
		if (buff.id != "")
		{
			currentBuff = perk.player.curBuffs.GetBuffContainer(buff.id);
		}
		if (currentBuff == null)
		{
			perk.player.curBuffs.AddBuff(buff);
			currentBuff = perk.player.curBuffs.GetBuffContainer(buff.id);
		}
		currentBuff.SetMultiplier(0f);
	}

	public override void Update()
	{
		base.Update();
		bool flag = false;
		if (consumptionReason == ConsumptionReason.stamina && perk.player.GetLowestGripStrength() < 0.2f)
		{
			flag = true;
		}
		if (flag)
		{
			List<Item> itemsByTag = Inventory.instance.GetItemsByTag(itemTag);
			if ((float)itemsByTag.Count > 0f)
			{
				Inventory.instance.ClearItemFromInventory(itemsByTag[0]);
				if (restoreGrip > 0f)
				{
					perk.player.AddGripStrength(restoreGrip);
					perk.player.SetHandsWait(0f);
				}
				currentMultiplier = 1f;
				if (consumeAudio != null)
				{
					AudioManager.PlaySound(consumeAudio, perk.player.transform.position, 1f, 1f, 0.3f);
				}
				if (invokeOnEat)
				{
					ENT_Player.GetPlayer().OnEat("food");
				}
				CL_CameraControl.Shake(consumeShake);
			}
		}
		currentBuff.SetMultiplier(currentMultiplier);
		currentMultiplier = Mathf.Max(0f, currentMultiplier - Time.deltaTime * buffDecayRate);
	}

	public override void OnDestroy()
	{
		perk.player.curBuffs.RemoveBuffContainer(currentBuff.id);
		base.OnDestroy();
	}
}
