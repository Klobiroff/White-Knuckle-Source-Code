using Drawing;
using UnityEngine;
using UnityEngine.Events;

public class UT_LookTrigger : MonoBehaviour
{
	public float maxAngle = 90f;

	public float maxDistance = 10f;

	public bool checkOnUpdate = true;

	public bool runOnce;

	public UnityEvent onLookAt;

	public UnityEvent onLookAway;

	[Header("Facing Angle")]
	public bool useFacingAngle;

	public float facingAngle = 180f;

	[Header("Raycast")]
	public bool useRaycast;

	public LayerMask raycastMask;

	private bool isLooking;

	private bool hasLooked;

	private float checkTime;

	[Header("Debug")]
	public bool showDebug;

	private void Update()
	{
		if (checkOnUpdate)
		{
			if (checkTime <= 0f)
			{
				checkTime = 0.05f;
				LookCheck();
			}
			checkTime -= Time.deltaTime;
		}
		if (showDebug && CL_UIManager.debug)
		{
			CL_DebugView.draw.Label2D(base.transform.position, (isLooking ? "Can See" : "Cannot See") + " :: " + base.name, 14f, LabelAlignment.Center, isLooking ? Color.green : Color.red);
		}
	}

	public void LookCheck()
	{
		if (runOnce && hasLooked)
		{
			return;
		}
		CL_CameraControl camRoot = ENT_Player.playerObject.camRoot;
		float num = Vector3.Distance(base.transform.position, ENT_Player.playerObject.camRoot.transform.position);
		if (useFacingAngle)
		{
			Vector3 normalized = (camRoot.transform.position - base.transform.position).normalized;
			if (Vector3.Angle(base.transform.forward, normalized) > facingAngle)
			{
				if (isLooking)
				{
					isLooking = false;
					onLookAway.Invoke();
				}
				return;
			}
		}
		if (num > maxDistance)
		{
			if (isLooking)
			{
				isLooking = false;
				onLookAway.Invoke();
			}
		}
		else if (ENT_Player.playerObject.camRoot.CanSeeTarget(base.transform, maxAngle))
		{
			if (useRaycast && Physics.Linecast(camRoot.transform.position, base.transform.position, out var hitInfo, raycastMask) && hitInfo.collider.transform != base.transform)
			{
				if (isLooking)
				{
					isLooking = false;
					onLookAway.Invoke();
				}
			}
			else if (!isLooking)
			{
				isLooking = true;
				onLookAt.Invoke();
				hasLooked = true;
			}
		}
		else if (isLooking)
		{
			isLooking = false;
			onLookAway.Invoke();
		}
	}

	public void ResetState()
	{
		hasLooked = false;
		isLooking = false;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
		Gizmos.DrawIcon(base.transform.position, "gizmo-eye");
		Gizmos.DrawWireSphere(base.transform.position, maxDistance);
		if (useFacingAngle)
		{
			float num = Mathf.Cos(facingAngle * 0.00872665f);
			float num2 = Mathf.Sin(facingAngle * 0.00872665f);
			Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
			Gizmos.DrawRay(base.transform.position, base.transform.forward * maxDistance);
			Gizmos.DrawRay(base.transform.position, (base.transform.right * num2 + base.transform.forward * num) * maxDistance);
			Gizmos.DrawRay(base.transform.position, (base.transform.right * (0f - num2) + base.transform.forward * num) * maxDistance);
			Gizmos.DrawRay(base.transform.position, (base.transform.up * (0f - num2) + base.transform.forward * num) * maxDistance);
			Gizmos.DrawRay(base.transform.position, (base.transform.up * num2 + base.transform.forward * num) * maxDistance);
		}
	}
}
