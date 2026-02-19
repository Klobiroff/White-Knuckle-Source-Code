using System;
using UnityEngine;

namespace DarkMachine.AI
{
	[Serializable]
	public class AIC_SimpleCreature_Wander : AIStateComponent
	{
		public float wanderDistance = 5f;

		public float wanderTimeMin = 2f;

		public float wanderTimeMax = 5f;

		public bool stayNearHome;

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
		}

		public override void Execute(AIGameEntity e, string[] args = null)
		{
			base.Execute(e, args);
			if (wanderTime <= 0f)
			{
				Vector3 a = UnityEngine.Random.insideUnitSphere * wanderDistance;
				a = Vector3.Scale(a, new Vector3(1f, wanderHeightMult, 1f));
				if (wanderRaycast && Physics.Raycast(e.transform.position, a.normalized, out var hitInfo, a.magnitude, wanderRaycastMask))
				{
					a = a.normalized * (hitInfo.distance - wanderRaycastOffset);
				}
				e.targetPosition = e.transform.position + a;
				if (stayNearHome)
				{
					Vector3 vector = e.targetPosition - wanderHome;
					if (vector.magnitude > homeDistance)
					{
						vector = Vector3.ClampMagnitude(vector, homeDistance);
						e.targetPosition = wanderHome + vector;
					}
				}
				lookVector = Vector3.Lerp(lookVector, a, 0.5f);
				wanderTime = UnityEngine.Random.Range(wanderTimeMin, wanderTimeMax);
			}
			wanderTime -= Time.deltaTime;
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
