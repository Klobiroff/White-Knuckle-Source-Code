using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class App_PerkPage : MonoBehaviour
{
	public enum PerkPageType
	{
		regular,
		unstable
	}

	public PerkPageType perkPageType;

	public List<Perk> perks;

	public List<string> requiredPerkTags = new List<string> { "standard" };

	public App_PerkPage_Card cardAsset;

	public Transform cardParent;

	public GameObject perksNotAvailableScreen;

	public Image iconAsset;

	public Transform iconParent;

	public int minCards = 1;

	public int maxCards = 3;

	private List<App_PerkPage_Card> cards;

	private App_PerkPage_Card selectedCard;

	public Button purchaseButton;

	public OS_Window fulfillmentWindow;

	private OS_Window window;

	private string id;

	private OS_Manager os;

	private int lastRoaches;

	private bool fullfilled;

	public int refreshCost = 15;

	public GameObject outOfPerksRoot;

	public GameObject reloadSettingsRoot;

	private void Start()
	{
		window = GetComponent<OS_Window>();
		id = Guid.NewGuid().ToString();
		cards = new List<App_PerkPage_Card>();
		os = window.os;
		lastRoaches = CL_GameManager.roaches;
		Dictionary<string, string> dictionary = DarkMachineFunctions.ParseKeyValueString(window.file.fileInfo.data);
		if (dictionary.ContainsKey("perkTags"))
		{
			List<string> list = DarkMachineFunctions.ParseStringArray(dictionary["perkTags"]);
			if (list != null && list.Count > 0)
			{
				requiredPerkTags = list;
			}
			foreach (string item in list)
			{
				Debug.Log("Required Perk Tag: " + item);
			}
		}
		GenerateCards();
		CheckIronKnuckle();
	}

	private void OnEnable()
	{
		GenerateIcons();
		CheckIronKnuckle();
	}

	private void CheckIronKnuckle()
	{
		if (SettingsManager.settings.g_iron)
		{
			Message_Manager.Message_Packet message_Packet = new Message_Manager.Message_Packet();
			message_Packet.type = "default";
			message_Packet.closeText = "Quit";
			message_Packet.closeFunction = window.CloseApp;
			message_Packet.message = "You are playing in IRON KNUCKLE mode. No perks for you!";
			message_Packet.screenPos = new Vector2(0f, 0f);
			window.os.messageManager.CreateMessage(message_Packet);
		}
	}

	private void Update()
	{
		if (fullfilled || lastRoaches == CL_GameManager.roaches)
		{
			return;
		}
		selectedCard = cards[0];
		for (int i = 0; i < cards.Count; i++)
		{
			App_PerkPage_Card app_PerkPage_Card = cards[i];
			if (i == 0)
			{
				app_PerkPage_Card.SelectCard();
			}
			else
			{
				app_PerkPage_Card.DeselectCard();
			}
			app_PerkPage_Card.UpdateCard();
		}
		lastRoaches = CL_GameManager.roaches;
	}

	private void GenerateCards(bool refresh = false)
	{
		List<string> list = new List<string>();
		if (cards.Count > 0)
		{
			for (int num = cards.Count - 1; num >= 0; num--)
			{
				if (refresh)
				{
					list.Add(cards[num].perk.id);
				}
				UnityEngine.Object.Destroy(cards[num].gameObject);
			}
			cards.Clear();
		}
		CL_GameManager.SessionFlag gameFlag = CL_GameManager.GetGameFlag("recieved-" + os.worldInterface.computerID + "-perk");
		if (gameFlag != null && gameFlag.state)
		{
			outOfPerksRoot.SetActive(value: true);
			reloadSettingsRoot.SetActive(value: false);
			return;
		}
		if (os.worldInterface.GetSeed() != -1)
		{
			UnityEngine.Random.InitState(os.worldInterface.GetSeed());
		}
		int num2 = UnityEngine.Random.Range(minCards, maxCards + 1);
		List<Perk> list2 = new List<Perk>();
		list2.AddRange(CL_AssetManager.GetFullCombinedAssetDatabase().perkAssets);
		for (int num3 = list2.Count - 1; num3 >= 0; num3--)
		{
			if (perkPageType == PerkPageType.regular)
			{
				if (list2[num3].spawnPool != Perk.PerkPool.standard)
				{
					list2.RemoveAt(num3);
					continue;
				}
			}
			else if (perkPageType == PerkPageType.unstable && list2[num3].spawnPool != Perk.PerkPool.unstable)
			{
				list2.RemoveAt(num3);
				continue;
			}
			if (requiredPerkTags != null && requiredPerkTags.Count > 0)
			{
				Debug.Log("Has Required Tags");
				bool flag = false;
				foreach (string requiredPerkTag in requiredPerkTags)
				{
					if (list2[num3].tags.Contains(requiredPerkTag))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list2.RemoveAt(num3);
				}
			}
			if (refresh && list2.Count > maxCards && list != null && list.Contains(list2[num3].id))
			{
				Debug.Log("Removing Perk: " + list2[num3].id);
				list2.RemoveAt(num3);
			}
		}
		for (int i = 0; i < num2; i++)
		{
			App_PerkPage_Card component = UnityEngine.Object.Instantiate(cardAsset, cardParent.position, Quaternion.identity, cardParent).GetComponent<App_PerkPage_Card>();
			bool flag2 = false;
			Perk perk = null;
			int num4 = 0;
			while (!flag2 && num4 < 100)
			{
				num4++;
				perk = list2[UnityEngine.Random.Range(0, list2.Count)];
				if (!perk.CanSpawn())
				{
					Debug.Log("Found perk which can't spawn." + perk.name);
				}
				else if (perkPageType == PerkPageType.unstable)
				{
					flag2 = true;
				}
				else if ((i < num2 - 1 && perk.cost == 0) || (i == num2 - 1 && perk.cost > 0))
				{
					flag2 = true;
				}
			}
			list2.Remove(perk);
			perk = UnityEngine.Object.Instantiate(perk);
			int num5 = 0;
			if (CL_GameManager.gMan.GetPlayerBestTravelDistance() > 2000f)
			{
				num5 = Mathf.RoundToInt((CL_GameManager.gMan.GetPlayerBestTravelDistance() - 2000f) / 200f);
			}
			perk.cost += num5;
			perk.cost = Mathf.Min(perk.cost, 99);
			component.Initialize(this, perk);
			cards.Add(component);
		}
		SubmitCard(cards[0]);
	}

	private void GenerateIcons()
	{
		foreach (Transform item in iconParent.transform)
		{
			UnityEngine.Object.Destroy(item.gameObject);
		}
		List<Perk> list = CL_GameManager.gMan.localPlayer.perks;
		if (list.Count == 0)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			Image image = UnityEngine.Object.Instantiate(iconAsset, iconParent.position, Quaternion.identity, iconParent);
			image.sprite = list[i].icon;
			image.GetComponent<Tooltip>().tip = $"{list[i].GetTitle(includeColor: true)}<color=#C7C7C7> ({list[i].stackAmount}x)\n<color=\"grey\">{list[i].GetDescription(adjusted: true, total: true)}</color>";
			if (list[i].GetStackAmount() > 1)
			{
				image.GetComponentInChildren<TMP_Text>().text = $"x{list[i].GetStackAmount()}";
			}
		}
	}

	public void SelectCard(App_PerkPage_Card selection)
	{
		foreach (App_PerkPage_Card card in cards)
		{
			if (card != selection)
			{
				if (card != selectedCard)
				{
					card.DeselectCard();
				}
			}
			else if (card != selectedCard)
			{
				card.SelectCard();
			}
			card.UpdateCard();
		}
	}

	public void SubmitCard(App_PerkPage_Card selection)
	{
		foreach (App_PerkPage_Card card in cards)
		{
			if (card != selection)
			{
				card.DeselectCard();
			}
			else
			{
				card.SubmitCard();
				selectedCard = selection;
			}
			card.UpdateCard();
		}
	}

	public void PurchaseSelected()
	{
		if (selectedCard == null || SettingsManager.settings.g_iron || !selectedCard.CanAfford())
		{
			return;
		}
		fullfilled = true;
		reloadSettingsRoot.SetActive(value: false);
		foreach (App_PerkPage_Card card in cards)
		{
			if (card != selectedCard)
			{
				card.DisableCard();
			}
			else
			{
				card.BuyCard();
			}
			card.LockCard();
			card.UpdateCard();
		}
		purchaseButton.interactable = false;
		if (os.worldInterface.computerID != "")
		{
			CL_GameManager.SetGameFlag("recieved-" + os.worldInterface.computerID + "-perk", state: true);
		}
		if (perkPageType == PerkPageType.regular)
		{
			StartCoroutine(StandardPurchaseSequence());
			os.audioClipHandler.PlaySound("perk:buy");
		}
		else if (perkPageType == PerkPageType.unstable)
		{
			StartCoroutine(UnstablePurchaseSequence());
		}
	}

	private IEnumerator StandardPurchaseSequence()
	{
		os.audioClipHandler.PlaySound("os:error");
		OS_Window purchaseWindow = os.CreateAppWindow(fulfillmentWindow, window.id + "-purchase");
		while (purchaseWindow != null)
		{
			yield return null;
		}
		os.cameraControl.EndTakeover();
		os.SetInteractable(b: false);
		while (os.cameraControl.isTakingOver)
		{
			yield return null;
		}
		ENT_Player.playerObject.Lock();
		ENT_Player.playerObject.UnlockCamera();
		ENT_Player.playerObject.hands[0].SetLocked(b: true);
		ENT_Player.playerObject.hands[1].SetLocked(b: false);
		os.canControl = false;
		os.worldInterface.lever.SetInteractable(b: true);
		ENT_Player.playerObject.SetInteractWhitelist(new List<string> { "Injection-Lever" });
		while (!os.worldInterface.systemData.leverPulled)
		{
			ENT_Player.playerObject.hands[0].MoveTo(os.worldInterface.handPositions[0].position);
			ENT_Player.playerObject.hands[0].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("normal"));
			ENT_Player.playerObject.hands[0].handModel.transform.localScale = Vector3.one * 0.8f;
			yield return null;
		}
		Debug.Log(os.worldInterface.systemData.leverPulled);
		ENT_Player.playerObject.hands[1].SetLocked(b: true);
		float timer = 0f;
		while (timer < 0.5f)
		{
			ENT_Player.playerObject.hands[0].MoveTo(os.worldInterface.handPositions[0].position);
			ENT_Player.playerObject.hands[0].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("normal"));
			ENT_Player.playerObject.hands[0].handModel.transform.localScale = Vector3.one * 0.8f;
			ENT_Player.playerObject.hands[1].MoveTo(os.worldInterface.lever.transform.GetChild(0).transform.position);
			ENT_Player.playerObject.hands[1].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("grab"));
			ENT_Player.playerObject.hands[1].handModel.transform.localScale = Vector3.one * 0.8f;
			timer += Time.deltaTime;
			yield return null;
		}
		os.worldInterface.lever.SetInteractable(b: false);
		os.worldInterface.lever.SetState(b: false);
		ENT_Player.playerObject.StopInteractWhitelist();
		window.os.audioClipHandler.PlaySound("perk:inject");
		CL_GameManager.gMan.localPlayer.Damage(5f, "nonlethal");
		CL_GameManager.gMan.localPlayer.hands[0].SetGripStrength(0.5f);
		CL_GameManager.gMan.localPlayer.AddPerk(UnityEngine.Object.Instantiate(selectedCard.perk));
		BuffContainer newBuff = new BuffContainer();
		newBuff.loseOverTime = true;
		newBuff.loseRate = 0.05f;
		newBuff.buffs = new List<BuffContainer.Buff>();
		newBuff.buffs.Add(new BuffContainer.Buff
		{
			id = "pilled",
			maxAmount = 0.5f
		});
		newBuff.SetMultiplier(1f);
		newBuff.Initialize();
		os.worldInterface.GetEventController().PlayEvent("injector-plunge");
		CL_UIManager.instance.SetVignette("bloodied", 1f);
		for (timer = 0f; timer < 0.5f; timer += Time.deltaTime)
		{
			ENT_Player.playerObject.hands[0].MoveTo(os.worldInterface.handPositions[0].position);
			ENT_Player.playerObject.hands[0].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("open"));
			ENT_Player.playerObject.hands[0].handModel.transform.localScale = Vector3.one * 0.8f;
			ENT_Player.playerObject.hands[1].MoveTo(os.worldInterface.lever.transform.GetChild(0).transform.position);
			ENT_Player.playerObject.hands[1].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("grab"));
			ENT_Player.playerObject.hands[1].handModel.transform.localScale = Vector3.one * 0.8f;
			yield return null;
		}
		timer = 0f;
		while (timer < 0.5f)
		{
			ENT_Player.playerObject.hands[0].MoveTo(os.worldInterface.handPositions[0].position);
			ENT_Player.playerObject.hands[0].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("normal"));
			ENT_Player.playerObject.hands[0].handModel.transform.localScale = Vector3.one * 0.8f;
			ENT_Player.playerObject.hands[1].MoveTo(os.worldInterface.lever.transform.GetChild(0).transform.position);
			ENT_Player.playerObject.hands[1].SetSprite(ENT_Player.playerObject.hands[0].GetPoseSprite("grab"));
			ENT_Player.playerObject.hands[1].handModel.transform.localScale = Vector3.one * 0.8f;
			timer += Time.deltaTime;
			yield return null;
		}
		ENT_Player.playerObject.hands[0].SetLocked(b: false);
		ENT_Player.playerObject.hands[1].SetLocked(b: false);
		CL_GameManager.gMan.localPlayer.curBuffs.AddBuff(newBuff);
		GenerateIcons();
		yield return new WaitForSeconds(0.5f);
		CL_UIManager.instance.SetVignetteTarget("bloodied", 0f);
		CL_AchievementManager.SetAchievementValue("ACH_GETPERK", b: true);
		os.Deactivate();
	}

	private IEnumerator UnstablePurchaseSequence()
	{
		os.SetInteractable(b: false);
		yield return new WaitForSeconds(0.1f);
		os.audioClipHandler.PlaySound("os:error");
		CL_AchievementManager.SetAchievementValue("ACH_GETUNSTABLEPERK", b: true);
		yield return new WaitForSeconds(0.1f);
		window.os.audioClipHandler.PlaySound("perk:unstable-inject");
		CL_GameManager.gMan.localPlayer.AddPerk(UnityEngine.Object.Instantiate(selectedCard.perk));
		BuffContainer buffContainer = new BuffContainer();
		buffContainer.loseOverTime = true;
		buffContainer.loseRate = 0.05f;
		buffContainer.buffs = new List<BuffContainer.Buff>();
		buffContainer.buffs.Add(new BuffContainer.Buff
		{
			id = "pilled",
			maxAmount = 0.5f
		});
		buffContainer.SetMultiplier(1f);
		buffContainer.Initialize();
		os.worldInterface.GetEventController().PlayEvent("buy-perk");
		CL_UIManager.instance.SetVignette("bloodied", 1f);
		CL_GameManager.gMan.localPlayer.curBuffs.AddBuff(buffContainer);
		GenerateIcons();
		yield return new WaitForSeconds(0.5f);
		CL_UIManager.instance.SetVignetteTarget("bloodied", 0f);
		os.SetInteractable(b: true);
		os.Deactivate();
	}

	public void PurchaseRefresh()
	{
		if (!fullfilled && CL_GameManager.roaches >= refreshCost)
		{
			CL_GameManager.AddRoaches(-refreshCost);
			GenerateCards(refresh: true);
		}
	}
}
