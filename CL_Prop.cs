using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(ObjectTagger))]
public class CL_Prop : GameEntity, Clickable
{
	[Serializable]
	public class PropAudioEffect
	{
		public string name;

		public float minVelocity = 0.5f;

		public float maxVelocity = 1f;

		public float minPitch = 1f;

		public float maxPitch = 1f;

		public float maxVolume = 1f;

		public List<AudioClip> clip;
	}

	public bool canInteract = true;

	public float holdDistance = 2f;

	public float addForceMult = 1f;

	public float loadInTime;

	public Vector3 holdOffset = Vector3.zero;

	private List<Collider> colliders;

	private List<Collision> collisionsInfo = new List<Collision>();

	private bool colliding;

	private Rigidbody rigid;

	[Range(0f, 2f)]
	public float volume = 0.5f;

	[Range(0f, 2f)]
	public float dragVolume = 0.5f;

	public List<PropAudioEffect> hitSounds;

	public List<PropAudioEffect> dragSounds;

	public List<PropAudioEffect> breakSounds;

	public List<PropAudioEffect> unstickSounds;

	private AudioSource hitAud;

	private AudioSource dragAud;

	private AudioSource thirdAud;

	public bool stuck;

	public float stuckStrength = 1f;

	public float stuckHealth;

	public Vector3 anchorPoint;

	public UnityEvent unstickEvent;

	public bool usePhysicsHitEffect;

	public float minPhysHitImpulse = 1f;

	public GameObject physHitEffect;

	private float timeSinceCollision;

	private Vector3 calculatedVelocity = Vector3.zero;

	private Vector3 lastPos;

	private float velMag;

	private bool initialized;

	private float breakStuckMagnitude;

	public override void Start()
	{
		base.Start();
		Initialize();
	}

	private void FixedUpdate()
	{
		calculatedVelocity = base.transform.position - lastPos;
		velMag = calculatedVelocity.magnitude / Time.fixedDeltaTime;
		lastPos = base.transform.position;
		if (loadInTime >= 0f)
		{
			loadInTime -= Time.fixedDeltaTime;
		}
		if (colliding && !stuck)
		{
			if (dragAud != null)
			{
				PropAudioEffect soundFromVelocity = GetSoundFromVelocity(dragSounds, rigid.velocity.magnitude);
				dragAud.volume = dragVolume * (soundFromVelocity.maxVolume * (velMag / soundFromVelocity.maxVelocity));
				dragAud.pitch = Mathf.Lerp(soundFromVelocity.minPitch, soundFromVelocity.maxPitch, velMag / soundFromVelocity.maxVelocity);
			}
		}
		else if (dragAud != null)
		{
			if (dragAud.volume > 0f && dragAud.isPlaying && !stuck)
			{
				dragAud.volume = Mathf.Lerp(dragAud.volume, 0f, Time.fixedDeltaTime * 30f);
			}
			else
			{
				dragAud.Pause();
			}
		}
		if (stuck)
		{
			if (breakStuckMagnitude > stuckStrength)
			{
				Unstick();
			}
			else if ((bool)dragAud)
			{
				dragAud.volume = Mathf.Lerp(dragAud.volume, breakStuckMagnitude / stuckStrength * dragVolume * 0.25f, Time.fixedDeltaTime * 4f);
				dragAud.pitch = Mathf.Clamp(Mathf.Lerp(dragAud.pitch, breakStuckMagnitude / stuckStrength, Time.deltaTime * 3f), 0.8f, 1f);
				if (breakStuckMagnitude > 0.1f && !dragAud.isPlaying)
				{
					dragAud.Play();
				}
			}
			breakStuckMagnitude = Mathf.Lerp(breakStuckMagnitude, 0f, Time.fixedDeltaTime * 10f);
		}
		if (!rigid.isKinematic && rigid.velocity.sqrMagnitude > 0f)
		{
			if (!dragAud.isPlaying)
			{
				dragAud.Play();
			}
		}
		else if (!dragAud.isPlaying)
		{
			dragAud.Pause();
		}
	}

	private void OnCollisionEnter(Collision other)
	{
		if (!(Time.timeSinceLevelLoad < 1f) && !(loadInTime >= 0f))
		{
			if (dragAud != null && !dragAud.isPlaying)
			{
				dragAud.Play();
			}
			if (hitSounds.Count > 0)
			{
				PropAudioEffect soundFromVelocity = GetSoundFromVelocity(hitSounds, rigid.velocity.magnitude);
				hitAud.clip = soundFromVelocity.clip[UnityEngine.Random.Range(0, soundFromVelocity.clip.Count)];
				hitAud.volume = volume * (soundFromVelocity.maxVolume * (velMag / soundFromVelocity.maxVelocity));
				hitAud.Play();
			}
			if (usePhysicsHitEffect && other.impulse.magnitude >= minPhysHitImpulse)
			{
				UnityEngine.Object.Instantiate(physHitEffect, other.GetContact(0).point, Quaternion.identity);
			}
		}
	}

	private void OnCollisionExit(Collision other)
	{
		colliding = false;
	}

	private void OnCollisionStay(Collision other)
	{
		if (!(Time.timeSinceLevelLoad < 1f) && !(loadInTime >= 0f))
		{
			if (dragAud != null && !dragAud.isPlaying)
			{
				dragAud.Play();
			}
			colliding = true;
		}
	}

