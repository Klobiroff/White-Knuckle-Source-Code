using DarkMachine.AI;
using Drawing;
using UnityEngine;
using UnityEngine.Events;

public class DEN_Turret : GameEntity, Activatable
{
	private Transform target;

	public bool active = true;

	public float lookSpeed = 1f;

	public float maxTurnAngle = 90f;

	public float maxShootAngle = 10f;

	public float maxRange = 15f;

	public float shootSpeed = 1f;

	private float shootTime;

	public float shootDelay = 0.5f;

	private float shootDelayTime;

	[Header("Aim")]
	public float bulletSpread = 0.1f;

	public float leadMult = 1f;

	private float spreadMult = 1f;

	[Header("Damage")]
	public float damage = 0.5f;

	public string damageType;

	public LayerMask shootMask;

	[Header("Idle Animations")]
	public float spinScanAmount;

	public float spinScanSpeed = 1f;

	[Header("Other")]
	public bool canKnockOver = true;

	public float knockOverAngle = 30f;

	[Header("Events")]
	public UnityEvent activateEvent;

	public UnityEvent deactivateEvent;

	public UnityEvent deathEvent;

	public Transform turretGun;

	public Transform turretBarrel;

	public AISightComponent vision;

	[Header("Effects")]
	public ParticleSystem shootParticles;

	public ParticleSystem hitParticles;

	public ParticleSystem flashParticles;

	[Header("Audio")]
	public UT_AudioClipHandler clipHandler;

	public float barkSoundFrequency = 3f;

	private float barkSoundTime = 10f;

	public CL_Prop prop;

	private Vector3 forwardStart;

	private bool hasSightedTarget;

	private bool knockedOver;

	private float knockOverShootTime;

	private Vector3 targetLastPos;

	private Rigidbody rigid;

	public override void Start()
	{
		rigid = GetComponent<Rigidbody>();
		base.Start();
		forwardStart = base.transform.InverseTransformDirection(turretGun.forward);
		barkSoundTime = barkSoundFrequency * Random.value + 2f;
		shootDelayTime = shootDelay;
	}

	private void FixedUpdate()
	{
		if (!active)
		{
			return;
		}
		if (target == null)
		{
			if (ENT_Player.playerObject == null)
			{
				return;
			}
			target = ENT_Player.playerObject.transform;
		}
		if (canKnockOver)
		{
			if (knockedOver)
			{
				if (knockOverShootTime < 1f && !dead)
				{
					turretGun.localRotation = Quaternion.Lerp(turretGun.localRotation, Quaternion.Euler(Mathf.Cos(Time.time * spinScanSpeed * 3f) * spinScanAmount, Mathf.Sin(Time.time * spinScanSpeed * 5f) * spinScanAmount, 0f), Time.deltaTime * 5f);
					if (shootTime < shootSpeed)
					{
						shootTime += Time.deltaTime;
					}
					else
					{
						Shoot();
					}
					knockOverShootTime += Time.deltaTime;
				}
				else if (knockOverShootTime >= 1f && !dead)
				{
					clipHandler.PlaySound("turret:pushover");
					Deactivate();
					dead = true;
					deathEvent.Invoke();
				}
				return;
			}
			if (Vector3.Angle(base.transform.up, Vector3.up) > knockOverAngle)
			{
				knockedOver = true;
			}
		}
		vision.Update();
		Quaternion b = Quaternion.LookRotation(target.position + (target.position - targetLastPos) * Time.fixedDeltaTime * leadMult - turretGun.position);
		Vector3 to = base.transform.TransformDirection(forwardStart);
		float num = Vector3.Angle((target.position - turretGun.position).normalized, to);
		bool flag = false;
		if (num < maxTurnAngle && vision.CanSeeTarget(target))
		{
			flag = true;
			if (!hasSightedTarget)
			{
				hasSightedTarget = true;
				clipHandler.PlaySound("turret:targetfound");
			}
			turretGun.rotation = Quaternion.Lerp(turretGun.rotation, b, Time.deltaTime * lookSpeed);
			if (Vector3.Angle((target.position - turretGun.position).normalized, turretGun.forward) < maxShootAngle)
			{
				if (shootDelayTime > 0f)
				{
					shootDelayTime -= Time.deltaTime;
				}
				else
				{
					spreadMult = Mathf.Lerp(spreadMult, 1f, Time.fixedDeltaTime);
					if (shootTime < shootSpeed)
					{
						shootTime += Time.deltaTime;
					}
					else
					{
						Shoot();
					}
				}
			}
		}
		if (!flag)
		{
			spreadMult = Mathf.Lerp(spreadMult, 2f, Time.fixedDeltaTime);
			if (hasSightedTarget)
			{
				hasSightedTarget = false;
				clipHandler.PlaySound("turret:targetlost");
				shootDelayTime = shootDelay;
			}
			if (!vision.CanRemember())
			{
				turretGun.localRotation = Quaternion.Lerp(turretGun.localRotation, Quaternion.Euler(0f, Mathf.Sin(Time.time * spinScanSpeed) * spinScanAmount, 0f), Time.deltaTime * lookSpeed * 0.5f);
			}
			barkSoundTime -= Time.fixedDeltaTime;
			if (barkSoundTime < 0f)
			{
				barkSoundTime = barkSoundFrequency * Random.value + 2f;
				clipHandler.PlaySound("turret:randombark");
			}
		}
		targetLastPos = target.position;
	}

