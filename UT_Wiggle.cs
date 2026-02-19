using UnityEngine;

public class UT_Wiggle : MonoBehaviour
{
	public float wiggleAmplitude = 1f;

	public float wiggleSpeed = 1f;

	public float wiggleOffset = 1f;

	public float wiggleRot;

	public float randomOffset;

	public float randomSpeed;

	private Vector3 startPos;

	private void Start()
	{
		startPos = base.transform.localPosition;
		randomOffset = Random.value * randomOffset;
		wiggleSpeed += Random.value * randomSpeed;
	}

	private void FixedUpdate()
	{
		base.transform.localPosition = startPos + base.transform.right * Mathf.Sin(Time.time * wiggleSpeed + randomOffset) * wiggleAmplitude + base.transform.up * Mathf.Cos(Time.time * wiggleSpeed + wiggleOffset) * wiggleAmplitude;
		base.transform.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * wiggleSpeed + randomOffset) * wiggleRot * 0.01f);
	}
}
