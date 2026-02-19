using System.Collections.Generic;
using Drawing;
using UnityEngine;

public class UT_TriggerBase : MonoBehaviourGizmos
{
	public string[] triggerTags = new string[1] { "Player" };

	internal List<GameObject> triggerObjects = new List<GameObject>();

	private int stillInsideCheckCounter;

	private int tickFrame = 5;

	private Collider triggerCollider;

	internal virtual void Start()
	{
		tickFrame = Random.Range(0, 10);
		triggerCollider = GetComponent<Collider>();
	}

	internal virtual void TriggerTick()
	{
		tickFrame--;
		if (tickFrame <= 0)
		{
			tickFrame = 5;
			TickBoundsCheck();
		}
	}

	internal virtual void TickBoundsCheck()
	{
		if (!(triggerCollider == null) && triggerObjects.Count > 0)
		{
			if (stillInsideCheckCounter >= triggerObjects.Count)
			{
				stillInsideCheckCounter = 0;
			}
			Bounds bounds = triggerCollider.bounds;
			bounds.Expand(2f);
			if (!bounds.Contains(triggerObjects[stillInsideCheckCounter].transform.position))
			{
				RemoveIndexFromTrigger(stillInsideCheckCounter);
			}
		}
	}

	internal virtual void RemoveIndexFromTrigger(int i)
	{
		triggerObjects.RemoveAt(i);
	}

	internal virtual void FixedUpdate()
	{
		TickBoundsCheck();
	}
}
