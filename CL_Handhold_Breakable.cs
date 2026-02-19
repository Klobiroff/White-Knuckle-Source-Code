using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CL_Handhold_Breakable : CL_Handhold
{
	public float maxHoldTime = 3f;

	public bool useTotalHoldTime;

	public bool drainTotalHoldTime;

	public float slipSpeed = 1f;

	public float handShakeHoldTime = 1f;

	public float handShakeAmount = 0.1f;

	public float holdShakeAmount = 1f;

	public float holdShakeRate = 0.2f;

	private float holdShakeTimer;

	private float holdShakeSoundTimer;

	[Space]
	[Header("Audio")]
	public AudioClip slipSound;

	public AudioClip shakeStartSound;

	public UnityEvent slipEvent;

	private Dictionary<ENT_Player.Hand, float> handHoldTime = new Dictionary<ENT_Player.Hand, float>();

	private float totalHoldTime;

	private Quaternion localRotation;

	private void Start()
	{
		localRotation = base.transform.localRotation;
	}

	internal override void Update()
	{
		base.Update();
		if (useTotalHoldTime)
		{
			if (holdShakeTimer <= 0f)
			{
				base.transform.localRotation = localRotation * Quaternion.Euler(Random.insideUnitSphere * totalHoldTime * holdShakeAmount);
				holdShakeTimer = holdShakeRate;
			}
			holdShakeTimer -= Time.deltaTime;
			if (holdShakeSoundTimer <= 0f)
			{
				if (shakeStartSound != null && totalHoldTime > handShakeHoldTime)
				{
					AudioManager.PlaySound(shakeStartSound, base.transform.position, totalHoldTime / maxHoldTime);
					holdShakeSoundTimer = shakeStartSound.length;
				}
			}
			else
			{
				holdShakeSoundTimer -= Time.deltaTime;
			}
		}
		if (GetHolding())
		{
			if (hands.Count <= 0)
			{
				return;
			}
			if (useTotalHoldTime)
			{
				totalHoldTime += Time.deltaTime;
				bool flag = false;
				for (int i = 0; i < hands.Count; i++)
				{
					flag = handHoldTime[hands[i]] > handShakeHoldTime;
					handHoldTime[hands[i]] += Time.deltaTime;
					hands[i].OffsetHoldPosition(Vector3.down * Time.deltaTime * slipSpeed);
				}
				if (totalHoldTime > handShakeHoldTime)
				{
					for (int j = 0; j < hands.Count; j++)
					{
						hands[j].ShakeHand(handShakeAmount * Time.deltaTime);
					}
					CL_CameraControl.Shake(0.0005f);
					if (!flag)
					{
						_ = shakeStartSound != null;
					}
				}
				if (totalHoldTime > maxHoldTime)
				{
					for (int num = hands.Count - 1; num >= 0; num--)
					{
						hands[num].DropHand();
					}
					if (slipSound != null)
					{
						AudioManager.PlaySound(slipSound, base.transform.position);
					}
					slipEvent.Invoke();
					base.gameObject.SetActive(value: false);
				}
				return;
			}
			for (int k = 0; k < hands.Count; k++)
			{
				if (!handHoldTime.ContainsKey(hands[k]))
				{
					continue;
				}
				bool flag2 = handHoldTime[hands[k]] > handShakeHoldTime;
				handHoldTime[hands[k]] += Time.deltaTime;
				hands[k].OffsetHoldPosition(Vector3.down * Time.deltaTime * slipSpeed);
				if (handHoldTime[hands[k]] > handShakeHoldTime)
				{
					hands[k].ShakeHand(handShakeAmount * Time.deltaTime);
					CL_CameraControl.Shake(0.0005f);
					if (!flag2 && shakeStartSound != null)
					{
						AudioManager.PlaySound(shakeStartSound, base.transform.position);
					}
				}
				if (handHoldTime[hands[k]] > maxHoldTime)
				{
					for (int num2 = hands.Count - 1; num2 >= 0; num2--)
					{
						hands[num2].DropHand();
					}
					if (slipSound != null)
					{
						AudioManager.PlaySound(slipSound, base.transform.position);
					}
					slipEvent.Invoke();
					base.gameObject.SetActive(value: false);
					break;
				}
			}
		}
		else if (useTotalHoldTime && drainTotalHoldTime)
		{
			totalHoldTime = Mathf.Max(totalHoldTime - Time.deltaTime, 0f);
		}
	}

	public override void Interact(ENT_Player p, ENT_Player.Hand hand)
	{
		if (!handHoldTime.ContainsKey(hand))
		{
			handHoldTime.Add(hand, 0f);
		}
		base.Interact(p, hand);
		Vector3 holdPosition = hand.GetHoldPosition();
		hand.SetHoldPosition(holdPosition);
	}

	public override void StopInteract(ENT_Player p, ENT_Player.Hand dropHand, string s = "")
	{
		if (handHoldTime.ContainsKey(dropHand))
		{
			handHoldTime.Remove(dropHand);
		}
		base.StopInteract(p, dropHand, s);
	}
}
