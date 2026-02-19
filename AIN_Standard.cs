using System;
using DarkMachine.AI;
using Pathfinding;
using UnityEngine;

[Serializable]
public class AIN_Standard
{
	public Seeker seeker;

	private GameEntity gameEntity;

	private Path path;

	public void Initialize(GameEntity gE)
	{
		gameEntity = gE;
		seeker = gameEntity.gameObject.AddComponent<Seeker>();
	}

	public void UpdatePath(Vector3 startPos, Vector3 targetPos, OnPathDelegate OnPathComplete)
	{
		OnPathComplete = (OnPathDelegate)Delegate.Combine(OnPathComplete, new OnPathDelegate(OnTargetPathComplete));
		seeker.StartPath(startPos, targetPos, OnPathComplete);
	}

	public Path GetLastPath()
	{
		return path;
	}

	public void OnTargetPathComplete(Path p)
	{
		if (!p.error)
		{
			path = p;
		}
	}

	public Vector3 GetMovementTarget(AISightComponent sight, Vector3 targetPosition)
	{
		if (path == null)
		{
			UpdatePath(gameEntity.transform.position, targetPosition, null);
		}
		Vector3 result = gameEntity.transform.position;
		if (GetLastPath() != null)
		{
			result = ((!sight.CanSeeToPosition(GetLastPath().vectorPath[1])) ? GetLastPath().vectorPath[0] : GetLastPath().vectorPath[1]);
		}
		return result;
	}
}
