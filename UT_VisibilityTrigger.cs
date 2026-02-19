using System.Collections.Generic;
using UnityEngine;

public class UT_VisibilityTrigger : UT_TriggerBase
{
	public float visibilityModifier = 1f;

	private List<GameEntity> visTargets = new List<GameEntity>();

	private void Update()
	{
		foreach (GameEntity visTarget in visTargets)
		{
			visTarget.AdjustFrameVisibilityCoefficient(visibilityModifier);
		}
	}

	internal override void RemoveIndexFromTrigger(int i)
	{
		base.RemoveIndexFromTrigger(i);
		visTargets.RemoveAt(i);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (ObjectTagger.TagCheck(other.gameObject, triggerTags))
		{
			GameEntity component = other.GetComponent<GameEntity>();
			if (component != null)
			{
				triggerObjects.Add(other.gameObject);
				visTargets.Add(component);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (ObjectTagger.TagCheck(other.gameObject, triggerTags))
		{
			GameEntity component = other.GetComponent<GameEntity>();
			if (visTargets.Contains(component))
			{
				RemoveIndexFromTrigger(visTargets.IndexOf(component));
			}
		}
	}
}
