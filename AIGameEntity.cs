using System;
using System.Collections.Generic;
using DarkMachine.AI;
using UnityEngine;

public class AIGameEntity : GameEntity
{
	public interface Grappler
	{
		void ReleaseGrapple();
	}

	public List<AIStateComponent> aiStates = new List<AIStateComponent>();

	public Transform target;

	public AIStateVariable[] stateVariables;

	public AISightComponent sight;

	public UT_AudioClipHandler clipHandler;

	internal AIStateComponent currentState;

	internal Vector3 targetPosition;

	internal Action<string> _OnChangeState;

	public virtual void ChangeState(string state)
	{
		foreach (AIStateComponent aiState in aiStates)
		{
			if (state == aiState.name)
			{
				if (currentState != null)
				{
					currentState.Exit(this);
				}
				currentState = aiState;
				aiState.Enter(this);
				_OnChangeState?.Invoke(state);
				break;
			}
		}
	}
}
