using UnityEngine;

[DefaultExecutionOrder(5)]
public class UT_FollowPlayer : MonoBehaviour
{
	public UT_FollowBase follow;

	public bool OnLateUpdate;

	private void Update()
	{
		if (!OnLateUpdate)
		{
			follow.MoveToTarget(base.transform, ENT_Player.playerObject.transform);
		}
	}

	private void LateUpdate()
	{
		if (OnLateUpdate)
		{
			follow.MoveToTarget(base.transform, ENT_Player.playerObject.transform);
		}
	}
}
