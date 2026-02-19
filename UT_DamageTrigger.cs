using System.Collections.Generic;
using UnityEngine;

public class UT_DamageTrigger : UT_TriggerBase
{
	public float damage = 1f;

	public string damageType = "trigger";

	public bool damageOverTime;

	public float damageRate = 0.5f;

	private float damageTime;

	public bool damageWhenMoving;

	public float speedMultiplier = 1f;

	public float minimumSpeed;

	public float minimumDamage;

	private Vector3 lastPosition;

	private float currentSpeed;

	private float curDamage;

	private List<Damageable> damageTargets = new List<Damageable>();

	public List<AudioClip> damageAudio;

	public float damageAudioVolume = 1f;

	public float damageAudioPitch = 1f;

	internal override void FixedUpdate()
	{
		base.FixedUpdate();
		if (!damageOverTime)
		{
			return;
		}
		damageTime -= Time.fixedDeltaTime;
		if (!(damageTime < 0f))
		{
			return;
		}
		damageTime = damageRate;
		foreach (Damageable damageTarget in damageTargets)
		{
			if (damageTarget == null)
			{
				damageTargets.Remove(damageTarget);
				break;
			}
			Damage(damageTarget);
		}
	}

	private void LateUpdate()
	{
		currentSpeed = (base.transform.position - lastPosition).magnitude / Time.deltaTime / 50f;
		lastPosition = base.transform.position;
		if (damageWhenMoving)
		{
			curDamage = Mathf.Max(currentSpeed * speedMultiplier * damage, minimumDamage);
		}
	}

	private void Update()
	{
		if (!CL_UIManager.debug || !damageWhenMoving)
		{
			return;
		}
		if (currentSpeed > minimumSpeed)
		{
			if (curDamage >= 5f)
			{
				CL_DebugView.draw.Label2D(base.transform.position, "VDMG: " + curDamage, Color.red);
			}
			else
			{
				CL_DebugView.draw.Label2D(base.transform.position, "VDMG: " + curDamage, Color.yellow);
			}
		}
		else
		{
			CL_DebugView.draw.Label2D(base.transform.position, "VDMG: " + curDamage, Color.green);
		}
	}

	internal override void RemoveIndexFromTrigger(int i)
	{
		base.RemoveIndexFromTrigger(i);
		damageTargets.RemoveAt(i);
	}

	private void Damage(Damageable damageable)
	{
		if (damageable == null || !damageable.GetGameObject().activeInHierarchy)
		{
			return;
		}
		if (damageAudio != null && damageAudio.Count > 0)
		{
			AudioManager.PlaySound(damageAudio[Random.Range(0, damageAudio.Count)], damageable.GetGameObject().transform.position, damageAudioVolume, damageAudioPitch);
		}
		if (damageWhenMoving)
		{
			float num = currentSpeed * speedMultiplier;
			if (currentSpeed > minimumSpeed)
			{
				damageable.Damage(Mathf.Max(damage * num, minimumDamage), damageType);
			}
			else if (minimumDamage > 0f)
			{
				damageable.Damage(minimumDamage, damageType);
			}
		}
		else
		{
			damageable.Damage(damage, damageType);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!ObjectTagger.TagCheck(other.gameObject, triggerTags))
		{
			return;
		}
		Damageable component = other.GetComponent<Damageable>();
		if (component != null)
		{
			if (damageOverTime)
			{
				damageTime = 0f;
				damageTargets.Add(component);
				triggerObjects.Add(other.gameObject);
			}
			else
			{
				Damage(component);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (ObjectTagger.TagCheck(other.gameObject, triggerTags))
		{
			Damageable component = other.GetComponent<Damageable>();
			if (damageTargets.Contains(component))
			{
				RemoveIndexFromTrigger(damageTargets.IndexOf(component));
			}
		}
	}
}
