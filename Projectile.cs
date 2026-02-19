using System;
using System.Collections.Generic;
using Drawing;
using UnityEngine;

public class Projectile : MonoBehaviourGizmos
{
	[Serializable]
	public class HitEffect
	{
		public string name;

		public List<string> tags;

		public GameObject hitEffect;

		public HitType hitType = HitType.none;
	}

	public enum HitType
	{
		parent,
		locationParent,
		pierce,
		none,
		ignore
	}

	public float damage = 1f;

	public string damageType;

	public bool knockHold;

	public float speed = 1f;

	public float lifetime = 10f;

	public bool pierceOnKill;

	internal Vector3 velocity;

	public LayerMask hitMask;

	public float airResistance = 0.1f;

	public float hitRadius = 0.1f;

	public float hitForceMultiplier = 1f;

	public string hitForceTag = "projectile";

	public float gravity;

	public bool canRicochet = true;

	public float bounceAngle = 30f;

	public float bounceDampen = 1f;

	public int maxBounces;

	public Vector3 lastPos;

	public bool faceVelocity = true;

	public bool useHitEffects = true;

	public bool destroyOnHit = true;

	public GameObject hitEffect;

	public HitType hitType = HitType.none;

	public List<HitEffect> customHitEffects;

	public float hitFaceNormalBlend;

	public List<AudioClip> spawnSound;

	public List<AudioClip> reflectSound;

	public List<AudioClip> hitSound;

	public List<AudioClip> pierceSound;

	public bool broadcastHitToListeners;

	public string broadcastTag;

	public float broadcastRadius;

	internal bool stopped;

	internal int bounces;

	private Vector3 fakeStartPos = Vector3.zero;

	internal float timer;

	internal List<Transform> hasHit = new List<Transform>();

	private Vector3 startScale;

	private float velMult = 1f;

	private List<GameObject> ignoreObjects = new List<GameObject>();

	private void Start()
	{
		startScale = base.transform.localScale;
		lastPos = base.transform.position;
		if (spawnSound != null && spawnSound.Count > 0)
		{
			AudioManager.PlaySound(spawnSound[UnityEngine.Random.Range(0, spawnSound.Count)], base.transform.position);
		}
	}

