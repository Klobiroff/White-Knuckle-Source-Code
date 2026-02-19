using UnityEngine;

public class PerkModule_PlayerStates : PerkModule
{
	public enum PlayerState
	{
		normal,
		grounded,
		notGrounded,
		sprinting,
		fullSprint,
		crouching,
		healthPercent,
		staminaPercent
	}

	public PlayerState playerState;

	public BuffContainer buff;

	public float buffMultiplier = 1f;

	public bool useCurve;

	public AnimationCurve curve;

	public float buffChangeRate = 10f;

	private float curBuffAmount;

	private BuffContainer currentBuff;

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
		currentBuff.SetMultiplier(1f * buffMultiplier);
	}

	public override void Update()
	{
		base.Update();
		float num = 0f;
		switch (playerState)
		{
		case PlayerState.normal:
			num = ((!ENT_Player.GetPlayer().IsCrouching() && !ENT_Player.GetPlayer().IsGrounded() && !ENT_Player.GetPlayer().IsSprinting()) ? 1f : 0f);
			break;
		case PlayerState.grounded:
			num = ((!ENT_Player.GetPlayer().IsGrounded()) ? 0f : 1f);
			break;
		case PlayerState.notGrounded:
			num = ((!ENT_Player.GetPlayer().IsGrounded()) ? 1f : 0f);
			break;
		case PlayerState.crouching:
			num = ((!ENT_Player.GetPlayer().IsCrouching()) ? 0f : 1f);
			break;
		case PlayerState.sprinting:
			num = ((!ENT_Player.GetPlayer().IsSprinting()) ? 0f : 1f);
			break;
		case PlayerState.fullSprint:
			num = ((!ENT_Player.GetPlayer().IsInFullSprint()) ? 0f : 1f);
			break;
		case PlayerState.healthPercent:
			num = ENT_Player.GetPlayer().health / ENT_Player.GetPlayer().maxHealth;
			break;
		case PlayerState.staminaPercent:
			num = ENT_Player.GetPlayer().GetLowestGripStrength() / ENT_Player.GetPlayer().GetCurrentGripStrengthTimer();
			break;
		}
		if (useCurve)
		{
			num = curve.Evaluate(num);
		}
		curBuffAmount = Mathf.Lerp(curBuffAmount, num, buffChangeRate * Time.deltaTime);
		currentBuff.SetMultiplier(curBuffAmount * buffMultiplier * (float)perk.GetStackAmount());
	}

	public override void OnDestroy()
	{
		perk.player.curBuffs.RemoveBuffContainer(buff.id);
		base.OnDestroy();
	}
}
