using System;
using UnityEngine;

public class FX_RunningLightFlare : MonoBehaviour
{
	public float onTime = 1f;

	public float offTime = 1f;

	public float changeRate = 3f;

	public float blinkOffset;

	public float randomOffset;

	public float randomBright;

	private float blinkTime;

	private bool blinkState;

	public bool faceCamera = true;

	private SpriteRenderer sprite;

	private Color color;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
		color = sprite.color;
		color.a *= UnityEngine.Random.Range(1f - randomBright, 1f);
	}

	private void OnEnable()
	{
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPreRender, new Camera.CameraCallback(OnPreRenderCallback));
		blinkTime = blinkOffset + UnityEngine.Random.Range(0f, randomOffset);
	}

	private void OnPreRenderCallback(Camera cam)
	{
		if (faceCamera)
		{
			base.transform.rotation = Quaternion.LookRotation(cam.transform.position - base.transform.position);
		}
	}

	private void OnDisable()
	{
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(OnPreRenderCallback));
	}

	private void Update()
	{
		blinkTime -= Time.deltaTime;
		if (blinkTime <= 0f)
		{
			blinkState = !blinkState;
			blinkTime = (blinkState ? onTime : offTime);
		}
		sprite.color = Color.Lerp(sprite.color, blinkState ? color : Color.clear, Time.deltaTime * changeRate);
	}

	public void SetColor(Color c)
	{
		color = c;
	}
}
