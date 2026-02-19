using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandItem : Hand_Base
{
	[HideInInspector]
	public Item item;

	public bool active;

	public bool used;

	public Animator anim;

	public bool canUseWhileHanging = true;

	public bool useAimCircle;

	public List<string> useStats;

	[SerializeReference]
	public List<Item_InteractionModule> interactionModules;

	public List<Cosmetic_Item> itemCosmetics;

	internal ViewSway sway;

	private Hand_SpriteController[] handSprites;

	internal bool allowInteract = true;

	private bool isCurrentlyInteracting;

	public virtual void Initialize(Item i, ENT_Player.Hand h)
	{
		item = i;
		used = i.used;
		hand = h;
		handSprites = base.gameObject.GetComponentsInChildren<Hand_SpriteController>();
		sway = GetComponent<ViewSway>();
		sway.handBase = this;
		Cosmetic_Item activeItemCosmetic = CL_CosmeticManager.GetActiveItemCosmetic(item.prefabName);
		if (activeItemCosmetic != null)
		{
			itemCosmetics.Add(activeItemCosmetic);
			activeItemCosmetic.SetupHandItem(this);
		}
	}

	public virtual void Use()
	{
		if (!canUseWhileHanging)
		{
			hand.GetPlayer().IsHanging();
		}
	}

	public virtual void StopUse()
	{
		if (!canUseWhileHanging)
		{
			hand.GetPlayer().IsHanging();
		}
	}

	public virtual void Update()
	{
		isCurrentlyInteracting = false;
		if (!ENT_Player.CanHoldItems())
		{
			ENT_Player.GetPlayer().StashItemsInHand(force: true);
		}
		if (ENT_Player.GetPlayer().IsInFullSprint())
		{
			if (sway != null)
			{
				sway.SetCustomParameters(ENT_Player.GetPlayer().itemViewSwayParameters);
			}
		}
		else if (sway != null)
		{
			sway.UnsetCustomParameters();
		}
	}

	public override void LateUpdate()
	{
		base.LateUpdate();
		if (itemCosmetics == null || itemCosmetics.Count <= 0)
		{
			return;
		}
		foreach (Cosmetic_Item itemCosmetic in itemCosmetics)
		{
			Cosmetic_Item cosmetic = itemCosmetic;
			if (!(cosmetic == null) && cosmetic.handItemCosmetic != null)
			{
				cosmetic.handItemCosmetic.SpriteSwap(base.gameObject, hand);
				StartCoroutine(ReturnSprite());
			}
			IEnumerator ReturnSprite()
			{
				yield return new WaitForEndOfFrame();
				cosmetic.handItemCosmetic.ReturnSprites();
			}
		}
	}

	internal virtual void UpdateStats()
	{
		item.IsUnlocked();
		foreach (string useStat in useStats)
		{
			StatManager.sessionStats.UpdateStatistic(useStat, 1, StatManager.Statistic.DataType.Int, StatManager.Statistic.ModType.Add);
		}
		item.UpdateProgressionStat();
		CL_ProgressionManager.UpdateUnlocks(showPopups: true);
	}

	public virtual bool ShowAimCircle()
	{
		return useAimCircle;
	}

	public virtual RaycastHit GetAimCircleHit()
	{
		return default(RaycastHit);
	}

	public void SetHandColor(Color c)
	{
		if (handSprites.Length != 0)
		{
			Hand_SpriteController[] array = handSprites;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].SetColor(c);
			}
		}
	}

	private void OnEnable()
	{
	}

	public virtual void Refresh()
	{
	}

	public virtual bool CanDrop()
	{
		return true;
	}

	public virtual void RemoveItem()
	{
		item.inventory.DestroyItemInHand(hand.id);
	}

	public virtual void Activate()
	{
	}

	internal void Execute(Inventory inventory)
	{
	}

	public int GetDirection()
	{
		if (hand.id <= 0)
		{
			return -1;
		}
		return 1;
	}

	public override bool CanClimb()
	{
		return false;
	}

	public bool HasInteractor()
	{
		if (interactionModules != null)
		{
			return interactionModules.Count > 0;
		}
		return false;
	}

	public virtual bool IsCurrentlyInteracting()
	{
		return isCurrentlyInteracting;
	}

	public virtual void Interact(Interaction interaction, ref bool interacting, ref InteractHit hit, out Sprite interactSprite)
	{
		if (!allowInteract)
		{
			interacting = false;
			interactSprite = null;
			return;
		}
		Item_InteractionModule item_InteractionModule = null;
		foreach (Item_InteractionModule interactionModule in interactionModules)
		{
			if (interactionModule.CanInteractWithInteractable(interaction))
			{
				item_InteractionModule = interactionModule;
				break;
			}
		}
		if (item_InteractionModule != null)
		{
			item_InteractionModule.Interact(interaction, ref interacting, ref hit, out interactSprite);
			isCurrentlyInteracting = true;
		}
		else
		{
			interactSprite = null;
		}
	}

	public virtual bool UseGrabMemory()
	{
		foreach (Item_InteractionModule interactionModule in interactionModules)
		{
			if (interactionModule.UseGrabMemory())
			{
				return true;
			}
		}
		return false;
	}
}
