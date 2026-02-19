using System;
using UnityEngine;

[Serializable]
public class DenizenMovement_BasicFlier : DenizenMovementModule
{
	public float flySpeed = 1f;

	public float flySpeedClamp = 1f;

	public float crawlSpeed = 1f;

	public float hoverDistance = 1f;

	public float rotationSpeed = 2f;

	public float maxBankAngle = 45f;

	[Header("Physics")]
	public float pGain = 1f;

	public float iGain = 0.1f;

	public float dGain = 0.5f;

	private Rigidbody rigid;

	private Vector3 positionErrorSum = Vector3.zero;

	private Vector3 lastPositionError = Vector3.zero;

	public float noiseIntensity = 0.5f;

	public float noiseFrequency = 1f;

	private float noiseOffsetX;

	private float noiseOffsetY;

	private float noiseOffsetZ;

	private Vector3 landDir;

	private Vector3 targetPosition;

	private Vector3 lookVector;

	private Vector3 targetMoveVector;

	private float noiseOffsetRand;

	public override void Initialize(GameEntity gE)
	{
		rigid = gE.GetComponent<Rigidbody>();
		base.Initialize(gE);
		noiseOffsetRand = UnityEngine.Random.value * 1000f;
	}

	public override void Update()
	{
		base.Update();
		Movement();
	}

	private void Movement()
	{
		ApplyBankingRotation();
		Fly();
		rigid.AddForce(targetMoveVector);
	}

	private void Fly()
	{
		rigid.useGravity = true;
		rigid.isKinematic = false;
		Vector3 vector = new Vector3(Mathf.PerlinNoise(Time.time * noiseFrequency + noiseOffsetX + noiseOffsetRand, 0f) - 0.5f, Mathf.PerlinNoise(Time.time * noiseFrequency + noiseOffsetY + 600f + noiseOffsetRand, 0f) - 0.5f, Mathf.PerlinNoise(Time.time * noiseFrequency + noiseOffsetZ + 1500f + noiseOffsetRand, 0f) - 0.5f);
		vector *= noiseIntensity;
		Vector3 vector2 = targetPosition - ent.transform.position;
		Vector3 vector3 = vector2;
		positionErrorSum = Vector3.ClampMagnitude(positionErrorSum, 1f);
		positionErrorSum += vector2 * Time.fixedDeltaTime;
		if (CL_UIManager.debug)
		{
			CL_DebugView.draw.Arrow(ent.transform.position, ent.transform.position + positionErrorSum, Color.green);
			CL_DebugView.draw.Arrow(ent.transform.position, ent.transform.position + rigid.velocity, Color.blue);
			CL_DebugView.draw.Arrow(ent.transform.position, ent.transform.position + vector2, Color.red);
		}
		Vector3 vector4 = positionErrorSum;
		Vector3 vector5 = (vector2 - lastPositionError) / Time.fixedDeltaTime;
		Vector3 vector6 = pGain * vector3 + iGain * vector4 + dGain * vector5;
		vector6 = Vector3.ClampMagnitude(vector6 * flySpeed, flySpeedClamp);
		rigid.AddForce((vector6 + vector) * Time.deltaTime * 100f);
		lookVector = Vector3.Scale((rigid.velocity.normalized + vector2.normalized).normalized, new Vector3(1f, 0.2f, 1f));
		lastPositionError = vector2;
	}

	private void ApplyBankingRotation()
	{
		if (lookVector.magnitude < 0.01f)
		{
			lookVector = targetPosition - ent.transform.position;
		}
		Vector3 normalized = lookVector.normalized;
		normalized.y *= 0.3f;
		float num = Mathf.Clamp(Vector3.SignedAngle(ent.transform.forward, normalized, Vector3.up), 0f - maxBankAngle, maxBankAngle);
		Quaternion quaternion = Quaternion.Euler(0f, 0f, 0f - num);
		Quaternion b = Quaternion.LookRotation(normalized, Vector3.up) * quaternion;
		ent.transform.rotation = Quaternion.Slerp(ent.transform.rotation, b, Time.deltaTime * rotationSpeed);
	}

	public void SetLookVector(Vector3 v)
	{
		lookVector = v;
	}

	public void SetTargetPosition(Vector3 t)
	{
		targetPosition = t;
	}
}
