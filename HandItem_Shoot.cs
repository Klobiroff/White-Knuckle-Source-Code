using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class HandItem_Shoot : HandItem
{
	[Serializable]
	public class ChargeShot
	{
		public string chargeShotName;

		public float chargeShotTime = 1f;

		public int chargeShotAmmoUse = 2;

		public GameObject chargeProjectile;

		public string primeAnimationTrigger = "Charged";

		public string shootAnimationName = "Use";

		public UnityEvent shotStartEvent;

		public UnityEvent shotFireEvent;
	}

	public LayerMask aimMask;

	public GameObject projectile;

	private RaycastHit hit;

	public float shootSpeed = 50f;

	public float recoil = 1f;

	public float maxRecoilMagnitude = 0.5f;

	public bool useAmmo;

	public string ammoTag;

	public bool canReload = true;

	public bool canChargeReload;

	public int chargeReloadAmount = 1;

	public float chargeReloadTime = 3f;

	public UnityEvent chargeReloadStartEvent;

	public UnityEvent chargeReloadFinishEvent;

	public UnityEvent chargeReloadStopEvent;

	public int maxAmmo = 5;

	public string maxAmmoBuffMod = "";

	public bool loadedAnimationState;

	private int ammo = 5;

	public bool shootOnStopUse;

	public bool useChargeShot;

	private bool isInUse;

	public List<ChargeShot> chargeShots;

	public float addThrowBuffMult = 1f;

	public UnityEvent useEvent;

	public UnityEvent reloadEvent;

	public UT_AudioClipHandler clipHandler;

	public bool destroyItemAfterShoot;

	public string recoilJumpStat;

	public float shootStartShake = 0.015f;

	public float shootShake = 0.1f;

	public float primeShake;

	public string primeAnimationName = "Primed";

	public string chargeReloadAnimationName = "Recharge";

	public float shootPunchFOV;

	private bool primed;

	private float primeStartTime;

	private ChargeShot curChargeShot;

	private bool recharging;

	private bool rechargeHasStarted;

	private float rechargeStartTime;

	private ChargeShot lastChargeShot;

	public override void Initialize(Item i, ENT_Player.Hand h)
	{
		base.Initialize(i, h);
		if (useAmmo)
		{
			int.TryParse(item.GetFirstDataStringByType("ammo"), out ammo);
			if (loadedAnimationState)
			{
				anim.SetBool("Loaded", ammo > 0);
			}
		}
	}

	private void OnEnable()
	{
		ResetUsedState();
	}

	public override void Update()
	{
		base.Update();
		if (primed && !isInUse)
		{
			CL_CameraControl.Shake(primeShake * Time.deltaTime);
			if (useChargeShot)
			{
				if (useChargeShot && curChargeShot != null && lastChargeShot != curChargeShot)
				{
					curChargeShot.shotStartEvent.Invoke();
					lastChargeShot = curChargeShot;
				}
				float num = Time.time - primeStartTime;
				float num2 = -1f;
				bool flag = false;
				ChargeShot chargeShot = null;
				foreach (ChargeShot chargeShot2 in chargeShots)
				{
					if (num > chargeShot2.chargeShotTime && chargeShot2.chargeShotTime > num2 && ammo >= chargeShot2.chargeShotAmmoUse)
					{
						num2 = chargeShot2.chargeShotTime;
						chargeShot = chargeShot2;
					}
				}
				if (curChargeShot != chargeShot)
				{
					curChargeShot = chargeShot;
					flag = true;
				}
				if (curChargeShot != null && flag && !string.IsNullOrEmpty(curChargeShot.primeAnimationTrigger))
				{
					anim.SetTrigger(curChargeShot.primeAnimationTrigger);
				}
			}
		}
		if (!recharging)
		{
			return;
		}
		if (Time.time - rechargeStartTime > chargeReloadTime)
		{
			recharging = false;
			rechargeHasStarted = false;
			StartReload();
			Recharge(chargeReloadAmount);
			if (!string.IsNullOrEmpty(primeAnimationName))
			{
				anim.SetBool(primeAnimationName, value: false);
			}
			if (!string.IsNullOrEmpty(chargeReloadAnimationName))
			{
				anim.SetBool(chargeReloadAnimationName, value: false);
			}
			chargeReloadStopEvent.Invoke();
			primed = false;
			used = false;
			isInUse = false;
		}
		else if (!rechargeHasStarted && Time.time - rechargeStartTime > 0.4f)
		{
			rechargeHasStarted = true;
			chargeReloadStartEvent.Invoke();
			if (!string.IsNullOrEmpty(chargeReloadAnimationName))
			{
				anim.SetBool(chargeReloadAnimationName, value: true);
			}
		}
	}

	public override void Refresh()
	{
		base.Refresh();
		int.TryParse(item.GetFirstDataStringByType("ammo"), out ammo);
	}

	public override void Use()
	{
		if (IsCurrentlyInteracting())
		{
			return;
		}
		base.Use();
		if (isInUse)
		{
			return;
		}
		if (useAmmo && ammo <= 0 && canChargeReload)
		{
			recharging = true;
			rechargeStartTime = Time.time;
			if (!shootOnStopUse && clipHandler != null)
			{
				clipHandler.PlaySound("item:noAmmo");
			}
		}
		primed = true;
		primeStartTime = Time.time;
		if (!shootOnStopUse)
		{
			StartShoot();
		}
		else if ((!useAmmo || ammo > 0) && !string.IsNullOrEmpty(primeAnimationName))
		{
			anim.SetBool(primeAnimationName, value: true);
		}
	}

	public override void StopUse()
	{
		base.StopUse();
		if (primed)
		{
			if (shootOnStopUse)
			{
				StartShoot();
			}
			primed = false;
			if (!string.IsNullOrEmpty(primeAnimationName))
			{
				anim.SetBool(primeAnimationName, value: false);
			}
		}
		if (recharging)
		{
			recharging = false;
			rechargeHasStarted = false;
			chargeReloadStopEvent.Invoke();
			if (!string.IsNullOrEmpty(chargeReloadAnimationName))
			{
				anim.SetBool(chargeReloadAnimationName, value: false);
			}
		}
	}

	public void StartShoot()
	{
		if (isInUse)
		{
			return;
		}
		if (useAmmo)
		{
			int.TryParse(base.item.GetFirstDataStringByType("ammo"), out ammo);
			if (loadedAnimationState)
			{
				anim.SetBool("Loaded", ammo > 0);
			}
			if (ammo <= 0)
			{
				Item item = null;
				if (canReload)
				{
					item = Inventory.instance.GetItemByTag(ammoTag);
				}
				if (item != null)
				{
					item.DestroyItem();
					StartReload();
				}
				else if (clipHandler != null)
				{
					clipHandler.PlaySound("item:noAmmo");
				}
				return;
			}
		}
		used = true;
		isInUse = true;
		if (curChargeShot != null)
		{
			anim.SetTrigger(curChargeShot.shootAnimationName);
		}
		else
		{
			anim.SetTrigger("Use");
		}
		if (useAmmo)
		{
			if (curChargeShot != null)
			{
				ammo -= curChargeShot.chargeShotAmmoUse;
			}
			else
			{
				ammo--;
			}
			base.item.SetFirstDataStringsofType("ammo", ammo.ToString());
			if (loadedAnimationState && ammo == 0)
			{
				anim.SetBool("Loaded", value: false);
			}
		}
		CL_CameraControl.Shake(shootStartShake);
		if (clipHandler != null)
		{
			clipHandler.PlaySound("item:use");
		}
		useEvent.Invoke();
	}

	public void Shoot()
	{
		Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out var hitInfo, float.PositiveInfinity, aimMask);
		Vector3 position = Vector3.Lerp(base.transform.position, Camera.main.transform.position, 0.8f) + -Camera.main.transform.forward * 0.4f;
		GameObject chargeProjectile = projectile;
		if (useChargeShot && curChargeShot != null)
		{
			chargeProjectile = curChargeShot.chargeProjectile;
			curChargeShot.shotFireEvent.Invoke();
		}
		if (chargeProjectile != null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(chargeProjectile, position, Quaternion.LookRotation(base.transform.forward));
			Projectile component = gameObject.GetComponent<Projectile>();
			if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hitInfo, float.PositiveInfinity, aimMask))
			{
				component.Initialize((hitInfo.point - gameObject.transform.position).normalized * shootSpeed);
			}
			else
			{
				component.Initialize(Camera.main.transform.forward * shootSpeed);
			}
			if (ENT_Player.GetPlayer().curBuffs.GetBuff("addThrow") > 0f)
			{
				component.damage *= addThrowBuffMult * ENT_Player.GetPlayer().curBuffs.GetBuff("addThrow") + 1f;
			}
		}
		UpdateStats();
		CL_CameraControl.Shake(shootShake);
		if (recoilJumpStat != "" && hand.GetPlayer().cCon.velocity.y > 1f)
		{
			StatManager.sessionStats.UpdateStatistic(recoilJumpStat, 1, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add);
		}
		if (hand.GetPlayer().cCon.isGrounded)
		{
			hand.GetPlayer().AddForce(-Camera.main.transform.forward * recoil * 0.2f);
		}
		else
		{
			hand.GetPlayer().AddForce(-Camera.main.transform.forward * recoil * 1f, maxRecoilMagnitude, "", 0.5f);
			if (!canUseWhileHanging)
			{
				hand.GetPlayer().DropHang(0.3f);
			}
		}
		curChargeShot = null;
		lastChargeShot = null;
		if (destroyItemAfterShoot)
		{
			item.hasBeenDestroyed = true;
			item.DestroyItemFromBag();
		}
		ENT_Player.GetPlayer().FOVShock(shootPunchFOV);
	}

	public void ResetUsedState()
	{
		used = false;
		isInUse = false;
	}

	public void PitonHit()
	{
		Shoot();
	}

	public virtual void StartReload()
	{
		used = true;
		isInUse = true;
		anim.SetTrigger("Reload");
		if (clipHandler != null)
		{
			clipHandler.PlaySound("item:reload");
		}
	}

	public virtual void FinishReload()
	{
		used = false;
		isInUse = false;
		ammo++;
		item.SetFirstDataStringsofType("ammo", ammo.ToString() ?? "");
		if (loadedAnimationState)
		{
			anim.SetBool("Loaded", value: true);
		}
		reloadEvent.Invoke();
	}

	public override bool CanDrop()
	{
		return !isInUse;
	}

	public int GetAmmo()
	{
		return ammo;
	}

	public int GetMaxAmmo()
	{
		float num = maxAmmo;
		if (maxAmmoBuffMod != "")
		{
			float num2 = 1f + ENT_Player.GetPlayer().curBuffs.GetBuff(maxAmmoBuffMod);
			num *= num2;
		}
		return Mathf.CeilToInt(num);
	}

	public float GetAmmoPercent()
	{
		return (float)ammo / (float)GetMaxAmmo();
	}

	public float GetPrimeLength()
	{
		if (!primed)
		{
			return 0f;
		}
		return Time.time - primeStartTime;
	}

	public void Recharge()
	{
		ammo = GetMaxAmmo();
		item.SetFirstDataStringsofType("ammo", ammo.ToString());
	}

	public void Recharge(int i)
	{
		ammo = Mathf.Clamp(ammo + i, 0, GetMaxAmmo());
		item.SetFirstDataStringsofType("ammo", ammo.ToString());
	}
}
