using System;
using System.Collections.Generic;
using UnityEngine;

public class HandItem_Hammer : HandItem
{
	[Serializable]
	public class HammerHitEffect
	{
		public string tag;

		public string hitAudioSet;

		public bool useLastHitAudio;

		public string lasthitAudioSet;

		public GameObject hitEffect;

		public bool freezeOnHit;

		public float freezeTime = 0.2f;
	}

	public LayerMask hitMask;

	public UT_AudioClipHandler aud;

	public List<HammerHitEffect> hitEffects;

	private RaycastHit hit;

	private bool hasHit;

	private ObjectTagger hitTagger;

	public int damage = 1;

	public float hammerAmount = 0.35f;

	public float hammerAssist = 50f;

	public float hammerAssistRadius = 1f;

	public int randomHammerAnims = 3;

	public bool banHammer;

	private float timeSinceLastSwing;

	private void OnEnable()
	{
		used = false;
	}

	private new void Update()
	{
		if (CL_UIManager.debug && Physics.SphereCast(Camera.main.transform.position, 0.1f, Camera.main.transform.forward, out var hitInfo, 2.8f, hitMask))
		{
			CL_DebugView.draw.SphereOutline(hitInfo.point, 0.1f, Color.magenta);
		}
		HitCast();
		if (hasHit && hitTagger != null && hitTagger.HasTag("Hammerable") && hitTagger.HasTag("Highlightable"))
		{
			UT_Highlight component = hitTagger.GetComponent<UT_Highlight>();
			if (component != null)
			{
				component.Highlight();
			}
		}
		timeSinceLastSwing += Time.deltaTime;
	}

	public override void Use()
	{
		base.Use();
		if (!used)
		{
			used = true;
			if (timeSinceLastSwing < 0.8f)
			{
				anim.SetInteger("Random", UnityEngine.Random.Range(0, randomHammerAnims));
				ENT_Player.playerObject.AddRotationVelocity(Vector3.up * -GetDirection() * UnityEngine.Random.Range(-0.5f, 1.1f) * 15f + UnityEngine.Random.Range(0f, 7f) * Vector3.right);
			}
			else
			{
				anim.SetInteger("Random", 0);
			}
			anim.SetTrigger("Use");
			CL_CameraControl.Shake(0.01f);
		}
	}

	public void HitCast()
	{
		float num = 0.1f;
		if (Physics.SphereCast(Camera.main.transform.position, num, Camera.main.transform.forward, out hit, 2.8f, hitMask))
		{
			hasHit = true;
			hitTagger = hit.collider.GetComponent<ObjectTagger>();
		}
		else
		{
			hasHit = false;
			hitTagger = null;
		}
		if (timeSinceLastSwing < 0.8f && hitTagger == null && Physics.SphereCast(Camera.main.transform.position, num * 2f, Camera.main.transform.forward, out var hitInfo, 2.8f, hitMask))
		{
			hasHit = true;
			hit = hitInfo;
			hitTagger = hit.collider.GetComponent<ObjectTagger>();
		}
		if (!InputManager.IsGamepad())
		{
			return;
		}
		Vector3 point = Camera.main.transform.position + Camera.main.transform.forward * 2.5f;
		if (hasHit)
		{
			point = hit.point;
		}
		Collider[] array = Physics.OverlapCapsule(point, Camera.main.transform.position, hammerAssistRadius, hitMask);
		for (int i = 0; i < array.Length; i++)
		{
			ObjectTagger component = array[i].GetComponent<ObjectTagger>();
			if (component != null && component.HasTag("Hammerable") && component.HasTag("Highlightable"))
			{
				CL_Handhold component2 = component.GetComponent<CL_Handhold>();
				if (!component2.secure)
				{
					Vector3 normalized = (component2.transform.position - (Camera.main.transform.forward + Camera.main.transform.position)).normalized;
					Vector3 normalized2 = (Camera.main.transform.forward - normalized).normalized;
					normalized2 = Camera.main.transform.InverseTransformVector(normalized2);
					Vector3 vector = new Vector3(normalized2.y, 0f - normalized2.x, 0f);
					ENT_Player.playerObject.AddRotationVelocity(vector * hammerAssist * Time.deltaTime);
					hasHit = true;
					hitTagger = component;
					break;
				}
			}
		}
	}

