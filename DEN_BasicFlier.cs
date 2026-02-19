using System;
using System.Collections;
using System.Collections.Generic;
using DarkMachine.AI;
using UnityEngine;
using UnityEngine.Events;

public class DEN_BasicFlier : Denizen
{
	public enum FlierAttackType
	{
		melee,
		projectile
	}

	public Animator animator;

	public DenizenMovement_BasicFlier movementModule;

	public AITargetComponent targetComponent;

	public AIC_SimpleCreature_Wander wanderState;

	public AIC_SimpleCreature_Hunt huntState;

	public string attackDamageTag = "flier";

	private float attackTime;

	public FlierAttackType attackType;

	public float meleeAttackBoost = 1f;

	public float meleeAttackHitDamage = 1f;

	public float meleeAttackHitForce = 1f;

	public float meleeAttackUpwardForce = 1f;

	public float meleeAttackReboundForce = 1f;

	public bool meleeAttackDropHang = true;

	public Projectile attackProjectile;

	public List<Transform> projectileOrigin;

	public int projectileCount;

	public float projectileShootDelay;

	public float projectileShootHold;

	public float rangedAttackCooldown = 1f;

	public float projectileSpread;

	private Rigidbody rigid;

	private bool attacking;

	private bool hasHit;

	internal Vector3 targetPositionOffset;

	public UnityEvent deathEvent;

	public bool destroyOnKill;

	private int lastProjectileTransform;

	public override void Start()
	{
		base.Start();
		rigid = GetComponent<Rigidbody>();
		movementModule.Initialize(this);
		movementModule.Start();
		aiStates = new List<AIStateComponent> { wanderState, huntState };
		AIC_SimpleCreature_Hunt aIC_SimpleCreature_Hunt = huntState;
		aIC_SimpleCreature_Hunt._OnAttackCheck = (Action)Delegate.Combine(aIC_SimpleCreature_Hunt._OnAttackCheck, new Action(AttackCheck));
		foreach (AIStateComponent aiState in aiStates)
		{
			aiState.Initialize(this, stateVariables);
		}
		if (base.transform.lossyScale.x < 0f)
		{
			base.transform.localScale = Vector3.Scale(base.transform.localScale, new Vector3(-1f, 1f, 1f));
		}
		ChangeState("wander");
	}

	public override void Update()
	{
		base.Update();
		if (dead)
		{
			base.transform.rotation = Quaternion.Lerp(base.transform.rotation, Quaternion.identity, Time.deltaTime * 5f);
			return;
		}
		movementModule.SetTargetPosition(targetPosition + targetPositionOffset);
		targetPositionOffset = Vector3.zero;
		if (currentState.name == "hunt" && target != null)
		{
			movementModule.SetLookVector(target.position - base.transform.position);
		}
		else if (currentState.name == "wander")
		{
			movementModule.SetLookVector(wanderState.GetLookVector());
		}
		movementModule.Update();
		currentState.Execute(this);
		if (!targetComponent.HasTarget())
		{
			targetComponent.CheckForTarget(base.transform.position, sight.sightDistance);
		}
		else if (!sight.CanSeeTarget(targetComponent.target.targetTransform, checkMemory: true))
		{
			targetComponent.target.Clear();
		}
		else
		{
			target = targetComponent.target.targetTransform;
		}
		if (attacking && attackType == FlierAttackType.melee)
		{
			attackTime -= Time.deltaTime;
			if (attackTime <= 0f)
			{
				attacking = false;
				hasHit = false;
			}
		}
	}

	private void LateUpdate()
	{
	}

	public void AttackCheck()
	{
		if (attackType == FlierAttackType.melee)
		{
			MeleeAttack();
			clipHandler.PlaySound("denizen:attack-start");
		}
		else if (attackType == FlierAttackType.projectile && !attacking)
		{
			animator?.SetTrigger("Attack");
			clipHandler.PlaySound("denizen:attack-start");
			attacking = true;
		}
	}

