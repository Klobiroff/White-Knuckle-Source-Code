using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-10)]
public class ENT_Player : GameEntity
{
	[Serializable]
	public class PlayerAudioList
	{
		public string name;

		public string group;

		public string set;
	}

	[Serializable]
	public class InteractionSprite
	{
		public string name;

		public Sprite sprite;
	}

	public enum InteractType
	{
		none,
		press,
		grab,
		hold,
		hanging,
		item
	}

	public enum PlayerState
	{
		grounded,
		airborne,
		hanging
	}

	[Serializable]
	public class Footsteps
	{
		public string name;

		public float volume = 0.15f;

		[Range(0f, 2f)]
		public float minPitch = 1f;

		[Range(0f, 2f)]
		public float maxPitch = 1f;

		public ObjectMaterial.MaterialType material;

		public List<AudioClip> audio;

		public bool useLandingAudio;

		public List<AudioClip> landingAudio;

		public float landingAudioVolume = 1f;

		public ParticleSystem landingEffect;

		public float friction = 1f;

		public float moveLerp = 1f;

		public float moveSpeed = 1f;
	}

	[Serializable]
	public class Hand
	{
		[Serializable]
		public class HandPoses
		{
			public string id;

			public Sprite sprite;
		}

		public int id;

		private bool moveLocked;

		[Header("Hand Components")]
		public Transform handModel;

		private ViewSway handSway;

		public Hand_Base handBase;

		public List<Cosmetic_HandItem> currentCosmetics;

		[Space(10f)]
		public Image uiInteract;

		private bool canInteract = true;

		[Header("Sprites")]
		public SpriteRenderer handSprite;

		public SpriteRenderer handForegroundSprite;

		public List<HandPoses> handPoses;

		[Header("Controls")]
		public string throwButton = "q";

		[Header("Controls")]
		public string fireButton = "Fire1";

		[Header("Interactions")]
		public InteractType interactState;

		internal bool hasItem;

		public Clickable currentInteract;

		public Clickable holdMemory;

		public Vector3 holdMemoryPosition;

		public InteractHit holdMemoryHit;

		public Transform holdTarget;

		public float memoryTime;

		public float grabWait;

		public float holdTime;

		private float regenWait;

		public Vector3 holdPosition = Vector3.zero;

		private Vector3 holdVelocity;

		private Vector3 lastHoldPosition;

		[Header("Status")]
		public float dragMult;

		public float gripStrength = 10f;

		public CL_Prop grabTarget;

		[HideInInspector]
		public Inventory.ItemHand inventoryHand;

		[HideInInspector]
		public CL_Handhold handhold;

		[HideInInspector]
		public Sprite curBackgroundSprite;

		[HideInInspector]
		public Sprite curForegroundSprite;

		[HideInInspector]
		public bool lockHand;

		[HideInInspector]
		public float cooldown;

		private float interactSpriteTimer;

		private bool showingCustomInteractionSprite;

		private ENT_Player player;

		public void Initialize(ENT_Player p)
		{
			player = p;
			handSway = handModel.gameObject.GetComponent<ViewSway>();
			handSway.Initialize(this);
			if (handBase == null)
			{
				handBase = handModel.gameObject.GetComponentInChildren<Hand_Base>();
			}
			if (handBase != null)
			{
				handBase.hand = this;
			}
			if (currentCosmetics == null)
			{
				currentCosmetics = new List<Cosmetic_HandItem>();
			}
			Cosmetic_HandItem cosmeticInHand = CL_CosmeticManager.GetCosmeticInHand(id);
			if (cosmeticInHand != null)
			{
				currentCosmetics.Add(cosmeticInHand);
			}
		}

		public void FixedUpdate()
		{
			if (holdTarget != null)
			{
				Vector3 vector = holdTarget.TransformPoint(holdPosition);
				holdVelocity = (lastHoldPosition - vector) / Time.fixedDeltaTime;
				if (handhold != null)
				{
					holdVelocity *= handhold.velocityMult;
					if (!handhold.gameObject.activeInHierarchy && handhold.dropOnInactive)
					{
						DropHand();
					}
				}
				lastHoldPosition = vector;
				DebugMenu.UpdateDebugText("handvel" + id, $"Hand {id} Velocity: {holdVelocity * 10f}");
			}
			if (!IsLocked())
			{
				handModel.localScale = Vector3.Lerp(handModel.localScale, Vector3.one, Time.deltaTime * 5f);
			}
			if (regenWait > 0f)
			{
				regenWait -= Time.fixedDeltaTime;
			}
			if (showingCustomInteractionSprite)
			{
				if (interactSpriteTimer <= 0f)
				{
					showingCustomInteractionSprite = false;
				}
				interactSpriteTimer = Mathf.Max(interactSpriteTimer - Time.deltaTime, 0f);
			}
			if (!IsHolding())
			{
				return;
			}
			_ = player.cam.transform.position;
			Vector3 vector2 = handModel.position - player.cam.transform.position;
			RaycastHit[] array = Physics.RaycastAll(player.cam.transform.position, vector2.normalized, vector2.magnitude);
			if (array == null || array.Length == 0)
			{
				return;
			}
			RaycastHit[] array2 = array;
			foreach (RaycastHit raycastHit in array2)
			{
				ObjectTagger component = raycastHit.collider.GetComponent<ObjectTagger>();
				if (component != null && component.HasTag("InteractBlocker") && IsHolding())
				{
					DropHand();
				}
			}
		}

		public bool IsLocked()
		{
			return moveLocked;
		}

		public void SetLocked(bool b)
		{
			moveLocked = b;
			if (moveLocked)
			{
				handSprite.gameObject.layer = LayerMask.NameToLayer("Default");
			}
			else
			{
				handSprite.gameObject.layer = LayerMask.NameToLayer("Player");
			}
		}

		public void MoveTo(Vector3 pos)
		{
			handModel.position = pos;
			handModel.rotation = Quaternion.LookRotation(handModel.position - player.cam.transform.position, player.cam.transform.up);
		}

		public void DropHand(bool skipWait = false)
		{
			holdMemory = null;
			playerObject.StopInteraction(id, "", !skipWait);
		}

		public void AddHandWait(float amount = 1f)
		{
			grabWait += amount;
		}

		public void SetHandWait(float amount = 0f)
		{
			grabWait = amount;
		}

		public void SetSprite(Sprite background, Sprite foreground = null)
		{
			curBackgroundSprite = background;
			handSprite.sprite = background;
			curForegroundSprite = foreground;
			handForegroundSprite.sprite = foreground;
		}

		public bool CanUseSpecialPoseSprite(string poseName)
		{
			if (currentCosmetics != null && currentCosmetics.Count > 0)
			{
				bool flag = false;
				foreach (Cosmetic_HandItem currentCosmetic in currentCosmetics)
				{
					if (currentCosmetic.cosmeticData.swapSprites != null && currentCosmetic.cosmeticData.swapSprites.Count > 0)
					{
						flag = true;
					}
					if (currentCosmetic.cosmeticData.allowedSpecialtyPoses != null && currentCosmetic.cosmeticData.allowedSpecialtyPoses.Contains(poseName))
					{
						return true;
					}
				}
				if (flag)
				{
					return false;
				}
			}
			return true;
		}

		public Sprite GetPoseSprite(string poseID)
		{
			foreach (HandPoses handPose in handPoses)
			{
				if (handPose.id == poseID)
				{
					return handPose.sprite;
				}
			}
			return handPoses[0].sprite;
		}

		public void ShowCustomInteractionSprite(Sprite s, float time = 0.01f)
		{
			Sprite cosmeticInteractSprite = GetCosmeticInteractSprite(s);
			if (cosmeticInteractSprite != null)
			{
				s = cosmeticInteractSprite;
			}
			uiInteract.sprite = s;
			uiInteract.gameObject.SetActive(value: true);
			interactSpriteTimer = time;
			showingCustomInteractionSprite = true;
		}

		public void SetInteractionSprite(Sprite s)
		{
			if (!showingCustomInteractionSprite)
			{
				Sprite cosmeticInteractSprite = GetCosmeticInteractSprite(s);
				if (cosmeticInteractSprite != null)
				{
					s = cosmeticInteractSprite;
				}
				uiInteract.sprite = s;
			}
		}

		public void HideInteractionSprite()
		{
			if (!showingCustomInteractionSprite)
			{
				uiInteract.gameObject.SetActive(value: false);
			}
		}

		public void ShowInteractionSprite()
		{
			uiInteract.gameObject.SetActive(value: true);
		}

		public Sprite GetCosmeticInteractSprite(Sprite s)
		{
			foreach (Cosmetic_HandItem currentCosmetic in currentCosmetics)
			{
				Sprite interactSwap = currentCosmetic.GetInteractSwap(s);
				if (interactSwap != null)
				{
					return interactSwap;
				}
			}
			return null;
		}

		public ENT_Player GetPlayer()
		{
			return player;
		}

		public ViewSway GetViewSway()
		{
			return handSway;
		}

		public void ShakeHand(float amount)
		{
			handSway.Shake(amount);
		}

		public float GetShake()
		{
			return handSway.GetShake();
		}

		public void RockHand(float amount)
		{
			handSway.Rock(amount);
		}

		public void AddGripStrength(float amount)
		{
			gripStrength = Mathf.Clamp(gripStrength + amount, 0f, player.GetCurrentGripStrengthTimer());
		}

		public void SetGripStrength(float amount)
		{
			gripStrength = Mathf.Clamp(amount, 0f, player.GetCurrentGripStrengthTimer());
		}

		public void MinGripStrength(float value)
		{
			gripStrength = Mathf.Min(gripStrength, value);
		}

		public float GetGripStrength()
		{
			return gripStrength;
		}

		public float GetGripStrengthPercent()
		{
			return gripStrength / player.GetCurrentGripStrengthTimer();
		}

		public void DropItem(Vector3 pos)
		{
			if (inventoryHand.HasItem())
			{
				Inventory.instance.DropItemFromHand(pos, id);
			}
		}

		public void DropItem()
		{
			if (inventoryHand.HasItem())
			{
				Inventory.instance.DropItemFromHand(handModel.position, id);
			}
		}

		public void DestroyItem()
		{
			if (inventoryHand.HasItem())
			{
				Inventory.instance.DestroyItemInHand(id);
			}
		}

		public HandItem GetHandItem()
		{
			if (inventoryHand.currentItem == null)
			{
				return null;
			}
			return inventoryHand.currentItem.GetHandItem();
		}

		public void GrabTarget(Transform target, Vector3 worldspacePos)
		{
			lastHoldPosition = worldspacePos;
			holdTarget = target;
			holdPosition = holdTarget.InverseTransformPoint(worldspacePos);
			holdVelocity = Vector3.zero;
		}

		public void GrabHold(Transform target, Vector3 worldspacePos)
		{
			lastHoldPosition = worldspacePos;
			holdTarget = target;
			holdPosition = holdTarget.InverseTransformPoint(worldspacePos);
			holdVelocity = Vector3.zero;
			handhold = target.GetComponent<CL_Handhold>();
		}

		public void GrabHold(Transform target)
		{
			holdTarget = target;
			lastHoldPosition = holdTarget.TransformPoint(holdPosition);
			holdVelocity = Vector3.zero;
			handhold = target.GetComponent<CL_Handhold>();
		}

		public void OffsetHoldPosition(Vector3 offset)
		{
			Vector3 position = holdTarget.TransformPoint(holdPosition) + offset;
			holdPosition = holdTarget.InverseTransformPoint(position);
		}

		public void SetHoldPosition(Vector3 relativePosition)
		{
			holdPosition = relativePosition;
		}

		public void SetWorldHoldPosition(Vector3 position)
		{
			holdPosition = holdTarget.InverseTransformPoint(position);
		}

		public void OffsetLastHoldPosition(Vector3 offset)
		{
			lastHoldPosition += offset;
		}

		public Vector3 GetHoldPosition()
		{
			return holdPosition;
		}

		public Vector3 GetHoldWorldPosition()
		{
			if (holdTarget == null)
			{
				return handModel.position;
			}
			return holdTarget.TransformPoint(holdPosition);
		}

		public Vector3 GetVelocity()
		{
			if (holdTarget == null)
			{
				return Vector3.zero;
			}
			return holdVelocity;
		}

		public void SetHandOffset(Vector3 offset)
		{
			handSway.OffsetInitialPosition(offset);
		}

		internal bool CanRegenerate()
		{
			return regenWait <= 0f;
		}

		internal void SetRegenWait(float v)
		{
			regenWait = v;
		}

		public bool IsFree()
		{
			if (interactState != InteractType.none)
			{
				return false;
			}
			if (inventoryHand.HasItem())
			{
				return false;
			}
			return true;
		}

		public bool IsHolding()
		{
			if (interactState == InteractType.grab || interactState == InteractType.hanging)
			{
				return true;
			}
			return false;
		}

		public void SetCanInteract(bool b)
		{
			canInteract = b;
		}

		public bool CanInteract()
		{
			return canInteract;
		}

		internal Color GetStaminaDrainColor()
		{
			Color result = Color.red;
			if (currentCosmetics != null)
			{
				foreach (Cosmetic_HandItem currentCosmetic in currentCosmetics)
				{
					if (currentCosmetic.cosmeticData.useCustomStaminaColor)
					{
						result = currentCosmetic.GetCustomStaminaColor();
					}
				}
			}
			return result;
		}
	}

	[Serializable]
	public class PlayerBuff
	{
		public string name;

		public List<BuffContainer> currentBuffs;

		private Dictionary<string, BuffContainer.Buff> finalBuffs;

		public void Initialize()
		{
			finalBuffs = new Dictionary<string, BuffContainer.Buff>();
			currentBuffs = new List<BuffContainer>();
		}

		public void UpdateBuffs()
		{
			finalBuffs.Clear();
			for (int i = 0; i < currentBuffs.Count; i++)
			{
				bool flag = currentBuffs[i].Update();
				foreach (BuffContainer.Buff buff2 in currentBuffs[i].buffs)
				{
					if (!finalBuffs.ContainsKey(buff2.id))
					{
						BuffContainer.Buff buff = new BuffContainer.Buff();
						buff.id = buff2.id;
						buff.amount = 0f;
						finalBuffs.Add(buff2.id, buff);
					}
					finalBuffs[buff2.id].amount += buff2.amount * currentBuffs[i].GetMultiplier();
					DebugMenu.UpdateDebugText("buff" + buff2.id, "BUFF: " + buff2.id + " " + finalBuffs[buff2.id].amount);
				}
				if (flag)
				{
					currentBuffs.Remove(currentBuffs[i]);
					break;
				}
			}
		}

		public List<BuffContainer> GetBuffContainers(string id)
		{
			List<BuffContainer> list = new List<BuffContainer>();
			foreach (BuffContainer currentBuff in currentBuffs)
			{
				if (currentBuff.id == id)
				{
					list.Add(currentBuff);
				}
			}
			return list;
		}

		public BuffContainer GetBuffContainer(string id)
		{
			foreach (BuffContainer currentBuff in currentBuffs)
			{
				if (currentBuff.id == id)
				{
					return currentBuff;
				}
			}
			return null;
		}

		public void RemoveBuffContainer(string id)
		{
			bool flag = false;
			for (int num = currentBuffs.Count - 1; num >= 0; num--)
			{
				if (currentBuffs[num].id == id)
				{
					Debug.Log("Removing Buff: " + id);
					flag = true;
					foreach (BuffContainer.Buff buff in currentBuffs[num].buffs)
					{
						if (buff != null)
						{
							DebugMenu.DeleteDebugText("buff" + buff.id);
						}
					}
					currentBuffs.RemoveAt(num);
				}
			}
			if (!flag)
			{
				Debug.Log("Attempted to find buff: " + id + ",  Buff not found.");
			}
		}

		public void RemoveBuffContainer(BuffContainer b)
		{
			if (!currentBuffs.Contains(b))
			{
				return;
			}
			foreach (BuffContainer.Buff buff in b.buffs)
			{
				DebugMenu.DeleteDebugText("buff" + buff.id);
			}
			currentBuffs.Remove(b);
		}

		public bool HasBuffContainer(string id)
		{
			foreach (BuffContainer currentBuff in currentBuffs)
			{
				if (currentBuff.id == id)
				{
					return true;
				}
			}
			return false;
		}

		public float GetBuff(string id)
		{
			if (finalBuffs == null)
			{
				return 0f;
			}
			if (!finalBuffs.ContainsKey(id))
			{
				return 0f;
			}
			return finalBuffs[id].amount;
		}

		public void AddBuff(BuffContainer buffContainer)
		{
			currentBuffs.Add(buffContainer);
			foreach (BuffContainer.Buff buff in buffContainer.buffs)
			{
				if (buff.id == "food")
				{
					playerObject.AddGripStrength(buff.maxAmount);
				}
				else if (!finalBuffs.ContainsKey(buff.id))
				{
					new BuffContainer.Buff
					{
						id = buff.id,
						amount = 0f
					};
				}
			}
		}

		public void AddOrResetBuff(BuffContainer buffContainer)
		{
			foreach (BuffContainer currentBuff in currentBuffs)
			{
				if (currentBuff.id == buffContainer.id)
				{
					currentBuff.buffTime = 1f;
					currentBuff.loseRate = buffContainer.loseRate;
					return;
				}
			}
			AddBuff(buffContainer);
		}
	}

