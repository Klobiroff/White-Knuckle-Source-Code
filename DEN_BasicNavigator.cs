using System;
using System.Collections;
using System.Collections.Generic;
using DarkMachine.AI;
using UnityEngine;

public class DEN_BasicNavigator : Denizen
{
	public AITargetComponent targetComponent;

	public AIN_Standard navigator = new AIN_Standard();

	public DenizenMovement_SteeringVehicle movementModule = new DenizenMovement_SteeringVehicle();

	public AIC_SimpleCreature_Wander_Patrol patrolState = new AIC_SimpleCreature_Wander_Patrol();

	public AIC_SimpleCreature_Hunt huntState = new AIC_SimpleCreature_Hunt();

	public float speedMult = 1f;

	internal Vector3 moveTarget;

	public Animator animator;

	public bool locked;

	public bool checkHitAutomatically = true;

	private Vector3 lastStuckPosition;

	private float stuckTime;

	internal Vector3 wanderLocator;

	internal bool canSeeTarget;

	private float seeTargetTime;

	internal bool canRememberTarget;

	private bool attacking;

	private float attackStartTime;

	public float attackDistance = 2f;

	public string attackTag = "denizen";

	public float swipeDamage = 1f;

	public float attackRate = 1f;

	private void Awake()
	{
		navigator.Initialize(this);
	}

	public override void Start()
	{
		base.Start();
		movementModule.Initialize(this);
		movementModule.Start();
		aiStates = new List<AIStateComponent> { patrolState, huntState };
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
		moveTarget = base.transform.position;
		targetPosition = base.transform.position;
		ChangeState("wander");
		AIC_SimpleCreature_Wander_Patrol aIC_SimpleCreature_Wander_Patrol = patrolState;
		aIC_SimpleCreature_Wander_Patrol._OnReachWaypoint = (Action)Delegate.Combine(aIC_SimpleCreature_Wander_Patrol._OnReachWaypoint, new Action(OnReachPatrolPoint));
		wanderLocator = AI_NodeGraphCreator.GetRandomNode().position;
		_OnChangeState = (Action<string>)Delegate.Combine(_OnChangeState, new Action<string>(OnChangeState));
		base.Start();
	}

	public override void Update()
	{
		if (locked)
		{
			return;
		}
		base.Update();
		DebugDraw();
		currentState.Execute(this);
		Movement();
		if (currentState == patrolState)
		{
			stuckTime += Time.deltaTime;
			if (stuckTime > 4f)
			{
				wanderLocator = AI_NodeGraphCreator.GetRandomNode().position;
			}
			if (Vector3.Distance(lastStuckPosition, base.transform.position) > 1f)
			{
				stuckTime = 0f;
				lastStuckPosition = base.transform.position;
			}
		}
	}

	public override void TickUpdate()
	{
		base.TickUpdate();
		UpdateTarget();
	}

	private void Movement()
	{
		_ = speedMult;
		movementModule.targetPosition = targetPosition;
		movementModule.currentPosition = base.transform.position;
		movementModule.Update();
		if (canSeeTarget)
		{
			base.transform.rotation = Quaternion.Lerp(base.transform.rotation, Quaternion.LookRotation(Vector3.Lerp(targetComponent.target.targetTransform.position - base.transform.position, movementModule.GetVelocity(), 0.2f)), Time.deltaTime * movementModule.maxTurnRate);
		}
		else
		{
			base.transform.rotation = Quaternion.Lerp(base.transform.rotation, Quaternion.LookRotation(Vector3.Lerp(targetPosition - base.transform.position, movementModule.GetVelocity(), 0.2f)), Time.deltaTime * movementModule.maxTurnRate);
		}
	}

	public virtual void UpdateTarget()
	{
		_ = wanderLocator;
		if (Vector3.Distance(base.transform.position, wanderLocator) < 5f || navigator.GetLastPath() == null || navigator.GetLastPath().vectorPath == null || navigator.GetLastPath().vectorPath.Count <= 1)
		{
			wanderLocator = AI_NodeGraphCreator.GetRandomNode().position;
		}
		canSeeTarget = false;
		canRememberTarget = false;
		if (!targetComponent.HasTarget())
		{
			targetComponent.CheckForTarget(base.transform.position, sight.sightDistance);
			navigator.UpdatePath(base.transform.position, wanderLocator, null);
			seeTargetTime = 0f;
		}
		else
		{
			bool flag = sight.CanSeeTarget(targetComponent.target.targetTransform);
			if (flag)
			{
				canSeeTarget = flag;
				seeTargetTime += tickRate;
			}
			canRememberTarget = canSeeTarget;
			bool flag2 = false;
			if (!canSeeTarget)
			{
				huntState.huntMoveToTarget = false;
				if (sight.CanRemember())
				{
					wanderLocator = targetComponent.target.targetTransform.position;
					canRememberTarget = true;
					flag2 = true;
					if (currentState == huntState)
					{
						targetPosition = moveTarget;
					}
				}
			}
			else
			{
				huntState.huntMoveToTarget = true;
			}
			if (!flag && !canSeeTarget && !canRememberTarget && currentState == patrolState)
			{
				targetComponent.target.Clear();
			}
			else
			{
				target = targetComponent.target.targetTransform;
			}
			if (flag2)
			{
				navigator.UpdatePath(base.transform.position, wanderLocator, null);
			}
		}
		if (navigator.GetLastPath() != null)
		{
			if (sight.CanSeeToPosition(navigator.GetLastPath().vectorPath[1]) || Vector3.Distance(base.transform.position, navigator.GetLastPath().vectorPath[0]) < 2f)
			{
				moveTarget = navigator.GetLastPath().vectorPath[1];
			}
			else
			{
				moveTarget = navigator.GetLastPath().vectorPath[0];
			}
		}
		patrolState.SetHomePosition(moveTarget);
	}

