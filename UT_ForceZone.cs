using System.Collections.Generic;
using Drawing;
using UnityEngine;

public class UT_ForceZone : UT_TriggerBase
{
	public Vector3 force;

	private Vector3 curForce;

	public bool active = true;

	public bool radialForce;

	public List<GameEntity> gameEntities = new List<GameEntity>();

	public string forceType = "";

	public bool fadeByDistance;

	public float distanceFadeAmount;

	public AnimationCurve fadeCurve;

	private float forceMult = 1f;

	public float forceLerpAcceleration = 1f;

	public bool preventPlayerGrab;

	public float preventPlayerGrabCooldown;

	public bool useAudio;

	public AudioSource audioSource;

	public float audioVolume;

	internal override void Start()
	{
		curForce = force;
		base.Start();
	}

	internal override void FixedUpdate()
	{
		if (CL_GameManager.gMan.isPaused || !active)
		{
			return;
		}
		bool flag = false;
		curForce = Vector3.Lerp(curForce, force * forceMult, forceLerpAcceleration * Time.fixedDeltaTime);
		foreach (GameEntity gameEntity in gameEntities)
		{
			if (gameEntity == null)
			{
				gameEntities.Remove(gameEntity);
				return;
			}
			ObjectTagger tagger = gameEntity.GetTagger();
			if (tagger.HasTag("IgnoreForce") || !tagger.HasTagInList(triggerTags))
			{
				continue;
			}
			float num = Vector3.Distance(gameEntity.transform.position, base.transform.position);
			float num2 = 1f;
			if (fadeByDistance)
			{
				num2 = 1f - num / distanceFadeAmount;
				num2 = fadeCurve.Evaluate(num2);
			}
			Vector3 vector = base.transform.TransformVector(curForce) * Time.fixedDeltaTime * num2;
			if (radialForce)
			{
				vector = (base.transform.position - gameEntity.transform.position) * curForce.y * Time.fixedDeltaTime * num2;
			}
			if (tagger.HasTag("Player"))
			{
				gameEntity.AddForce(vector, forceType);
				if (preventPlayerGrab)
				{
					gameEntity.GetComponent<ENT_Player>().DropHang(preventPlayerGrabCooldown, 0f);
				}
				flag = true;
			}
			else if (tagger.HasTag("Entity") || tagger.HasTag("Prop"))
			{
				gameEntity.AddForce(vector * 30f, forceType);
			}
		}
		if (flag && (bool)audioSource)
		{
			audioSource.volume = Mathf.Lerp(audioSource.volume, audioVolume * forceMult, Time.deltaTime);
			if (!audioSource.isPlaying)
			{
				audioSource.Play();
			}
		}
		else if ((bool)audioSource)
		{
			audioSource.volume = Mathf.Lerp(audioSource.volume, 0f, Time.deltaTime);
			if (audioSource.volume == 0f && audioSource.isPlaying)
			{
				audioSource.Pause();
			}
		}
		base.FixedUpdate();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (ObjectTagger.TagCheck(other.gameObject, triggerTags, out var _))
		{
			GameEntity component = other.GetComponent<GameEntity>();
			if (component != null && !gameEntities.Contains(component))
			{
				gameEntities.Add(component);
				Debug.Log("Added entity: " + component.name);
				triggerObjects.Add(other.gameObject);
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		GameEntity component = other.GetComponent<GameEntity>();
		if (gameEntities.Contains(component))
		{
			RemoveIndexFromTrigger(gameEntities.IndexOf(component));
		}
	}

	public override void DrawGizmos()
	{
		if (GizmoContext.InSelection(this))
		{
			Draw.Arrow(base.transform.position, base.transform.position + base.transform.TransformDirection(force), Vector3.up, 0.1f, new Color(1f, 0.92f, 0.016f, 1f));
			if (fadeByDistance)
			{
				Draw.Cross(base.transform.position - base.transform.TransformDirection(force.normalized) * distanceFadeAmount, Color.yellow);
				Draw.Cross(base.transform.position + base.transform.TransformDirection(force.normalized) * distanceFadeAmount, Color.yellow);
			}
		}
		else
		{
			Draw.Arrow(base.transform.position, base.transform.position + base.transform.TransformDirection(force), Vector3.up, 0.1f, new Color(1f, 0.92f, 0.016f, 0.1f));
		}
	}

	public void SetForce(Vector3 f)
	{
		force = f;
	}

	public void MultForce(float m)
	{
		forceMult = m;
	}

	internal override void RemoveIndexFromTrigger(int i)
	{
		Debug.Log("Removed entity: " + gameEntities[i].name);
		base.RemoveIndexFromTrigger(i);
		gameEntities.RemoveAt(i);
	}
}
