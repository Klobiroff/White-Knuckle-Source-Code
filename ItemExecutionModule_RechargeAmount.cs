using System;
using UnityEngine;

[Serializable]
public class ItemExecutionModule_RechargeAmount : ItemExecutionModule
{
	public float maxCharge = 50f;

	public float rechargeRate = 1f;

	private float rechargeTime;

	public bool playAudioOnRecharge;

	public AudioClip rechargeAudio;

	public bool charging = true;

	public override void Execute()
	{
		base.Execute();
		if (charging && item != null)
		{
			float result = 0f;
			float.TryParse(item.GetFirstDataStringByType("charge"), out result);
			result = Mathf.Clamp(result + Time.deltaTime * rechargeRate, 0f, maxCharge);
			item.SetFirstDataStringsofType("charge", result.ToString());
		}
	}

	public override ItemExecutionModule GetCopy()
	{
		return new ItemExecutionModule_RechargeAmount
		{
			rechargeAudio = rechargeAudio,
			rechargeRate = rechargeRate,
			maxCharge = maxCharge,
			playAudioOnRecharge = playAudioOnRecharge,
			charging = charging
		};
	}
}