	public void SetNavigationTarget(Vector3 navTarget)
	{
		wanderLocator = navTarget;
		navigator.UpdatePath(base.transform.position, navTarget, null);
		if (sight.CanSeeToPosition(navTarget))
		{
			moveTarget = navTarget;
			patrolState.SetHomePosition(moveTarget);
			targetPosition = navTarget;
		}
		else
		{
			patrolState.SetHomePosition(navigator.GetLastPath().vectorPath[0]);
			moveTarget = navigator.GetLastPath().vectorPath[0];
			targetPosition = navigator.GetLastPath().vectorPath[0];
		}
	}

	private void OnReachPatrolPoint()
	{
		if (navigator.GetLastPath() != null)
		{
			if (navigator.GetLastPath().vectorPath.Count > 1)
			{
				moveTarget = navigator.GetLastPath().vectorPath[1];
			}
			else
			{
				SetNavigationTarget(AI_NodeGraphCreator.GetRandomNode().position);
			}
		}
	}

	private void DebugDraw()
	{
		if (CL_UIManager.debug && CommandConsole.hasCheated)
		{
			for (int i = 0; i < navigator.GetLastPath().vectorPath.Count - 1; i++)
			{
				CL_DebugView.draw.Arrow(navigator.GetLastPath().vectorPath[i], navigator.GetLastPath().vectorPath[i + 1], Color.yellow);
				CL_DebugView.draw.Label2D(navigator.GetLastPath().vectorPath[i], "PH:" + i);
			}
			CL_DebugView.draw.Label2D(base.transform.position, (navigator.GetLastPath() != null) ? "Path: Found" : "Path: Null", Color.white);
			CL_DebugView.draw.Arrow(base.transform.position, moveTarget, Color.red);
			CL_DebugView.draw.Arrow(base.transform.position, targetPosition, Color.white);
			CL_DebugView.draw.Label2D(base.transform.position + Vector3.up * 0.5f, "State: " + currentState.name);
			if (target != null)
			{
				CL_DebugView.draw.Label2D(base.transform.position + Vector3.up, $"Current Target: {target.name} | See: {canSeeTarget} | Remember: {canRememberTarget}");
			}
			CL_DebugView.draw.Cross(wanderLocator, Color.white);
		}
	}

	internal virtual void OnChangeState(string s)
	{
		if (s == "hunt")
		{
			clipHandler.PlaySound("ai:hunt-start");
		}
		else if (s == "wander")
		{
			clipHandler.PlaySound("ai:patrol-start");
			SetNavigationTarget(AI_NodeGraphCreator.GetRandomNode().position);
		}
	}

	private void AttackCheck()
	{
		if (attackStartTime + 10f < Time.time)
		{
			attacking = false;
		}
		if (attacking)
		{
			return;
		}
		attackStartTime = Time.time;
		if (!(targetComponent.target.targetEntity == null))
		{
			attacking = true;
			Debug.Log("Attacking!");
			clipHandler.PlaySound("ai:attack-start");
			if (animator != null)
			{
				animator.SetTrigger("attack");
			}
			if (checkHitAutomatically)
			{
				AttackTarget();
			}
		}
	}

	public void AttackTarget()
	{
		GameEntity targetEntity = targetComponent.target.targetEntity;
		if (Vector3.Distance(base.transform.position, targetComponent.target.targetEntity.transform.position) < attackDistance)
		{
			OnAttackHit(targetEntity);
		}
		else
		{
			clipHandler.PlaySound("ai:attack-miss");
		}
		StartCoroutine(AttackTarget());
		IEnumerator AttackTarget()
		{
			yield return new WaitForSeconds(attackRate);
			attacking = false;
		}
	}

	internal virtual void OnKillPlayer()
	{
	}

	internal virtual void OnAttackHit(GameEntity hitEntity)
	{
		if (hitEntity.Damage(swipeDamage, attackTag) && hitEntity.GetTagger().HasTag("Player"))
		{
			OnKillPlayer();
		}
		clipHandler.PlaySound("ai:attack-hit");
		hitEntity.AddForce(base.transform.forward);
	}
}
