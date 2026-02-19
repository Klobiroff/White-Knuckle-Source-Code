using System;
using UnityEngine;

[Serializable]
public class DenizenMovement_SimpleWalker : DenizenMovementModule
{
	public float moveSpeedMax = 10f;

	public float acceleration = 10f;

	public float turnSpeed = 10f;

	public float jumpForce = 5f;

	public float speedMult = 1f;

	private Rigidbody rigid;

	private Vector3 targetPosition;

	public LayerMask worldMask;

	private bool canMove = true;

	private bool isGrounded;

	private Vector3 groundedNormal;

	private float stuckTime;

	public bool jumpIfStuck = true;

	private Vector3 lastPos;

	private Vector3 smoothedVelocity;

	public bool faceTargetPosition = true;

	public Action _OnJump;

	public Action _OnLand;

	private bool jumping;

	public float groundedCheckDistance = 0.3f;

	public bool preventFalling;

	public override void Initialize(GameEntity gE)
	{
		base.Initialize(gE);
		rigid = gE.GetComponent<Rigidbody>();
		lastPos = gE.transform.position;
	}

	public override void Update()
	{
		base.Update();
		smoothedVelocity = Vector3.Lerp(smoothedVelocity, rigid.velocity, Time.deltaTime * 5f);
		GroundedCheck();
		MoveToTargetPosition();
	}

	public void MoveToTargetPosition()
	{
		Vector3 vector = targetPosition - ent.transform.position;
		Vector3 vector2 = Vector3.ClampMagnitude(vector, moveSpeedMax);
		vector2 = Vector3.ProjectOnPlane(vector2, Vector3.up);
		if (vector2.magnitude < 1f)
		{
			vector2 = vector2.normalized;
		}
		if ((double)rigid.velocity.magnitude > 0.02 && !faceTargetPosition)
		{
			Quaternion b = (isGrounded ? Quaternion.LookRotation(Vector3.ProjectOnPlane(smoothedVelocity, groundedNormal)) : Quaternion.LookRotation(smoothedVelocity));
			ent.transform.rotation = Quaternion.Lerp(ent.transform.rotation, b, Time.deltaTime * 10f);
		}
		else
		{
			Quaternion b2 = Quaternion.LookRotation(Vector3.ProjectOnPlane(vector, groundedNormal));
			ent.transform.rotation = Quaternion.Lerp(ent.transform.rotation, b2, Time.deltaTime * 3f);
		}
		if (preventFalling && !Physics.Raycast(ent.transform.position + vector2.normalized, Vector3.down, out var _, 5f, worldMask))
		{
			vector2 = Vector3.ProjectOnPlane(ent.transform.forward, vector2).normalized;
		}
		if (jumpIfStuck && !preventFalling)
		{
			if (rigid.velocity.magnitude <= 0.01f && Vector3.SqrMagnitude(lastPos - ent.transform.position) / Time.deltaTime < 0.003f && Vector3.SqrMagnitude(Vector3.ProjectOnPlane(ent.transform.position - targetPosition, Vector3.up)) > 2.5f)
			{
				stuckTime += Time.deltaTime;
				if (stuckTime > 0.5f)
				{
					Jump();
					stuckTime = 0f;
				}
			}
			else
			{
				stuckTime = 0f;
			}
			lastPos = ent.transform.position;
		}
		if (canMove && isGrounded)
		{
			Vector3 vector3 = Vector3.ProjectOnPlane(rigid.velocity, Vector3.up);
			if (Vector3.Dot(vector3.normalized, vector2.normalized) < 0f || vector3.magnitude < moveSpeedMax)
			{
				rigid.AddForce(vector2 * Time.deltaTime * acceleration * speedMult, ForceMode.VelocityChange);
			}
		}
	}

	public void GroundedCheck()
	{
		if (Physics.SphereCast(ent.transform.position + Vector3.up * 0.03f, 0.2f, -Vector3.up, out var hitInfo, groundedCheckDistance, worldMask))
		{
			isGrounded = true;
			groundedNormal = hitInfo.normal;
		}
		else
		{
			groundedNormal = Vector3.up;
			isGrounded = false;
		}
		if (CL_UIManager.debug)
		{
			CL_DebugView.draw.Label2D(ent.transform.position, "Grounded:" + isGrounded, Color.red);
			CL_DebugView.draw.WireCapsule(ent.transform.position + Vector3.up * 0.03f, ent.transform.position + -Vector3.up * groundedCheckDistance, 0.2f, new Color(1f, 0f, 0f, 0.6f));
		}
		if (jumping && isGrounded && Vector3.Dot(rigid.velocity, Vector3.up) < 0.02f)
		{
			Land();
		}
	}

	public bool IsCurrentlyGrounded()
	{
		return isGrounded;
	}

	public void SetTargetPosition(Vector3 t)
	{
		targetPosition = t;
	}

	public void SetCanMove(bool b)
	{
		canMove = b;
	}

	public void Jump(float mult = 1f, float leap = 0f)
	{
		Vector3 vector = ent.transform.forward * leap;
		rigid.AddForce(jumpForce * Vector3.up * mult + vector, ForceMode.VelocityChange);
		if (_OnJump != null)
		{
			_OnJump();
		}
		jumping = true;
	}

	public void Land()
	{
		if (jumping)
		{
			jumping = false;
			if (_OnLand != null)
			{
				_OnLand();
			}
		}
	}

	public bool IsWalking()
	{
		return rigid.velocity.magnitude > 0.1f;
	}
}
