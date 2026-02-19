using System.Collections.Generic;
using Drawing;
using UnityEngine;

public class DEN_SimpleChaseKiller : AIGameEntity
{
	private Queue<Vector3> playerTrackPositions;

	private Vector3 lastPlayerTrackPosition;

	public float speed = 1f;

	private float curSpeed = 1f;

	public float speedIncreaseRate = 0.1f;

	public float trackPositionDistance = 0.5f;

	private Rigidbody rigid;

	public float contactPushForce = 1f;

	private Vector3 contactDir;

	private bool targetVisible;

	public bool ignoreCollisions;

	public override void Start()
	{
		base.Start();
		playerTrackPositions = new Queue<Vector3>();
		curSpeed = speed;
		base.transform.parent = null;
		rigid = GetComponent<Rigidbody>();
		target = ENT_Player.playerObject.transform;
	}

	public override void Update()
	{
		base.Update();
		TrackPlayerPosition();
		Movement();
		contactDir = Vector3.Lerp(contactDir, Vector3.zero, Time.deltaTime * 2f);
		if (ENT_Player.playerObject.IsDead())
		{
			Object.Destroy(base.gameObject);
		}
		else if (CL_UIManager.debug)
		{
			CL_DebugView.draw.Cross(base.transform.position, 0.3f, new Color(1f, 0f, 0f, 0.5f));
			CL_DebugView.draw.Label2D(base.transform.position + Vector3.up, "Using F5 to spy is cringe.", 16f, LabelAlignment.Center);
			CL_DebugView.draw.Label2D(base.transform.position + Vector3.up * 2f, "Mood: Pissed Off.", 14f, LabelAlignment.Center);
			CL_DebugView.draw.Label2D(base.transform.position + Vector3.up * -1f, "Speed: " + curSpeed, 14f, LabelAlignment.Center);
		}
	}

	private void Movement()
	{
		if (playerTrackPositions.Count > 0)
		{
			curSpeed += Time.deltaTime * speedIncreaseRate;
			Vector3 vector = playerTrackPositions.Peek();
			Vector3 normalized = (vector - base.transform.position).normalized;
			float num = Vector3.Distance(target.position, base.transform.position);
			if ((num > 10f && !targetVisible) || ignoreCollisions)
			{
				rigid.isKinematic = true;
				base.transform.position += normalized * Time.deltaTime * curSpeed;
			}
			else
			{
				rigid.isKinematic = false;
				rigid.velocity = normalized * curSpeed + contactDir * contactPushForce;
			}
			if (Vector3.Distance(base.transform.position, vector) < trackPositionDistance)
			{
				playerTrackPositions.Dequeue();
			}
			if (num < 2f)
			{
				ENT_Player.playerObject.Kill(objectType);
			}
		}
	}

	private void TrackPlayerPosition()
	{
		targetVisible = sight.CanSeeTarget(target);
		if (targetVisible)
		{
			playerTrackPositions.Clear();
			playerTrackPositions.Enqueue(target.position);
		}
		if (Vector3.Distance(lastPlayerTrackPosition, ENT_Player.playerObject.transform.position) > trackPositionDistance)
		{
			playerTrackPositions.Enqueue(ENT_Player.playerObject.transform.position);
			lastPlayerTrackPosition = ENT_Player.playerObject.transform.position;
		}
	}

	private void OnCollisionStay(Collision collision)
	{
		contactDir = Vector3.zero;
		ContactPoint[] contacts = collision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			contactDir += contactPoint.normal;
		}
	}
}
