using System;
using System.Collections.Generic;
using Drawing;
using UnityEngine;

[RequireComponent(typeof(ObjectTagger))]
public class GameEntity : MonoBehaviourGizmos, Damageable
{
	public class EntityEffects
	{
		public float fire;
	}

	[Serializable]
	public class BaseEntitySaveData
	{
		public string entityID;

		public Vector3 position;

		public Quaternion rotation;

		public string entityData;

		public SaveableInfo saveInfo;
	}

	public static List<GameEntity> entities = new List<GameEntity>();

	public string objectType = "entity";

	public string entityPrefabID = "entity";

	public bool canSave = true;

	public float health = 10f;

	public float maxHealth = 10f;

	[HideInInspector]
	public bool dead;

	public GameObject destroyObject;

	public GameObject gibAsset;

	public bool spawnWithBounds = true;

	public float movementRecordDelta = 0.5f;

	[Header("Tick Rate")]
	public float tickRate = 0.1f;

	private float tickTime;

	private Vector3 lastPosition = Vector3.zero;

	private ObjectTagger tagger;

	internal EntityEffects entityEffects = new EntityEffects();

	private float effectFireTime;

	public bool canCatchFire = true;

	public float fireTimeMult = 1f;

	public float fireDamageMult = 1f;

	public float sightVisibility = 1f;

	internal Action _OnFireTick;

	internal float curVisibilityCoefficient = 1f;

	private void OnEnable()
	{
		if (entities == null)
		{
			entities = new List<GameEntity>();
		}
		entities.Add(this);
	}

	private void OnDisable()
	{
		entities.Remove(this);
	}

	public virtual void Start()
	{
		CL_GameTracker.AddEventToSession(CL_GameTracker.CreateEvent(base.name, base.gameObject.GetInstanceID().ToString(), objectType, CL_GameTracker.Session.Tick.Event.EventType.spawn, base.transform.position));
		CL_GameTracker.EventUpdate = (Action)Delegate.Combine(CL_GameTracker.EventUpdate, new Action(SessionUpdate));
		lastPosition = base.transform.position;
	}

	public virtual void Update()
	{
		tickTime -= Time.deltaTime;
		if (tickTime < 0f)
		{
			tickTime = tickRate;
			TickUpdate();
		}
		UpdateEntityEffects();
		curVisibilityCoefficient = 1f;
	}

	public virtual void TickUpdate()
	{
	}

	private void OnDestroy()
	{
		if (CL_GameTracker.session != null)
		{
			CL_GameTracker.AddEventToSession(CL_GameTracker.CreateEvent(base.name, base.gameObject.GetInstanceID().ToString(), objectType, CL_GameTracker.Session.Tick.Event.EventType.destroy, base.transform.position));
			CL_GameTracker.EventUpdate = (Action)Delegate.Remove(CL_GameTracker.EventUpdate, new Action(SessionUpdate));
		}
	}

	public virtual bool Damage(float amount, string type)
	{
		if (dead)
		{
			return false;
		}
		health -= amount;
		if (health <= 0f)
		{
			Kill(type);
			return true;
		}
		return false;
	}

	public virtual void Teleport(Vector3 pos)
	{
		base.transform.position = pos;
	}

	public virtual void Teleport(Vector3 pos, Quaternion rot, bool keepVelocity = false)
	{
		Teleport(pos);
		base.transform.rotation = rot;
	}

	public virtual void Kill(string type = "")
	{
		dead = true;
		if (type == "gib" && gibAsset != null)
		{
			UnityEngine.Object.Instantiate(gibAsset, base.transform.position, base.transform.rotation, base.transform.parent);
		}
		else if ((bool)destroyObject)
		{
			UnityEngine.Object.Instantiate(destroyObject, base.transform.position, base.transform.rotation, base.transform.parent);
		}
		health = 0f;
	}

	public virtual bool IsDead()
	{
		return dead;
	}

	public virtual void AddForce(Vector3 v, string source = "")
	{
	}

	public virtual void AddForceAtPosition(Vector3 v, Vector3 p, string source = "")
	{
		AddForce(v);
	}

	public virtual void AddForce(Vector3 v, float maxVel, string source = "", float maxVelScale = 0f)
	{
		AddForce(v);
	}

	public virtual void SetDirectionalForce(Vector3 v)
	{
		AddForce(v);
	}

