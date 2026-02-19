using Drawing;
using UnityEngine;
using UnityEngine.Events;

public class UT_Door : MonoBehaviourGizmos
{
	public enum UseSpace
	{
		Local,
		LocalRelativeToSelf,
		World
	}

	public bool startOpen = true;

	public float startOpenDelay;

	private bool open;

	private bool active;

	private bool canMove = true;

	public UseSpace space;

	public Vector3 move = Vector3.zero;

	public Vector3 rotate = Vector3.zero;

	public float moveSpeed = 1f;

	private Vector3 startPos;

	private Vector3 endPos;

	private Quaternion startRot;

	private Quaternion endRot;

	public bool useCurve;

	public AnimationCurve animationCurve;

	public AnimationCurve rotateAnimationCurve;

	public UnityEvent openEvent;

	public UnityEvent closeEvent;

	public UnityEvent finishEvent;

	public AudioClip openClip;

	public AudioClip closeClip;

	private AudioSource aud;

	private bool latched = true;

	private float lerpAmount;

	private float delayTimer;

	private void Start()
	{
		aud = GetComponent<AudioSource>();
		CalculateMovement();
		delayTimer = startOpenDelay;
		if (startOpen)
		{
			if (startOpenDelay > 0f)
			{
				canMove = false;
			}
			else
			{
				Open();
			}
			Open();
		}
		else
		{
			Close();
		}
	}

	private void FixedUpdate()
	{
		if (startOpenDelay > 0f && delayTimer > 0f)
		{
			delayTimer -= Time.fixedDeltaTime;
			if (delayTimer <= 0f)
			{
				canMove = true;
				Open();
			}
		}
		if (CL_GameManager.gMan.isPaused || !canMove)
		{
			return;
		}
		if (open)
		{
			lerpAmount = Mathf.Clamp01(lerpAmount + Time.fixedDeltaTime * moveSpeed);
			if (lerpAmount >= 1f && !latched)
			{
				latched = true;
				finishEvent.Invoke();
			}
		}
		else
		{
			lerpAmount = Mathf.Clamp01(lerpAmount - Time.fixedDeltaTime * moveSpeed);
			if (lerpAmount <= 0f && !latched)
			{
				latched = true;
				finishEvent.Invoke();
			}
		}
		float t = (useCurve ? animationCurve.Evaluate(lerpAmount) : lerpAmount);
		float t2 = (useCurve ? rotateAnimationCurve.Evaluate(lerpAmount) : lerpAmount);
		if (space == UseSpace.World)
		{
			base.transform.position = Vector3.LerpUnclamped(startPos, endPos, t);
		}
		else
		{
			base.transform.localPosition = Vector3.LerpUnclamped(startPos, endPos, t);
		}
		if (rotate.magnitude > 0f)
		{
			base.transform.localRotation = Quaternion.LerpUnclamped(startRot, endRot, t2);
		}
	}

	public void Open()
	{
		if (open)
		{
			return;
		}
		open = true;
		active = true;
		openEvent.Invoke();
		latched = false;
		if (openClip != null)
		{
			if (aud != null)
			{
				aud.clip = openClip;
				aud.Play();
			}
			else
			{
				AudioManager.PlaySound(openClip, base.transform.position);
			}
		}
	}

	public void Close()
	{
		if (!open)
		{
			return;
		}
		open = false;
		active = true;
		closeEvent.Invoke();
		latched = false;
		if (openClip != null)
		{
			if (aud != null)
			{
				aud.clip = closeClip;
				aud.Play();
			}
			else
			{
				AudioManager.PlaySound(closeClip, base.transform.position);
			}
		}
	}

	public void Toggle()
	{
		if (open)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	public void SetNewOpen(Vector3 newMove)
	{
		endPos = startPos + newMove;
	}

	public void CalculateMovement()
	{
		if (space == UseSpace.Local)
		{
			startPos = base.transform.localPosition;
			endPos = startPos + move;
			startRot = base.transform.localRotation;
			endRot = startRot * Quaternion.Euler(rotate);
		}
		else if (space == UseSpace.LocalRelativeToSelf)
		{
			startPos = base.transform.localPosition;
			Vector3 vector = base.transform.forward * move.y + base.transform.right * move.x + base.transform.up * move.z;
			if (base.transform.parent != null)
			{
				endPos = base.transform.parent.InverseTransformPoint(base.transform.position + vector);
			}
			else
			{
				endPos = startPos + base.transform.InverseTransformPoint(vector);
			}
			startRot = base.transform.localRotation;
			endRot = startRot * Quaternion.Euler(rotate);
		}
		else
		{
			startPos = base.transform.position;
			endPos = startPos + move;
			startRot = base.transform.rotation;
			endRot = startRot * Quaternion.Euler(rotate);
		}
	}

	private void OnInspectorUpdate()
	{
		if (!Application.isPlaying)
		{
			CalculateMovement();
		}
	}

	public override void DrawGizmos()
	{
		if (!Application.isPlaying)
		{
			CalculateMovement();
		}
		if (space == UseSpace.World || base.transform.parent == null)
		{
			Draw.Arrow(startPos, endPos, base.transform.up, 0.5f, Color.green);
		}
		else
		{
			Draw.Arrow(base.transform.parent.TransformPoint(startPos), base.transform.parent.TransformPoint(endPos), base.transform.up, 0.5f, Color.green);
		}
	}
}
