using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class CL_HoldButton : MonoBehaviour, Clickable, ValueControl
{
	public bool active = true;

	public bool canUse = true;

	public UnityEvent activeEvent;

	public UnityEvent stopEvent;

	public UnityEvent finishEvent;

	public UnityEvent failEvent;

	public UnityEvent<float> progressEvent;

	[HideInInspector]
	public bool hasBeenPressed;

	public int maxPresses;

	private int presses;

	public bool projectilesCanPress = true;

	internal bool cooldown;

	[Header("Audio")]
	public AudioClip pressSound;

	public AudioClip letgoSound;

	[Header("Materials")]
	public int materialIndex;

	public Material unpressedMaterial;

	public Material pressedMaterial;

	public Material inactiveMaterial;

	private MeshRenderer rendererComponent;

	public bool holdUntil;

	public float curValue;

	public float minValue;

	public float maxValue = 1f;

	public float useSpeed = 1f;

	private bool holding;

	private float direction = 1f;

	private ENT_Player player;

	public bool resetOnStop;

	public bool flipFlop;

	public bool disableOnFinish;

	[HideInInspector]
	public bool hasFinished;

	private void Start()
	{
		rendererComponent = GetComponent<MeshRenderer>();
		ChooseMaterial();
	}

	public void Update()
	{
		if (!holding || !holdUntil)
		{
			return;
		}
		if (curValue > maxValue)
		{
			if (disableOnFinish)
			{
				canUse = false;
			}
			finishEvent.Invoke();
			stopEvent.Invoke();
			hasFinished = true;
			Stop();
			curValue = maxValue;
		}
		if (curValue < minValue)
		{
			if (disableOnFinish)
			{
				canUse = false;
			}
			finishEvent.Invoke();
			stopEvent.Invoke();
			hasFinished = true;
			Stop();
			curValue = minValue;
		}
		progressEvent.Invoke(curValue);
		curValue += Time.deltaTime * direction * useSpeed;
	}

	public virtual void Interact()
	{
		if ((maxPresses <= 0 || presses < maxPresses) && active)
		{
			if (flipFlop)
			{
				direction *= -1f;
			}
			presses++;
			hasBeenPressed = true;
			holding = true;
			AudioManager.PlaySound(pressSound, base.transform.position);
			ChooseMaterial();
			activeEvent.Invoke();
		}
	}

	public void Interact(ENT_Player p, ENT_Player.Hand hand)
	{
		Interact();
		player = p;
	}

	public void StopInteract(ENT_Player p, string s = "")
	{
		Stop();
		player = null;
		if (curValue <= maxValue)
		{
			failEvent.Invoke();
		}
		if (resetOnStop)
		{
			curValue = 0f;
		}
	}

	private void Stop()
	{
		presses++;
		AudioManager.PlaySound(letgoSound, base.transform.position);
		holding = false;
		ChooseMaterial();
		stopEvent.Invoke();
	}

	public void SetValue(float v)
	{
		curValue = v;
	}

	public void SetInteractable(bool b)
	{
		active = b;
		ChooseMaterial();
	}

	public ObjectTagger GetTagger()
	{
		return base.gameObject.GetComponent<ObjectTagger>();
	}

	public bool CanInteract(ENT_Player p, ENT_Player.Hand curHand)
	{
		if (!canUse || holding)
		{
			return false;
		}
		if (presses >= maxPresses && maxPresses > 0)
		{
			return false;
		}
		return active;
	}

	public GameObject GetGameObject()
	{
		return base.gameObject;
	}

	internal virtual void ChooseMaterial()
	{
		if (active && (maxPresses <= 0 || presses < maxPresses))
		{
			if (holding)
			{
				SetMaterial(pressedMaterial);
			}
			else
			{
				SetMaterial(unpressedMaterial);
			}
		}
		else
		{
			SetMaterial(inactiveMaterial);
		}
	}

	public void SetMaterial(Material mat)
	{
		if (rendererComponent != null && mat != null)
		{
			Material[] materials = rendererComponent.materials;
			materials[materialIndex] = mat;
			rendererComponent.SetMaterials(materials.ToList());
		}
	}
}