	public void Shoot()
	{
		shootTime = 0f;
		clipHandler.PlaySound("turret:shoot");
		Vector3 vector = turretBarrel.forward + Random.insideUnitSphere * bulletSpread * spreadMult;
		ParticleSystem.EmitParams emitParams = default(ParticleSystem.EmitParams);
		if (Physics.Raycast(turretBarrel.position, vector, out var hitInfo, maxRange, shootMask))
		{
			emitParams.velocity = vector * 100f;
			emitParams.startLifetime = hitInfo.distance / 100f;
			ParticleSystem.EmitParams emitParams2 = new ParticleSystem.EmitParams
			{
				position = hitInfo.point,
				applyShapeToPosition = true
			};
			hitParticles.Emit(emitParams2, 20);
			emitParams2.position = turretBarrel.position;
			flashParticles.Emit(emitParams2, 15);
			if (ObjectTagger.TagCheck(hitInfo.collider.gameObject, new string[1] { "Damageable" }))
			{
				Damageable component = hitInfo.collider.GetComponent<Damageable>();
				if (component != null)
				{
					if (!knockedOver)
					{
						component.Damage(damage, damageType);
					}
					GameEntity component2 = hitInfo.collider.GetComponent<GameEntity>();
					if (component2 != null)
					{
						component2.AddForce(vector.normalized * 0.1f, "denizen");
					}
				}
			}
		}
		else
		{
			emitParams.startLifetime = maxRange / 100f;
			emitParams.velocity = vector * 100f;
			ParticleSystem.EmitParams emitParams3 = new ParticleSystem.EmitParams
			{
				applyShapeToPosition = true,
				position = turretBarrel.position
			};
			flashParticles.Emit(emitParams3, 15);
		}
		shootParticles.Emit(emitParams, 1);
	}

	public override void DrawGizmos()
	{
		if (GizmoContext.InSelection(this))
		{
			float num = Mathf.Cos(maxTurnAngle * 0.00872665f);
			float num2 = Mathf.Sin(maxTurnAngle * 0.00872665f);
			Draw.Line(base.transform.position, base.transform.position + base.transform.forward * maxRange, Color.red);
			float num3 = 0.25f;
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + base.transform.up * num2).normalized * maxRange, num3, num3, Color.white);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + -base.transform.up * num2).normalized * maxRange, num3, num3, Color.white);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + -base.transform.right * num2).normalized * maxRange, num3, num3, Color.white);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + base.transform.right * num2).normalized * maxRange, num3, num3, Color.white);
		}
	}

	public override void AddForce(Vector3 v, string source = "")
	{
		prop.Unstick();
		rigid.AddForce(v * 3f);
		base.AddForce(v);
	}

	public override void AddForceAtPosition(Vector3 v, Vector3 p, string source = "")
	{
		prop.Unstick();
		base.AddForceAtPosition(v * 6f + Vector3.up * 2f, p);
	}

	public override bool Damage(float amount, string type)
	{
		if (amount > 4f)
		{
			knockedOver = true;
			return true;
		}
		return false;
	}

	public override void Kill(string type = "")
	{
	}

	public void Deactivate()
	{
		if (!dead)
		{
			deactivateEvent.Invoke();
			clipHandler.PlaySound("turret:deactivate");
			active = false;
		}
	}

	public void Activate()
	{
		if (!dead)
		{
			activateEvent.Invoke();
			clipHandler.PlaySound("turret:activate");
			active = true;
		}
	}

	public void ToggleActivated()
	{
		if (active)
		{
			Deactivate();
		}
		else
		{
			Activate();
		}
	}
}