	public virtual void TonguePull(Vector3 v)
	{
	}

	public virtual void AddAcceleration(Vector3 v)
	{
	}

	public virtual ObjectTagger GetTagger()
	{
		if (tagger == null)
		{
			tagger = GetComponent<ObjectTagger>();
		}
		return tagger;
	}

	public virtual void SessionUpdate()
	{
		if (Vector3.Distance(base.transform.position, lastPosition) > movementRecordDelta)
		{
			lastPosition = base.transform.position;
			CL_GameTracker.AddEventToSession(CL_GameTracker.CreateEvent(base.name, base.gameObject.GetInstanceID().ToString(), objectType, CL_GameTracker.Session.Tick.Event.EventType.move, base.transform.position));
		}
	}

	public GameObject GetGameObject()
	{
		return base.gameObject;
	}

	internal virtual void ClampVelocityToAxis(Vector3 up)
	{
		throw new NotImplementedException();
	}

	public void LoadEntitySaveData(BaseEntitySaveData entitySaveData)
	{
		GetComponent<SaveableObject>()?.SetSaveInfo(JsonUtility.FromJson<SaveableInfo>(entitySaveData.entityData), null);
		UT_SpawnChance component = GetComponent<UT_SpawnChance>();
		if (component != null)
		{
			component.enabled = false;
		}
	}

	public virtual BaseEntitySaveData GetEntitySaveData()
	{
		BaseEntitySaveData baseEntitySaveData = new BaseEntitySaveData();
		baseEntitySaveData.entityID = entityPrefabID;
		SaveableObject component = GetComponent<SaveableObject>();
		if (component != null)
		{
			baseEntitySaveData.entityData = JsonUtility.ToJson(component.GetSaveInfo());
		}
		return baseEntitySaveData;
	}

	public static void OffsetEntities(float amount)
	{
		for (int num = entities.Count - 1; num >= 0; num--)
		{
			if (entities[num] == null)
			{
				entities.RemoveAt(num);
			}
		}
		if (entities == null)
		{
			return;
		}
		foreach (GameEntity entity in entities)
		{
			entity.OffsetEntity(amount);
		}
	}

	public virtual void OffsetEntity(float amount)
	{
		if (base.transform != null && base.transform.parent == null)
		{
			base.transform.position += Vector3.up * amount;
		}
	}

	public static GameEntity GetGameEntity(GameObject g)
	{
		GameEntity component = g.GetComponent<GameEntity>();
		if ((bool)component)
		{
			return component;
		}
		ENT_Hitbox component2 = g.GetComponent<ENT_Hitbox>();
		if ((bool)component2)
		{
			return component2.GetEntity();
		}
		return null;
	}

	public virtual void AddEffect(string effect, float amount)
	{
		if (!(effect == "fire") || !canCatchFire || !(maxHealth > 0f))
		{
			return;
		}
		entityEffects.fire = Mathf.Max(entityEffects.fire, amount * fireTimeMult);
		if (effectFireTime == 0f)
		{
			effectFireTime = 0.5f;
			Damage(0.5f * fireDamageMult, "fire");
			if (!dead)
			{
				AudioManager.PlaySound(AudioManager.GetAudioClipFromList("fire"), base.transform.position);
			}
			FXManager.PlayParticle("fire-small", base.transform.position, 4);
			_OnFireTick?.Invoke();
		}
	}

	internal virtual void UpdateEntityEffects()
	{
		if (entityEffects.fire > 0f && canCatchFire && maxHealth > 0f)
		{
			entityEffects.fire -= Time.deltaTime;
			if (effectFireTime > 0f)
			{
				effectFireTime -= Time.deltaTime;
				return;
			}
			Damage(0.5f * fireDamageMult, "fire");
			if (!dead)
			{
				AudioManager.PlaySound(AudioManager.GetAudioClipFromList("fire"), base.transform.position);
			}
			FXManager.PlayParticle("fire-small", base.transform.position, 4);
			effectFireTime = 0.5f;
			_OnFireTick?.Invoke();
		}
		else
		{
			effectFireTime = 0f;
		}
	}

	public virtual float GetVisibility()
	{
		return sightVisibility * curVisibilityCoefficient;
	}

	public virtual void AdjustFrameVisibilityCoefficient(float f)
	{
		curVisibilityCoefficient = Mathf.Min(curVisibilityCoefficient, f);
	}
}
