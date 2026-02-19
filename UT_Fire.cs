using System.Collections.Generic;
using UnityEngine;

public class UT_Fire : UT_TriggerBase
{
	public bool active = true;

	public float fireTime = 1f;

	private float damageTime;

	private List<Damageable> damageTargets = new List<Damageable>();

	public List<AudioClip> damageAudio;

	public float damageAudioVolume = 1f;

	public float damageAudioPitch = 1f;

	private ParticleSystem particleSystem;

	internal override void Start()
	{
		base.Start();
		particleSystem = GetComponent<ParticleSystem>();
	}

	internal override void FixedUpdate()
	{
		base.FixedUpdate();
		damageTime -= Time.fixedDeltaTime;
		if (!(damageTime < 0f))
		{
			return;
		}
		damageTime = 0.5f;
		foreach (GameEntity damageTarget in damageTargets)
		{
			if (damageTarget == null)
			{
				damageTargets.Remove(damageTarget);
				break;
			}
			Damage(damageTarget);
		}
	}

	private void Update()
	{
	}

	internal override void RemoveIndexFromTrigger(int i)
	{
		base.RemoveIndexFromTrigger(i);
		damageTargets.RemoveAt(i);
	}

	private void Damage(GameEntity gameEntity)
	{
		if (active && !(gameEntity == null) && gameEntity.GetGameObject().activeInHierarchy)
		{
			if (damageAudio != null && damageAudio.Count > 0)
			{
				AudioManager.PlaySound(damageAudio[Random.Range(0, damageAudio.Count)], gameEntity.GetGameObject().transform.position, damageAudioVolume, damageAudioPitch);
			}
			gameEntity?.AddEffect("fire", fireTime);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (ObjectTagger.TagCheck(other.gameObject, triggerTags))
		{
			GameEntity component = other.GetComponent<GameEntity>();
			if (component != null)
			{
				damageTime = 0f;
				damageTargets.Add(component);
				triggerObjects.Add(other.gameObject);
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

	public void SetFireState(bool b)
	{
		active = b;
		if (particleSystem != null)
		{
			if (active && !particleSystem.isPlaying)
			{
				particleSystem.Play();
			}
			else if (!active && particleSystem.isPlaying)
			{
				particleSystem.Stop();
			}
		}
	}

	public void ToggleFireState()
	{
		SetFireState(!active);
	}
}
