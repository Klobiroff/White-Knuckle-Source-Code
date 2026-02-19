using System;
using UnityEngine;

public class UT_FaceCamera : MonoBehaviour
{
	public float verticalMult = 1f;

	public bool keepConsistentScale;

	public float scaleFactor = 1f;

	public bool consistentScaleOverDistance;

	public AnimationCurve distanceScaleCurve;

	public float maxScaleDistance = 100f;

	private void OnEnable()
	{
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPreRender, new Camera.CameraCallback(OnPreRenderCallback));
	}

	private void OnPreRenderCallback(Camera cam)
	{
		Vector3 position = cam.transform.position;
		Vector3 forward = cam.transform.forward;
		position.y *= verticalMult;
		Vector3 position2 = base.transform.position;
		position2.y *= verticalMult;
		forward.y *= verticalMult;
		base.transform.rotation = Quaternion.LookRotation(position2 - (position + forward * -1f), Vector3.up);
		if (keepConsistentScale)
		{
			float num = Vector3.Distance(base.transform.position, cam.transform.position);
			float num2 = 1f;
			if (consistentScaleOverDistance)
			{
				num2 = distanceScaleCurve.Evaluate(num / maxScaleDistance);
			}
			base.transform.localScale = Vector3.one * num * scaleFactor * num2;
		}
	}

	private void OnDisable()
	{
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(OnPreRenderCallback));
	}
}
