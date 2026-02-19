using System;
using UnityEngine;

[Serializable]
public class ItemExecutionModule_RechargeUses : ItemExecutionModule
{
	public int maxUses;

	public float timeForEachUse = 5f;

	private float rechargeTime;

	public bool playAudioOnRecharge;

	public string usesDataString = "uses";

	public AudioClip rechargeAudio;

	public override void Execute()
	{
		base.Execute();
		if (item == null)
		{
			return;
		}
		int result = 0;
		int.TryParse(item.GetFirstDataStringByType(usesDataString), out result);
		if (result < maxUses)
		{
			rechargeTime -= Time.deltaTime;
			if (rechargeTime <= 0f)
			{
				rechargeTime = timeForEachUse;
				result++;
				item.SetFirstDataStringsofType(usesDataString, result.ToString());
				if (playAudioOnRecharge)
				{
					AudioManager.PlaySound(rechargeAudio, item.GetDropObject().transform.position, 0.6f);
				}
			}
		}
		else
		{
			rechargeTime = timeForEachUse;
		}
	}

	public override ItemExecutionModule GetCopy()
	{
		return new ItemExecutionModule_RechargeUses
		{
			rechargeAudio = rechargeAudio,
			maxUses = maxUses,
			timeForEachUse = timeForEachUse,
			rechargeTime = rechargeTime,
			playAudioOnRecharge = playAudioOnRecharge
		};
	}
}
