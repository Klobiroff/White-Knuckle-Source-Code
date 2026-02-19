using System;
using UnityEngine;

namespace DarkMachine.AI
{
	[Serializable]
	public class AIC_SimpleCreature_Hunt : AIStateComponent
	{
		public bool checkForTarget;

		public string stateOnLoseTarget = "wander";

		public bool canAttackTarget = true;

		public float attackDistance = 10f;

		public float attackRate = 0.5f;

		private float attackTime;

		public bool fear;

		public float fearDistance = 5f;

		public Vector3 huntOffset;

		public bool huntMoveToTarget = true;

		public float huntHoldDistance = 1f;

		public Vector3 huntPositionScale = Vector3.one;

		public Action _OnAttackCheck;

		internal bool canSeeTarget;

		public override string name => "hunt";

		public override void Initialize(AIGameEntity e, AIStateVariable[] variables, string[] args = null)
		{
			base.Initialize(e, variables, args);
		}

		public override void Enter(AIGameEntity e, string[] args)
		{
			base.Enter(e, args);
			attackTime = attackRate;
		}

		public override void Execute(AIGameEntity e, string[] args = null)
		{
			base.Execute(e, args);
			canSeeTarget = false;
			if (checkForTarget)
			{
				if (e.target != null)
				{
					canSeeTarget = e.sight.CanSeeTarget(e.target);
					if (!canSeeTarget && !e.sight.CanRemember())
					{
						e.ChangeState(stateOnLoseTarget);
						return;
					}
				}
				else
				{
					e.ChangeState(stateOnLoseTarget);
				}
				if (canAttackTarget && canSeeTarget)
				{
					attackTime -= Time.deltaTime;
					if (attackTime <= 0f)
					{
						if (Vector3.Distance(e.transform.position, e.target.position) < attackDistance)
						{
							AttackCheck();
						}
						attackTime = attackRate;
					}
				}
			}
			if (fear)
			{
				if (Vector3.Distance(e.target.position, e.transform.position) < fearDistance)
				{
					e.targetPosition = e.transform.position + Vector3.ProjectOnPlane(e.transform.position - e.target.position, Vector3.up).normalized * 2f;
				}
				else
				{
					e.ChangeState(stateOnLoseTarget);
				}
			}
			else if (huntMoveToTarget)
			{
				Vector3 a = e.target.position - e.transform.position;
				a = Vector3.Scale(a, huntPositionScale);
				e.targetPosition = e.sight.GetLastSeenPosition() + huntOffset + huntHoldDistance * -a.normalized;
			}
		}

		public void AttackCheck()
		{
			if (_OnAttackCheck != null)
			{
				_OnAttackCheck();
			}
		}
	}
}
