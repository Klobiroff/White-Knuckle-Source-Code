using UnityEngine;

public class Item_InteractionModule_Floppy : Item_InteractionModule
{
	public override void Interact(Interaction interaction, ref bool interacting, ref InteractHit hit, out Sprite interactSprite)
	{
		if (interaction.tagger.HasTag(interactionTag))
		{
			interactSprite = interactionSprite;
			OS_FloppyReader component = interaction.clickable.GetGameObject().GetComponent<OS_FloppyReader>();
			UT_InsertableItem uT_InsertableItem = null;
			if (component == null)
			{
				uT_InsertableItem = interaction.clickable.GetGameObject().GetComponent<UT_InsertableItem>();
			}
			if (component != null && component.CanInteract(interaction.curhand.GetPlayer(), interaction.curhand))
			{
				interaction.curhand.ShowInteractionSprite();
			}
			else if (uT_InsertableItem != null && uT_InsertableItem.CanInteract(interaction.curhand.GetPlayer(), interaction.curhand))
			{
				interaction.curhand.ShowInteractionSprite();
			}
			else
			{
				interaction.curhand.HideInteractionSprite();
			}
			if (InputManager.GetButton(interaction.fireButton).Down && !interacting)
			{
				if (component != null)
				{
					interaction.curhand.DropItem(component.transform.position);
					component.InsertFloppy(interaction.curhand.GetPlayer(), interaction.item);
				}
				else if (uT_InsertableItem != null && uT_InsertableItem.CanInteract(interaction.curhand.GetPlayer(), interaction.curhand))
				{
					interaction.curhand.DestroyItem();
					uT_InsertableItem.Interact();
				}
			}
		}
		else
		{
			interactSprite = null;
			interaction.curhand.HideInteractionSprite();
		}
	}
}
