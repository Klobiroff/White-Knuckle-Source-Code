using System;
using UnityEngine;

namespace DarkMachine.AI
{
	[Serializable]
	public class AIC_SimpleCreature_Wander_Patrol : AIStateComponent
	{
		public float wanderDistance = 1f;

		public float wanderTimeMin = 2f;

		public float wanderTimeMax = 5f;

		public float homeDistance = 10f;

		public bool checkForTarget;

		public string stateOnSeeTarget = "hunt";

		public float targetHuntDistanceMod = 1f;

		private float wanderTime;

		public bool wanderRaycast;

		public LayerMask wanderRaycastMask;

		public float wanderRaycastOffset = 2f;

		public float wanderHeightMult = 1f;

		private Vector3 lookVector;

		private Vector3 wanderHome;

		public Action _OnReachWaypoint;

		private Vector3 patrolPosition;

		private float patrolCheckTime;

		public override string name => "wander";

		public override void Initialize(AIGameEntity e, AIStateVariable[] variables, string[] args = null)
		{
			base.Initialize(e, variables, args);
			wanderHome = e.transform.position;
		}

		public override void Enter(AIGameEntity e, string[] args)
		{
			wanderTime = 0f;
			base.Enter(e, args);
			patrolPosition = e.transform.position;
		}

		public override void Execute(AIGameEntity e, string[] args = null)
		{
			base.Execute(e, args);
			float num = Vector3.Distance(e.transform.position, patrolPosition);
			patrolCheckTime += Time.deltaTime;
			if (num <= 1.5f || patrolCheckTime > 3f)
			{
				patrolCheckTime = 0f;
				Vector3 a = UnityEngine.Random.insideUnitSphere * wanderDistance;
				a = Vector3.Scale(a, new Vector3(1f, wanderHeightMult, 1f));
				if (wanderRaycast && Physics.Raycast(e.transform.position, a.normalized, out var hitInfo, a.magnitude, wanderRaycastMask))
				{
					a = a.normalized * (hitInfo.distance - wanderRaycastOffset);
				}
				patrolPosition = wanderHome + a;
				e.targetPosition = patrolPosition;
				Vector3 vector = e.targetPosition - wanderHome;
				if (vector.magnitude > homeDistance)
				{
					vector = Vector3.ClampMagnitude(vector, homeDistance);
					e.targetPosition = wanderHome + vector;
				}
				lookVector = Vector3.Lerp(lookVector, a, 0.5f);
				_OnReachWaypoint?.Invoke();
			}
			if (checkForTarget && e.target != null && e.sight.CanSeeTarget(e.transform.position, e.target, e.sight.sightDistance * targetHuntDistanceMod))
			{
				e.ChangeState(stateOnSeeTarget);
			}
		}

		public Vector3 GetLookVector()
		{
			return lookVector;
		}

		public void SetHomePosition(Vector3 h)
		{
			wanderHome = h;
		}
	}
}
