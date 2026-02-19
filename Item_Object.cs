using System;
using System.Collections.Generic;
using Drawing;
using UnityEngine;
using UnityEngine.Events;

public class Item_Object : MonoBehaviourGizmos, SaveableObject
{
	public Item itemData;

	public ObjectTagger tagger;

	private float dropTime;

	public bool canPickup = true;

	private bool dropWait;

	public UnityEvent pickupEvent;

	public Action<Item_Object> onPickup;

	public Action<Item_Object> onFirstPickup;

	private bool hasPickedUp;

	public UnityEvent onPlaceInInventory;

	public UnityEvent onPlaceInWorld;

	public UnityEvent onDrop;

	private void Start()
	{
		itemData.InitializeItemData(this);
	}

	public ObjectTagger GetTagger()
	{
		if ((bool)(tagger = null))
		{
			tagger = base.gameObject.GetComponent<ObjectTagger>();
		}
		return tagger;
	}

	private void Update()
	{
		if (dropTime > 0f)
		{
			dropTime -= Time.deltaTime;
			dropWait = true;
		}
		else
		{
			dropWait = false;
		}
		if (!itemData.InInventory())
		{
			itemData.Execute(null);
		}
	}

	private void FixedUpdate()
	{
		if (!itemData.InInventory())
		{
			FixedExecute(null);
		}
	}

	public void Pickup()
	{
		if (!hasPickedUp)
		{
			pickupEvent.Invoke();
			onFirstPickup?.Invoke(this);
		}
		onPickup?.Invoke(this);
		hasPickedUp = true;
		itemData.OnPickup();
	}

	public void OnDrop()
	{
		dropTime = 0.15f;
		dropWait = true;
		onDrop.Invoke();
	}

	public bool CanPickup()
	{
		if (canPickup)
		{
			return !dropWait;
		}
		return false;
	}

	public virtual void Execute(Inventory inv)
	{
	}

	public virtual void FixedExecute(Inventory inv)
	{
	}

	public SaveableInfo GetSaveInfo()
	{
		SaveableInfo saveableInfo = new SaveableInfo();
		itemData.Save();
		saveableInfo.id = itemData.prefabName;
		saveableInfo.data = JsonUtility.ToJson(itemData);
		return saveableInfo;
	}

	public void SetSaveInfo(SaveableInfo info, List<string> flags)
	{
		itemData.data = new List<string>();
		Item item = new Item();
		item = JsonUtility.FromJson<Item>(info.data);
		item.Load();
		itemData.data = item.data;
		itemData.dataModules = item.dataModules;
		itemData.dataModuleSaves = item.dataModuleSaves;
	}

	public override void DrawGizmos()
	{
		if (GizmoContext.InSelection(this) || DebugCore.showItems)
		{
			Draw.SphereOutline(base.transform.position, 0.3f, Color.grey);
			Draw.SphereOutline(base.transform.position, 0.5f, Color.magenta);
		}
	}

	internal void OnPlaceInInventory()
	{
		onPlaceInInventory.Invoke();
	}

	internal void OnPlaceInWorld()
	{
		onPlaceInWorld.Invoke();
	}
}