	private int GetSoundEffectLevel(List<PropAudioEffect> effects, float vel)
	{
		int result = 0;
		for (int i = 0; i < effects.Count; i++)
		{
			if (rigid.velocity.magnitude > effects[i].minVelocity)
			{
				result = i;
			}
		}
		return result;
	}

	private PropAudioEffect GetSoundFromVelocity(List<PropAudioEffect> effects, float vel)
	{
		int index = 0;
		for (int i = 0; i < effects.Count; i++)
		{
			if (rigid.velocity.magnitude > effects[i].minVelocity)
			{
				index = i;
			}
		}
		return effects[index];
	}

	public Rigidbody GetRigidbody()
	{
		return rigid;
	}

	public void Pickup()
	{
		Unstick();
		if (rigid != null)
		{
			rigid.collisionDetectionMode = CollisionDetectionMode.Continuous;
		}
	}

	public override void Kill(string type = "")
	{
		if (!dead)
		{
			if (breakSounds.Count > 0)
			{
				PropAudioEffect propAudioEffect = breakSounds[0];
				AudioManager.PlaySound(propAudioEffect.clip[UnityEngine.Random.Range(0, propAudioEffect.clip.Count)], base.transform.position, propAudioEffect.maxVolume);
			}
			base.Kill();
			base.gameObject.SetActive(value: false);
		}
	}

	public void Drop()
	{
		Initialize();
		dragAud.volume = 0f;
		dragAud.Play();
		dragAud.Pause();
		rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
	}

	public void Unstick()
	{
		if (stuck)
		{
			unstickEvent.Invoke();
			rigid.isKinematic = false;
			stuck = false;
			if (unstickSounds.Count > 0)
			{
				thirdAud.clip = unstickSounds[0].clip[UnityEngine.Random.Range(0, unstickSounds[0].clip.Count)];
				thirdAud.volume = Mathf.Clamp(rigid.velocity.magnitude * 0.8f, 0.7f, 1f);
				thirdAud.Play();
			}
		}
	}

	public void Stick()
	{
		rigid.isKinematic = true;
		stuck = true;
	}

	public void Initialize()
	{
		if (!initialized)
		{
			colliders = new List<Collider>();
			colliders.AddRange(GetComponentsInChildren<Collider>());
			rigid = GetComponent<Rigidbody>();
			if (stuck)
			{
				rigid.isKinematic = true;
			}
			hitAud = GetComponent<AudioSource>();
			if (hitAud == null)
			{
				hitAud = base.gameObject.AddComponent<AudioSource>();
				hitAud.spatialBlend = 1f;
				hitAud.playOnAwake = false;
				hitAud.volume = volume;
			}
			if (dragSounds.Count > 0)
			{
				dragAud = base.gameObject.AddComponent<AudioSource>();
				dragAud.loop = true;
				dragAud.clip = dragSounds[0].clip[UnityEngine.Random.Range(0, dragSounds[0].clip.Count)];
				dragAud.spatialBlend = 1f;
				dragAud.playOnAwake = false;
				dragAud.volume = 0f;
			}
			if (unstickSounds.Count > 0)
			{
				thirdAud = base.gameObject.AddComponent<AudioSource>();
				thirdAud.clip = dragSounds[0].clip[UnityEngine.Random.Range(0, dragSounds[0].clip.Count)];
				thirdAud.spatialBlend = 1f;
				thirdAud.playOnAwake = false;
			}
			lastPos = base.transform.position;
			initialized = true;
		}
	}

	public new GameObject GetGameObject()
	{
		return base.gameObject;
	}

	public override void SetDirectionalForce(Vector3 v)
	{
		AddForce(v);
	}

	public override void AddForce(Vector3 v, string source = "")
	{
		v *= 10f * addForceMult;
		rigid.AddForce(v);
	}

	public override void AddForceAtPosition(Vector3 v, Vector3 p, string source = "")
	{
		v *= 10f * addForceMult;
		rigid.AddForceAtPosition(v, p);
	}

	public override void TonguePull(Vector3 v)
	{
		base.TonguePull(v);
		AddForce(v * 1000f);
	}

	public override void AddForce(Vector3 v, float maxVel, string source = "", float maxVelScale = 0f)
	{
		rigid.AddForce(v * 5f, ForceMode.Acceleration);
	}

	public void AddBreakingVelocity(Vector3 v)
	{
		breakStuckMagnitude = v.magnitude;
	}

	public void Interact(ENT_Player p, ENT_Player.Hand hand)
	{
		if (rigid.isKinematic && !stuck)
		{
			rigid.isKinematic = false;
		}
		rigid.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
	}

	public override bool Damage(float amount, string type)
	{
		PropAudioEffect soundFromVelocity = GetSoundFromVelocity(hitSounds, amount);
		hitAud.clip = soundFromVelocity.clip[UnityEngine.Random.Range(0, soundFromVelocity.clip.Count)];
		hitAud.volume = volume * soundFromVelocity.maxVolume;
		hitAud.Play();
		if (type == "drone")
		{
			amount *= 0.25f;
		}
		if (stuckHealth > 0f)
		{
			stuckHealth -= amount;
			if (stuckHealth <= 0f)
			{
				Unstick();
			}
		}
		if (maxHealth > 0f)
		{
			return base.Damage(amount, type);
		}
		return false;
	}

	public bool CanInteract(ENT_Player p, ENT_Player.Hand hand)
	{
		return canInteract;
	}

	public List<Collider> GetColliders()
	{
		return colliders;
	}
}
