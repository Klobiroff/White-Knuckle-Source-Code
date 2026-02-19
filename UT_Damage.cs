using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class UT_Damage : MonoBehaviour, Damageable
{
	[Serializable]
	public class DamageSource
	{
		public List<string> sourceTypes;

		public float damageMult = 1f;

		public UnityEvent DamageEvent;
	}

	public enum KillType
	{
		hide,
		destroy,
		nothing
	}

	public Action<float> DamageAction;

	public Action KillAction;

	public UnityEvent DamageEvent;

	public UnityEvent KillEvent;

	public float health = 1f;

	public float maxHealth = 1f;

	public float damageMult = 1f;

	private bool dead;

	public List<DamageSource> damageSources;

	public KillType killType;

	public bool Damage(float damage, string type)
	{
		foreach (DamageSource damageSource in damageSources)
		{
			if (damageSource.sourceTypes.Contains(type))
			{
				damage *= damageSource.damageMult;
				damageSource.DamageEvent.Invoke();
				break;
			}
		}
		if (DamageAction != null)
		{
			DamageAction(damage);
		}
		DamageEvent.Invoke();
		if (maxHealth > 0f)
		{
			health -= damage;
			if (health <= 0f && !dead)
			{
				dead = true;
				Kill();
				return true;
			}
			return false;
		}
		return false;
	}

	public void Kill()
	{
		KillEvent.Invoke();
		if (KillAction != null)
		{
			KillAction();
		}
		switch (killType)
		{
		case KillType.hide:
			base.gameObject.SetActive(value: false);
			break;
		case KillType.destroy:
			UnityEngine.Object.Destroy(base.gameObject);
			break;
		}
	}

	public void ResetHealth()
	{
		health = maxHealth;
		dead = false;
	}

	public GameObject GetGameObject()
	{
		return base.gameObject;
	}
}
