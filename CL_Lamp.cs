using System;
using System.Collections.Generic;
using Drawing;
using UnityEngine;

[ExecuteInEditMode]
public class CL_Lamp : MonoBehaviourGizmos
{
	public enum Animations
	{
		None,
		Pulse,
		Flicker,
		Lightning
	}

	public static List<CL_Lamp> effectorLamps;

	public bool lampActive;

	[Range(0f, 240f)]
	public float range = 1f;

	[Range(0f, 10f)]
	public int attentuation = 1;

	[HideInInspector]
	public float curRange = 1f;

	public Color startColor = Color.white;

	[HideInInspector]
	public Color color;

	[Range(0f, 360f)]
	public float angle;

	public float intensity = 1f;

	private float intensityMultiplier = 1f;

	public float bypassLightmap;

	public float emissiveMult = 1f;

	public bool prioritizeOnEnable;

	public Animations anim;

	public float animSpeed = 0.2f;

	public float animAmplitude = 0.2f;

	public float animOffset;

	[Space]
	public float fadeTarget = 1f;

	public float fadeStart = 1f;

	public float fadeSpeed = 2f;

	private float fade = 1f;

	private float flickerTime;

	private Color flickerTarget = Color.black;

	public bool isEffector;

	public float fearMultiplier = 1f;

	public bool fearUsesIntensity = true;

	private void Awake()
	{
		fade = fadeStart;
		intensityMultiplier = 1f;
	}

	private void Update()
	{
		fade = Mathf.Lerp(fade, fadeTarget, Time.deltaTime * fadeSpeed);
	}

	private void OnRenderObject()
	{
		if (!base.gameObject.activeInHierarchy)
		{
			return;
		}
		switch (anim)
		{
		case Animations.Flicker:
			if (flickerTime <= 0f)
			{
				flickerTime = 1f / animSpeed;
				curRange = range;
				flickerTarget = startColor * (1f - UnityEngine.Random.Range(0f, animAmplitude * 0.5f));
			}
			color = Color.Lerp(color, flickerTarget, Time.deltaTime * 2f);
			flickerTime -= Time.deltaTime;
			break;
		case Animations.Pulse:
			color = startColor * Mathf.Max(1f - (Mathf.Sin(Time.realtimeSinceStartup * animSpeed + animOffset) + 1f) * animAmplitude * 0.1f, 0f);
			curRange = range;
			flickerTime -= Time.deltaTime;
			break;
		case Animations.Lightning:
			color = Color.Lerp(color, Color.black, Time.deltaTime * animAmplitude);
			curRange = range;
			intensityMultiplier = Mathf.Lerp(intensityMultiplier, 0f, Time.deltaTime * animAmplitude);
			if (UnityEngine.Random.value < animSpeed * Time.deltaTime / 100f && flickerTime <= 0f)
			{
				color = startColor;
				curRange = range;
				intensityMultiplier = 1f;
				flickerTime = 1f;
			}
			flickerTime -= Time.deltaTime;
			break;
		default:
			if (color != startColor || curRange != range)
			{
				color = startColor;
				curRange = range;
				return;
			}
			break;
		}
		if (FXManager.fxMan != null)
		{
			FXManager.fxMan.UpdateLamp(this);
		}
	}

	private void OnEnable()
	{
		if (effectorLamps == null)
		{
			effectorLamps = new List<CL_Lamp>();
		}
		if (isEffector)
		{
			effectorLamps.Add(this);
		}
		if (!(FXManager.fxMan == null))
		{
			FXManager.fxMan.AddLamp(this);
			SetIntensityMultiplier(1f);
			if (prioritizeOnEnable)
			{
				MoveToFrontOfQueue();
			}
		}
	}

	private void OnDisable()
	{
		if (effectorLamps == null)
		{
			effectorLamps = new List<CL_Lamp>();
		}
		if (isEffector && effectorLamps.Contains(this))
		{
			effectorLamps.Add(this);
		}
		if (!(FXManager.fxMan == null))
		{
			FXManager.fxMan.DeleteLamp(this);
		}
	}

	private void OnDestroy()
	{
		if (!(FXManager.fxMan == null))
		{
			FXManager.fxMan.DeleteLamp(this);
		}
	}

