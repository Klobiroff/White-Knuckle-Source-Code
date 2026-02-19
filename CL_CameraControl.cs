using System;
using UnityEngine;

public class CL_CameraControl : MonoBehaviour
{
	private float shakeAmount;

	private Vector3 localRoot;

	private float shakeTime = 0.01f;

	public static Action<float> Shake;

	public static Action<Vector3, float, float> ShakeAtPosition;

	public Camera camera;

	private void Start()
	{
		localRoot = base.transform.localPosition;
	}

	private void OnEnable()
	{
		Shake = (Action<float>)Delegate.Combine(Shake, new Action<float>(ShakeCamera));
		ShakeAtPosition = (Action<Vector3, float, float>)Delegate.Combine(ShakeAtPosition, new Action<Vector3, float, float>(ShakeCamera));
	}

	private void OnDisable()
	{
		Shake = (Action<float>)Delegate.Remove(Shake, new Action<float>(ShakeCamera));
		ShakeAtPosition = (Action<Vector3, float, float>)Delegate.Remove(ShakeAtPosition, new Action<Vector3, float, float>(ShakeCamera));
	}

	private void LateUpdate()
	{
		shakeAmount = Mathf.Lerp(shakeAmount, 0f, Time.unscaledDeltaTime * 6f);
		shakeTime -= Time.unscaledDeltaTime * 0.4f;
		if (shakeTime <= 0f && shakeAmount > 0.001f)
		{
			shakeTime = 0.01f;
			base.transform.GetChild(0).localPosition = Vector3.ClampMagnitude(UnityEngine.Random.insideUnitSphere * shakeAmount, 0.5f);
			base.transform.GetChild(0).localRotation = Quaternion.Euler(Vector3.ClampMagnitude(UnityEngine.Random.insideUnitSphere * shakeAmount * 30f, 20.5f));
		}
	}

	public void UpdateLocalPosition(Vector3 newPos)
	{
		localRoot = newPos;
	}

	public Vector3 GetLocalPosition()
	{
		return localRoot;
	}

	public void ShakeCamera(float amount)
	{
		shakeAmount += amount;
	}

	public void ShakeCamera(Vector3 position, float amount, float distance)
	{
		float num = 1f - Mathf.Clamp01(Vector3.Distance(position, base.transform.position) / distance);
		ShakeCamera(amount * num);
	}

	public static void CalculateShake(Vector3 position, float amount, float distance)
	{
		if (ShakeAtPosition != null)
		{
			ShakeAtPosition(position, amount, distance);
		}
	}

	public bool CanSeeTarget(Transform target, float maxAngle = 90f)
	{
		float num = ((!(camera != null)) ? Vector3.Angle(base.transform.forward, (target.position - base.transform.position).normalized) : Vector3.Angle(camera.transform.forward, (target.position - camera.transform.position).normalized));
		if (num < maxAngle)
		{
			return true;
		}
		return false;
	}
}