	public void MeleeAttack()
	{
		if (!(target == null))
		{
			Vector3 normalized = (target.position - base.transform.position).normalized;
			rigid.velocity = normalized * meleeAttackBoost;
			attacking = true;
			attackTime = 2f;
			hasHit = false;
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (dead || !attacking || hasHit || attackType != FlierAttackType.melee)
		{
			return;
		}
		GameEntity gameEntity = GameEntity.GetGameEntity(collision.gameObject);
		if (gameEntity != null)
		{
			attacking = false;
			gameEntity.Damage(meleeAttackHitDamage, attackDamageTag);
			gameEntity.AddForce((gameEntity.transform.position - base.transform.position) * meleeAttackHitForce + Vector3.up * meleeAttackUpwardForce, "denizen");
			rigid.AddForce(collision.contacts[0].normal * meleeAttackReboundForce, ForceMode.VelocityChange);
			clipHandler.PlaySound("denizen:attack-hit");
			if (meleeAttackDropHang && gameEntity.GetTagger().HasTag("Player"))
			{
				gameEntity.GetComponent<ENT_Player>()?.DropHang();
			}
			hasHit = true;
			Debug.Log("has hit:" + gameEntity.name);
		}
	}

	public override void AddForce(Vector3 v, string source = "")
	{
		rigid.AddForce(v * 10f);
	}

	public override bool Damage(float amount, string type)
	{
		if (dead)
		{
			return false;
		}
		clipHandler.PlaySound("denizen:hurt");
		animator?.SetTrigger("Hurt");
		return base.Damage(amount, type);
	}

	public override void Kill(string type = "")
	{
		if (!dead)
		{
			clipHandler.PlaySound("denizen:die");
			animator?.SetBool("Dead", value: true);
			deathEvent.Invoke();
			animator?.SetLayerWeight(1, 1f);
			base.gameObject.layer = LayerMask.NameToLayer("CreaturePassthrough");
			base.Kill(type);
			if (destroyOnKill)
			{
				base.gameObject.SetActive(value: false);
			}
		}
	}

	public void ShootProjectile()
	{
		StartCoroutine(Shoot());
		IEnumerator Shoot()
		{
			List<Projectile> shotProjectiles = new List<Projectile>();
			for (int i = 0; i < projectileCount; i++)
			{
				Vector3 vector = base.transform.forward;
				if (target != null)
				{
					vector = (target.position - projectileOrigin[lastProjectileTransform].position).normalized;
				}
				vector = (vector + UnityEngine.Random.insideUnitSphere * projectileSpread).normalized;
				Projectile projectile = UnityEngine.Object.Instantiate(attackProjectile, projectileOrigin[lastProjectileTransform].position, Quaternion.LookRotation(vector));
				projectile.Initialize(vector);
				projectile.AddIgnore(base.gameObject);
				shotProjectiles.Add(projectile);
				if (projectileShootHold > 0f)
				{
					projectile.SetVelocityMultiplier(0f);
				}
				if (projectileShootDelay > 0f)
				{
					yield return new WaitForSeconds(projectileShootDelay);
				}
				lastProjectileTransform++;
				if (lastProjectileTransform >= projectileOrigin.Count)
				{
					lastProjectileTransform = 0;
				}
			}
			if (projectileShootHold > 0f)
			{
				yield return new WaitForSeconds(projectileShootHold);
				for (int i = 0; i < projectileCount; i++)
				{
					if (shotProjectiles[i] != null)
					{
						shotProjectiles[i].SetVelocityMultiplier(1f);
						if (target != null)
						{
							Vector3 normalized = (target.position - shotProjectiles[i].transform.position).normalized;
							normalized = (normalized + UnityEngine.Random.insideUnitSphere * projectileSpread).normalized;
							shotProjectiles[i].Initialize(normalized);
						}
						yield return new WaitForSeconds(projectileShootDelay);
					}
				}
			}
			yield return new WaitForSeconds(rangedAttackCooldown);
			attacking = false;
		}
	}

	public void SetHome()
	{
		wanderState.SetHomePosition(base.transform.position);
	}
}