	public void Hit()
	{
		float buff = ENT_Player.playerObject.curBuffs.GetBuff("addStrike");
		float num = (float)damage + buff;
		bool flag = false;
		bool flag2 = false;
		if (hasHit)
		{
			if (banHammer)
			{
				UnityEngine.Object.Destroy(hit.collider.gameObject);
				aud.GetGroup("hit").PlayAudioSet("hit");
				return;
			}
			if (hitTagger != null)
			{
				if (hitTagger.HasTag("Damageable"))
				{
					flag2 = hit.collider.GetComponent<Damageable>().Damage(num, "Hammer");
				}
				else if (hitTagger.HasTag("Handhold"))
				{
					CL_Handhold component = hitTagger.GetComponent<CL_Handhold>();
					if (component != null && component.canHammer)
					{
						float buff2 = ENT_Player.playerObject.curBuffs.GetBuff("addHammer");
						component.HammerIn(hammerAmount + buff2);
						flag = true;
						if (!component.secure)
						{
							aud.GetGroup("hit").PlayAudioSet("hit-piton");
						}
						else
						{
							HitFreeze();
							aud.GetGroup("hit").PlayAudioSet("hit-secure");
						}
					}
				}
				else if (hitTagger.HasTag("Button"))
				{
					CL_Button component2 = hitTagger.GetComponent<CL_Button>();
					if (component2 != null && component2.hammerCanPress)
					{
						component2.Interact();
					}
				}
				if (hitTagger.HasTag("Hitbox"))
				{
					GameEntity entity = hitTagger.GetComponent<ENT_Hitbox>().GetEntity();
					if (entity.GetTagger().HasTag("Prop"))
					{
						entity.AddForceAtPosition(Camera.main.transform.forward * 40f, hit.point);
						CL_Prop component3 = GetComponent<CL_Prop>();
						if (component3 != null)
						{
							component3.AddBreakingVelocity(Camera.main.transform.forward);
						}
					}
					else
					{
						entity.AddForce(Camera.main.transform.forward * 20f);
					}
				}
				else if (hitTagger.HasTag("Entity"))
				{
					GameEntity component4 = hitTagger.GetComponent<GameEntity>();
					if (hitTagger.HasTag("Prop"))
					{
						component4.AddForceAtPosition(Camera.main.transform.forward * 40f, hit.point);
						CL_Prop component5 = GetComponent<CL_Prop>();
						if (component5 != null)
						{
							component5.AddBreakingVelocity(Camera.main.transform.forward);
						}
					}
					else if (component4 != null)
					{
						component4.AddForce(Camera.main.transform.forward * 20f);
					}
				}
				if (!flag)
				{
					foreach (HammerHitEffect hitEffect in hitEffects)
					{
						if (!hitTagger.HasTag(hitEffect.tag))
						{
							continue;
						}
						UnityEngine.Object.Instantiate(hitEffect.hitEffect, hit.point, Quaternion.Euler(hit.normal), null);
						if (hitEffect.freezeOnHit && flag2)
						{
							CL_CameraControl.Shake(0.03f);
							HitFreeze(hitEffect.freezeTime, 0.02f);
							if (hitEffect.useLastHitAudio)
							{
								aud.GetGroup("hit").PlayAudioSet(hitEffect.lasthitAudioSet);
							}
						}
						if (!flag2 || !hitEffect.useLastHitAudio)
						{
							aud.GetGroup("hit").PlayAudioSet(hitEffect.hitAudioSet);
						}
						flag = true;
						break;
					}
				}
			}
			if (!flag)
			{
				UnityEngine.Object.Instantiate(hitEffects[0].hitEffect, hit.point, Quaternion.Euler(hit.normal), null);
				aud.GetGroup("hit").PlayAudioSet("hit");
			}
			CL_CameraControl.Shake(0.015f);
			used = true;
		}
		else
		{
			aud.GetGroup("hammer").PlayAudioSet("swing");
		}
		void HitFreeze(float amount = 0.1f, float shakeAmount = 0.01f)
		{
			CL_GameManager.gMan.FreezeForTime(amount, 0.01f);
			sway.Shake(shakeAmount);
		}
	}

	public void Ready()
	{
		used = false;
		timeSinceLastSwing = 0f;
	}
}