	[Serializable]
	public class SaveData
	{
		public List<Perk.PerkSaveData> perks;

		public List<BuffContainer> buffs;

		public Item[] inventory;

		public Item[] handInventory;

		public Vector3 positionRelativeToLevel;

		public Quaternion playerRotation;

		public Quaternion playerCameraRotation;

		public void SaveDataIntoClass(ENT_Player player)
		{
			perks = new List<Perk.PerkSaveData>();
			foreach (Perk perk in player.perks)
			{
				perks.Add(Perk.PerkSaveData.GetPerkSaveData(perk));
			}
			buffs = new List<BuffContainer>();
			foreach (BuffContainer currentBuff in player.curBuffs.currentBuffs)
			{
				buffs.Add(currentBuff);
			}
			player.inventory.RescanInventory();
			inventory = new Item[player.inventory.bagItems.Count];
			for (int i = 0; i < player.inventory.bagItems.Count; i++)
			{
				player.inventory.bagItems[i].Save();
				inventory[i] = player.inventory.bagItems[i].GetClone();
			}
			handInventory = new Item[2];
			if (player.inventory.itemHands[0].currentItem != null)
			{
				player.inventory.itemHands[0].currentItem.Save();
				handInventory[0] = player.inventory.itemHands[0].currentItem.GetClone();
			}
			if (player.inventory.itemHands[1].currentItem != null)
			{
				player.inventory.itemHands[1].currentItem.Save();
				handInventory[1] = player.inventory.itemHands[1].currentItem.GetClone();
			}
			if (WorldLoader.initialized)
			{
				Transform transform = WorldLoader.GetCurrentLevelFromBounds().level.transform;
				positionRelativeToLevel = transform.InverseTransformPoint(player.transform.position);
				playerRotation = Quaternion.Inverse(transform.rotation) * player.transform.rotation;
				playerCameraRotation = player.camTransform.localRotation;
			}
			else
			{
				playerRotation = player.transform.rotation;
				playerCameraRotation = player.camTransform.localRotation;
				positionRelativeToLevel = player.transform.position;
			}
		}

		public Item[] ProcessWipeInventory(ENT_Player player, Item[] inventory, CL_SaveManager.SaveState.SaveType type)
		{
			List<Item> list = new List<Item>();
			bool flag = false;
			if (type != CL_SaveManager.SaveState.SaveType.reset)
			{
				if (player.HasPerk("Perk_AnomalousBonds") && type == CL_SaveManager.SaveState.SaveType.disk)
				{
					player.inventory.ClearItemTagFromInventory("disk");
					list.AddRange(player.inventory.GetItems());
					Item[] array = inventory;
					for (int i = 0; i < array.Length; i++)
					{
						if (array[i].HasTag("hammer"))
						{
							flag = true;
							break;
						}
					}
					Debug.Log("Player Has Hammer: " + flag);
					if (!flag)
					{
						Item clone = CL_AssetManager.GetAssetGameObject("Item_Hammer").GetComponent<Item_Object>().itemData.GetClone();
						clone.bagPosition = new Vector3(0f, 0f, 1f);
						clone.bagRotation = Quaternion.LookRotation(-GetPlayer().transform.forward + Vector3.up * 0.5f) * Quaternion.LookRotation(clone.upDirection);
						list.Add(clone);
					}
					return list.ToArray();
				}
				List<Item> itemsByTag = player.inventory.GetItemsByTag("artifact");
				foreach (Item item2 in itemsByTag)
				{
					if (!item2.hasBeenDestroyed)
					{
						list.Add(item2);
					}
				}
				if (type != CL_SaveManager.SaveState.SaveType.disk && (itemsByTag == null || itemsByTag.Count == 0))
				{
					Item[] array = inventory;
					foreach (Item item in array)
					{
						if (item.HasTag("artifact"))
						{
							list.Add(item);
						}
					}
				}
			}
			flag = false;
			foreach (Item item3 in list)
			{
				foreach (string itemTag in item3.itemTags)
				{
					Debug.Log(itemTag);
				}
				if (item3.HasTag("hammer"))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				Debug.Log("Adding Hammer");
				Item clone2 = CL_AssetManager.GetAssetGameObject("Item_Hammer").GetComponent<Item_Object>().itemData.GetClone();
				clone2.bagPosition = new Vector3(0f, 0f, 1f);
				clone2.bagRotation = Quaternion.LookRotation(-GetPlayer().transform.forward + Vector3.up * 0.5f) * Quaternion.LookRotation(clone2.upDirection);
				list.Add(clone2);
			}
			return list.ToArray();
		}

		public void LoadDataIntoPlayer(ENT_Player player, bool loadInventory = true, bool loadPerks = false, bool loadBuffs = false, string type = "disk")
		{
			Debug.Log("Got Here");
			if (loadBuffs)
			{
				player.curBuffs.currentBuffs = buffs;
			}
			if (loadInventory)
			{
				Debug.Log("Got Here");
				player.inventory.RescanInventory();
				player.inventory.ClearInventory();
				Debug.Log("Clearing Inventory: " + player.inventory.bagItems.Count);
				List<Item> list = new List<Item>();
				for (int i = 0; i < inventory.Length; i++)
				{
					Debug.Log(inventory[i].itemName);
					inventory[i].Load();
					inventory[i].CopyNonDataFromItemAsset();
					list.Add(inventory[i].GetClone());
				}
				for (int j = 0; j < list.Count; j++)
				{
					Debug.Log(list[j].itemName);
				}
				player.inventory.RescanInventory();
				player.inventory.LoadItemsIntoBag(list);
				Debug.Log("Clearing Inventory 0: " + player.inventory.bagItems.Count);
				for (int k = 0; k < 2; k++)
				{
					if (handInventory[k] != null && handInventory[k].prefabName != "")
					{
						handInventory[k].Load();
						handInventory[k].CopyNonDataFromItemAsset();
						player.inventory.AddItemToHand(handInventory[k].GetClone(), player.hands[k]);
					}
				}
				Debug.Log("Clearing Inventory 0.5: " + player.inventory.bagItems.Count);
				player.inventory.RescanInventory();
				Debug.Log("Got Here");
			}
			Debug.Log("Clearing Inventory 1: " + player.inventory.bagItems.Count);
			player.Revive();
			Debug.Log("Got Here");
			if (loadPerks)
			{
				player.RemoveAllPerks();
				foreach (Perk.PerkSaveData perk2 in perks)
				{
					Perk perk = UnityEngine.Object.Instantiate(CL_AssetManager.GetPerkAsset(perk2.id));
					Perk.PerkSaveData.SetPerkSaveData(perk, perk2);
					player.AddPerk(perk, perk2.stackAmount);
				}
			}
			Debug.Log("Got Here");
			player.inventory.RescanInventory();
			Debug.Log("Data loaded into player");
			Debug.Log("Clearing Inventory 2: " + player.inventory.bagItems.Count);
		}
	}

	private CL_GameManager gMan;

	public CharacterController cCon;

	public Transform effectsRoot;

	private Dictionary<string, ParticleSystem> playerEffects = new Dictionary<string, ParticleSystem>();

	public static ENT_Player playerObject;

	private Inventory inventory;

	private float tick;

	[Header("Player stats")]
	public float speed = 1.5f;

	public float sprintSpeed = 2.5f;

	public float crouchSpeed = 0.75f;

	public float jumpHeight = 0.5f;

	public int extraJumps;

	private int extraJumpsRemaining;

	private float timeSinceJumpBoost;

	private bool sprinting;

	private bool crouching;

	private Vector3 vel;

	private Vector3 curVel;

	private Vector3 wishVel;

	[Space(10f)]
	public float standingHeight = 1.5f;

	public float crouchHeight = 0.75f;

	public float crouchTransitionDuration = 0.25f;

	private bool crouchPressed;

	private PlayerState playerState = PlayerState.airborne;

	private Vector2 inputAxis;

	public float gripStrengthTimer = 10f;

	private float gripStrengthLossRate = 1f;

	public float climbJumpDrain = 0.5f;

	[Header("Camera")]
	public Camera cam;

	public Camera inventoryCam;

	public Transform camTransform;

	public Transform invRoot;

	public Transform mainCamTarget;

	public CL_CameraControl camRoot;

	public float camMaxY = 88f;

	public float camMinY = -80f;

	private float curFOV = 90f;

	private float sprintFOV = 100f;

	private float camY;

	private float camSpeed = 1f;

	private float smoothedFOV = 90f;

	private float slowFOVAdjust;

	private float camSway;

	private Vector3 currentFixedCameraPosition;

	private Vector3 previousFixedCameraPosition;

	private Vector3 softParentPreviousOffset;

	private Vector3 lastFixedPlayerPosition;

	private Vector3 lastFixedPlayerParentedPosition;

	private Vector3 lastPlayerPosition;

	private Vector3 cameraRotationVelocity;

	public float headbob = 0.5f;

	public float sprintHeadbob = 0.5f;

	public float sprintHeadbobOffset;

	public float headbobFrequency = 5f;

	public float headbobSprintFrequency = 5f;

	public float headbobSprintSwayFrequency = 6f;

	public float headbobSprintSwayAmount = 0.6f;

	public float headbobSprintSwayOffset;

	private float bobTime;

	public ViewSway.ViewSwayParameters sprintViewSwayParameters = new ViewSway.ViewSwayParameters();

	public ViewSway.ViewSwayParameters itemViewSwayParameters = new ViewSway.ViewSwayParameters();

	public ViewSway.ViewSwayParameters airbornViewSwayParameters = new ViewSway.ViewSwayParameters();

	public ViewSway.ViewSwayParameters longFallViewSwayParameters = new ViewSway.ViewSwayParameters();

	public float dragCoefficient = 0.1f;

	public float frictionMultiplier = 50f;

	public float wallfrictionMultiplier = 10f;

	public float gravity = -9.81f;

	private float gravityMult = 1f;

	public float wallPushForce = 0.0001f;

	public float coyoteTime = 0.12f;

	private bool wasGrounded = true;

	private bool isGrounded;

	private float forceAirbornTime;

	private bool canJumpThisFrame = true;

	private bool isSliding;

	private float timeSinceGrounded;

	private float timeSinceSprinting;

	private Vector3 climbDir = Vector3.up;

	private Vector3 jumpDir = Vector3.up;

	private float hitTime;

	private bool grappled;

	private List<AIGameEntity.Grappler> grapplers = new List<AIGameEntity.Grappler>();

	private bool hasGravity = true;

	private Vector3 moveAxis = Vector3.zero;

	private Vector3 hitNormal;

	private bool hasHit;

	private ControllerColliderHit cConHit;

	private bool verticalSlide;

	[Space(10f)]
	public float slopeLimit = 45f;

	[Space(10f)]
	public float slopeMax = 89f;

	public float upSlopeLimit = 91f;

	public float slideFriction = 0.3f;

	public float slideSpeed = 0.3f;

	public float airControl = 0.3f;

	private Vector3 lastVel;

	private SoftParent softParent;

	private bool softParentHasUpdatedPosition;

	public LayerMask interactMask;

	public LayerMask inventoryItemMask;

	public LayerMask jumpMask;

	public LayerMask parentMask;

	public LayerMask stepMask;

	private bool interactRay;

	private bool mouseInteract;

	private bool paused;

	private bool moveLocked;

	private bool camLocked;

	private bool invLocked;

	private bool moveToLocked;

	private float holdDistance = 1.8f;

	[Space(10f)]
	public float interactDistance = 2f;

	public float propHangForce = 1f;

	public float grabForgive = 0.3f;

	private bool hasJumped;

	[Space(10f)]
	public Hand[] hands = new Hand[2]
	{
		new Hand(),
		new Hand()
	};

	[Space(10f)]
	private bool grabAnywhere;

	public CL_Handhold[] grabAnywhereFakeHandholds;

	private Vector3[] grabAnywherePosition = new Vector3[2];

	private Transform[] grabAnywhereHit = new Transform[2];

	[Header("UI")]
	public List<InteractionSprite> interactionSprites;

	public Dictionary<string, InteractionSprite> uiSpriteDict;

	private bool useInteractWhitelist;

	private List<string> interactWhitelist = new List<string>();

	public SpriteRenderer aimCircle;

	private float transitionTimer;

	private bool transitioning;

	public UT_AudioClipHandler clipHandler;

	public float softLandCutoff = 1.3f;

	public float mediumLandCutoff = 5f;

	public float heavyLandCutoff = 20f;

	[Space(10f)]
	public AudioSource windAudio;

	public float windAudioVelocityMultiplier;

	private bool fallingAudio;

	private List<AudioSource> audioChannels;

	[Space(10f)]
	public float footstepSpeed = 1f;

	public float footstepCrouchSpeed = 1f;

	public float footstepSprintSpeed = 1f;

	public List<Footsteps> footsteps;

	private Footsteps curFootstep;

	private RaycastHit curFootstepRaycast;

	private float footstepTime;

	private int lastFootstep = -1;

	[Header("Debug")]
	public bool noclip;

	private bool hideInv;

	private bool hideUI;

	private bool infiniteStamina;

	private bool godmode;

	private float curFallDistance;

	private bool falling;

	private float fallStartHeight;

	private float fallHurtTime;

	private float timeSinceLastHit;

	private string lastHitSource = "";

	private Vector3 cameraPosition;

	private Quaternion cameraRotation;

	private float poisonedHurtTime;

	public CapsuleCollider capsuleCollider;

	[Header("Buffs")]
	public PlayerBuff curBuffs;

	public List<Perk> perks;

	private List<Perk> oldPerks;

	public UI_Perk_Icon perkIconAsset;

	public Transform perkIconHolder;

	public Action _OnKill;

	private Coroutine currentMoveCoroutine;

	private Vector3 lastMoveToTarget;

	private float lastFrame;

	public Action<string> _OnEat;

