using UnityEngine;
using UnityEngine.Events;

public class UT_InsertableItem : MonoBehaviour, Clickable
{
	public bool active = true;

	public UnityEvent activeEvent;

	[HideInInspector]
	public bool hasBeenPressed;

	public void Interact()
	{
		activeEvent.Invoke();
		hasBeenPressed = true;
	}

	public void Interact(ENT_Player p, string s = "")
	{
		activeEvent.Invoke();
		hasBeenPressed = true;
	}

	public void Reset()
	{
		hasBeenPressed = false;
	}

	public bool CanInteract(ENT_Player p, ENT_Player.Hand hand)
	{
		if (!active)
		{
			return false;
		}
		if (hand.interactState == ENT_Player.InteractType.item && hand.inventoryHand.currentItem.interactType == Item.InteractType.usable)
		{
			return true;
		}
		return false;
	}

	public GameObject GetGameObject()
	{
		return base.gameObject;
	}

	public ObjectTagger GetTagger()
	{
		return base.gameObject.GetComponent<ObjectTagger>();
	}

	public void SetInteractable(bool b)
	{
		active = b;
	}
}
