using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class HandItem_Buff : HandItem
{
	public BuffContainer buff;

	public bool useSecondaryBuffs;

	public List<BuffContainer> secondaryBuffs;

	public AudioClip audioClip;

	public float audioVolume;

	public UnityEvent useEvent;

	public UnityEvent applyBuffEvent;

	public string onEatType = "consumeable";

	private void OnEnable()
	{
		used = false;
	}

	public override void Use()
	{
		base.Use();
		if (!used)
		{
			used = true;
			anim.SetTrigger("Use");
			CL_CameraControl.Shake(0.015f);
			if (!string.IsNullOrEmpty(onEatType))
			{
				hand.GetPlayer().OnEat(onEatType);
			}
			if (audioClip != null)
			{
				AudioManager.PlaySound(audioClip, base.transform.position, audioVolume, 1f, 0f);
			}
			useEvent.Invoke();
		}
	}

	public override void Activate()
	{
		CL_CameraControl.Shake(0.115f);
		buff.Initialize();
		CL_GameManager.gMan.localPlayer.Buff(buff);
		if (useSecondaryBuffs)
		{
			foreach (BuffContainer secondaryBuff in secondaryBuffs)
			{
				secondaryBuff.Initialize();
				CL_GameManager.gMan.localPlayer.Buff(secondaryBuff);
			}
		}
		applyBuffEvent.Invoke();
		UpdateStats();
	}

	public override bool CanDrop()
	{
		return !used;
	}
}