	private void AchievementCheck()
	{
		if (CL_GameManager.gamemode.allowHeightAchievements)
		{
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 250f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_250_METERS", b: true);
			}
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 500f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_500_METERS", b: true);
			}
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 1000f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_1000_METERS", b: true);
			}
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 2000f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_2000_METERS", b: true);
			}
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 5000f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_5000_METERS", b: true);
			}
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 10000f)
			{
				CL_AchievementManager.SetAchievementValue("ACH_10000_METERS", b: true);
			}
		}
	}

	private void KillAchievements(string type)
	{
		switch (type)
		{
		case "steam":
			CL_AchievementManager.SetAchievementValue("ACH_STEAMDEATH", b: true);
			break;
		case "bloodbug":
			CL_AchievementManager.SetAchievementValue("ACH_BLOODBUGKILL", b: true);
			break;
		case "crushed":
			CL_AchievementManager.SetAchievementValue("ACH_CRUSHED", b: true);
			break;
		case "fan":
			CL_AchievementManager.SetAchievementValue("ACH_FANKILL", b: true);
			break;
		case "barnacle":
			CL_AchievementManager.SetAchievementValue("ACH_BARNACLED", b: true);
			break;
		case "teeth":
			CL_AchievementManager.SetAchievementValue("ACH_TEETHKILL", b: true);
			break;
		case "ventthing":
			CL_AchievementManager.SetAchievementValue("ACH_THINGKILL", b: true);
			break;
		}
	}

	private void MouseLook()
	{
		if (softParent.IsParented())
		{
			base.transform.rotation *= softParent.GetRotationalDifference();
		}
		if (!IsMoveLocked() || !IsInputLocked())
		{
			InterpolateCamera();
		}
		if (IsLocked())
		{
			return;
		}
		float num = camSpeed * ((float)SettingsManager.settings.mouseSensitivity * 2f);
		float num2 = 0f - InputManager.GetLookVector().y;
		if (SettingsManager.settings.invertY)
		{
			num2 = 0f - num2;
		}
		float num3 = camMaxY;
		if (hands[0].interactState == InteractType.grab || hands[1].interactState == InteractType.grab)
		{
			num3 -= 20f;
		}
		camY = Mathf.Clamp(camY + num2 * num, camMinY, num3);
		Vector3 vector = new Vector3(camY, InputManager.GetLookVector().x * num, camSway);
		Action<string, string> updateDebugText = DebugMenu.UpdateDebugText;
		Vector3 vector2 = cameraRotationVelocity;
		updateDebugText("rotationVelocity", "Rotation Velocity: " + vector2.ToString());
		vector += cameraRotationVelocity * Time.deltaTime;
		camY = vector.x;
		base.transform.rotation *= Quaternion.Euler(0f, vector.y, 0f);
		camTransform.localRotation = Quaternion.Euler(vector.x, 0f, vector.z);
		cameraRotationVelocity = Vector3.Lerp(cameraRotationVelocity, Vector3.zero, Time.deltaTime * 3f);
		if (!IsMoveLocked())
		{
			if (timeSinceGrounded < 0.2f)
			{
				bobTime += Time.deltaTime * Mathf.Clamp(cCon.velocity.magnitude * 0.5f, 0f, 1f);
				Vector3 localPosition = new Vector3(Mathf.Sin(bobTime * 6f) * 0.5f, Mathf.Cos(bobTime * 12f), 0f) * 0.03f * Mathf.Min(cCon.velocity.magnitude, 1f);
				camTransform.localPosition = localPosition;
			}
			else
			{
				camTransform.localPosition = Vector3.Lerp(camTransform.localPosition, Vector3.zero, Time.deltaTime * 4f);
			}
		}
		else
		{
			camTransform.localPosition = Vector3.Lerp(camTransform.localPosition, Vector3.zero, Time.deltaTime * 4f);
			cam.fieldOfView = smoothedFOV;
		}
		cameraPosition = camTransform.position;
		cameraRotation = camTransform.rotation;
		softParent.UpdateRotationInfo();
	}

	private void InterpolateCamera()
	{
		Vector3 vector = Vector3.zero;
		if (lastFixedPlayerPosition != base.transform.position)
		{
			vector = base.transform.position - lastFixedPlayerPosition;
			Action<string, string> updateDebugText = DebugMenu.UpdateDebugText;
			Vector3 vector2 = vector;
			updateDebugText("interpolationOffset", "Interpolation Offset: " + vector2.ToString());
		}
		float num = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
		if (1f / Time.deltaTime > 50f)
		{
			camRoot.transform.position = Vector3.Lerp(previousFixedCameraPosition, currentFixedCameraPosition, num) + (1f - num) * vector;
		}
		else
		{
			camRoot.transform.position = currentFixedCameraPosition;
		}
	}

	private void CreateCommands()
	{
		CommandConsole.AddCommand("noclip", Noclip);
		CommandConsole.AddCommand("kill", KillCommand, cheat: false);
		CommandConsole.AddCommand("addforcetoplayer", AddForceCommand);
		CommandConsole.AddCommand("infiniteStamina", InfiniteStaminaCommand);
		CommandConsole.AddCommand("addperk", AddPerk);
		CommandConsole.AddCommand("listperks", ListPerks);
		CommandConsole.AddCommand("godmode", GodMode);
		CommandConsole.AddCommand("hands-mobile", SetHandsToMobilePosition, cheat: false);
	}

	public void ListPerks(string[] args)
	{
		foreach (Perk perkAsset in CL_AssetManager.GetFullCombinedAssetDatabase().perkAssets)
		{
			CommandConsole.Log("Perk: " + perkAsset.id.ToLower());
		}
	}

	public void AddPerk(string[] args)
	{
		AddPerk(CL_AssetManager.GetPerkAsset(args[0]));
	}

	public void KillCommand(string[] args)
	{
		Kill();
	}

	public void AddForceCommand(string[] args)
	{
		AddForce(new Vector3(float.Parse(args[0]), float.Parse(args[1]), float.Parse(args[2])));
	}

	public void InfiniteStaminaCommand(string[] args)
	{
		if (args.Length == 0)
		{
			infiniteStamina = !infiniteStamina;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false/0/1).");
				return;
			}
			infiniteStamina = Convert.ToBoolean(args[0]);
		}
		CommandConsole.Log("Infinite Stamina set to " + infiniteStamina);
	}

	public void Noclip(string[] args)
	{
		if (args.Length == 0)
		{
			noclip = !noclip;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false/0/1).");
				return;
			}
			noclip = Convert.ToBoolean(args[0]);
		}
		CommandConsole.Log("Noclip set to " + noclip);
	}

	public void SetGodMode(bool b)
	{
		godmode = b;
	}

	public void GodMode(string[] args)
	{
		if (args.Length == 0)
		{
			godmode = !godmode;
			CommandConsole.Log("Godmode set to " + godmode);
		}
		else
		{
			godmode = Convert.ToBoolean(args[0]);
			CommandConsole.Log("Godmode set to " + godmode);
		}
	}

	internal void SetHandsToMobilePosition(string[] args)
	{
		float num = 0.12f;
		hands[0].SetHandOffset(Vector3.right * num);
		hands[1].SetHandOffset(Vector3.right * (0f - num));
		inventory.itemHands[0].handInventoryRoot.transform.localPosition += Vector3.right * num;
		inventory.itemHands[1].handInventoryRoot.transform.localPosition += Vector3.right * (0f - num);
	}

	public SoftParent GetSoftParent()
	{
		return softParent;
	}

	private void Awake()
	{
		playerObject = this;
		curBuffs = new PlayerBuff();
		curBuffs.Initialize();
		if (clipHandler != null)
		{
			clipHandler.Initialize();
			clipHandler.GetGroup("fatigue").GetSet("level").Play(0f);
		}
		GetInventory();
		_OnFireTick = (Action)Delegate.Combine(_OnFireTick, new Action(OnFireTick));
	}

	public override void Start()
	{
		base.Start();
		softParent = new SoftParent();
		softParent.Initialize(base.transform, null);
		softParent.lockAngles = new Vector3(0f, 1f, 0f);
		Cursor.lockState = CursorLockMode.Locked;
		gMan = GameObject.Find("GameManager").GetComponent<CL_GameManager>();
		audioChannels = new List<AudioSource> { GetComponent<AudioSource>() };
		for (int i = 0; i < 5; i++)
		{
			audioChannels.Add(base.gameObject.AddComponent<AudioSource>());
			audioChannels[audioChannels.Count - 1].volume = 0.5f;
			audioChannels[i].outputAudioMixerGroup = AudioManager.instance.gameMixer;
		}
		curFootstep = footsteps[0];
		Hand[] array = hands;
		foreach (Hand obj in array)
		{
			obj.gripStrength = gripStrengthTimer;
			obj.Initialize(this);
		}
		uiSpriteDict = new Dictionary<string, InteractionSprite>();
		foreach (InteractionSprite interactionSprite in interactionSprites)
		{
			uiSpriteDict.Add(interactionSprite.name, interactionSprite);
		}
		CreateCommands();
		CL_DebugView.SetCameraTarget(cam);
	}

	public override void Update()
	{
		base.Update();
	}

	private void FixedUpdate()
	{
		if (!IsLocked())
		{
			curFOV = Mathf.Clamp(curFOV + curBuffs.GetBuff("addFOV"), 60f, 140f);
			smoothedFOV = Mathf.Lerp(smoothedFOV, curFOV + slowFOVAdjust, Time.deltaTime * 5f);
			slowFOVAdjust = Mathf.Lerp(slowFOVAdjust, 0f, Time.deltaTime);
			curFOV = SettingsManager.settings.playerFOV;
			cam.fieldOfView = smoothedFOV;
		}
		if (IsMoveLocked())
		{
			previousFixedCameraPosition = currentFixedCameraPosition;
			currentFixedCameraPosition = mainCamTarget.position;
			lastFixedPlayerPosition = base.transform.position;
			if (softParent.IsParented())
			{
				lastFixedPlayerParentedPosition = softParent.GetParentPosition();
			}
		}
		else if (!isFrozen())
		{
			Hand[] array = hands;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].FixedUpdate();
			}
			Movement();
			lastFixedPlayerPosition = base.transform.position;
			if (softParent.IsParented())
			{
				lastFixedPlayerParentedPosition = softParent.GetParentPosition();
			}
			previousFixedCameraPosition = currentFixedCameraPosition;
			currentFixedCameraPosition = mainCamTarget.position;
			gMan.uiMan.SetVignetteTarget("hurt", 1f - health / maxHealth);
		}
	}

	private void LateUpdate()
	{
		DebugMenu.UpdateDebugText("visibility", "PLAYER VIS: " + GetVisibility());
		softParentHasUpdatedPosition = false;
		for (int num = perks.Count - 1; num >= 0; num--)
		{
			perks[num].Update();
		}
		CL_UIManager.instance.SetVignetteTarget("hidden", 1f - GetVisibility());
		if (gMan.isPaused)
		{
			windAudio.volume = Mathf.Lerp(windAudio.volume, 0f, Time.unscaledDeltaTime * 8f);
			return;
		}
		if (SettingsManager.settings.toggleCrouch)
		{
			if (InputManager.GetButton("Crouch").Down)
			{
				crouchPressed = !crouchPressed;
			}
		}
		else
		{
			crouchPressed = InputManager.GetButton("Crouch").Pressed;
		}
		if (!gMan.lockPlayer || !gMan.freecam)
		{
			if (Input.GetKeyDown(KeyCode.F2))
			{
				hideInv = !hideInv;
				inventoryCam.enabled = hideInv;
				gMan.uiMan.canvas.gameObject.SetActive(hideInv);
			}
			if (Input.GetKeyDown(KeyCode.F4))
			{
				hideUI = !hideUI;
				gMan.uiMan.canvas.gameObject.SetActive(hideUI);
			}
		}
		if (!isFrozen() && !gMan.lockPlayerInput)
		{
			LandingAudio();
			if (hitTime > 0f)
			{
				hitTime -= Time.deltaTime;
				DebugMenu.UpdateDebugText("hittime", "HITTIME: " + hitTime);
			}
			else
			{
				hitNormal = Vector3.zero;
				hasHit = false;
				climbDir = Vector3.up;
				jumpDir = Vector3.up;
			}
			sprintFOV = SettingsManager.settings.playerFOV + 15f;
			if (!camLocked)
			{
				MouseLook();
			}
			Actions();
			if (!dead)
			{
				health = Mathf.Clamp(health + Time.deltaTime * 0.15f, 0f, maxHealth);
			}
			if (tick <= 0f)
			{
				tick = 0.15f;
				SlowTick();
			}
			tick -= Time.deltaTime;
			curBuffs.UpdateBuffs();
			ApplyBuffEffects();
			PoisonCheck();
			if (grabAnywhereHit[0] != null)
			{
				grabAnywhereFakeHandholds[0].transform.position = grabAnywhereHit[0].TransformPoint(grabAnywherePosition[0]);
				grabAnywhereFakeHandholds[0].transform.rotation = quaternion.identity;
			}
			if (grabAnywhereHit[1] != null)
			{
				grabAnywhereFakeHandholds[1].transform.position = grabAnywhereHit[1].TransformPoint(grabAnywherePosition[1]);
				grabAnywhereFakeHandholds[1].transform.rotation = quaternion.identity;
			}
			lastVel = cCon.velocity;
			if (cCon.velocity.y < -2f && !dead && !gMan.IsReviving() && !IsHanging())
			{
				if (!falling)
				{
					fallStartHeight = gMan.GetPlayerCorrectedHeight();
					falling = true;
				}
				float num2 = (curFallDistance = Mathf.Max(fallStartHeight - gMan.GetPlayerCorrectedHeight(), 0f));
				DebugMenu.UpdateDebugText("falldistance", "Fall Distance: " + num2);
				if (num2 > 50f && !noclip)
				{
					if (fallHurtTime > 0f)
					{
						fallHurtTime -= Time.deltaTime;
					}
					else
					{
						fallHurtTime = 1f;
						Damage(0.5f, "falling");
					}
					camRoot.ShakeCamera(0.1f * Time.deltaTime);
				}
				else
				{
					fallHurtTime = 0f;
				}
				if (Mathf.Abs(gMan.GetPlayerCorrectedHeight() - fallStartHeight) > 75f)
				{
					CL_AchievementManager.SetAchievementValue("ACH_LONGFALL", b: true);
				}
			}
			else
			{
				if (falling)
				{
					float num3 = Mathf.Max(fallStartHeight - gMan.GetPlayerCorrectedHeight(), 0f);
					if (num3 > 50f)
					{
						Damage(Mathf.Ceil((num3 - 60f) / 15f) + 1f, "falling");
					}
				}
				DebugMenu.UpdateDebugText("falldistance", "Fall Distance: 0");
				falling = false;
				curFallDistance = 0f;
			}
			timeSinceLastHit += Time.deltaTime;
			DebugMenu.UpdateDebugText("lasthittime", "<color=red>Time Since Last Hit: " + timeSinceLastHit);
		}
		SoftParentWait();
	}

	private void SlowTick()
	{
		curFootstep = GetFootstepMaterial();
		AchievementCheck();
		if (grapplers != null && grapplers.Count > 0)
		{
			for (int num = grapplers.Count - 1; num >= 0; num--)
			{
			}
		}
	}

	private void SoftParentWait()
	{
		StartCoroutine(WaitFunc());
		IEnumerator WaitFunc()
		{
			if (softParent.IsParented())
			{
				Vector3 vector = base.transform.position - lastPlayerPosition;
				Action<string, string> updateDebugText = DebugMenu.UpdateDebugText;
				Vector3 vector2 = vector;
				updateDebugText("trueChangeVector", "True Change Vector : " + vector2.ToString());
				base.transform.position += softParent.GetPositionDeltaWorldDifference();
				lastFixedPlayerPosition += softParent.GetPositionDeltaWorldDifference();
				currentFixedCameraPosition += softParent.GetPositionDeltaWorldDifference();
				previousFixedCameraPosition += softParent.GetPositionDeltaWorldDifference();
				softParent.UpdatePositionInfo();
				softParent.UpdateRotationInfo();
			}
			lastPlayerPosition = base.transform.position;
			yield return new WaitForEndOfFrame();
		}
	}

	private void WindSound()
	{
		if (!dead)
		{
			windAudio.volume = Mathf.Lerp(windAudio.volume, Mathf.Max((0f - cCon.velocity.y - 2f) * windAudioVelocityMultiplier, 0f), Time.fixedDeltaTime * 5f);
			if (cCon.velocity.y < -2f && !fallingAudio)
			{
				fallingAudio = true;
				windAudio.Play();
			}
			else if (fallingAudio && isGrounded && !isSliding)
			{
				fallingAudio = false;
			}
		}
	}

	private void AimCircle(InteractHit hit, Hand curhand)
	{
		if (curhand.GetHandItem() != null && curhand.inventoryHand.currentItem.handItemAsset.ShowAimCircle())
		{
			RaycastHit aimCircleHit = curhand.inventoryHand.currentItem.handItemAsset.GetAimCircleHit();
			if (CL_UIManager.debug)
			{
				CL_DebugView.draw.SphereOutline(aimCircleHit.point, 0.3f);
			}
			aimCircle.gameObject.SetActive(value: true);
			aimCircle.transform.position = aimCircleHit.point + aimCircleHit.normal * 0.01f;
			aimCircle.transform.rotation = Quaternion.LookRotation(aimCircleHit.normal);
		}
	}

	public override bool Damage(float amount, string type)
	{
		if (godmode)
		{
			return false;
		}
		type = type.ToLower();
		lastHitSource = type;
		CL_CameraControl.Shake(0.1f);
		timeSinceLastHit = 0f;
		gMan.uiMan.Hurt();
		amount *= 1f - Mathf.Clamp(curBuffs.GetBuff("damageResist"), 0f, 0.9f);
		amount *= 1f + curBuffs.GetBuff("damageMult");
		if ((type == "teeth" || type == "phage") && health - amount <= 0f)
		{
			return true;
		}
		if (type.ToLower() == "bloodbug" || type.ToLower() == "gasbag" || type.ToLower() == "turret" || type == "steam" || type == "sturge")
		{
			float buff = curBuffs.GetBuff("gripResist");
			if (UnityEngine.Random.value > buff)
			{
				DropHang();
			}
		}
		if (type == "rebarexplosion")
		{
			CL_AchievementManager.SetAchievementValue("ACH_ROCKETJUMP", b: true);
		}
		switch (type)
		{
		case "steam":
		case "heat":
		{
			clipHandler.GetGroup("player").GetSet("hurt-heat").Play(1f, audioChannels[1]);
			Hand[] array = hands;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].ShakeHand(0.05f);
			}
			break;
		}
		case "falling":
			clipHandler.GetGroup("player").GetSet("hurt-falling").Play(1f, audioChannels[1]);
			break;
		default:
			if (SettingsManager.settings.voice == 1)
			{
				clipHandler.GetGroup("player").GetSet("hurt").Play(1f, audioChannels[1]);
			}
			else
			{
				clipHandler.GetGroup("player").GetSet("fem-hurt").Play(1f, audioChannels[1]);
			}
			break;
		case "poison":
			break;
		}
		if (type.ToLower() == "nonlethal")
		{
			clipHandler.GetGroup("movement").GetSet("fem-land-heavy").Play(1f, audioChannels[1]);
			return false;
		}
		if (base.Damage(amount, type))
		{
			cCon.enabled = false;
			return true;
		}
		return false;
	}

	public void Revive()
	{
		dead = false;
		windAudio.Play();
		cCon.enabled = true;
		inventoryCam.gameObject.SetActive(value: true);
		vel = Vector3.zero;
		health = maxHealth;
		grappled = false;
		gravityMult = 1f;
		falling = false;
		DropHang();
		UnLock();
		inventory.RescanInventory();
	}

	public override void Kill(string type = "")
	{
		if (!dead && !gMan.IsReviving() && !godmode)
		{
			dead = true;
			type = type.ToLower();
			Debug.Log("The Player has died.");
			StashItemsInHand();
			if (_OnKill != null)
			{
				_OnKill();
			}
			if (type == "deathfloor" && timeSinceLastHit < 3f)
			{
				Debug.Log(lastHitSource);
			}
			else
			{
				lastHitSource = type;
			}
			windAudio.Stop();
			cCon.enabled = false;
			inventoryCam.gameObject.SetActive(value: false);
			vel = Vector3.zero;
			KillAchievements(lastHitSource);
			base.Kill();
			DropHang();
			gMan.Die(type);
		}
	}

	public void KillEffects(string type)
	{
		if (type == "falling")
		{
			clipHandler.GetGroup("player").GetSet("death-splatter").Play(1f);
		}
		clipHandler.GetGroup("player").GetSet("death").Play(1f);
		dead = true;
	}

	private void PoisonCheck()
	{
		float buff = curBuffs.GetBuff("poisoned");
		if (!(buff > 0f))
		{
			return;
		}
		float num = 5f + curBuffs.GetBuff("poisonTimer");
		float buff2 = curBuffs.GetBuff("poisonDamage");
		float buff3 = curBuffs.GetBuff("poisonStaminaDamage");
		bool flag = curBuffs.GetBuff("poisonDropHands") > UnityEngine.Random.value;
		poisonedHurtTime -= Time.deltaTime;
		if (!(poisonedHurtTime <= 0f))
		{
			return;
		}
		poisonedHurtTime = num;
		if (buff2 > 0f)
		{
			Damage(buff, "poison");
		}
		if (buff3 > 0f)
		{
			AddGripStrength(0f - buff3);
		}
		if (flag)
		{
			if (IsHanging())
			{
				camRoot.ShakeCamera(0.08f);
			}
			DropHang();
		}
		camRoot.ShakeCamera(0.05f);
		if (SettingsManager.settings.voice == 1)
		{
			clipHandler.GetGroup("player").GetSet("cough").Play(1f, audioChannels[1]);
		}
		else
		{
			clipHandler.GetGroup("player").GetSet("fem-cough").Play(1f, audioChannels[1]);
		}
	}

	private void OnControllerColliderHit(ControllerColliderHit hit)
	{
		hitNormal = hit.normal;
		hasHit = true;
		cConHit = hit;
		hitTime = 0.1f;
		float num = Vector3.Angle(Vector3.up, hitNormal);
		if (Vector3.Dot(vel.normalized, hitNormal) <= 0f && num > slopeLimit)
		{
			Vector3 vector = Vector3.ProjectOnPlane(vel, hitNormal);
			vel = vector;
			verticalSlide = true;
		}
	}

	private void OnFireTick()
	{
		if (UnityEngine.Random.value > 0.5f)
		{
			DropHang();
		}
	}

	public static ENT_Player GetPlayer()
	{
		if (playerObject == null)
		{
			GameObject gameObject = GameObject.Find("ENT_Player");
			if (gameObject == null)
			{
				return null;
			}
			playerObject = gameObject.GetComponent<ENT_Player>();
		}
		return playerObject;
	}

	public static Inventory GetInventory()
	{
		if (playerObject == null)
		{
			GetPlayer();
		}
		if (playerObject.inventory == null)
		{
			playerObject.inventory = playerObject.gameObject.GetComponent<Inventory>();
			playerObject.inventory.Initialize(playerObject);
			Debug.Log("Initializing Inventory");
			return playerObject.inventory;
		}
		return playerObject.inventory;
	}

	public Vector3 GetCameraTargetPosition()
	{
		return cameraPosition;
	}

	public Quaternion GetCameraTargetRotation()
	{
		return cameraRotation;
	}

	public float GetCurrentFOV()
	{
		return curFOV;
	}

	private bool CanUncrouch()
	{
		Vector3 vector = base.transform.position + cCon.center + Vector3.up * (crouchHeight / 2f);
		Vector3 end = vector + Vector3.up * (standingHeight - crouchHeight);
		float radius = cCon.radius * 0.9f;
		bool flag = Physics.CheckCapsule(vector, end, radius, jumpMask);
		if (gMan.lockPlayer)
		{
			return false;
		}
		return !flag;
	}

	private IEnumerator ChangeHeight(float targetHeight)
	{
		float elapsedTime = 0f;
		float currentHeight = cCon.height;
		while (elapsedTime < crouchTransitionDuration)
		{
			elapsedTime += Time.deltaTime;
			float t = elapsedTime / crouchTransitionDuration;
			float num = Mathf.Lerp(currentHeight, targetHeight, t);
			_ = cCon.height;
			cCon.height = num;
			cCon.center = Vector3.up * (num - standingHeight) * 0.5f;
			_ = targetHeight / standingHeight;
			mainCamTarget.localPosition = Vector3.Lerp(mainCamTarget.localPosition, new Vector3(0f, 0.45f + (num - standingHeight), 0f), t);
			yield return null;
		}
	}

	public Vector3 GetControllerPosition()
	{
		return base.transform.TransformPoint(cCon.center);
	}

	public void SetGravityMult(float g)
	{
		gravityMult = g;
	}

	public static bool IsNullOrDestroyed(object obj)
	{
		return obj?.Equals(null) ?? true;
	}

	public bool IsLocked()
	{
		if (!camLocked)
		{
			return isFrozen();
		}
		return true;
	}

	public bool IsMoveLocked()
	{
		if (!isFrozen() && !moveLocked && !gMan.lockPlayer && !gMan.IsReviving())
		{
			return moveToLocked;
		}
		return true;
	}

	public bool IsInputLocked()
	{
		if (!isFrozen())
		{
			return gMan.lockPlayerInput;
		}
		return true;
	}

	public bool isFrozen()
	{
		if (!paused && !gMan.freecam && !dead)
		{
			return gMan.isPaused;
		}
		return true;
	}

	public bool IsInventoryLocked()
	{
		return invLocked;
	}

	public void FOVShock(float s, bool slow = false)
	{
		if (slow)
		{
			if (s >= 0f)
			{
				slowFOVAdjust = Mathf.Max(slowFOVAdjust, s);
			}
			else
			{
				slowFOVAdjust = Mathf.Min(slowFOVAdjust, s);
			}
		}
		else
		{
			smoothedFOV += s;
		}
	}

	public void SetFOVShock(float s, bool slow = false)
	{
		if (slow)
		{
			if (s >= 0f)
			{
				slowFOVAdjust = Mathf.Max(slowFOVAdjust, s);
			}
			else
			{
				slowFOVAdjust = Mathf.Min(slowFOVAdjust, s);
			}
		}
		else
		{
			smoothedFOV = s;
		}
	}

	public void LockCamera()
	{
		camLocked = true;
	}

	public void UnlockCamera()
	{
		camLocked = false;
		mouseInteract = true;
		vel = Vector3.zero;
	}

	public void Lock()
	{
		mouseInteract = false;
		camLocked = true;
		moveLocked = true;
		Cursor.lockState = CursorLockMode.Locked;
		invLocked = true;
		vel = Vector3.zero;
	}

	public void UnLock()
	{
		mouseInteract = true;
		camLocked = false;
		moveLocked = false;
		invLocked = false;
		Cursor.lockState = CursorLockMode.Locked;
	}

	public void LockMovementInput()
	{
		moveLocked = true;
		Cursor.lockState = CursorLockMode.Locked;
	}

	internal override void ClampVelocityToAxis(Vector3 up)
	{
		vel = Vector3.ProjectOnPlane(vel, up);
		isGrounded = false;
		lastVel = vel;
		cCon.Move(-cCon.velocity * Time.fixedDeltaTime);
	}

	public override void SetDirectionalForce(Vector3 v)
	{
		ClampVelocityToAxis(v);
		canJumpThisFrame = false;
		forceAirbornTime = 0.05f;
		AddForce(v);
	}

	public override void AddForce(Vector3 v, string source = "")
	{
		switch (source)
		{
		case "hazard":
		case "denizen":
		case "projectile":
			v /= 1f + curBuffs.GetBuff("knockbackResist");
			break;
		}
		v /= 10f;
		vel += v;
		if (v.y > 0.05f)
		{
			isGrounded = false;
			forceAirbornTime = 0.05f;
		}
	}

	public override void AddForce(Vector3 v, float maxVel, string source = "", float maxVelScale = 0f)
	{
		switch (source)
		{
		case "hazard":
		case "denizen":
		case "projectile":
			v /= 1f + curBuffs.GetBuff("knockbackResist");
			break;
		}
		v /= 10f;
		float magnitude = Vector3.Project(vel + v, v).magnitude;
		float num = 1f;
		if (!(magnitude < maxVel))
		{
			Vector3.Dot(vel.normalized, v.normalized);
			_ = 0f;
		}
		if (magnitude > maxVel)
		{
			num = maxVelScale;
		}
		Vector3 vector = vel + v * num;
		vel = vector;
		cCon.Move(v * num);
		if (v.y > 0.05f)
		{
			isGrounded = false;
			forceAirbornTime = 0.05f;
		}
	}

	public override void AddForceAtPosition(Vector3 v, Vector3 p, string source = "")
	{
		AddForce(v);
	}

	public void AddRotationVelocity(Vector3 v)
	{
		cameraRotationVelocity += v;
	}

	public Vector3 GetCurrentPlayerRotation()
	{
		Vector3 eulerAngles = camTransform.localRotation.eulerAngles;
		eulerAngles.x = camY;
		eulerAngles.y = base.transform.rotation.eulerAngles.y;
		return eulerAngles;
	}

	public void SetPlayerRotation(Vector3 eulerRot)
	{
		base.transform.rotation = Quaternion.Euler(0f, eulerRot.y, 0f);
		camTransform.localRotation = Quaternion.Euler(eulerRot.x, 0f, eulerRot.z);
		camY = eulerRot.x;
	}

	public void RotatePlayerTowardsRotation(Vector3 target, float speed)
	{
		Vector3 vector = target - GetCurrentPlayerRotation();
		AddRotationVelocity(vector * speed);
	}

	public override void TonguePull(Vector3 v)
	{
		base.TonguePull(v);
		grappled = true;
		Vector3 vector = new Vector3(InputManager.GetVector("Move").vector.x, InputManager.GetVector("Move").vector.y);
		v += base.transform.forward * vector.y * Time.deltaTime * 0.01f;
		v += base.transform.right * vector.x * Time.deltaTime * 0.01f;
		if (v.y > 0f && cCon.isGrounded)
		{
			vel += Vector3.up * 0.01f;
		}
		if (v.y > 0f)
		{
			v.y *= 2f;
		}
		vel += v;
		cCon.Move(v);
	}

	public override void Teleport(Vector3 pos)
	{
		ClearGrapple();
		base.Teleport(pos);
		if (softParent != null)
		{
			softParent.Unparent();
		}
	}

	public override void Teleport(Vector3 pos, Quaternion rot, bool keepVelocity = false)
	{
		ClearGrapple();
		DropHang();
		if (cCon.enabled)
		{
			cCon.enabled = false;
			falling = false;
			base.Teleport(pos, rot);
			fallStartHeight = pos.y;
			cCon.enabled = true;
		}
		else
		{
			base.Teleport(pos, rot);
			fallStartHeight = pos.y;
			falling = false;
		}
		if (!keepVelocity)
		{
			vel = Vector3.zero;
			lastVel = Vector3.zero;
			lastFixedPlayerPosition = base.transform.position;
			lastPlayerPosition = base.transform.position;
		}
		if (softParent != null)
		{
			softParent.Unparent();
		}
	}

	public void MoveTo(Vector3 targetPos, float moveTime, float velMult = 10f)
	{
		float curTime;
		Vector3 startPos;
		if (Time.fixedTime != lastFrame)
		{
			lastFrame = Time.fixedTime;
			moveToLocked = true;
			if (currentMoveCoroutine != null)
			{
				StopCoroutine(currentMoveCoroutine);
			}
			curTime = moveTime;
			startPos = base.transform.position;
			lastMoveToTarget = targetPos;
			currentMoveCoroutine = StartCoroutine(MovePlayerTo());
		}
		IEnumerator MovePlayerTo()
		{
			while (curTime > 0f)
			{
				Vector3 vector = targetPos - base.transform.position;
				base.transform.position = Vector3.Lerp(startPos, targetPos, 1f - curTime / moveTime);
				curTime -= Time.deltaTime;
				vel = vector * Time.fixedDeltaTime * velMult;
				if (curTime > 0f)
				{
					yield return null;
				}
			}
			moveToLocked = false;
		}
	}

	public bool IsGrounded(bool includeCoyoteTime = false)
	{
		if (includeCoyoteTime)
		{
			if (!(timeSinceGrounded < coyoteTime))
			{
				return isGrounded;
			}
			return true;
		}
		return isGrounded;
	}

	public void SetGrappled(bool b, AIGameEntity.Grappler grappler = null)
	{
		grappled = b;
		if (grappler != null)
		{
			if (b && !grapplers.Contains(grappler))
			{
				grapplers.Add(grappler);
			}
			else if (!b && grapplers.Contains(grappler))
			{
				grapplers.Remove(grappler);
			}
		}
	}

	public void ClearGrapple()
	{
		for (int num = grapplers.Count - 1; num >= 0; num--)
		{
			if (grapplers[num] != null)
			{
				grapplers[num].ReleaseGrapple();
			}
			else
			{
				grapplers.RemoveAt(num);
			}
		}
	}

	public void SetGravity(bool b)
	{
		hasGravity = b;
	}

	public void FreezeInputForTime(float f)
	{
		StartCoroutine(FreezeCoroutine(f));
		IEnumerator FreezeCoroutine(float seconds)
		{
			LockMovementInput();
			yield return new WaitForSeconds(seconds);
			UnLock();
		}
	}

	public void FreezeInputForFrame()
	{
		StartCoroutine(FreezeCoroutine());
		static IEnumerator FreezeCoroutine()
		{
			InputManager.DeactivateMap(0);
			yield return null;
			InputManager.ActivateMap(0);
		}
	}

	public float GetCurrentFallDistance()
	{
		return curFallDistance;
	}

	public string GetLastHitSource()
	{
		return lastHitSource;
	}

	public static Vector3 MostYFacingPerpendicular(Vector3 inputVector)
	{
		inputVector.Normalize();
		return Vector3.ProjectOnPlane(Vector3.up, inputVector).normalized;
	}

	internal void StashItemsInHand(bool force = false)
	{
		inventory.DropItemFromHand(inventory.inventoryCenterLocator.position, 0, addtoInventory: true, force);
		inventory.DropItemFromHand(inventory.inventoryCenterLocator.position, 1, addtoInventory: true, force);
	}

	private bool IsSprintHeld()
	{
		if (((InputManager.GetButton("Sprint").Pressed && !SettingsManager.settings.alwaysSprint) || (SettingsManager.settings.alwaysSprint && !InputManager.GetButton("Sprint").Pressed)) && inputAxis.magnitude > 0.8f)
		{
			return !crouching;
		}
		return false;
	}

	internal void SetCrouched(bool v)
	{
		crouching = true;
		cCon.height = crouchHeight;
	}

	public bool IsCrouching()
	{
		return crouching;
	}

	public bool IsSprinting()
	{
		return sprinting;
	}

	public bool IsInFullSprint()
	{
		if (sprinting && timeSinceSprinting > 0.1f)
		{
			return timeSinceGrounded < 0.1f;
		}
		return false;
	}

	public override void OffsetEntity(float amount)
	{
		base.OffsetEntity(amount);
		Hand[] array = hands;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].OffsetLastHoldPosition(Vector3.up * amount);
		}
	}

	public void SetInteractWhitelist(List<string> whitelistTags)
	{
		interactWhitelist = whitelistTags;
		useInteractWhitelist = true;
	}

	public void StopInteractWhitelist()
	{
		useInteractWhitelist = false;
	}

	public bool IsHanging()
	{
		bool result = false;
		Hand[] array = hands;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].interactState == InteractType.hanging)
			{
				result = true;
			}
		}
		return result;
	}

	public void DropHang(float grabCooldown = 0.1f, float gripStrengthLoss = 1f, bool cooldownOnlyOnHangingHands = false, string stopInteractType = "drop")
	{
		Hand[] array = hands;
		foreach (Hand hand in array)
		{
			if (hand.interactState == InteractType.hanging)
			{
				StopInteraction(hand.id, stopInteractType);
				hand.gripStrength -= gripStrengthLoss / (curBuffs.GetBuff("addGripStrength") + 1f);
				if (cooldownOnlyOnHangingHands && hand.grabWait < grabCooldown)
				{
					hand.grabWait = grabCooldown;
				}
			}
			if (!cooldownOnlyOnHangingHands && hand.grabWait < grabCooldown)
			{
				hand.grabWait = grabCooldown;
			}
			hand.uiInteract.gameObject.SetActive(value: false);
		}
	}

	internal void DropEverything(bool destroyItems = true, float dropTime = 5f)
	{
		DropHang(dropTime);
		Hand[] array = hands;
		foreach (Hand hand in array)
		{
			if (destroyItems)
			{
				hand.DestroyItem();
			}
			else
			{
				hand.DropItem();
			}
			hand.uiInteract.gameObject.SetActive(value: false);
		}
	}

	public override float GetVisibility()
	{
		float num = base.GetVisibility();
		if (crouching)
		{
			num = ((!IsGrounded()) ? (num * 0.5f) : (num * 0.25f));
		}
		return num;
	}

	public static bool CanHoldItems()
	{
		return !OS_Manager.IsAnyComputerInUse();
	}

	private void FootstepAudio(Vector3 moveAxis, float curSpeed)
	{
		if (!(moveAxis.magnitude > 0.5f) || !(timeSinceGrounded < 0.2f))
		{
			return;
		}
		footstepTime -= Mathf.Max(curSpeed, 1.2f) * Time.deltaTime;
		if (footstepTime <= 0f)
		{
			int num;
			for (num = UnityEngine.Random.Range(0, curFootstep.audio.Count); num == lastFootstep; num = UnityEngine.Random.Range(0, curFootstep.audio.Count))
			{
			}
			lastFootstep = num;
			AudioManager.PlaySound(curFootstep.audio[num], base.transform.position, curFootstep.volume, UnityEngine.Random.Range(curFootstep.minPitch, curFootstep.maxPitch), 0f);
			AudioManager.PlayListenedSound("footstep", base.transform.position, curFootstep.volume * 5f);
			if (crouching)
			{
				footstepTime = footstepCrouchSpeed;
			}
			else if (sprinting)
			{
				footstepTime = footstepSprintSpeed;
			}
			else
			{
				footstepTime = footstepSpeed;
			}
		}
	}

	private Footsteps GetFootstepMaterial()
	{
		Footsteps result = footsteps[0];
		if (Physics.SphereCast(base.transform.position, cCon.radius * 0.8f, -base.transform.up, out var hitInfo, cCon.height + 0.5f, stepMask))
		{
			Collider collider = hitInfo.collider;
			curFootstepRaycast = hitInfo;
			if (collider == null)
			{
				return result;
			}
			ObjectMaterial component = collider.GetComponent<ObjectMaterial>();
			DebugMenu.UpdateDebugText("footstepmaterial", "Footstep Material: " + footsteps[0].name);
			if (component == null)
			{
				return footsteps[0];
			}
			for (int i = 0; i < footsteps.Count; i++)
			{
				if (footsteps[i].material == component.GetMaterialType())
				{
					DebugMenu.UpdateDebugText("footstepmaterial", "Footstep Material: " + footsteps[i].name);
					return footsteps[i];
				}
			}
		}
		return result;
	}

	private void LandingAudio()
	{
		if (IsHanging() && timeSinceGrounded > 0.2f && cCon.isGrounded)
		{
			clipHandler.GetGroup("movement").GetSet("mantle").Play(1f, audioChannels[1]);
		}
		else
		{
			if (wasGrounded == cCon.isGrounded || isSliding)
			{
				return;
			}
			curFootstep = GetFootstepMaterial();
			if (cCon.isGrounded && lastVel.y < 0f - softLandCutoff && (timeSinceGrounded > 0.2f || IsHanging()) && !dead)
			{
				if (curFootstep.useLandingAudio)
				{
					clipHandler.GetGroup("movement").GetSet("land-heavy").PlaySound(curFootstep.landingAudioVolume, curFootstep.landingAudio[UnityEngine.Random.Range(0, curFootstep.landingAudio.Count)]);
					if (curFootstep.landingEffect != null)
					{
						if (!playerEffects.ContainsKey(curFootstep.landingEffect.name))
						{
							playerEffects.Add(curFootstep.landingEffect.name, UnityEngine.Object.Instantiate(curFootstep.landingEffect, curFootstepRaycast.point, Quaternion.identity, effectsRoot));
						}
						ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
						{
							position = curFootstepRaycast.point,
							applyShapeToPosition = true
						};
						playerEffects[curFootstep.landingEffect.name].Emit(emitParams, 20);
					}
				}
				else if (lastVel.y < 0f - heavyLandCutoff)
				{
					if (SettingsManager.settings.voice == 1)
					{
						clipHandler.GetGroup("movement").GetSet("land-heavy").Play(1f, audioChannels[1]);
					}
					else
					{
						clipHandler.GetGroup("movement").GetSet("fem-land-heavy").Play(1f, audioChannels[1]);
					}
					CL_CameraControl.Shake(0.05f);
					ViewSway.RecieveGlobalImpulse(Vector3.down * 0.5f);
				}
				else if (lastVel.y < 0f - mediumLandCutoff)
				{
					clipHandler.GetGroup("movement").GetSet("land-medium").Play(1f, audioChannels[1]);
					CL_CameraControl.Shake(0.01f);
					ViewSway.RecieveGlobalImpulse(Vector3.down * 0.3f);
				}
				else
				{
					clipHandler.GetGroup("movement").GetSet("land-soft").Play(1f, audioChannels[1]);
					ViewSway.RecieveGlobalImpulse(Vector3.down * 0.12f);
				}
			}
			wasGrounded = cCon.isGrounded;
		}
	}

	public void AddGripStrength(float amount, bool onlyToGrabbingHands = false, bool food = false)
	{
		Hand[] array = hands;
		foreach (Hand hand in array)
		{
			if (!onlyToGrabbingHands || hand.interactState == InteractType.hanging)
			{
				hand.AddGripStrength(amount);
			}
		}
	}

	public void OnEat(string type)
	{
		_OnEat?.Invoke(type);
	}

	public float GetLowestGripStrength()
	{
		float num = gripStrengthTimer;
		Hand[] array = hands;
		foreach (Hand hand in array)
		{
			num = Mathf.Min(num, hand.gripStrength);
		}
		return num;
	}

	public void SetHandsWait(float w)
	{
		Hand[] array = hands;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetHandWait(w);
		}
	}

	public float GetCurrentGripStrengthTimer()
	{
		return gripStrengthTimer * (1f + curBuffs.GetBuff("addStamina")) - curBuffs.GetBuff("limitGripStrength") * gripStrengthTimer;
	}

	public bool AreHandsFree()
	{
		Hand[] array = hands;
		for (int i = 0; i < array.Length; i++)
		{
			if (!array[i].IsFree())
			{
				return false;
			}
		}
		return true;
	}

	private void Actions()
	{
		Physics.queriesHitBackfaces = false;
		if (hands[0].interactState == InteractType.hanging && hands[1].interactState == InteractType.hanging)
		{
			gripStrengthLossRate = 0.5f;
		}
		else
		{
			gripStrengthLossRate = 1f;
		}
		aimCircle.gameObject.SetActive(value: false);
		if (!gMan.isPaused)
		{
			InteractCheck(0);
			InteractCheck(1);
		}
		UT_AudioClipHandler.AudioSet set = clipHandler.GetGroup("fatigue").GetSet("level");
		if (IsHanging())
		{
			set.SetVolume(Mathf.Lerp(set.GetCurrentVolume(), (1f - GetLowestGripStrength() / gripStrengthTimer - 0.5f) * 2f * set.maxVolume, Time.deltaTime * 3f));
		}
		else
		{
			set.SetVolume(Mathf.Lerp(set.GetCurrentVolume(), 0f, Time.deltaTime * 3f));
		}
	}

	private void InteractCheck(int hand)
	{
		Hand hand2 = hands[hand];
		if (hand2.lockHand)
		{
			return;
		}
		if (camLocked)
		{
			hand2.HideInteractionSprite();
		}
		Vector3 vector = base.transform.right * 2f * hand - base.transform.right;
		if (hand2.memoryTime > 0f)
		{
			hand2.memoryTime -= Time.deltaTime;
		}
		if (hand2.grabWait >= 0f)
		{
			hand2.grabWait -= Time.deltaTime;
		}
		bool flag = hand2.CanInteract();
		string text = "";
		if (hand2.inventoryHand.currentItem != null)
		{
			if (hand2.inventoryHand.currentItem.interactType != Item.InteractType.none)
			{
				text += "Item Has Interactor";
				flag = true;
			}
			else
			{
				text += "Is Holding Item ";
				flag = false;
			}
		}
		if (hand2.IsLocked())
		{
			text += "Is Locked ";
			flag = false;
		}
		if ((bool)OS_Manager.activeComputer && OS_Manager.activeComputer.canControl)
		{
			text += "Is In Computer ";
			flag = false;
		}
		if (DebugMenu.visible)
		{
			if (text == "")
			{
				text = "N/A";
			}
			DebugMenu.UpdateDebugText($"hand{hand}CanInteract", $"Hand {hand} Can Interact: {flag} - Reason: {text}");
		}
		bool interacting = ((hand2.currentInteract != null || hand2.grabTarget != null) ? true : false);
		string fireButton = hand2.fireButton;
		if (DebugMenu.visible)
		{
			string arg = "";
			if (hand2.grabTarget != null)
			{
				arg = "- " + hand2.grabTarget.name;
			}
			else if (hand2.currentInteract != null)
			{
				arg = "- " + hand2.currentInteract.GetGameObject().name;
			}
			DebugMenu.UpdateDebugText($"hand{hand}Interacting", $"Hand {hand} Is Interacting: {interacting} {arg}");
		}
		if (Inventory.IsShowingInventory() && hand2.hasItem && InputManager.GetButton(fireButton).Down)
		{
			inventory.DropItemFromHand(camTransform.position + camTransform.forward, hand);
			return;
		}
		if (hand2.cooldown > 0f)
		{
			hand2.cooldown -= Time.deltaTime;
			return;
		}
		float num = interactDistance * (1f + curBuffs.GetBuff("addReach"));
		InteractHit hit = new InteractHit();
		bool interactFound = false;
		bool flag2 = false;
		if (!interacting && !camLocked)
		{
			float num2 = Mathf.Clamp(cCon.velocity.magnitude * 0.03f, 0.15f, 0.3f);
			if (InputManager.IsGamepad())
			{
				num2 *= 1.5f;
			}
			Physics.queriesHitBackfaces = true;
			RaycastHit hitInfo;
			RaycastHit hitInfo2;
			if (Inventory.IsShowingInventory() && flag)
			{
				hand2.SetInteractionSprite(uiSpriteDict["hand-point"].sprite);
				hand2.HideInteractionSprite();
				if (Physics.Raycast(camTransform.position, camTransform.forward, out hitInfo, num * 2f, inventoryItemMask))
				{
					ObjectTagger component = hitInfo.collider.GetComponent<ObjectTagger>();
					if (!hand2.hasItem)
					{
						if (component != null)
						{
							if (hitInfo.collider.GetComponent<Clickable>().CanInteract(this, hand2))
							{
								hand2.ShowInteractionSprite();
								interactRay = true;
								UT_HoverCursor component2 = hitInfo.collider.GetComponent<UT_HoverCursor>();
								if (component2 != null)
								{
									hand2.SetInteractionSprite(component2.GetCursor());
								}
								else if (component.HasTag("Pickupable"))
								{
									hand2.SetInteractionSprite(uiSpriteDict["hand-point"].sprite);
								}
							}
							else
							{
								hand2.HideInteractionSprite();
								interactRay = false;
							}
							if (InputManager.GetButton(fireButton).Down && interactRay && !interacting && component.HasTag("Item"))
							{
								Item_Object component3 = hitInfo.collider.GetComponent<Item_Object>();
								if (component3.CanPickup())
								{
									if (component.HasTag("Prop"))
									{
										hitInfo.collider.GetComponent<CL_Prop>().Pickup();
									}
									inventory.AddItemToHand(component3.itemData, hand2);
									hitInfo.collider.gameObject.SetActive(value: false);
									hand2.HideInteractionSprite();
									hand2.cooldown += 0.15f;
									return;
								}
								hand2.HideInteractionSprite();
							}
						}
						else
						{
							hand2.HideInteractionSprite();
						}
					}
				}
			}
			else if ((Physics.Raycast(camTransform.position + vector * 0.01f, camTransform.forward, out hitInfo2, num, interactMask) | Physics.SphereCast(camTransform.position + vector * 0.01f, num2, camTransform.forward, out hitInfo, num, interactMask)) && !Inventory.IsShowingInventory())
			{
				flag2 = true;
				if (hitInfo.transform != null)
				{
					hit.Initialize(hitInfo);
				}
				else
				{
					hit.Initialize(hitInfo2);
				}
				if (flag)
				{
					ObjectTagger objectTagger = hit.collider.GetComponent<ObjectTagger>();
					hand2.SetInteractionSprite(uiSpriteDict["hand-open"].sprite);
					if (hitInfo2.collider != null)
					{
						Collider[] array = Physics.OverlapSphere(hitInfo2.point, 0.1f, interactMask);
						ObjectTagger component4 = hitInfo2.collider.GetComponent<ObjectTagger>();
						if (component4 != null && component4.HasTag("InteractBlocker"))
						{
							hand2.HideInteractionSprite();
							return;
						}
						if (component4 != null && (component4.HasTag("Button") || component4.HasTag("Item") || component4.HasTag("Handhold")))
						{
							hit.Initialize(hitInfo2);
							hit.collider = hitInfo2.collider;
							if (!hitInfo2.collider.GetComponent<MeshCollider>())
							{
								hit.point = hitInfo2.collider.ClosestPoint(hit.point);
							}
							objectTagger = component4;
							if (CL_UIManager.debug)
							{
								CL_DebugView.draw.SphereOutline(hitInfo2.point, 0.1f, Color.green);
							}
						}
						else
						{
							Collider[] array2 = array;
							foreach (Collider collider in array2)
							{
								component4 = collider.GetComponent<ObjectTagger>();
								if (component4 != null && component4.HasTag("Handhold"))
								{
									hit.Initialize(hitInfo2);
									hit.collider = collider;
									objectTagger = component4;
									if (CL_UIManager.debug)
									{
										CL_DebugView.draw.SphereOutline(hitInfo2.point, 0.1f, Color.green);
									}
									break;
								}
							}
						}
					}
					if (CL_UIManager.debug && hand == 0)
					{
						CL_DebugView.draw.Label2D(hit.point, hit.collider.name, Color.green);
					}
					if (hand2.grabWait <= 0f)
					{
						if (objectTagger != null)
						{
							Clickable component5 = hit.collider.GetComponent<Clickable>();
							if (component5 != null)
							{
								Sprite interactSprite = uiSpriteDict["hand-open"].sprite;
								Interaction interaction = new Interaction
								{
									curhand = hand2,
									fireButton = fireButton,
									hitCollider = hit.collider,
									tagger = objectTagger,
									clickable = component5,
									player = this
								};
								if (!hand2.hasItem)
								{
									Interact(interaction, ref interacting, ref hit, out interactSprite);
									interactFound = true;
								}
								else
								{
									interaction.item = hand2.GetHandItem().item;
									hand2.inventoryHand.currentItem.Interact(interaction, ref interacting, ref hit, out interactSprite);
									interactFound = true;
								}
								if (interactSprite == null)
								{
									interactSprite = uiSpriteDict["hand-open"].sprite;
								}
								hand2.SetInteractionSprite(interactSprite);
							}
						}
						else
						{
							hand2.HideInteractionSprite();
						}
						GrabAnywhere(hand, hand2, ref interacting, fireButton, ref hit, interactFound, ref objectTagger);
					}
				}
			}
			else
			{
				hand2.HideInteractionSprite();
				interactRay = false;
				aimCircle.gameObject.SetActive(value: false);
			}
		}
		if (flag2)
		{
			AimCircle(hit, hand2);
		}
		Physics.queriesHitBackfaces = false;
		if (flag2)
		{
			if (InputManager.GetButton(hand2.throwButton).Down && hand2.hasItem)
			{
				inventory.DropItemFromHand(hit.point + hit.normal * 0.1f - camTransform.forward * 0.3f, hand);
				return;
			}
		}
		else if (InputManager.GetButton(hand2.throwButton).Down && hand2.hasItem)
		{
			inventory.DropItemFromHand(camTransform.position + camTransform.forward, hand);
			return;
		}
		if (hand2.memoryTime > 0f && hand2.grabWait < 0f && !IsNullOrDestroyed(hand2.holdMemory) && flag)
		{
			Clickable holdMemory = hand2.holdMemory;
			ObjectTagger objectTagger2 = holdMemory.GetTagger();
			if (holdMemory.CanInteract(this, hand2))
			{
				if (hand2.hasItem && !interacting)
				{
					if (hand2.GetHandItem().UseGrabMemory())
					{
						interacting = true;
						Sprite interactSprite2 = null;
						bool interacting2 = false;
						Interaction interaction2 = new Interaction
						{
							curhand = hand2,
							fireButton = hand2.fireButton,
							hitCollider = hand2.holdMemoryHit.collider,
							tagger = objectTagger2,
							clickable = holdMemory,
							interactSettings = new Interaction.InteractSettings
							{
								allowMemorySave = false,
								allowPressHoldInteract = true
							},
							player = this
						};
						hand2.GetHandItem().item.Interact(interaction2, ref interacting2, ref hand2.holdMemoryHit, out interactSprite2);
						hand2.SetInteractionSprite(interactSprite2);
					}
				}
				else
				{
					hand2.ShowInteractionSprite();
					interactRay = true;
					UT_HoverCursor component6 = holdMemory.GetGameObject().GetComponent<UT_HoverCursor>();
					if (component6 != null)
					{
						hand2.SetInteractionSprite(component6.GetCursor());
					}
					else if (objectTagger2.HasTag("Pickupable"))
					{
						hand2.SetInteractionSprite(uiSpriteDict["hand-open"].sprite);
					}
					else if (objectTagger2.HasTag("Button"))
					{
						hand2.SetInteractionSprite(uiSpriteDict["hand-point"].sprite);
					}
				}
			}
			else
			{
				hand2.HideInteractionSprite();
				interactRay = false;
			}
			if (InputManager.GetButton(fireButton).Pressed && !interacting && !hand2.hasItem && holdMemory.CanInteract(this, hand2))
			{
				interacting = true;
				hand2.interactState = InteractType.hanging;
				if (curBuffs.GetBuff("grabAnything") > 0f && holdMemory == grabAnywhereFakeHandholds[hand])
				{
					hand2.GrabHold(holdMemory.GetGameObject().transform, holdMemory.GetGameObject().transform.position);
				}
				else
				{
					hand2.GrabHold(holdMemory.GetGameObject().transform, holdMemory.GetGameObject().transform.TransformPoint(hand2.holdMemoryPosition));
				}
				hand2.currentInteract = holdMemory;
				CL_Handhold component7 = holdMemory.GetGameObject().GetComponent<CL_Handhold>();
				hand2.currentInteract.Interact(this, hand2);
				hand2.dragMult = component7.dragMult;
				PlayHandholdSound(component7.GetMaterialType());
			}
		}
		if (interacting && flag && InputManager.GetButton(fireButton).Up && (hand2.currentInteract != null || hand2.grabTarget != null) && (hand2.interactState == InteractType.hold || hand2.interactState == InteractType.grab || hand2.interactState == InteractType.hanging))
		{
			StopInteraction(hand);
		}
		HandAnimation(hand2, interacting, flag);
		HandStamina(hand, hand2, flag, interacting, num);
	}

	private void GrabAnywhere(int hand, Hand curhand, ref bool interacting, string fireButton, ref InteractHit interactHit, bool interactFound, ref ObjectTagger tagger)
	{
		if (curBuffs.GetBuff("grabAnything") > 0f && curhand.grabWait <= 0f && !interacting && !interactFound && curhand.interactState == InteractType.none && curhand.handhold != grabAnywhereFakeHandholds[hand])
		{
			grabAnywhereFakeHandholds[hand].gameObject.SetActive(value: true);
			grabAnywherePosition[hand] = interactHit.transform.InverseTransformPoint(interactHit.point);
			tagger = grabAnywhereFakeHandholds[hand].GetTagger();
			grabAnywhereHit[hand] = interactHit.transform;
			Sprite interactSprite = uiSpriteDict["hand-open"].sprite;
			Interaction interaction = new Interaction
			{
				curhand = curhand,
				fireButton = fireButton,
				tagger = tagger,
				clickable = grabAnywhereFakeHandholds[hand],
				player = this
			};
			Interact(interaction, ref interacting, ref interactHit, out interactSprite);
			curhand.SetInteractionSprite(interactSprite);
			curhand.holdPosition = Vector3.zero;
		}
		else
		{
			grabAnywhereFakeHandholds[hand].gameObject.SetActive(value: false);
		}
	}

	private void HandStamina(int hand, Hand curhand, bool canInteract, bool interacting, float currentInteractDistance)
	{
		float currentGripStrengthTimer = GetCurrentGripStrengthTimer();
		DebugMenu.UpdateDebugText("gripstrengthtimer", "Max Grip Strength Timer: " + currentGripStrengthTimer);
		DebugMenu.UpdateDebugText("gripstrength", "Current Grip Strength: " + curhand.gripStrength);
		if (infiniteStamina)
		{
			curhand.gripStrength = currentGripStrengthTimer;
		}
		if (interacting && canInteract)
		{
			if (curhand.interactState == InteractType.hanging && !IsNullOrDestroyed(curhand.currentInteract))
			{
				curhand.holdTime += Time.deltaTime;
				if (!isGrounded || grappled)
				{
					float num = 1f;
					if (curhand.handhold != null)
					{
						num *= curhand.handhold.strainRate;
					}
					curhand.gripStrength = Mathf.Clamp(curhand.gripStrength - Time.deltaTime * (gripStrengthLossRate / (curBuffs.GetBuff("addGripStrength") + 1f)) * num, 0f, currentGripStrengthTimer);
				}
				else
				{
					curhand.gripStrength = Mathf.Clamp(curhand.gripStrength + Time.deltaTime * 0.75f, 0f, currentGripStrengthTimer);
				}
			}
			else if ((curhand.interactState == InteractType.grab || curhand.interactState == InteractType.hold) && !IsNullOrDestroyed(curhand.currentInteract))
			{
				curhand.holdTime = 0f;
				curhand.gripStrength = Mathf.Clamp(curhand.gripStrength + Time.deltaTime * 0.5f, 0f, currentGripStrengthTimer);
				if (curhand.interactState == InteractType.grab)
				{
					GrabPropUpdate(hand);
				}
				if (curhand.interactState == InteractType.hold && curhand.holdTarget != null)
				{
					float num2 = Vector3.Distance(base.transform.position, curhand.holdTarget.position);
					if (num2 > currentInteractDistance * 1.1f)
					{
						StopInteraction(hand);
					}
					else if (num2 > currentInteractDistance * 0.9f)
					{
						AddForce((curhand.holdTarget.position - base.transform.position) * Time.deltaTime * 1.1f);
					}
				}
			}
		}
		else
		{
			curhand.holdTime = 0f;
			float num3 = 1f + curBuffs.GetBuff("addStaminaRegen");
			if (isGrounded)
			{
				curhand.gripStrength = Mathf.Clamp(curhand.gripStrength + Time.deltaTime * 0.9f * num3, 0f, currentGripStrengthTimer);
				curhand.gripStrength += curBuffs.GetBuff("groundedRegeneration") * Time.deltaTime;
			}
			else if (curhand.CanRegenerate())
			{
				curhand.gripStrength = Mathf.Clamp(curhand.gripStrength + Time.deltaTime * 0.75f * num3, 0f, currentGripStrengthTimer);
			}
		}
		if (curhand.gripStrength <= 0.1f && curhand.grabWait < 0.1f)
		{
			clipHandler.GetGroup("fatigue").GetSet("drop").Play(1f, audioChannels[1]);
			StopInteraction(hand);
			curhand.grabWait = 1f;
		}
		else
		{
			curhand.gripStrength = Mathf.Clamp(curhand.gripStrength + Time.deltaTime * curBuffs.GetBuff("regenerateGripStrength"), 0f, currentGripStrengthTimer);
		}
	}

	private void HandAnimation(Hand curhand, bool interacting, bool canInteract)
	{
		string fireButton = curhand.fireButton;
		GetCurrentGripStrengthTimer();
		float num = Mathf.Clamp01(1f - curhand.gripStrength / gripStrengthTimer);
		if (interacting && canInteract)
		{
			if (curhand.interactState == InteractType.hanging && !IsNullOrDestroyed(curhand.currentInteract))
			{
				if (num > 0.92f)
				{
					CL_CameraControl.Shake(0.0005f * num);
				}
				curhand.SetInteractionSprite(uiSpriteDict["hand-grabbed"].sprite);
				Vector3 vector = UnityEngine.Random.insideUnitSphere * (num + curhand.GetShake() * 10f);
				if (!curhand.IsLocked())
				{
					if (curhand.hasItem)
					{
						curhand.GetHandItem().transform.position = curhand.currentInteract.GetGameObject().transform.TransformPoint(curhand.holdPosition) + vector * 0.02f;
						curhand.GetHandItem().transform.rotation = Quaternion.LookRotation(curhand.GetHandItem().transform.position - cam.transform.position, cam.transform.up);
					}
					else
					{
						curhand.handModel.position = curhand.currentInteract.GetGameObject().transform.TransformPoint(curhand.holdPosition) + vector * 0.02f;
						curhand.handModel.rotation = Quaternion.LookRotation(curhand.handModel.position - cam.transform.position, cam.transform.up);
						curhand.SetSprite(curhand.GetPoseSprite("grab"));
					}
				}
			}
			else if ((curhand.interactState == InteractType.grab || curhand.interactState == InteractType.hold) && !IsNullOrDestroyed(curhand.currentInteract))
			{
				if (!curhand.IsLocked())
				{
					curhand.handModel.position = curhand.currentInteract.GetGameObject().transform.TransformPoint(curhand.holdPosition);
					curhand.handModel.rotation = Quaternion.LookRotation(curhand.handModel.position - cam.transform.position, cam.transform.up);
					curhand.SetSprite(curhand.GetPoseSprite("grab"));
				}
				curhand.SetSprite(curhand.GetPoseSprite("grab"));
			}
		}
		else
		{
			curhand.ShakeHand(num * Time.deltaTime * 0.04f);
			curhand.IsLocked();
			if (!IsGrounded() && cCon.velocity.y < 0f)
			{
				if (curFallDistance > 15f)
				{
					curhand.GetViewSway().SetCustomParameters(longFallViewSwayParameters);
				}
				else
				{
					curhand.GetViewSway().SetCustomParameters(airbornViewSwayParameters);
				}
			}
			else if (IsSprinting() && curhand.CanUseSpecialPoseSprite("sprint") && timeSinceSprinting > 0.1f && timeSinceGrounded < 0.1f && !SettingsManager.settings.disableSprintAnim)
			{
				if (!AreHandsFree())
				{
					curhand.GetViewSway().SetCustomParameters(itemViewSwayParameters);
				}
				else
				{
					curhand.GetViewSway().SetCustomParameters(sprintViewSwayParameters);
				}
			}
			else
			{
				curhand.GetViewSway().UnsetCustomParameters();
			}
			if (canInteract)
			{
				if (InputManager.GetButton(fireButton).Pressed)
				{
					curhand.SetSprite(curhand.GetPoseSprite("open"));
					if (IsSprinting())
					{
						curhand.GetViewSway().UnsetCustomParameters();
					}
				}
				else if (IsCrouching() && curhand.CanUseSpecialPoseSprite("crouch"))
				{
					curhand.SetSprite(curhand.GetPoseSprite("crouch"));
				}
				else if (IsSprinting() && curhand.CanUseSpecialPoseSprite("sprint") && AreHandsFree() && timeSinceSprinting > 0.3f && cCon.velocity.magnitude > 0.3f && IsGrounded() && !SettingsManager.settings.disableSprintAnim)
				{
					curhand.SetSprite(curhand.GetPoseSprite("sprint"));
				}
				else
				{
					curhand.SetSprite(curhand.GetPoseSprite("normal"));
				}
			}
		}
		Color b = Color.white;
		if (curBuffs.GetBuff("grabAnything") > 0f)
		{
			b = Color.Lerp(Color.yellow, b, 1f - curBuffs.GetBuff("gooped"));
		}
		b = Color.Lerp(new Color(0f, 0.4812922f, 1f), b, 1f - curBuffs.GetBuff("pilled") * 0.5f * (Mathf.Sin(Time.time * 6f) / 2f + 0.5f));
		b = Color.Lerp(new Color(0.8084344f, 101f / 106f, 0.2921413f), b, 1f - curBuffs.GetBuff("boosted") * 0.5f * (Mathf.Sin(Time.time * 6f) / 2f + 0.5f));
		Color color = Color.Lerp(curhand.GetStaminaDrainColor(), b, Mathf.Round(curhand.gripStrength / gripStrengthTimer * 6f) / 6f);
		curhand.uiInteract.color = color;
		curhand.handSprite.color = color;
		if (curhand.hasItem)
		{
			curhand.GetHandItem().SetHandColor(color);
		}
	}

	public void Interact(Interaction interaction, ref bool interacting, ref InteractHit hit, out Sprite interactSprite)
	{
		if (interaction.interactSettings == null)
		{
			interaction.interactSettings = new Interaction.InteractSettings();
		}
		if ((useInteractWhitelist && !interaction.tagger.HasTagInList(interactWhitelist.ToArray())) || interaction.curhand.IsLocked())
		{
			interactSprite = null;
			interaction.curhand.HideInteractionSprite();
			interactRay = false;
			interacting = false;
			return;
		}
		float num = interactDistance * (1f + curBuffs.GetBuff("addReach"));
		Sprite sprite = null;
		if (interaction.clickable.CanInteract(this, interaction.curhand))
		{
			if (interaction.tagger.HasTag("Handhold"))
			{
				if (interaction.interactSettings.allowMemorySave)
				{
					interaction.curhand.memoryTime = grabForgive;
					interaction.curhand.holdMemory = interaction.clickable;
					interaction.curhand.holdMemoryPosition = interaction.clickable.GetGameObject().transform.InverseTransformPoint(hit.point);
					interaction.curhand.holdMemoryHit = hit;
				}
			}
			else if (interaction.tagger.HasTag("Button") && hit != null && hit.distance > num * 0.85f)
			{
				sprite = null;
				interactSprite = sprite;
				interaction.curhand.HideInteractionSprite();
				interactRay = false;
				interacting = false;
				return;
			}
			interaction.curhand.ShowInteractionSprite();
			interactRay = true;
			UT_HoverCursor uT_HoverCursor = null;
			if ((bool)interaction.hitCollider)
			{
				uT_HoverCursor = interaction.hitCollider.GetComponent<UT_HoverCursor>();
			}
			if (uT_HoverCursor != null)
			{
				sprite = uT_HoverCursor.GetCursor();
			}
			else if (interaction.tagger.HasTag("Pickupable"))
			{
				sprite = uiSpriteDict["hand-open"].sprite;
			}
			else if (interaction.tagger.HasTag("Handhold"))
			{
				sprite = uiSpriteDict["hand-open"].sprite;
			}
			else if (interaction.tagger.HasTag("Button"))
			{
				sprite = uiSpriteDict["hand-point"].sprite;
			}
			else if (interaction.tagger.HasTag("Item"))
			{
				sprite = uiSpriteDict["hand-item"].sprite;
			}
		}
		else
		{
			interaction.curhand.HideInteractionSprite();
			interactRay = false;
		}
		bool flag = InputManager.GetButton(interaction.fireButton).Down;
		if (interaction.interactSettings.allowPressHoldInteract && InputManager.GetButton(interaction.fireButton).Pressed)
		{
			flag = true;
		}
		if (flag && interactRay && !interacting)
		{
			if (interaction.tagger.HasTag("Item"))
			{
				Item_Object item_Object = null;
				item_Object = ((hit == null) ? interaction.tagger.GetComponent<Item_Object>() : hit.collider.GetComponent<Item_Object>());
				if (item_Object.CanPickup())
				{
					item_Object.Pickup();
					if (interaction.tagger.HasTag("Prop"))
					{
						interaction.hitCollider?.GetComponent<CL_Prop>().Pickup();
					}
					inventory.AddItemToHand(item_Object.itemData, interaction.curhand);
					interaction.hitCollider?.gameObject.SetActive(value: false);
					interaction.curhand.HideInteractionSprite();
				}
				else
				{
					interaction.curhand.HideInteractionSprite();
				}
			}
			else if (interaction.tagger.HasTag("Pickupable"))
			{
				if (hit != null)
				{
					interaction.curhand.grabTarget = hit.rigidbody.GetComponent<CL_Prop>();
					interaction.curhand.holdTarget = hit.transform;
				}
				else
				{
					interaction.curhand.grabTarget = interaction.tagger.GetComponent<CL_Prop>();
					interaction.curhand.holdTarget = interaction.tagger.transform;
				}
				sprite = uiSpriteDict["hand-grabbed"].sprite;
				interacting = true;
				if (hit != null)
				{
					interaction.curhand.holdPosition = interaction.clickable.GetGameObject().transform.InverseTransformPoint(hit.point);
				}
				else
				{
					interaction.curhand.holdPosition = interaction.clickable.GetGameObject().transform.InverseTransformPoint(interaction.tagger.transform.position);
				}
				interaction.curhand.currentInteract = interaction.clickable;
				interaction.curhand.currentInteract.Interact(this, "");
				if (interaction.curhand.grabTarget != null)
				{
					holdDistance = interaction.curhand.grabTarget.holdDistance;
				}
				else
				{
					holdDistance = 1.8f;
				}
				interaction.curhand.interactState = InteractType.grab;
				if (hit != null)
				{
					interaction.curhand.grabTarget.anchorPoint = interaction.curhand.grabTarget.transform.InverseTransformPoint(hit.point);
				}
				else
				{
					interaction.curhand.grabTarget.anchorPoint = interaction.curhand.grabTarget.transform.InverseTransformPoint(interaction.tagger.transform.position);
				}
			}
			else if (interaction.tagger.HasTag("Button"))
			{
				if (interaction.clickable.CanInteract(this, interaction.curhand))
				{
					interaction.clickable.Interact(this, "");
					interaction.curhand.HideInteractionSprite();
					if (interaction.curhand.hasItem)
					{
						interaction.curhand.interactState = InteractType.item;
					}
					else
					{
						interaction.curhand.interactState = InteractType.none;
					}
				}
			}
			else if (interaction.tagger.HasTag("HoldButton"))
			{
				if (interaction.clickable.CanInteract(this, interaction.curhand))
				{
					interaction.curhand.currentInteract = interaction.clickable;
					interaction.curhand.currentInteract.Interact(this, interaction.curhand);
					interaction.curhand.GrabTarget(interaction.clickable.GetGameObject().transform, hit.point);
					interacting = true;
					interaction.curhand.interactState = InteractType.hold;
					interaction.curhand.holdTarget = interaction.clickable.GetGameObject().transform;
				}
			}
			else if (interaction.tagger.HasTag("Handhold") && interaction.clickable.CanInteract(this, interaction.curhand))
			{
				interacting = true;
				interaction.curhand.interactState = InteractType.hanging;
				interaction.curhand.currentInteract = interaction.clickable;
				if ((bool)interaction.hitCollider)
				{
					interaction.curhand.GrabHold(interaction.hitCollider.transform, hit.point);
				}
				else
				{
					interaction.curhand.GrabHold(interaction.clickable.GetGameObject().transform, hit.point);
				}
				interaction.curhand.currentInteract.Interact(this, interaction.curhand);
				CL_Handhold component = interaction.clickable.GetGameObject().GetComponent<CL_Handhold>();
				interaction.curhand.dragMult = component.dragMult;
				PlayHandholdSound(component.GetMaterialType());
				sprite = uiSpriteDict["hand-grabbed"].sprite;
			}
		}
		interactSprite = sprite;
	}

	public void StopInteraction(int hand, string type = "", bool addWait = true)
	{
		Hand hand2 = hands[hand];
		hand2.SetRegenWait(0.17f);
		camLocked = false;
		if (!IsNullOrDestroyed(hand2.currentInteract))
		{
			hand2.currentInteract.StopInteract(this, hand2, type);
			if (hand2.currentInteract.GetTagger() != null)
			{
				if (hand2.currentInteract.GetTagger().HasTag("Handhold"))
				{
					hand2.holdTarget = null;
					if (addWait)
					{
						hand2.grabWait += 0.25f;
					}
					clipHandler.GetGroup("climbing").GetSet("drop").Play(1f, audioChannels[0]);
					hand2.handhold = null;
					hand2.holdMemory = null;
					hand2.memoryTime = 0f;
				}
				else if (hand2.currentInteract.GetTagger().HasTag("HoldButton"))
				{
					CL_HoldButton component = hand2.holdTarget.GetComponent<CL_HoldButton>();
					hand2.holdTarget = null;
					hand2.grabWait += 0.25f;
					clipHandler.GetGroup("climbing").GetSet("drop").Play(1f, audioChannels[0]);
					if (component != null)
					{
						component.StopInteract(this);
					}
					hand2.holdMemory = null;
					hand2.memoryTime = 0f;
				}
			}
		}
		hand2.currentInteract = null;
		DropGrabbedProp(hand);
		hand2.grabTarget = null;
		hand2.currentInteract = null;
		hand2.SetInteractionSprite(uiSpriteDict["hand-open"].sprite);
		if (!hand2.hasItem)
		{
			hand2.interactState = InteractType.none;
		}
		else
		{
			hand2.interactState = InteractType.item;
		}
	}

	public void GrabPropUpdate(int hand)
	{
		string fireButton = hands[hand].fireButton;
		Hand hand2 = hands[hand];
		if (hand2.grabTarget == null || !hand2.grabTarget.gameObject.activeInHierarchy)
		{
			DropGrabbedProp(hand);
		}
		else
		{
			if (hand2.interactState != InteractType.grab)
			{
				return;
			}
			Rigidbody rigidbody = hand2.grabTarget.GetRigidbody();
			hand2.grabTarget.gameObject.GetComponent<ObjectTagger>();
			Vector3 vector = Vector3.Lerp(hand2.grabTarget.transform.TransformPoint(hand2.grabTarget.anchorPoint), hand2.grabTarget.transform.position, 0.01f);
			Vector3 vector2 = camTransform.position + camTransform.forward * holdDistance - vector;
			Vector3 holdOffset = hand2.grabTarget.holdOffset;
			if (hand == 1)
			{
				holdOffset.x = 0f - holdOffset.x;
			}
			vector2 += camTransform.TransformVector(holdOffset);
			Vector3 force = 200f * Time.deltaTime * (camTransform.position + camTransform.forward * holdDistance - hand2.grabTarget.transform.TransformPoint(hand2.grabTarget.anchorPoint));
			bool flag = false;
			if (hand2.grabTarget.GetColliders().Contains(cConHit.collider) && base.transform.position.y - 0.25f > vector.y)
			{
				flag = true;
			}
			if (hand2.holdTarget != null)
			{
				Vector3 vector3 = vector;
				if (CL_UIManager.debug)
				{
					CL_DebugView.draw.SphereOutline(vector3, 0.1f, Color.yellow);
				}
				if (Vector3.Distance(vector3, base.transform.position) > interactDistance * 1.1f)
				{
					float magnitude = hand2.grabTarget.GetRigidbody().velocity.magnitude;
					magnitude = Mathf.Clamp01(1f - magnitude);
					Vector3 vector4 = vector3 - base.transform.position;
					float num = vector4.magnitude - interactDistance * 0.5f;
					AddForce(vector4 * num * Time.deltaTime * propHangForce * magnitude);
				}
			}
			if (hand2.grabTarget.stuck)
			{
				hand2.grabTarget.AddBreakingVelocity(vector2 / rigidbody.mass);
				CL_CameraControl.Shake((vector2 / rigidbody.mass).magnitude * 0.0007f);
				hand2.gripStrength -= Time.deltaTime * 2f;
			}
			else if (!flag)
			{
				rigidbody.velocity = vector2 / rigidbody.mass * 8f + Vector3.down * rigidbody.mass;
				rigidbody.AddForceAtPosition(force, hand2.grabTarget.transform.TransformPoint(hand2.grabTarget.anchorPoint));
			}
			float num2 = 0f;
			if (hand2.grabTarget.stuck)
			{
				num2 = hand2.grabTarget.stuckStrength * 0.25f;
			}
			camSpeed = Mathf.Clamp(1f - rigidbody.mass * 0.25f - num2, 0.1f, 1f);
			if (InputManager.GetButton("Rotate").Pressed)
			{
				rigidbody.AddTorque((InputManager.GetVector("Look").vector.y * base.transform.right + base.transform.up * (0f - InputManager.GetVector("Look").vector.x)) / (rigidbody.mass * 6f), ForceMode.VelocityChange);
				camLocked = true;
			}
			else
			{
				camLocked = false;
			}
			float num3 = Vector3.Distance(base.transform.position, hand2.grabTarget.transform.TransformPoint(hand2.grabTarget.anchorPoint));
			if (InputManager.GetButton(hand2.throwButton).Down)
			{
				rigidbody.AddForce(camTransform.forward * 150f);
				StopInteraction(hand);
			}
			else if (InputManager.GetButton(fireButton).Up || num3 > interactDistance * 1.5f)
			{
				DropGrabbedProp(hand);
			}
		}
	}

	private void DropGrabbedProp(int hand)
	{
		camSpeed = 1f;
		if (hands[hand].grabTarget != null)
		{
			hands[hand].grabTarget.GetRigidbody().velocity = Vector3.ClampMagnitude(hands[hand].grabTarget.GetRigidbody().velocity, Mathf.Clamp(10f - hands[hand].grabTarget.GetRigidbody().mass, 1f, 10f));
			hands[hand].grabTarget.Drop();
		}
		if (hands[hand].hasItem)
		{
			hands[hand].interactState = InteractType.item;
		}
		else
		{
			hands[hand].interactState = InteractType.none;
		}
		hands[hand].grabTarget = null;
		hands[hand].currentInteract = null;
		hands[hand].holdTarget = null;
		camLocked = false;
	}

	private void PlayHandholdSound(string handholdMaterial)
	{
		if (handholdMaterial != "standard" && clipHandler.HasSound("climbing:handhold-" + handholdMaterial))
		{
			clipHandler.GetGroup("climbing").GetSet("handhold-" + handholdMaterial).Play(1f, audioChannels[3]);
		}
		else
		{
			clipHandler.GetGroup("climbing").GetSet("handhold").Play(1f, audioChannels[3]);
		}
	}

	private void Movement()
	{
		float num = (grappled ? 0.25f : 1f);
		timeSinceJumpBoost += Time.fixedDeltaTime;
		if (forceAirbornTime > 0f)
		{
			isGrounded = false;
			wasGrounded = false;
		}
		if (isGrounded && !cCon.isGrounded && vel.y < 0f && !isSliding)
		{
			vel.y = 0f;
		}
		bool flag = crouching && curBuffs.GetBuff("addJumpBoost") > 0f && cCon.isGrounded && GetLowestGripStrength() > 2f;
		if (flag && !isGrounded)
		{
			clipHandler.GetGroup("perk").GetSet("jumpboost-prime").Play(1f, audioChannels[2]);
		}
		if (forceAirbornTime > 0f)
		{
			forceAirbornTime -= Time.deltaTime;
			isGrounded = false;
		}
		else
		{
			isGrounded = cCon.isGrounded;
		}
		inputAxis = new Vector3(InputManager.GetVector("Move").vector.x, InputManager.GetVector("Move").vector.y, 0f);
		if (IsMoveLocked())
		{
			inputAxis = Vector2.zero;
		}
		moveAxis = Vector3.Lerp(moveAxis, ((playerState == PlayerState.hanging) ? Vector3.zero : (base.transform.forward * inputAxis.y)) + base.transform.right * inputAxis.x, Time.fixedDeltaTime * 100f * curFootstep.moveLerp);
		moveAxis = Vector3.ClampMagnitude(moveAxis, 1f);
		jumpDir = Vector3.up;
		float curSpeed = speed;
		float num2 = gravity * gravityMult * Mathf.Max(1f + curBuffs.GetBuff("addGravity"), 0.2f);
		if (!hasGravity)
		{
			num2 = 0f;
		}
		playerState = PlayerState.airborne;
		float curDrag = dragCoefficient;
		bool flag2 = IsHanging();
		if (flag2)
		{
			playerState = PlayerState.hanging;
		}
		if (!cCon.isGrounded)
		{
			isGrounded = false;
			if (!IsHanging() && hitTime <= 0f)
			{
				hitNormal = Vector3.up;
			}
		}
		else if (extraJumpsRemaining < extraJumps + Mathf.CeilToInt(curBuffs.GetBuff("addExtraJumps")))
		{
			extraJumpsRemaining = Mathf.Max(extraJumpsRemaining, extraJumps + Mathf.CeilToInt(curBuffs.GetBuff("addExtraJumps")));
			clipHandler.GetGroup("perk").GetSet("doublejump-recharge").Play(1f);
		}
		float num3 = Vector3.Angle(Vector3.up, hitNormal);
		bool flag3 = num3 >= slopeLimit && num3 <= slopeMax;
		isSliding = flag3;
		if (isSliding)
		{
			Vector3 vector = -MostYFacingPerpendicular(hitNormal);
			Vector3 zero = Vector3.zero;
			zero += hitNormal * Time.fixedDeltaTime * slideSpeed * (num3 / 90f);
			curSpeed *= 0.5f;
			jumpDir = Vector3.up;
			float num4 = Vector3.Angle(hitNormal, Vector3.up);
			if (num4 < 90f && num4 > 20f)
			{
				jumpDir = Vector3.Lerp(hitNormal, Vector3.up, 0.9f).normalized;
			}
			else if (num4 > 90f && num4 < 140f && flag2)
			{
				jumpDir = -vector + hitNormal * 0.1f;
			}
			else
			{
				jumpDir = Vector3.up;
			}
			vel += zero * Time.fixedDeltaTime;
			DebugMenu.UpdateDebugText("player-slideBool", "Sliding");
		}
		else
		{
			DebugMenu.UpdateDebugText("player-slideBool", "Not Sliding");
		}
		DebugMenu.UpdateDebugText("player-grounded", "Grounded: " + cCon.isGrounded);
		if (isGrounded && playerState != PlayerState.hanging)
		{
			playerState = PlayerState.grounded;
			timeSinceGrounded = 0f;
		}
		else if (isGrounded && playerState == PlayerState.hanging)
		{
			timeSinceGrounded = 0f;
		}
		else
		{
			timeSinceGrounded += Time.fixedDeltaTime;
		}
		_ = base.transform.position + cCon.center + Vector3.up * (0f - cCon.height) * 0.5f + Vector3.up * cCon.height;
		if (Physics.SphereCast(base.transform.position, cCon.radius * 1.1f, -base.transform.up, out var hitInfo, cCon.height, parentMask) && !noclip)
		{
			if (hitInfo.collider.tag == "Platform" || hitInfo.collider.tag == "World")
			{
				DebugMenu.UpdateDebugText("playerparent", "Player Parent: " + hitInfo.collider.name);
				softParent.Parent(hitInfo.transform);
			}
			else
			{
				DebugMenu.UpdateDebugText("playerparent", "Player Parent: N/A");
				Unparent();
			}
		}
		else
		{
			DebugMenu.UpdateDebugText("playerparent", "Player Parent: N/A");
			Unparent();
		}
		if (noclip && !gMan.freecam)
		{
			falling = false;
			softParent.Unparent();
			vel = Vector3.zero;
			if (!gMan.lockPlayerInput)
			{
				vel.y = (((InputManager.GetButton("Jump").Pressed && (!gMan.lockPlayer || !gMan.lockPlayerInput)) ? 1 : 0) - (((Input.GetKey(KeyCode.F) || InputManager.GetButton("Crouch").Pressed) && !gMan.lockPlayer) ? 1 : 0)) * 10;
				cCon.enabled = false;
				capsuleCollider.enabled = false;
				if (InputManager.GetButton("Sprint").Pressed)
				{
					moveAxis *= 4f;
					vel.y *= 3f;
				}
				base.transform.position += (moveAxis * 6f + vel) * Time.fixedDeltaTime * 2f;
			}
			curSpeed = sprintSpeed;
			cam.fieldOfView = SettingsManager.settings.playerFOV;
			curFOV = SettingsManager.settings.playerFOV;
			windAudio.volume = 0f;
			DebugMenu.UpdateDebugText("player-position", "Current Player Position: " + base.transform.position.ToString());
			DebugMenu.UpdateDebugText("player-controller-velocity", "CVEL: " + cCon.velocity.ToString());
			DebugMenu.UpdateDebugText("player-drag", "Current Player Drag: " + curDrag);
			return;
		}
		if (!cCon.enabled)
		{
			cCon.enabled = true;
			capsuleCollider.enabled = true;
		}
		if (IsSprintHeld())
		{
			if (!sprinting)
			{
				OnStartSprinting();
			}
			sprinting = true;
			if (IsGrounded() && vel.magnitude > 0.01f)
			{
				timeSinceSprinting += Time.deltaTime;
			}
		}
		else
		{
			if (sprinting)
			{
				OnStopSprinting();
			}
			sprinting = false;
			timeSinceSprinting = 0f;
		}
		if ((crouchPressed || grappled) && !gMan.lockPlayer && !gMan.lockPlayerInput && !gMan.freecam && !crouching)
		{
			crouching = true;
			sprinting = false;
			StopCoroutine("ChangeHeight");
			StartCoroutine("ChangeHeight", crouchHeight);
			flag = crouching && curBuffs.GetBuff("addJumpBoost") > 0f && cCon.isGrounded && GetLowestGripStrength() > 2f;
			if (flag && isGrounded && timeSinceJumpBoost > 0.3f)
			{
				clipHandler.GetGroup("perk").GetSet("jumpboost-prime").Play(1f, audioChannels[2]);
			}
		}
		if (crouching && !crouchPressed && !grappled && CanUncrouch())
		{
			crouching = false;
			StopCoroutine("ChangeHeight");
			StartCoroutine("ChangeHeight", standingHeight);
		}
		Hand[] array = hands;
		foreach (Hand hand in array)
		{
			if (hand.interactState == InteractType.grab && hand.grabTarget != null)
			{
				float num5 = Vector3.Distance(base.transform.position, hand.grabTarget.transform.position);
				float num6 = hand.grabTarget.holdDistance * 0.5f;
				if (num5 < num6)
				{
					Vector3 vector2 = base.transform.position - hand.grabTarget.transform.position;
					vector2.y = 0f;
					vector2 = vector2.normalized;
					vel += vector2 * (0f - (num5 - num6)) * Time.fixedDeltaTime * 0.5f;
				}
			}
		}
		if (!grappled)
		{
			vel.y += num2 * Time.fixedDeltaTime;
		}
		else
		{
			vel.y += num2 * Time.fixedDeltaTime * 0.8f;
		}
		if (isGrounded)
		{
			if (!isSliding)
			{
				vel.y = Mathf.Max(vel.y, -0.05f);
				curDrag = ((!(moveAxis.magnitude > Mathf.Epsilon)) ? (curDrag * (frictionMultiplier * curFootstep.friction)) : (curDrag * 15f));
			}
		}
		else
		{
			curSpeed *= airControl;
			if (IsHanging() && hitTime > 0f)
			{
				if (sprinting)
				{
					curDrag *= wallfrictionMultiplier;
				}
				else if (crouchPressed && !grappled)
				{
					curDrag *= wallfrictionMultiplier * 30f;
					vel = Vector3.Lerp(vel, Vector3.zero, Time.deltaTime * 5f);
				}
				else
				{
					curDrag *= wallfrictionMultiplier * 3f;
				}
			}
		}
		if (!IsMoveLocked() && !CommandConsole.IsConsoleVisible())
		{
			if (sprinting && isGrounded && !isSliding)
			{
				curSpeed = sprintSpeed;
				camSway = Mathf.Sin(Time.time * headbobSprintSwayFrequency + headbobSprintSwayOffset) * headbobSprintSwayAmount;
				if (!SettingsManager.settings.disableSprintFov)
				{
					curFOV = sprintFOV;
				}
				invRoot.transform.localPosition = Vector3.Lerp(invRoot.transform.localPosition, new Vector3(0f, Mathf.Sin(Time.time * headbobSprintFrequency + sprintHeadbobOffset) * sprintHeadbob, 0f), Time.fixedDeltaTime * 5f);
			}
			else if (crouching && !isSliding)
			{
				curSpeed = crouchSpeed;
				curFOV = SettingsManager.settings.playerFOV;
			}
			else
			{
				curFOV = SettingsManager.settings.playerFOV;
				invRoot.transform.localPosition = Vector3.Lerp(invRoot.transform.localPosition, new Vector3(0f, Mathf.Sin(Time.time * headbobFrequency) * headbob, 0f), Time.fixedDeltaTime * 5f);
			}
		}
		FootstepAudio(moveAxis, curSpeed);
		for (int j = 0; j < hands.Length; j++)
		{
			if ((bool)hands[j].grabTarget)
			{
				float num7 = 0f;
				if (hands[j].grabTarget.stuck)
				{
					num7 = hands[j].grabTarget.stuckStrength * 0.1f;
				}
				curSpeed = Mathf.Clamp(curSpeed - hands[j].grabTarget.GetRigidbody().mass * 0.1f - num7, 0f, curSpeed);
			}
		}
		Vector3 vector3 = Hang(ref moveAxis, ref curSpeed, ref curDrag);
		curSpeed *= inventory.GetEncumberance();
		if (gMan.lockPlayer || gMan.freecam || gMan.lockPlayerInput)
		{
			moveAxis = Vector3.zero;
		}
		float num8 = num * curBuffs.GetBuff("addSpeed") + 1f;
		if (IsHanging() && !isGrounded)
		{
			num8 *= num * curBuffs.GetBuff("addHangSpeed") + 1f;
		}
		vel += (moveAxis * (curSpeed * num8 * curFootstep.moveSpeed) + vector3 * 1.5f) * Time.fixedDeltaTime * 0.15f;
		float num9 = curDrag * vel.sqrMagnitude;
		Vector3 vector4 = -vel.normalized * num9;
		vel += Vector3.ClampMagnitude(vector4 * Time.fixedDeltaTime, vel.magnitude / 2f);
		if (!canJumpThisFrame)
		{
			timeSinceGrounded = coyoteTime + 0.01f;
		}
		if ((timeSinceGrounded < coyoteTime || playerState == PlayerState.hanging || extraJumpsRemaining > 0) && !gMan.lockPlayer && !gMan.freecam && !gMan.lockPlayerInput && canJumpThisFrame)
		{
			if (InputManager.GetButton("Jump").Pressed && !hasJumped)
			{
				Jump(flag);
			}
			else if (!InputManager.GetButton("Jump").Pressed)
			{
				hasJumped = false;
			}
		}
		verticalSlide = false;
		float num10 = Vector3.Dot(vel.normalized, hitNormal);
		Action<string, string> updateDebugText = DebugMenu.UpdateDebugText;
		Vector3 vector5 = hitNormal;
		updateDebugText("hitnormal", "HIT NORMAL: " + vector5.ToString());
		if (cConHit != null)
		{
			DebugMenu.UpdateDebugText("cconhitnormal", "CCON HIT NORMAL: " + cConHit.normal.ToString());
		}
		if (hitTime >= 0f && num10 <= 0f && num3 >= 85f)
		{
			vel = Vector3.ProjectOnPlane(vel, hitNormal);
			verticalSlide = true;
		}
		DebugMenu.UpdateDebugText("verticalSlide", "Vertical Slide: " + verticalSlide);
		DebugMenu.UpdateDebugText("hitdot", "Slide Dot: " + num10);
		DebugMenu.UpdateDebugText("slideangle", "Slide Angle: " + num3);
		cCon.Move(vel * Time.fixedDeltaTime * 175f);
		if (!verticalSlide && isGrounded)
		{
			Vector3 vector6 = cCon.velocity * Time.fixedDeltaTime;
			vel.x = Mathf.Clamp(vel.x, 0f - Mathf.Abs(vector6.x), Mathf.Abs(vector6.x));
			vel.z = Mathf.Clamp(vel.z, 0f - Mathf.Abs(vector6.z), Mathf.Abs(vector6.z));
			vel.y = Mathf.Clamp(vel.y, 0f - Mathf.Abs(vector6.y), Mathf.Abs(vector6.y));
		}
		DebugMenu.UpdateDebugText("player-position", "Current Player Position: " + base.transform.position.ToString());
		DebugMenu.UpdateDebugText("player-controller-velocity", "CVEL: " + cCon.velocity.ToString());
		DebugMenu.UpdateDebugText("player-drag", "Current Player Drag: " + curDrag);
		if (CL_UIManager.debug && cConHit != null)
		{
			CL_DebugView.draw.Circle(cConHit.point, cConHit.normal, 0.3f);
			CL_DebugView.draw.Arrow(cConHit.point, cConHit.point + cConHit.normal, Color.gray);
			CL_DebugView.draw.Arrow(cConHit.point, cConHit.point + jumpDir, Color.blue);
			CL_DebugView.draw.Arrow(base.transform.position + base.transform.forward, base.transform.position + base.transform.forward + hitNormal, Color.blue);
			CL_DebugView.draw.Arrow(base.transform.position + base.transform.forward, base.transform.position + base.transform.forward + cConHit.normal, Color.green);
			CL_DebugView.draw.Arrow(base.transform.position + base.transform.forward, base.transform.position + base.transform.forward + climbDir, Color.yellow);
			if (IsHanging())
			{
				CL_DebugView.draw.Arrow(cConHit.point, cConHit.point + climbDir, Color.red);
			}
		}
		if (hitTime <= 0f)
		{
			isSliding = false;
		}
		canJumpThisFrame = true;
		WindSound();
		void Unparent()
		{
			if (softParent.IsParented())
			{
				Vector3 deltaWorldVelocity = softParent.GetDeltaWorldVelocity();
				softParent.Unparent();
				float num11 = 1f;
				if (IsHanging())
				{
					num11 *= 0.05f;
				}
				vel += deltaWorldVelocity * 0.005f * num11;
			}
		}
	}

	private void OnStopSprinting()
	{
		Hand[] array = hands;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].GetViewSway().UnsetCustomParameters();
		}
	}

	private void OnStartSprinting()
	{
	}

	public void Jump(bool canJumpBoost = false, float mult = 1f)
	{
		bool flag = false;
		bool flag2 = false;
		if (playerState == PlayerState.hanging)
		{
			Hand[] array = hands;
			foreach (Hand hand in array)
			{
				if (hand.interactState != InteractType.hanging)
				{
					continue;
				}
				if (hand.handhold != null)
				{
					if (hand.handhold.allowAirbornJump || IsGrounded(includeCoyoteTime: true))
					{
						flag = true;
						hand.handhold.OnPlayerJump(hand);
						if (hand.handhold.dropOnJump)
						{
							hand.gripStrength -= climbJumpDrain / (1f + curBuffs.GetBuff("addGripStrength")) * hand.handhold.jumpStrainMult;
							StopInteraction(hand.id, "jump");
						}
					}
					else if (extraJumpsRemaining > 0)
					{
						flag = true;
						hand.handhold.OnPlayerJump(hand, doubleJump: true);
						flag2 = true;
					}
				}
				else
				{
					StopInteraction(hand.id, "jump");
					hand.gripStrength -= climbJumpDrain / (1f + curBuffs.GetBuff("addGripStrength"));
					flag = true;
				}
			}
		}
		else
		{
			flag = true;
		}
		Vector3 vector = (IsHanging() ? climbDir : jumpDir).normalized * (jumpHeight * (1f + curBuffs.GetBuff("addJump"))) * (0f - gravity) * Mathf.Min(inventory.GetEncumberance() * 2f, 1f);
		if (!flag)
		{
			return;
		}
		bool flag3 = false;
		if (vel.y < 0f)
		{
			vel.y = 0f;
		}
		if ((!(timeSinceGrounded < coyoteTime) && playerState != PlayerState.hanging) || flag2)
		{
			extraJumpsRemaining--;
			flag2 = true;
			AddGripStrength(curBuffs.GetBuff("addStaminaAfterExtraJump"));
		}
		else
		{
			AddGripStrength(curBuffs.GetBuff("addStaminaAfterJump"));
			if (canJumpBoost && isGrounded)
			{
				timeSinceJumpBoost = 0f;
				AddGripStrength(curBuffs.GetBuff("addStaminaAfterJumpBoost"));
				camRoot.ShakeCamera(0.06f);
				if (moveAxis.magnitude > 0.3f)
				{
					vector += moveAxis * curBuffs.GetBuff("addJumpBoost") + Vector3.up * 0.02f * mult;
				}
				else
				{
					vector += Vector3.up * curBuffs.GetBuff("addJumpBoost") * 0.55f * mult;
				}
				flag3 = true;
			}
		}
		timeSinceGrounded = coyoteTime;
		hasJumped = true;
		if (Vector3.Dot(climbDir, Vector3.up) > 0f)
		{
			climbDir = Vector3.up;
		}
		vel.y = Mathf.Max(vel.y, vector.y);
		vel.x += vector.x;
		vel.z += vector.z;
		wishVel = vector;
		if (flag2)
		{
			clipHandler.GetGroup("perk").GetSet("doublejump").Play(1f);
		}
		else if (flag3)
		{
			clipHandler.GetGroup("perk").GetSet("jumpboost").Play(1f);
		}
		else if (SettingsManager.settings.voice == 1)
		{
			clipHandler.GetGroup("movement").GetSet("jump").Play(1f, audioChannels[2]);
		}
		else
		{
			clipHandler.GetGroup("movement").GetSet("fem-jump").Play(1f, audioChannels[2]);
		}
		isGrounded = false;
		ViewSway.RecieveGlobalImpulse(Vector3.up * 0.2f);
	}

	private Vector3 Hang(ref Vector3 moveAxis, ref float curSpeed, ref float curDrag)
	{
		float num = (grappled ? 0.25f : 1f);
		Vector3 zero = Vector3.zero;
		if (playerState == PlayerState.hanging)
		{
			curSpeed = speed;
			float num2 = 1.2f;
			float num3 = 0f;
			if (!isGrounded)
			{
				climbDir = (hasHit ? MostYFacingPerpendicular(hitNormal) : Vector3.up);
				if (climbDir != Vector3.up)
				{
					climbDir += hitNormal * 0.1f;
				}
				DebugMenu.UpdateDebugText("player-climbBool", "Player is Climbing against Surface");
			}
			else
			{
				climbDir = Vector3.up;
				DebugMenu.UpdateDebugText("player-climbBool", "Player is NOT Climbing against Surface");
			}
			if (Physics.Raycast(cam.transform.position, base.transform.forward, out var _, cCon.radius * 2.5f, jumpMask) && IsHanging())
			{
				moveAxis = base.transform.right * inputAxis.x * 0.5f + inputAxis.y * Vector3.Lerp(cam.transform.forward, -climbDir, 0.3f).normalized;
			}
			else
			{
				moveAxis = base.transform.right * inputAxis.x * 0.5f + inputAxis.y * (cam.transform.forward + climbDir);
			}
			Vector3 vector = Vector3.zero;
			float num4 = interactDistance * (1f + curBuffs.GetBuff("addReach"));
			float num5 = 0f;
			for (int i = 0; i < hands.Length; i++)
			{
				if (hands[i].interactState != InteractType.hanging || IsNullOrDestroyed(hands[i].currentInteract))
				{
					continue;
				}
				Transform holdTarget = hands[i].holdTarget;
				Vector3 vector2 = hands[i].currentInteract.GetGameObject().transform.TransformPoint(hands[i].holdPosition) - base.transform.position;
				float magnitude = vector2.magnitude;
				if (magnitude <= num2)
				{
					vector2 *= 0f;
				}
				else
				{
					vector2 = vector2.normalized * (magnitude - num2);
				}
				if (magnitude > num4 * 1.25f)
				{
					vector2 *= 4f;
					if (magnitude > num4 * 2f)
					{
						StopInteraction(i);
					}
				}
				zero += vector2;
				if (hitNormal != Vector3.zero)
				{
					zero += hitNormal * 0.09f;
				}
				float num6 = Vector3.Dot(cam.transform.forward, Vector3.up);
				CL_Handhold component = holdTarget.GetComponent<CL_Handhold>();
				if (num6 >= 0f)
				{
					num3 = Mathf.Clamp(num3 + inputAxis.y * 0.015f, 0f, 0.02f);
					if (component != null)
					{
						num3 *= component.GetClimbMult();
					}
					if (num6 > 0.5f)
					{
						num3 *= 1f + num * curBuffs.GetBuff("addClimb");
					}
				}
				else if (num6 < 0f)
				{
					float t = Mathf.Abs(num6);
					num3 = Mathf.Clamp(num3 + Mathf.Lerp(inputAxis.y, 0f - inputAxis.y, t) * 0.015f, 0f, 0.02f);
					if (component != null)
					{
						num3 *= component.GetClimbMult();
					}
				}
				vel.x += climbDir.x * num3 * Time.fixedDeltaTime;
				vel.y = Mathf.Lerp(vel.y, num3 * climbDir.y, Time.fixedDeltaTime * 8f * Mathf.Clamp(hands[i].holdTime, 0f, 2f) * component.hangVelAdjust);
				vel.z += climbDir.z * num3 * Time.fixedDeltaTime;
				if (component != null)
				{
					vel.y += component.GetGravity() * Time.fixedDeltaTime;
				}
				curDrag = Mathf.Max(curDrag, dragCoefficient * hands[i].dragMult);
				num5 = ((!(component != null)) ? 1f : component.speedMult);
				if (moveAxis.magnitude < 0.05f && crouchPressed)
				{
					vel.y = 0f;
					vel = Vector3.Lerp(vel, Vector3.zero, Time.deltaTime * 5f);
				}
				vector = Vector3.ClampMagnitude(vector + hands[i].GetVelocity(), Mathf.Max(vector.magnitude, hands[i].GetVelocity().magnitude));
			}
			if (timeSinceGrounded > 0.1f)
			{
				zero += vector * -0.06f;
			}
			curSpeed *= 1f + curBuffs.GetBuff("addClimb");
			curSpeed *= num5;
		}
		else
		{
			DebugMenu.UpdateDebugText("player-climbBool", "Player is NOT Climbing");
		}
		return zero;
	}

	public void AddExtraJumps(int i)
	{
		extraJumpsRemaining += i;
	}

	public void AddPerk(Perk perk, int stackAmount = 1)
	{
		foreach (Perk perk3 in perks)
		{
			if (perk.id == perk3.id)
			{
				perk3.AddStack(stackAmount);
				return;
			}
		}
		Perk perk2 = UnityEngine.Object.Instantiate(perk);
		perks.Add(perk2);
		perk2.stackAmount = stackAmount;
		perk2.Initialize(this);
		if (oldPerks == null)
		{
			oldPerks = new List<Perk>();
		}
		oldPerks.Add(UnityEngine.Object.Instantiate(perk));
		UnityEngine.Object.Instantiate(perkIconAsset, perkIconHolder).SetPerk(perk2);
	}

	public List<Perk> GetOldPerks()
	{
		return oldPerks;
	}

	public void RemoveAllPerks()
	{
		if (perks != null && perks.Count != 0)
		{
			for (int num = perks.Count - 1; num >= 0; num--)
			{
				perks[num].RemoveFromPlayer();
			}
			perks.Clear();
		}
	}

	public void RemovePerk(Perk perk, bool removeAll = true)
	{
		if (perks.Contains(perk) && !removeAll && perk.stackAmount > 1)
		{
			perk.RemoveStack();
			return;
		}
		perk.ClearPerkEffects();
		perks.Remove(perk);
	}

	public void RemovePerk(string perkID, bool removeAll = true)
	{
		Perk perk = null;
		foreach (Perk perk2 in perks)
		{
			if (perk2.id == perkID)
			{
				perk = perk2;
				break;
			}
		}
		if (!(perk == null))
		{
			RemovePerk(perk, removeAll);
		}
	}

	public bool HasPerk(string perkID)
	{
		foreach (Perk perk in perks)
		{
			if (perk.id == perkID)
			{
				return true;
			}
		}
		return false;
	}

	public Perk GetPerk(string perkID)
	{
		foreach (Perk perk in perks)
		{
			if (perk.id == perkID)
			{
				return perk;
			}
		}
		return null;
	}

	public void Buff(BuffContainer buff)
	{
		curBuffs.AddBuff(buff);
	}

	private void ApplyBuffEffects()
	{
		gMan.uiMan.SetVignette("roids", curBuffs.GetBuff("roided"));
		gMan.uiMan.SetVignette("goop", curBuffs.GetBuff("gooped"));
		gMan.uiMan.SetVignette("pills", curBuffs.GetBuff("pilled"));
		gMan.uiMan.SetVignette("boost", curBuffs.GetBuff("boosted"));
		gMan.uiMan.SetVignetteTarget("unbound", curBuffs.GetBuff("unbound"));
		gMan.uiMan.SetVignette("freezing", curBuffs.GetBuff("freezing"));
		gMan.uiMan.SetVignette("warming", curBuffs.GetBuff("warming") + entityEffects.fire * 2f);
		gMan.uiMan.SetVignette("poisoned", curBuffs.GetBuff("poisoned"));
	}
}