	public virtual void Update()
	{
		ProjectilePhysics();
		lifetime -= Time.deltaTime;
		if (lifetime <= 0f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public virtual void ProjectilePhysics()
	{
		base.transform.localScale = Vector3.Lerp(startScale * 0.25f, startScale, timer * 8f);
		timer += Time.deltaTime;
		if (!stopped && !CL_GameManager.gMan.isPaused)
		{
			velocity += Vector3.down * gravity * Time.deltaTime;
			Vector3 vector = -velocity.normalized * airResistance * velocity.sqrMagnitude;
			velocity += vector * Time.deltaTime;
			base.transform.position += velocity * Time.deltaTime * velMult;
			if (faceVelocity)
			{
				base.transform.rotation = Quaternion.LookRotation(velocity);
			}
			CollisionCheck();
			lastPos = base.transform.position;
		}
	}

	internal virtual void CollisionCheck()
	{
		if (!Physics.SphereCast(lastPos, hitRadius, (base.transform.position - lastPos).normalized, out var hitInfo, Vector3.Distance(base.transform.position, lastPos), hitMask))
		{
			return;
		}
		ObjectTagger tagger = hitInfo.collider.GetComponent<ObjectTagger>();
		if (!ignoreObjects.Contains(hitInfo.collider.gameObject))
		{
			bool hasHitThis = false;
			bool num = RicochetCheck(hitInfo);
			bool hasKilled = false;
			if (tagger != null)
			{
				HitInteractions(ref hitInfo, ref tagger, ref hasHitThis, out hasKilled);
			}
			if (!num)
			{
				OnCollisionHit(hitInfo, tagger, hasHitThis, hasKilled);
			}
		}
	}

	internal virtual void OnCollisionHit(RaycastHit hit, ObjectTagger tagger, bool hasHitThis, bool hasKilled = false)
	{
		if (!(hit.collider != null))
		{
			return;
		}
		bool flag = false;
		if (tagger != null)
		{
			foreach (HitEffect customHitEffect in customHitEffects)
			{
				if (!tagger.HasTagInList(customHitEffect.tags.ToArray()))
				{
					continue;
				}
				if (customHitEffect.hitType == HitType.pierce)
				{
					if (!hasHitThis)
					{
						if (pierceSound != null && pierceSound.Count > 0)
						{
							AudioManager.PlaySound(pierceSound[UnityEngine.Random.Range(0, pierceSound.Count)], base.transform.position);
						}
						else if (hitSound != null && hitSound.Count > 0)
						{
							AudioManager.PlaySound(hitSound[UnityEngine.Random.Range(0, hitSound.Count)], base.transform.position);
						}
					}
				}
				else if (customHitEffect.hitType != HitType.ignore)
				{
					if (!hasKilled || !pierceOnKill)
					{
						CreateHitEffect(hit, customHitEffect);
					}
					flag = true;
				}
				return;
			}
		}
		if (!flag && (!hasKilled || !pierceOnKill))
		{
			HitEffect hitEffect = new HitEffect();
			hitEffect.hitEffect = this.hitEffect;
			hitEffect.hitType = hitType;
			CreateHitEffect(hit, hitEffect);
		}
	}

	internal virtual void CreateHitEffect(RaycastHit hit, HitEffect effect)
	{
		if (effect.hitEffect != null)
		{
			Quaternion rotation = Quaternion.Lerp(base.transform.rotation, Quaternion.LookRotation(-hit.normal), hitFaceNormalBlend);
			GameObject gameObject = UnityEngine.Object.Instantiate(effect.hitEffect, hit.point, rotation);
			gameObject.transform.parent = WorldLoader.GetCurrentLevelParentRoot();
			if (hit.transform != null)
			{
				if (effect.hitType == HitType.parent)
				{
					gameObject.transform.parent = hit.collider.transform;
				}
				else if (effect.hitType == HitType.locationParent)
				{
					gameObject.AddComponent<UT_SoftParent>().Initialize(hit.transform);
				}
			}
			if (WorldLoader.initialized)
			{
				WorldLoader.GetCurrentLevelFromBounds().level.AddPlacedObject(gameObject);
			}
		}
		if (hitSound != null && hitSound.Count > 0)
		{
			AudioManager.PlaySound(hitSound[UnityEngine.Random.Range(0, hitSound.Count)], base.transform.position);
		}
		if (broadcastHitToListeners)
		{
			AudioManager.PlayListenedSound(broadcastTag, base.transform.position, broadcastRadius);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}

	internal virtual bool RicochetCheck(RaycastHit hit)
	{
		if (!canRicochet)
		{
			return false;
		}
		if (Vector3.Angle(velocity, -hit.normal) > bounceAngle)
		{
			velocity = Vector3.Reflect(velocity, -hit.normal) * 0.8f * bounceDampen;
			if (reflectSound != null && reflectSound.Count > 0)
			{
				AudioSource.PlayClipAtPoint(reflectSound[UnityEngine.Random.Range(0, reflectSound.Count)], hit.point, 1f);
			}
			bounces++;
			if (maxBounces != 0 && maxBounces <= bounces && !useHitEffects && !destroyOnHit)
			{
				velocity = Vector3.zero;
				stopped = true;
			}
			OnRichochet();
			return true;
		}
		return false;
	}

	internal virtual void HitInteractions(ref RaycastHit hit, ref ObjectTagger tagger, ref bool hasHitThis, out bool hasKilled)
	{
		hasKilled = false;
		GameObject gameObject = hit.collider.gameObject;
		if (!hasHit.Contains(hit.transform))
		{
			if (tagger.HasTag("Hitbox"))
			{
				tagger = hit.collider.GetComponent<ENT_Hitbox>().GetEntity().GetTagger();
				gameObject = tagger.gameObject;
				if (!hasHit.Contains(hit.transform))
				{
					hasHit.Add(hit.transform);
				}
			}
			if (tagger.HasTag("Entity") || tagger.HasTag("Prop"))
			{
				GameEntity component = gameObject.GetComponent<GameEntity>();
				if (tagger.HasTag("Prop"))
				{
					component.AddForceAtPosition(velocity * hitForceMultiplier, hit.point, hitForceTag);
					Vector3 vector = velocity;
					Debug.Log("Hit Prop: " + vector.ToString());
				}
				else
				{
					component.AddForce(velocity * hitForceMultiplier, hitForceTag);
				}
				if (!hasHit.Contains(hit.transform))
				{
					hasHit.Add(hit.transform);
				}
				if (tagger.HasTag("Player") && knockHold)
				{
					component.GetComponent<ENT_Player>().DropHang();
				}
			}
			if (tagger.HasTag("Damageable"))
			{
				if (gameObject.GetComponent<Damageable>().Damage(damage, damageType) && pierceOnKill)
				{
					hasKilled = true;
					if (!hasHit.Contains(hit.transform))
					{
						hasHit.Add(hit.transform);
					}
				}
			}
			else if (tagger.HasTag("Button"))
			{
				CL_Button component2 = gameObject.GetComponent<CL_Button>();
				if (component2.projectilesCanPress)
				{
					component2.Interact();
				}
			}
		}
		else
		{
			hasHitThis = true;
		}
	}

	public virtual void OnRichochet()
	{
	}

	public void Initialize(Vector3 direction)
	{
		velocity = direction * speed;
	}

	public override void DrawGizmos()
	{
		if (GizmoContext.InSelection(this))
		{
			Draw.SphereOutline(base.transform.position, hitRadius, new Color(1f, 0.561f, 0f, 0.25f));
		}
	}

	public void SetVelocityMultiplier(float f)
	{
		velMult = f;
	}

	public void AddIgnore(GameObject g)
	{
		ignoreObjects.Add(g);
	}
}
