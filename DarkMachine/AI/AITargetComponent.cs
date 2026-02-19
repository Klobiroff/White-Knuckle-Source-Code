using System;
using UnityEngine;

namespace DarkMachine.AI
{
	[Serializable]
	public class AITargetComponent
	{
		public class AITarget
		{
			public Transform targetTransform;

			public ObjectTagger targetTagger;

			public GameEntity targetEntity;

			public Vector3 lastSighted;

			public bool isVisible;

			public float lastSightedTimer;

			public void Clear()
			{
				targetTransform = null;
				targetTagger = null;
				targetEntity = null;
				isVisible = false;
			}
		}

		public AITarget target = new AITarget();

		public LayerMask targetScanMask;

		public string[] targetScanTags;

		public Action _OnTargetFound;

		public bool HasTarget()
		{
			return target.targetTransform != null;
		}

		public void CheckForTarget(Vector3 pos, float scanRadius)
		{
			Collider[] array = Physics.OverlapSphere(pos, scanRadius, targetScanMask);
			foreach (Collider collider in array)
			{
				if (ObjectTagger.TagCheck(collider.gameObject, targetScanTags, out var tagger))
				{
					if (!HasTarget())
					{
						_OnTargetFound?.Invoke();
					}
					target.targetTagger = tagger;
					target.targetTransform = collider.transform;
					target.targetEntity = collider.GetComponent<GameEntity>();
					break;
				}
			}
		}
	}
}
