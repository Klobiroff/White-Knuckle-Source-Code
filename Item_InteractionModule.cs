using System;
using UnityEngine;

[Serializable]
public class Item_InteractionModule
{
	public enum InteractionType
	{
		normal,
		destroyItem,
		swapItem
	}

	public string interactorName;

	public string interactionTag;

	public Sprite interactionSprite;

	public string interactData = "";

	internal bool canInteract = true;

	public InteractionType interactionType;

	public virtual void Interact(Interaction interaction, ref bool interacting, ref InteractHit hit, out Sprite interactSprite)
	{
		if (!canInteract)
		{
			interacting = false;
			interactSprite = null;
		}
		if (interaction.tagger.HasTag(interactionTag))
		{
			interactSprite = interactionSprite;
			interaction.curhand.ShowInteractionSprite();
			if (!InputManager.GetButton(interaction.fireButton).Down || interacting)
			{
				return;
			}
			switch (interactionType)
			{
			case InteractionType.normal:
				if (interaction.item.data != null && interaction.item.data.Count > 0)
				{
					interaction.clickable.Interact(interaction.curhand.GetPlayer(), interaction.item.data);
				}
				else
				{
					interaction.clickable.Interact(interaction.curhand.GetPlayer(), interactData);
				}
				break;
			case InteractionType.destroyItem:
				if (interaction.item.data != null && interaction.item.data.Count > 0)
				{
					interaction.clickable.Interact(interaction.curhand.GetPlayer(), interaction.item.data);
				}
				else
				{
					interaction.clickable.Interact(interaction.curhand.GetPlayer(), interactData);
				}
				interaction.curhand.DestroyItem();
				break;
			}
		}
		else
		{
			interactSprite = null;
			interaction.curhand.HideInteractionSprite();
		}
	}

	public virtual bool CanInteractWithInteractable(Interaction interaction)
	{
		if (interaction.tagger != null)
		{
			bool flag = interaction.tagger.HasTag(interactionTag);
			if (flag)
			{
				flag = interaction.clickable.CanInteract(interaction.player, interaction.curhand);
			}
			return flag;
		}
		return false;
	}

	public virtual bool UseGrabMemory()
	{
		return false;
	}
}
