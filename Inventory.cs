using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
	[Serializable]
	public class ItemHand
	{
		[NonSerialized]
		public Item currentItem;

		public int currentItemNumber;

		public Transform handInventoryRoot;

		public ViewSway handModel;

		[NonSerialized]
		public ENT_Player.Hand hand;

		public bool HasItem()
		{
			return currentItem != null;
		}
	}

	[Serializable]
	public class Pocket
	{
		public Transform transform;

		public string key;

		public int targetHandID;

		public Item_Object item;
	}

	public Transform playerInventoryRoot;

	public ItemHand[] itemHands = new ItemHand[2]
	{
		new ItemHand(),
		new ItemHand()
	};

	public Image iconAsset;

	private UT_AudioClipHandler aud;

	private ENT_Player player;

	public bool showingInventory;

	public Transform inventory;

	public Transform itemRoot;

	public List<Item> bagItems = new List<Item>();

	public MeshRenderer bagRenderer;

	public Color bagEncumberedColor = Color.red;

	public Color bagUnencumberedColor = Color.white;

	private Color bagCurrentColor;

	public int maxEncumberedItems = 10;

	public int unencumberedItems = 5;

	public float encumberance = 1f;

	private Quaternion inventoryRotation;

	private Vector3 inventoryLookVector;

	private GameObject itemObject;

	public float minDistance = 1f;

	public float moveSpeed = 1f;

	public Transform inventoryCenterLocator;

	public List<Pocket> pockets;

	public static Inventory instance;

	public List<Item> testBagLoad;

	public void Initialize(ENT_Player p)
	{
		aud = GetComponent<UT_AudioClipHandler>();
		instance = this;
		for (int i = 0; i < itemRoot.childCount; i++)
		{
			Item_Object component = itemRoot.GetChild(i).GetComponent<Item_Object>();
			bagItems.Add(component.itemData);
		}
		player = p;
		showingInventory = false;
		for (int j = 0; j < itemHands.Length; j++)
		{
			player.hands[j].inventoryHand = itemHands[j];
			itemHands[j].hand = player.hands[j];
		}
	}

	private void Start()
	{
	}

	private void Update()
	{
		if (CL_GameManager.gMan.lockPlayer || CL_GameManager.gMan.isPaused)
		{
			return;
		}
		bagCurrentColor = Color.Lerp(bagCurrentColor, Color.Lerp(bagEncumberedColor, bagUnencumberedColor, encumberance), Time.deltaTime * 10f);
		bagRenderer.material.SetColor("_Color", bagCurrentColor);
		if (player.IsLocked() || CL_GameManager.gMan.lockPlayerInput)
		{
			return;
		}
		if (!player.IsInventoryLocked())
		{
			if (SettingsManager.settings.toggleInventory)
			{
				if (InputManager.GetButton("Inventory").Down)
				{
					if (showingInventory)
					{
						HideInventory();
					}
					else
					{
						ShowInventory();
					}
				}
			}
			else
			{
				if (InputManager.GetButton("Inventory").Down)
				{
					ShowInventory();
				}
				if (InputManager.GetButton("Inventory").Up)
				{
					HideInventory();
				}
			}
		}
		if (InputManager.GetButton("Hand-Swap").Down)
		{
			SwapHands();
		}
		foreach (Pocket pocket in pockets)
		{
			if (!InputManager.GetButton(pocket.key).Down || player.IsInventoryLocked())
			{
				continue;
			}
			if (itemHands[pocket.targetHandID].currentItem == null && pocket.item != null && player.hands[pocket.targetHandID].interactState == ENT_Player.InteractType.none)
			{
				pocket.item.gameObject.SetActive(value: false);
				AddItemToHand(pocket.item.itemData, player.hands[pocket.targetHandID]);
				pocket.item = null;
			}
			else if (itemHands[pocket.targetHandID].currentItem != null && pocket.item == null)
			{
				if (itemHands[pocket.targetHandID].currentItem.pocketable)
				{
					DropItemFromHand(pocket.transform.position, pocket.targetHandID, addtoInventory: true);
				}
				else
				{
					aud.PlaySound("inventory:inventory-toobig");
				}
			}
		}
		PushItemsApart();
		if (showingInventory)
		{
			if (player.GetSoftParent().IsParented())
			{
				Vector3 forward = player.GetSoftParent().parent.TransformDirection(inventoryLookVector);
				inventory.rotation = Quaternion.LookRotation(forward);
			}
			else
			{
				inventory.rotation = Quaternion.LookRotation(inventoryLookVector);
			}
			if (Vector3.Angle(Camera.main.transform.forward, inventory.forward) > 70f)
			{
				HideInventory();
			}
		}
		else if (inventoryLookVector != Vector3.zero)
		{
			inventory.rotation = Quaternion.LookRotation(base.transform.TransformDirection(inventoryLookVector), base.transform.up);
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			ItemHand itemHand = itemHands[i];
			ENT_Player.Hand hand = player.hands[i];
			if (itemHand.currentItem != null)
			{
				itemHand.currentItem.Execute(this);
			}
			if (itemHand.currentItem != null && !(hand.cooldown > 0f) && !showingInventory)
			{
				if (InputManager.GetButton(hand.fireButton).Down)
				{
					itemHand.currentItem.Use();
				}
				if (InputManager.GetButton(hand.fireButton).Up)
				{
					itemHand.currentItem.StopUse();
				}
			}
		}
		foreach (Item bagItem in bagItems)
		{
			bagItem.Execute(this);
		}
	}

	private void FixedUpdate()
	{
		for (int i = 0; i < itemHands.Length; i++)
		{
			ItemHand itemHand = itemHands[i];
			if (itemHand.currentItem != null)
			{
				itemHand.currentItem.FixedExecute(this);
			}
		}
		foreach (Item bagItem in bagItems)
		{
			bagItem.FixedExecute(this);
		}
	}

	private void PushItemsApart()
	{
		Item_Object[] componentsInChildren = itemRoot.GetComponentsInChildren<Item_Object>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Transform transform = componentsInChildren[i].transform;
			if (Vector3.Distance(transform.localPosition, inventoryCenterLocator.localPosition) > 1.3f)
			{
				Vector3 vector = (inventoryCenterLocator.localPosition - transform.localPosition).normalized * moveSpeed * Time.deltaTime;
				vector.z = 0f;
				transform.localPosition += vector * 0.5f;
			}
			for (int j = i + 1; j < componentsInChildren.Length; j++)
			{
				Transform transform2 = componentsInChildren[j].transform;
				if (componentsInChildren[i] != base.transform && componentsInChildren[j] != base.transform)
				{
					Vector3 vector2 = transform.localPosition - transform2.localPosition;
					float magnitude = vector2.magnitude;
					if (magnitude < minDistance)
					{
						vector2.Normalize();
						Vector3 vector3 = vector2 * (minDistance - magnitude) * moveSpeed * Time.deltaTime;
						transform2.localPosition -= vector3 / 2f;
						transform.localPosition += vector3 / 2f;
					}
				}
			}
			foreach (Pocket pocket in pockets)
			{
				float num = Vector3.Distance(pocket.transform.localPosition, transform.localPosition);
				if (!(num < minDistance * 1f))
				{
					continue;
				}
				if (pocket.item == null)
				{
					if (componentsInChildren[i].itemData.pocketable && componentsInChildren[i].gameObject.activeSelf)
					{
						pocket.item = componentsInChildren[i];
					}
					else
					{
						_ = componentsInChildren[i].itemData.pocketable;
					}
				}
				Vector3 vector4 = transform.localPosition - pocket.transform.localPosition;
				vector4.Normalize();
				Vector3 vector5 = vector4 * moveSpeed * Time.deltaTime * 0.25f;
				vector5.z = 0f;
				if (pocket.item == componentsInChildren[i])
				{
					float num2 = Mathf.Min(Vector3.Distance(transform.localPosition, pocket.transform.localPosition) * 3f, 1f);
					transform.localPosition -= vector5 * num2;
					transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * componentsInChildren[i].itemData.inventoryScale * 0.8f, Time.deltaTime * 8f);
					transform.localPosition = Vector3.Normalize(transform.localPosition) * 1.6f;
					continue;
				}
				transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * componentsInChildren[i].itemData.inventoryScale * 1.3f, Time.deltaTime * 6f);
				transform.localPosition += vector5;
				if ((double)num < (double)minDistance * 0.75)
				{
					bagCurrentColor = Color.red;
				}
			}
			transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * componentsInChildren[i].itemData.inventoryScale * 1.3f, Time.deltaTime * 6f);
			transform.localPosition = Vector3.Normalize(transform.localPosition) * 1.6f;
		}
	}

	private void ShowInventory()
	{
		if (!showingInventory)
		{
			showingInventory = true;
			inventory.gameObject.SetActive(value: true);
			inventory.localRotation = Quaternion.identity;
			Vector3 direction = Vector3.Lerp(base.transform.forward, Camera.main.transform.forward, 0.5f);
			if (player.GetSoftParent().IsParented())
			{
				inventoryLookVector = player.GetSoftParent().parent.InverseTransformDirection(direction);
			}
			else
			{
				inventoryLookVector = direction;
			}
			inventoryRotation = Quaternion.Lerp(inventory.rotation, player.transform.rotation, 0.5f);
		}
	}

	private void HideInventory()
	{
		if (showingInventory)
		{
			showingInventory = false;
			inventory.gameObject.SetActive(value: false);
		}
	}

	private bool CheckOtherHandsForItem(int currentHand, int itemNumber)
	{
		if (itemHands[currentHand].currentItemNumber == -1)
		{
			return false;
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			if (i != currentHand && itemHands[i].currentItemNumber == itemNumber)
			{
				return true;
			}
		}
		return false;
	}

	public Item GetItem(string itemName)
	{
		foreach (Item bagItem in bagItems)
		{
			if (bagItem.itemName.ToLower() == itemName.ToLower())
			{
				return bagItem;
			}
		}
		ItemHand[] array = itemHands;
		foreach (ItemHand itemHand in array)
		{
			if (itemHand.currentItem != null && itemHand.currentItem.itemName.ToLower() == itemName.ToLower())
			{
				return itemHand.currentItem;
			}
		}
		return null;
	}

	public Item GetItemByTag(string itemTag)
	{
		ItemHand[] array = itemHands;
		foreach (ItemHand itemHand in array)
		{
			if (itemHand.currentItem != null && itemHand.currentItem.HasTag(itemTag))
			{
				return itemHand.currentItem;
			}
		}
		foreach (Item bagItem in bagItems)
		{
			if (bagItem != null && bagItem.HasTag(itemTag))
			{
				return bagItem;
			}
		}
		return null;
	}

	public List<Item> GetItemsByTag(string itemTag, bool checkBag = true, bool checkHands = true)
	{
		List<Item> list = new List<Item>();
		if (checkHands)
		{
			ItemHand[] array = itemHands;
			foreach (ItemHand itemHand in array)
			{
				if (itemHand.currentItem != null && itemHand.currentItem.HasTag(itemTag))
				{
					list.Add(itemHand.currentItem);
				}
			}
		}
		if (checkBag)
		{
			foreach (Item bagItem in bagItems)
			{
				if (bagItem != null && bagItem.HasTag(itemTag))
				{
					list.Add(bagItem);
				}
			}
		}
		return list;
	}

	public List<Item> GetItems(bool checkBag = true, bool checkHands = true)
	{
		List<Item> list = new List<Item>();
		if (checkHands)
		{
			ItemHand[] array = itemHands;
			foreach (ItemHand itemHand in array)
			{
				if (itemHand.currentItem != null)
				{
					list.Add(itemHand.currentItem);
				}
			}
		}
		if (checkBag)
		{
			foreach (Item bagItem in bagItems)
			{
				if (bagItem != null)
				{
					list.Add(bagItem);
				}
			}
		}
		return list;
	}

	public int GetItemCount(bool checkBag = true, bool checkHands = true)
	{
		int num = 0;
		if (checkHands)
		{
			ItemHand[] array = itemHands;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].currentItem != null)
				{
					num++;
				}
			}
		}
		if (checkBag)
		{
			num += bagItems.Count;
		}
		return num;
	}

	public bool HasItemWithTag(string itemTag, bool inHand = false)
	{
		if (inHand)
		{
			Item itemByTag = GetItemByTag(itemTag);
			if (itemByTag != null && itemByTag.GetHandItem() != null)
			{
				return true;
			}
			return false;
		}
		return GetItemByTag(itemTag) != null;
	}

	public void DestroyItemInHand(int h)
	{
		ItemHand itemHand = itemHands[h];
		if (itemHand.currentItem != null)
		{
			itemHand.currentItem.DestroyItem();
		}
	}

	public void ClearItemFromHand(Item i)
	{
		ItemHand[] array = itemHands;
		foreach (ItemHand itemHand in array)
		{
			if (itemHand.currentItem != null && itemHand.currentItem == i)
			{
				UnityEngine.Object.Destroy(itemHand.currentItem.GetHandItem().gameObject);
				itemHand.currentItem = null;
				itemHand.hand.hasItem = false;
				itemHand.handModel.targetOffset = Vector3.zero;
				itemHand.hand.interactState = ENT_Player.InteractType.none;
			}
		}
		CalculateEncumberance();
	}

	public void AddItemToHand(Item i, int hand)
	{
		AddItemToHand(i, itemHands[hand].hand);
	}

	public void AddItemToHand(Item i, ENT_Player.Hand playerHand)
	{
		if (i == null)
		{
			return;
		}
		if (playerHand.interactState != ENT_Player.InteractType.none)
		{
			AddItemToInventoryScreen(new Vector3(0f, 0f, 1f) + UnityEngine.Random.insideUnitSphere * 0.01f, i, localSpacePosition: true, useStoredValues: true);
			return;
		}
		i.InitializeInHand(this, playerHand);
		itemHands[playerHand.id].currentItem = i;
		i.inventory = this;
		ItemHand itemHand = itemHands[playerHand.id];
		if (i.pickupSounds != null && i.pickupSounds.Count > 0)
		{
			aud.GetGroup("inventory").GetSet("inventory-swap").PlaySound(1f, i.pickupSounds[UnityEngine.Random.Range(0, i.pickupSounds.Count)]);
		}
		else
		{
			aud.GetGroup("inventory").GetSet("inventory-swap").Play(1f);
		}
		if (bagItems.Contains(i))
		{
			bagItems.Remove(i);
			CalculateEncumberance();
		}
		itemHand.currentItem.ActivateItem(itemHand);
		playerHand.interactState = ENT_Player.InteractType.item;
		playerHand.hasItem = true;
		if (itemHand.currentItem == null)
		{
			playerHand.interactState = ENT_Player.InteractType.none;
			playerHand.hasItem = false;
		}
		foreach (Pocket pocket in pockets)
		{
			pocket.item = null;
		}
		itemHand.handModel.targetOffset = Vector3.down * 0.6f;
		CalculateEncumberance();
	}

	public void MoveItemFromHandToInventoryScreen(Vector3 pos, int handID)
	{
		if (itemHands[handID].currentItem != null)
		{
			AddItemToInventoryScreen(pos, itemHands[handID].currentItem);
		}
	}

	public void AddItemToInventoryCenter(Item item)
	{
		AddItemToInventoryScreen(new Vector3(0f, 0f, 1f) + UnityEngine.Random.insideUnitSphere * 0.01f, item, localSpacePosition: true, useStoredValues: true);
	}

	public void AddItemToInventoryScreen(Vector3 pos, Item item, bool localSpacePosition = false, bool useStoredValues = false)
	{
		item.GetDropObject().transform.parent = itemRoot;
		item.GetDropObject().gameObject.layer = LayerMask.NameToLayer("Inventory");
		item.inBag = true;
		item.GetDropObject().gameObject.SetActive(value: true);
		item.GetDropObject().OnPlaceInInventory();
		if ((float)bagItems.Count >= GetUnencumberanceAmount())
		{
			aud.PlaySound("inventory:inventory-overencumbered");
		}
		bagItems.Add(item);
		Renderer[] componentsInChildren = item.GetDropObject().transform.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.gameObject.layer != LayerMask.NameToLayer("Scanner"))
			{
				renderer.gameObject.layer = LayerMask.NameToLayer("Inventory");
			}
		}
		item.GetDropObject().transform.localScale = Vector3.one * item.inventoryScale * 1f;
		if (!localSpacePosition)
		{
			item.GetDropObject().transform.position = item.GetDropObject().transform.position + UnityEngine.Random.insideUnitSphere * 0.01f;
		}
		else
		{
			item.GetDropObject().transform.localPosition = pos;
		}
		item.bagPosition = item.GetDropObject().transform.localPosition;
		if (useStoredValues)
		{
			item.GetDropObject().transform.localRotation = item.bagRotation;
		}
		else
		{
			item.GetDropObject().transform.rotation = Quaternion.LookRotation(pos - Camera.main.transform.position + Camera.main.transform.up * 0.5f) * Quaternion.LookRotation(item.upDirection);
			item.bagRotation = item.GetDropObject().transform.localRotation;
		}
		ObjectTagger component = item.GetDropObject().GetComponent<ObjectTagger>();
		if (component != null)
		{
			if (component.HasTag("Denizen"))
			{
				item.GetDropObject().GetComponent<Denizen>().enabled = false;
			}
			else if (component.HasTag("Roach"))
			{
				item.GetDropObject().GetComponent<DEN_Roach>().active = false;
			}
		}
		Rigidbody component2 = item.GetDropObject().GetComponent<Rigidbody>();
		if (component2 != null)
		{
			component2.isKinematic = true;
		}
		CalculateEncumberance();
		item.GetDropObject().transform.localPosition = Vector3.Normalize(item.GetDropObject().transform.localPosition) * 1.6f;
		item.InitializeItemData(item.GetDropObject());
	}

	public void DropItemFromHand(Vector3 pos, int h, bool addtoInventory = false, bool force = false)
	{
		ItemHand itemHand = itemHands[h];
		if (itemHand.currentItem == null)
		{
			return;
		}
		Item currentItem = itemHand.currentItem;
		if (currentItem.GetHandItem().CanDrop() || force)
		{
			if (showingInventory || addtoInventory)
			{
				aud.GetGroup("inventory").GetSet("inventory-drop").Play(1f);
				currentItem.Drop(pos, Camera.main.transform.forward);
				pos = (pos - Camera.main.transform.position).normalized * 1.9f + Camera.main.transform.position;
				MoveItemFromHandToInventoryScreen(pos, h);
				currentItem.inventory = this;
			}
			else
			{
				DropItemIntoWorld(currentItem, pos);
			}
			itemHand.currentItem = null;
			itemHand.handModel.targetOffset = Vector3.zero;
			player.hands[h].interactState = ENT_Player.InteractType.none;
			player.hands[h].hasItem = false;
		}
	}

	public void DropItemIntoWorld(Item item, Vector3 pos)
	{
		aud.GetGroup("inventory").GetSet("inventory-drop").Play(1f);
		item.Drop(pos, Camera.main.transform.forward);
		item.GetDropObject().OnPlaceInWorld();
		item.inventory = null;
		item.GetDropObject().gameObject.layer = LayerMask.NameToLayer("Interactable No Collide");
		Renderer[] componentsInChildren = item.GetDropObject().transform.GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer.gameObject.layer != LayerMask.NameToLayer("Scanner"))
			{
				renderer.gameObject.layer = LayerMask.NameToLayer("Interactable No Collide");
			}
		}
		if (WorldLoader.initialized)
		{
			WorldLoader.LevelInfo closestLevelToPosition = WorldLoader.GetClosestLevelToPosition(item.GetDropObject().transform.position);
			if (WorldLoader.initialized && closestLevelToPosition.level != null && WorldLoader.instance.IsWorldActive())
			{
				item.GetDropObject().transform.parent = WorldLoader.GetClosestLevelToPosition(item.GetDropObject().transform.position).level.GetParentRoot();
			}
			else
			{
				item.GetDropObject().transform.parent = null;
			}
		}
		else
		{
			item.GetDropObject().transform.parent = null;
		}
		item.GetDropObject().transform.rotation = player.cam.transform.rotation * Quaternion.LookRotation(item.upDirection);
		StartCoroutine(scaleUpDropObject());
		item.GetDropObject().OnDrop();
		Rigidbody component = item.GetDropObject().GetComponent<Rigidbody>();
		item.inBag = false;
		if (component != null)
		{
			component.isKinematic = false;
			component.AddForce(Camera.main.transform.forward * item.dropVel + Camera.main.transform.forward * 2f, ForceMode.VelocityChange);
		}
		ObjectTagger component2 = item.GetDropObject().GetComponent<ObjectTagger>();
		if (component2 != null)
		{
			if (component2.HasTag("Denizen"))
			{
				item.GetDropObject().GetComponent<Denizen>().enabled = true;
			}
			else if (component2.HasTag("Roach"))
			{
				item.GetDropObject().GetComponent<DEN_Roach>().active = true;
			}
		}
		if (bagItems.Contains(item))
		{
			bagItems.Remove(item);
		}
		CalculateEncumberance();
		IEnumerator scaleUpDropObject()
		{
			float time = 0.1f;
			while (time < 1f)
			{
				time = Mathf.Clamp(time + Time.deltaTime * 8f, 0f, 1f);
				item.GetDropObject().transform.localScale = Vector3.one * time;
				yield return null;
			}
		}
	}

	private void SwapHands()
	{
		Item currentItem = itemHands[0].currentItem;
		Item currentItem2 = itemHands[1].currentItem;
		if ((currentItem == null || itemHands[0].currentItem.GetHandItem().CanDrop()) && (currentItem2 == null || itemHands[1].currentItem.GetHandItem().CanDrop()) && ((((itemHands[0].hand.hasItem && itemHands[0].hand.interactState == ENT_Player.InteractType.item) || itemHands[0].hand.interactState == ENT_Player.InteractType.none) && itemHands[1].hand.hasItem && itemHands[1].hand.interactState == ENT_Player.InteractType.item) || itemHands[1].hand.interactState == ENT_Player.InteractType.none))
		{
			DropItemFromHand(Vector3.zero, 0);
			DropItemFromHand(Vector3.zero, 1);
			AddItemToHand(currentItem2, itemHands[0].hand);
			AddItemToHand(currentItem, itemHands[1].hand);
		}
	}

	private void CalculateEncumberance()
	{
		float buff = player.curBuffs.GetBuff("addCapacity");
		if ((float)bagItems.Count > GetUnencumberanceAmount())
		{
			encumberance = Mathf.Clamp(1f - ((float)(bagItems.Count - unencumberedItems) - buff) / (float)maxEncumberedItems, 0.1f, 1f);
			bagCurrentColor = Color.red;
		}
		else
		{
			encumberance = 1f;
		}
	}

	public float GetEncumberance()
	{
		return encumberance;
	}

	public float GetUnencumberanceAmount()
	{
		return player.curBuffs.GetBuff("addCapacity") + (float)unencumberedItems;
	}

	internal void LoadItemsIntoBag(List<Item> itemList)
	{
		Item[] array = itemList.ToArray();
		foreach (Item item in array)
		{
			AddItemToInventoryScreen(item.bagPosition, item, localSpacePosition: true, useStoredValues: true);
			item.inventory = this;
		}
	}

	internal void ClearInventory(HashSet<string> excludeTags = null)
	{
		for (int num = bagItems.Count - 1; num >= 0; num--)
		{
			if (excludeTags != null)
			{
				foreach (string itemTag in bagItems[num].itemTags)
				{
					excludeTags.Contains(itemTag);
				}
			}
			bagItems[num].Destroy(clearFromInventory: false);
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			if (itemHands[i].HasItem() && excludeTags != null)
			{
				foreach (string itemTag2 in itemHands[i].currentItem.itemTags)
				{
					excludeTags.Contains(itemTag2);
				}
			}
			DestroyItemInHand(i);
		}
		CalculateEncumberance();
	}

	internal void ClearInventoryExceptTag(string tag)
	{
		for (int num = bagItems.Count - 1; num >= 0; num--)
		{
			if (!bagItems[num].HasTag(tag))
			{
				bagItems[num].ClearDropObject();
				bagItems.RemoveAt(num);
			}
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			if (itemHands[i].currentItem != null && !itemHands[i].currentItem.HasTag(tag))
			{
				DestroyItemInHand(i);
			}
		}
		CalculateEncumberance();
	}

	internal void ClearItemTagFromInventory(string tag)
	{
		for (int num = bagItems.Count - 1; num >= 0; num--)
		{
			if (bagItems[num].HasTag(tag))
			{
				bagItems[num].ClearDropObject();
				bagItems.RemoveAt(num);
			}
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			if (itemHands[i].currentItem != null && itemHands[i].currentItem.HasTag(tag))
			{
				DestroyItemInHand(i);
			}
		}
		CalculateEncumberance();
	}

	internal void ClearItemFromInventory(Item item)
	{
		for (int num = bagItems.Count - 1; num >= 0; num--)
		{
			if (bagItems[num] == item)
			{
				bagItems[num].ClearDropObject();
				bagItems.RemoveAt(num);
			}
		}
		for (int i = 0; i < itemHands.Length; i++)
		{
			if (itemHands[i].currentItem != null && itemHands[i].currentItem == item)
			{
				DestroyItemInHand(i);
			}
		}
		CalculateEncumberance();
	}

	public void RescanInventory()
	{
		bagItems.Clear();
		for (int i = 0; i < itemRoot.childCount; i++)
		{
			Item_Object component = itemRoot.GetChild(i).gameObject.GetComponent<Item_Object>();
			if (component != null && component.gameObject.activeSelf && !component.itemData.hasBeenDestroyed)
			{
				bagItems.Add(component.itemData);
				component.itemData.inventory = this;
			}
		}
		CalculateEncumberance();
	}

	public static bool IsShowingInventory()
	{
		return instance.showingInventory;
	}
}