	public override void DrawGizmos()
	{
		Draw.SphereOutline(base.transform.position, 0.2f, Color.yellow);
		if (GizmoContext.InSelection(this))
		{
			Draw.SphereOutline(base.transform.position, range, startColor * new Color(1f, 1f, 1f, 0.1f));
		}
		else
		{
			Draw.SphereOutline(base.transform.position, range, startColor * new Color(1f, 1f, 1f, 0.005f));
		}
		if (angle > 0f)
		{
			float num = Mathf.Cos(angle * 0.00872665f);
			float num2 = Mathf.Sin(angle * 0.00872665f);
			Draw.Line(base.transform.position, base.transform.position + base.transform.forward * range, startColor);
			float num3 = 0.25f;
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + base.transform.up * num2).normalized * range, num3, num3, startColor);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + -base.transform.up * num2).normalized * range, num3, num3, startColor);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + -base.transform.right * num2).normalized * range, num3, num3, startColor);
			Draw.DashedLine(base.transform.position, base.transform.position + (base.transform.forward * num + base.transform.right * num2).normalized * range, num3, num3, startColor);
		}
	}

	public void SetAnimation(string a)
	{
		anim = (Animations)Enum.Parse(typeof(Animations), a);
	}

	public void SetColor(Color c)
	{
		startColor = c;
		color = c;
	}

	public void SetColor(string c)
	{
		Color color = this.color;
		ColorUtility.TryParseHtmlString(c, out color);
		this.color = color;
		startColor = color;
	}

	public void SetRange(float r)
	{
		range = r;
	}

	public void SetAngle(float a)
	{
		angle = a;
	}

	public void FadeOut()
	{
		fadeTarget = 0f;
	}

	public void FadeIn()
	{
		fadeTarget = 1f;
	}

	public void FadeTo(float f)
	{
		fadeTarget = f;
	}

	public float GetFade()
	{
		return fade;
	}

	public static List<CL_Lamp> GetEffectorsOfPosition(Vector3 position)
	{
		List<CL_Lamp> list = new List<CL_Lamp>();
		if (effectorLamps != null && effectorLamps.Count > 0)
		{
			foreach (CL_Lamp effectorLamp in effectorLamps)
			{
				if (effectorLamp == null)
				{
					continue;
				}
				Vector3 vector = position - effectorLamp.transform.position;
				float num = Vector3.SqrMagnitude(vector);
				float num2 = effectorLamp.range * effectorLamp.range;
				if (!(num < num2))
				{
					continue;
				}
				if (effectorLamp.angle > 0f)
				{
					if (Vector3.Angle(effectorLamp.transform.forward, vector) * 2f < effectorLamp.angle)
					{
						list.Add(effectorLamp);
					}
				}
				else
				{
					list.Add(effectorLamp);
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			return list;
		}
		return null;
	}

	public static bool IsLitByEffector(Vector3 position)
	{
		if (GetEffectorsOfPosition(position) != null)
		{
			return true;
		}
		return false;
	}

	public static float GetHighestEffectorFearRating(Vector3 position)
	{
		List<CL_Lamp> effectorsOfPosition = GetEffectorsOfPosition(position);
		if (effectorsOfPosition == null)
		{
			return 0f;
		}
		float num = 0f;
		foreach (CL_Lamp item in effectorsOfPosition)
		{
			if (item.fearMultiplier != 0f && !(item.fearMultiplier < num))
			{
				float num2 = Vector3.Distance(item.transform.position, position) / item.range;
				if (item.angle > 0f)
				{
					float num3 = 1f - Vector3.Angle(item.transform.forward, position - item.transform.position) * 2f / item.angle;
					num2 *= num3;
					float num4 = Mathf.Cos(item.angle * 0.00872665f);
					float num5 = Mathf.Sin(item.angle * 0.00872665f);
					Draw.Line(item.transform.position, item.transform.position + item.transform.forward * item.range, Color.red * item.fearMultiplier);
					Draw.SphereOutline(item.transform.position, 5f, Color.red * item.fearMultiplier);
					Draw.Label2D(item.transform.position, "Fear: " + num2 * item.fearMultiplier + " A: " + num3);
					float num6 = 0.25f;
					Draw.DashedLine(item.transform.position, item.transform.position + (item.transform.forward * num4 + item.transform.up * num5).normalized * item.range, num6, num6, Color.red * item.fearMultiplier);
					Draw.DashedLine(item.transform.position, item.transform.position + (item.transform.forward * num4 + -item.transform.up * num5).normalized * item.range, num6, num6, Color.red * item.fearMultiplier);
					Draw.DashedLine(item.transform.position, item.transform.position + (item.transform.forward * num4 + -item.transform.right * num5).normalized * item.range, num6, num6, Color.red * item.fearMultiplier);
					Draw.DashedLine(item.transform.position, item.transform.position + (item.transform.forward * num4 + item.transform.right * num5).normalized * item.range, num6, num6, Color.red * item.fearMultiplier);
				}
				if (item.fearUsesIntensity)
				{
					num2 *= item.intensity;
				}
				if (num2 > num)
				{
					num = item.fearMultiplier;
				}
			}
		}
		return num;
	}

	public float GetCurrentIntensity()
	{
		return intensity * intensityMultiplier;
	}

	internal void SetIntensityMultiplier(float v)
	{
		intensityMultiplier = v;
	}

	public void MoveToFrontOfQueue()
	{
		FXManager.fxMan.MoveLampToFrontOfQueue(this);
	}
}
