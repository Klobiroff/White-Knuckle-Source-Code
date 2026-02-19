using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_CosmeticInfoPanel : MonoBehaviour
{
	public UI_CosmeticsMenu menu;

	public UI_CosmeticButton cosmeticButton;

	public Cosmetic_Base selectedCosmetic;

	public Sprite defaultHandSprite;

	public Sprite activeHandSprite;

	public Material defaultHandMaterial;

	public Image handIcon;

	public TMP_Text nameText;

	public TMP_Text authorText;

	public TMP_Text descText;

	public TMP_Text debugText;

	public GameObject paletteRoot;

	public Image paletteTexture;

	public Action OnCloseMenu;

	public CanvasGroup parentGroup;

	private bool isPressed;

	public void Open(Cosmetic_Base cosmetic)
	{
		parentGroup.interactable = false;
		base.gameObject.SetActive(value: true);
		paletteRoot.SetActive(value: false);
		cosmeticButton?.Initialize(cosmetic, menu);
		selectedCosmetic = cosmetic;
		if (cosmetic.GetInfoSprite() == null)
		{
			handIcon.sprite = defaultHandSprite;
		}
		else
		{
			handIcon.sprite = cosmetic.GetInfoSprite();
		}
		handIcon.material = defaultHandMaterial;
		handIcon.material = UnityEngine.Object.Instantiate(defaultHandMaterial);
		handIcon.material.CopyPropertiesFromMaterial(defaultHandMaterial);
		nameText.text = cosmetic.cosmeticInfo.cosmeticName;
		authorText.text = cosmetic.cosmeticInfo.author;
		descText.text = cosmetic.cosmeticInfo.description;
		UpdateSprite();
		handIcon.material.SetFloat("_IgnoreWorld", 1f);
	}

	private void Update()
	{
		if (!(selectedCosmetic.cosmeticInfo.tag == "hand"))
		{
			return;
		}
		if (InputManager.GetButton("Hand-Left").Pressed)
		{
			if (!isPressed)
			{
				handIcon.sprite = activeHandSprite;
				UpdateSprite();
				isPressed = true;
			}
		}
		else if (isPressed)
		{
			handIcon.sprite = defaultHandSprite;
			UpdateSprite();
			isPressed = false;
		}
	}

	public void UpdateSprite()
	{
		if (selectedCosmetic.cosmeticInfo.tag == "hand")
		{
			Cosmetic_HandItem cosmetic_HandItem = selectedCosmetic as Cosmetic_HandItem;
			cosmetic_HandItem.SwapUISprite(handIcon);
			Material material = handIcon.material;
			handIcon.material = UnityEngine.Object.Instantiate(material);
			handIcon.material.CopyPropertiesFromMaterial(material);
			handIcon.material.SetFloat("_IgnoreWorld", 1f);
			if (cosmetic_HandItem.cosmeticData.palettes != null && cosmetic_HandItem.cosmeticData.palettes.Count > 0)
			{
				debugText.text = cosmetic_HandItem.cosmeticData.palettes[cosmetic_HandItem.currentPaletteId].title + $" ({cosmetic_HandItem.currentPaletteId + 1}/{cosmetic_HandItem.cosmeticData.palettes.Count})";
				paletteTexture.material.SetTexture("_OverlayMult", cosmetic_HandItem.cosmeticData.palettes[cosmetic_HandItem.currentPaletteId].texture);
				paletteRoot.SetActive(value: true);
			}
			else
			{
				paletteRoot.SetActive(value: false);
			}
		}
	}

	public void Close()
	{
		parentGroup.interactable = true;
		base.gameObject.SetActive(value: false);
	}

	public void ChangePalette()
	{
		handIcon.material = UnityEngine.Object.Instantiate(defaultHandMaterial);
		handIcon.material.CopyPropertiesFromMaterial(defaultHandMaterial);
		if (selectedCosmetic.cosmeticInfo.tag == "hand")
		{
			Cosmetic_HandItem cosmetic_HandItem = selectedCosmetic as Cosmetic_HandItem;
			cosmetic_HandItem.SwapPalette();
			CL_CosmeticManager.CosmeticSaveData.GetCosmeticSaveData().UpdateCosmeticData(selectedCosmetic, selectedCosmetic.GetCosmeticSaveData());
			debugText.text = "Palette: " + cosmetic_HandItem.currentPaletteId;
			cosmetic_HandItem.SwapUISprite(handIcon);
			Material material = handIcon.material;
			handIcon.material = UnityEngine.Object.Instantiate(material);
			handIcon.material.CopyPropertiesFromMaterial(material);
			if (cosmetic_HandItem.cosmeticData.palettes != null && cosmetic_HandItem.cosmeticData.palettes.Count > 0)
			{
				debugText.text = cosmetic_HandItem.cosmeticData.palettes[cosmetic_HandItem.currentPaletteId].title + $" ({cosmetic_HandItem.currentPaletteId + 1}/{cosmetic_HandItem.cosmeticData.palettes.Count})";
				paletteTexture.material.SetTexture("_OverlayMult", cosmetic_HandItem.cosmeticData.palettes[cosmetic_HandItem.currentPaletteId].texture);
			}
			handIcon.material.SetFloat("_IgnoreWorld", 1f);
		}
	}
}
