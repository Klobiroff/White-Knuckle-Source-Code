using System;
using System.Collections.Generic;
using DarkMachine.AI;
using UnityEngine;
using UnityEngine.Events;

public class DEN_Hopper : Denizen
{
	public DenizenMovement_SimpleWalker movementModule;

	public AIC_SimpleCreature_Wander wanderState;

	public AIC_SimpleCreature_Hunt huntState;

	public Animator animator;

	public float attackDamage;

	public float attackLeapForce = 5f;

	public float attackJumpHeight = 1f;

	private bool attacking;

	private float attackTime;

	public float attackBounceForce = 1f;

	private Rigidbody rigid;

	private bool hasHit;

	public float barkRate;

	private float barkTime;

	public UnityEvent deathEvent;

	public override void Start()
	{
		base.Start();
		rigid = GetComponent<Rigidbody>();
		target = ENT_Player.playerObject.transform;
		movementModule.Initialize(this);
		movementModule.Start();
		DenizenMovement_SimpleWalker denizenMovement_SimpleWalker = movementModule;
		denizenMovement_SimpleWalker._OnJump = (Action)Delegate.Combine(denizenMovement_SimpleWalker._OnJump, new Action(OnJump));
		DenizenMovement_SimpleWalker denizenMovement_SimpleWalker2 = movementModule;
		denizenMovement_SimpleWalker2._OnLand = (Action)Delegate.Combine(denizenMovement_SimpleWalker2._OnLand, new Action(OnLand));
		aiStates = new List<AIStateComponent> { wanderState, huntState };
		AIC_SimpleCreature_Hunt aIC_SimpleCreature_Hunt = huntState;
		aIC_SimpleCreature_Hunt._OnAttackCheck = (Action)Delegate.Combine(aIC_SimpleCreature_Hunt._OnAttackCheck, new Action(AttackCheck));
		foreach (AIStateComponent aiState in aiStates)
		{
			aiState.Initialize(this, stateVariables);
		}
		ChangeState("wander");
	}

	public override void Update()
	{
		base.Update();
		if (dead)
		{
			return;
		}
		barkTime -= Time.deltaTime;
		if (barkTime <= 0f)
		{
			barkTime = UnityEngine.Random.Range(barkRate, barkRate * 2f);
			clipHandler.PlaySound("hopper:bark");
		}
		if (target == ENT_Player.playerObject.transform && ENT_Player.GetPlayer().HasPerk("Perk_PheromoneGlands"))
		{
			target = null;
		}
		currentState.Execute(this);
		movementModule.SetTargetPosition(targetPosition);
		movementModule.Update();
		animator.SetBool("Walking", movementModule.IsWalking());
		if (CL_UIManager.debug)
		{
			CL_DebugView.draw.Label2D(base.transform.position + Vector3.up, "State:" + currentState.name, Color.yellow);
		}
		if (currentState.name == "hunt")
		{
			if (!huntState.fear && Vector3.Distance(base.transform.position, target.position) < 4f)
			{
				movementModule.speedMult = 0.3f;
			}
			else
			{
				movementModule.speedMult = 1f;
			}
		}
		else
		{
			movementModule.speedMult = 1f;
		}
		if (attacking)
		{
			attackTime -= Time.deltaTime;
			if (attackTime <= 0f && movementModule.IsCurrentlyGrounded())
			{
				attacking = false;
				movementModule.speedMult = 1f;
				hasHit = false;
			}
		}
	}

	private void OnJump()
	{
		animator.SetTrigger("Jump");
	}

	private void OnLand()
	{
		animator.SetTrigger("Land");
	}

	private void AttackCheck()
	{
		if (!attacking)
		{
			Debug.Log("Attacking!");
			Vector3 a = target.position - base.transform.position;
			a = Vector3.Scale(a, new Vector3(1f, 0.5f, 1f));
			if (movementModule.IsCurrentlyGrounded() && a.magnitude < 5f)
			{
				attackTime = 2f;
				float num = Mathf.Clamp((target.position.y - base.transform.position.y) * 0.5f, 1f, 5f);
				movementModule.Jump(attackJumpHeight * num, attackLeapForce);
				clipHandler.PlaySound("hopper:attack-start");
				attacking = true;
				barkTime = barkRate * 2f;
			}
		}
	}

	public override bool Damage(float amount, string type)
	{
		clipHandler.PlaySound("hopper:hurt");
		if (type == "Hammer")
		{
			rigid.AddForce(Vector3.up * 5f, ForceMode.VelocityChange);
		}
		barkTime = barkRate * 2f;
		return base.Damage(amount, type);
	}

	public override void Kill(string type = "")
	{
		if (!dead)
		{
			base.Kill(type);
			barkTime = barkRate * 2f;
			animator.SetTrigger("Die");
			clipHandler.PlaySound("hopper:die");
			deathEvent.Invoke();
			base.gameObject.layer = LayerMask.NameToLayer("CreaturePassthrough");
		}
	}

	public override void AddForce(Vector3 v, string source = "")
	{
		base.AddForce(v);
		rigid.AddForce(v * 10f);
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (dead || !attacking || hasHit)
		{
			return;
		}
		GameEntity gameEntity = GameEntity.GetGameEntity(collision.gameObject);
		if (gameEntity != null)
		{
			hasHit = true;
			float num = attackDamage;
			if (CL_GameManager.IsHardmode())
			{
				num *= 2f;
			}
			gameEntity.Damage(attackDamage, "hopper");
			rigid.AddForce(collision.contacts[0].normal * attackBounceForce, ForceMode.VelocityChange);
			clipHandler.PlaySound("hopper:attack-hit");
			if (gameEntity.GetTagger().HasTag("Player"))
			{
				gameEntity.GetComponent<ENT_Player>()?.DropHang();
			}
		}
	}

	public override void ChangeState(string state)
	{
		base.ChangeState(state);
		if (state == "hunt")
		{
			clipHandler.PlaySound("hopper:hunt");
		}
	}
}
