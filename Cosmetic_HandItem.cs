using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "New Hand Item Cosmetic", menuName = "White Knuckle/Cosmetic/Hand Item")]
public class Cosmetic_HandItem : Cosmetic_Base
{
	[Serializable]
	public class Cosmetic_HandItem_Data
	{
		[Serializable]
		public class ColorPalette
		{
			public string id;

			public string title;

			public string unlock;

			public Texture2D texture;
		}

		[Serializable]
		public class HandEmote
		{
			public string id;

			public string name;

			public string spriteName;

			public Sprite sprite;

			public Vector3 position;
		}

		public string id;

		public string author;

		public string description;

		public string cosmeticName;

		public string unlock;

		public List<HandEmote> emotes;

		public List<ColorPalette> palettes = new List<ColorPalette>();

		public List<string> allowedSpecialtyPoses;

		public bool useGlobalSecondary;

		public List<SwapSprite.SecondaryTextures> globalSecondary;

		internal Material globalMaterialSwap;

		public string globalMaterialBase;

		public bool forceGlobalMaterialOntoHands;

		public bool useCustomStaminaColor;

		public Color customStaminaColor = Color.red;

		public List<SwapSprite> swapSprites;

		public List<InteractSwap> interactSwaps;
	}

	[Serializable]
	public class SwapSprite
	{
		[Serializable]
		public class SecondaryTextures
		{
			public string name;

			public List<string> secondaryTextureNames;

			public List<Sprite> secondaryTextureSprites;

			public float framerate = 1f;

			public bool seperateAnimation;
		}

		public string spriteName;

		public List<string> replacementSpriteNames;

		public List<Sprite> replacementSprites;

		public List<SecondaryTextures> secondaryTextures;

		public float framerate = 1f;

		public float loopTimeOffset;

		public int hand = -1;

		public Vector2 offset;

		public float scale = 1f;

		public float rotation;

		public bool usePalette = true;

		public Material material;

		public string materialBase;
	}

	[Serializable]
	public class InteractSwap
	{
		public string spriteName;

		public string replacementSpriteName;

		public Sprite replacementSprite;
	}

	public class HandMaterials
	{
		public int hand;

		public Dictionary<Material, Material> handMaterialDict;

		private bool initialized;

		public Material GetMaterial(Material sourceMaterial, int h, string rendererName, Cosmetic_HandItem cosmetic)
		{
			if (!initialized)
			{
				initialized = true;
				handMaterialDict = new Dictionary<Material, Material>();
				hand = h;
			}
			if (sourceMaterial == null)
			{
				Debug.LogError("NO MATERIAL FOUND: " + rendererName);
				return null;
			}
			if (handMaterialDict == null)
			{
				handMaterialDict = new Dictionary<Material, Material>();
			}
			if (!handMaterialDict.ContainsKey(sourceMaterial))
			{
				Material material = new Material(sourceMaterial);
				material.name += "-checkmat";
				Debug.Log("Adding new material: " + material?.ToString() + " :: " + material.GetInstanceID());
				handMaterialDict.Add(sourceMaterial, material);
				handMaterialDict.Add(material, material);
			}
			if (handMaterialDict.ContainsKey(sourceMaterial))
			{
				return handMaterialDict[sourceMaterial];
			}
			return null;
		}
	}

	private class ReturnSprite
	{
		public SpriteRenderer spriteRenderer;

		public Sprite returnSprite;

		public Vector3 localposition;

		public Material material;

		public void Initialize(SpriteRenderer rend, Sprite s, Material m)
		{
			spriteRenderer = rend;
			returnSprite = s;
		}

		public void Return()
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.sprite = returnSprite;
			}
			spriteRenderer.transform.localPosition = localposition;
			if (material != null)
			{
				spriteRenderer.sharedMaterial = material;
			}
		}
	}

	public Cosmetic_HandItem_Data cosmeticData;

	private Dictionary<string, Material> materialDict;

	public int currentPaletteId;

	public List<int> currentEmoteIds = new List<int> { 0, 0 };

	private Sprite handSettingsSprite;

	private Dictionary<int, HandMaterials> hands;

	private Dictionary<Sprite, string> spriteNames;

	private Dictionary<string, SwapSprite> swapDict;

	private List<ReturnSprite> returnSprites;

	public override string GetCosmeticType()
	{
		return "hand";
	}

	internal void Initialize()
	{
		materialDict = new Dictionary<string, Material>();
		hands = new Dictionary<int, HandMaterials>();
		Material material = Resources.Load<Material>("Cosmetics/Materials/" + cosmeticData.globalMaterialBase);
		if (material != null)
		{
			materialDict.Add(cosmeticData.globalMaterialBase, UnityEngine.Object.Instantiate(material));
		}
		cosmeticData.globalMaterialSwap = material;
		if (cosmeticData.palettes == null)
		{
			cosmeticData.palettes = new List<Cosmetic_HandItem_Data.ColorPalette>();
		}
		swapDict = new Dictionary<string, SwapSprite>();
		returnSprites = new List<ReturnSprite>();
		foreach (SwapSprite swapSprite in cosmeticData.swapSprites)
		{
			swapDict.Add(swapSprite.spriteName + swapSprite.hand, swapSprite);
			swapDict.Add(swapSprite.spriteName, swapSprite);
			if (!string.IsNullOrEmpty(swapSprite.materialBase))
			{
				Material material2 = UnityEngine.Object.Instantiate(Resources.Load<Material>("Cosmetics/Materials/" + swapSprite.materialBase));
				if (material2 != null)
				{
					materialDict.Add(swapSprite.materialBase, material2);
				}
				swapSprite.material = material2;
			}
		}
		spriteNames = new Dictionary<Sprite, string>();
		CL_CosmeticManager.CosmeticSaveData.GetCosmeticSaveData().LoadDataIntoCosmetic(this);
		CL_GameManager.gMan.StartCoroutine(PrepareIcons());
		IEnumerator PrepareIcons()
		{
			yield return null;
			if (swapDict.ContainsKey("HND_B1A1") && swapDict["HND_B1A1"].replacementSprites != null && swapDict["HND_B1A1"].replacementSprites.Count > 0)
			{
				Texture2D texture = swapDict["HND_B1A1"].replacementSprites[0].texture;
				bool flag = (cosmeticData.palettes != null) & (cosmeticData.palettes.Count > 0);
				Texture2D texture2D = DarkMachineFunctions.ResizeNearest(texture, 512, 512, !flag, (!flag) ? FilterMode.Bilinear : FilterMode.Point, TextureWrapMode.Clamp, mipmap: true);
				Rect rect = new Rect(0f, 0f, texture2D.width, texture2D.height);
				handSettingsSprite = Sprite.Create(texture2D, rect, new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			}
		}
	}

	public override List<string> GetCosmeticSaveData()
	{
		return new List<string>
		{
			"palette:" + currentPaletteId,
			",emote-l:" + currentEmoteIds[0],
			",emote-r:" + currentEmoteIds[1]
		};
	}

	public override void SetCosmeticSaveData(List<string> data)
	{
		if (data != null && data.Count != 0)
		{
			Dictionary<string, string> dictionary = DarkMachineFunctions.ParseKeyValueString(data[0]);
			if (dictionary.ContainsKey("palette"))
			{
				int.TryParse(dictionary["palette"], out currentPaletteId);
			}
			if (dictionary.ContainsKey("emote-l"))
			{
				int result = 0;
				int.TryParse(dictionary["emote-l"], out result);
				currentEmoteIds[0] = result;
			}
			if (dictionary.ContainsKey("emote-r"))
			{
				int result2 = 0;
				int.TryParse(dictionary["emote-r"], out result2);
				currentEmoteIds[1] = result2;
			}
			base.SetCosmeticSaveData(data);
		}
	}

	public void SwapPalette()
	{
		if (cosmeticData.palettes != null && cosmeticData.palettes.Count > 0)
		{
			currentPaletteId++;
			if (currentPaletteId >= cosmeticData.palettes.Count)
			{
				currentPaletteId = 0;
			}
		}
	}

	public void ReturnSprites()
	{
		if (returnSprites == null)
		{
			return;
		}
		foreach (ReturnSprite returnSprite in returnSprites)
		{
			returnSprite.Return();
		}
		returnSprites.Clear();
	}

	public void SpriteSwap(GameObject root, ENT_Player.Hand hand)
	{
		if (hands == null)
		{
			hands = new Dictionary<int, HandMaterials>();
		}
		HandMaterials handMaterials;
		if (!hands.ContainsKey(hand.id))
		{
			handMaterials = new HandMaterials();
			hands.Add(hand.id, handMaterials);
		}
		else
		{
			handMaterials = hands[hand.id];
		}
		SpriteRenderer[] componentsInChildren = root.GetComponentsInChildren<SpriteRenderer>();
		if (componentsInChildren == null)
		{
			return;
		}
		SpriteRenderer[] array = componentsInChildren;
		foreach (SpriteRenderer checkRenderer in array)
		{
			Material sharedMaterial = checkRenderer.sharedMaterial;
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			Hand_SpriteController component = checkRenderer.gameObject.GetComponent<Hand_SpriteController>();
			if (component != null && component.allowGlobalMaterialAssignments)
			{
				if (cosmeticData.globalMaterialSwap != null && cosmeticData.forceGlobalMaterialOntoHands)
				{
					checkRenderer.sharedMaterial = handMaterials.GetMaterial(cosmeticData.globalMaterialSwap, hand.id, checkRenderer.gameObject.name, this);
					flag3 = true;
				}
				if (cosmeticData.useGlobalSecondary && cosmeticData.globalSecondary != null && cosmeticData.globalSecondary.Count > 0)
				{
					foreach (SwapSprite.SecondaryTextures item in cosmeticData.globalSecondary)
					{
						if (item.secondaryTextureSprites.Count > 0)
						{
							if (!flag3)
							{
								checkRenderer.sharedMaterial = handMaterials.GetMaterial(checkRenderer.sharedMaterial, hand.id, checkRenderer.gameObject.name, this);
								flag3 = true;
							}
							int index = Mathf.FloorToInt(Mathf.Repeat(Time.time * item.framerate, item.secondaryTextureSprites.Count));
							checkRenderer.sharedMaterial.SetTexture(item.name, item.secondaryTextureSprites[index].texture);
							flag2 = true;
						}
					}
				}
				if (flag3)
				{
					ReturnSprite returnSprite = new ReturnSprite();
					returnSprite.Initialize(checkRenderer, checkRenderer.sprite, sharedMaterial);
					returnSprite.localposition = checkRenderer.transform.localPosition;
					returnSprites.Add(returnSprite);
				}
			}
			string text = "";
			bool num = checkRenderer != null && checkRenderer.sprite != null;
			if (swapDict == null)
			{
				swapDict = new Dictionary<string, SwapSprite>();
			}
			if (num && spriteNames != null)
			{
				if (!spriteNames.ContainsKey(checkRenderer.sprite))
				{
					spriteNames.Add(checkRenderer.sprite, checkRenderer.sprite.name);
				}
				else
				{
					text = spriteNames[checkRenderer.sprite];
				}
			}
			SwapSprite swap;
			if (num)
			{
				swap = null;
				if (swapDict.ContainsKey(text + hand.id))
				{
					swap = swapDict[text + hand.id];
				}
				else if (swapDict.ContainsKey(text))
				{
					swap = swapDict[text];
				}
				if (swap != null)
				{
					if (swap.hand != -1 && swap.hand != hand.id)
					{
						continue;
					}
					if (text == swap.spriteName)
					{
						int num2 = 0;
						if (swap.replacementSprites != null && swap.replacementSprites.Count > 0)
						{
							if (swap.replacementSprites.Count > 0)
							{
								num2 = Mathf.FloorToInt(Mathf.Repeat(Time.time * swap.framerate + ((hand.id == 0) ? swap.loopTimeOffset : 0f), swap.replacementSprites.Count));
							}
							Sprite sprite = swap.replacementSprites[num2];
							if (checkRenderer.sprite != sprite)
							{
								ReturnSprite returnSprite2 = new ReturnSprite();
								returnSprite2.Initialize(checkRenderer, checkRenderer.sprite, sharedMaterial);
								returnSprite2.localposition = checkRenderer.transform.localPosition;
								returnSprites.Add(returnSprite2);
								checkRenderer.sprite = sprite;
							}
						}
						if (swap.secondaryTextures != null)
						{
							if (swap.material != null)
							{
								checkRenderer.sharedMaterial = handMaterials.GetMaterial(swap.material, hand.id, checkRenderer.gameObject.name, this);
								flag3 = true;
							}
							else if (cosmeticData.globalMaterialSwap != null)
							{
								checkRenderer.sharedMaterial = handMaterials.GetMaterial(cosmeticData.globalMaterialSwap, hand.id, checkRenderer.gameObject.name, this);
								flag3 = true;
							}
						}
						if (!flag3)
						{
							checkRenderer.sharedMaterial = handMaterials.GetMaterial(sharedMaterial, hand.id, checkRenderer.gameObject.name, this);
							flag3 = true;
						}
						if (cosmeticData.palettes != null && cosmeticData.palettes.Count > currentPaletteId && cosmeticData.palettes[currentPaletteId].texture != null)
						{
							checkRenderer.sharedMaterial.SetTexture("_PaletteBase", cosmeticData.palettes[currentPaletteId].texture);
							checkRenderer.sharedMaterial.SetFloat("_PaletteBaseBlend", 1f);
						}
						if (swap.secondaryTextures != null && swap.secondaryTextures.Count > 0)
						{
							foreach (SwapSprite.SecondaryTextures secondaryTexture in swap.secondaryTextures)
							{
								int num3 = num2;
								if (secondaryTexture.seperateAnimation)
								{
									num3 = Mathf.FloorToInt(Mathf.Repeat(Time.time * secondaryTexture.framerate, secondaryTexture.secondaryTextureSprites.Count));
								}
								if (secondaryTexture != null && secondaryTexture.secondaryTextureSprites.Count > 0 && (secondaryTexture.secondaryTextureSprites.Count > num3 || num3 == 0) && secondaryTexture.secondaryTextureSprites[num3].texture != null)
								{
									checkRenderer.sharedMaterial.SetTexture(secondaryTexture.name, secondaryTexture.secondaryTextureSprites[num3].texture);
								}
							}
						}
						flag = true;
						FXManager.fxMan.StartCoroutine(ResetAfterFrame());
					}
				}
			}
			if ((flag || flag2) && checkRenderer.sprite != null && checkRenderer.sharedMaterial.HasVector("_OverlayRect"))
			{
				Vector4 value = new Vector4(checkRenderer.sprite.textureRect.x, checkRenderer.sprite.textureRect.y, checkRenderer.sprite.textureRect.width, checkRenderer.sprite.textureRect.height);
				value.x /= checkRenderer.sprite.texture.width;
				value.y /= checkRenderer.sprite.texture.height;
				value.z /= checkRenderer.sprite.texture.width;
				value.w /= checkRenderer.sprite.texture.height;
				checkRenderer.sharedMaterial.SetVector("_OverlayRect", value);
			}
			IEnumerator ResetAfterFrame()
			{
				Vector2 vector = new Vector2(swap.offset.x, swap.offset.y);
				float num4 = swap.rotation;
				if (hand.id == 1)
				{
					vector.x = 0f - vector.x;
					num4 = 0f - num4;
				}
				checkRenderer.sharedMaterial.SetVector("_Transformation", new Vector4(vector.x, vector.y, swap.scale, num4));
				if (cosmeticData.palettes != null && cosmeticData.palettes.Count > currentPaletteId && cosmeticData.palettes[currentPaletteId].texture != null && !swap.usePalette)
				{
					checkRenderer.sharedMaterial.SetFloat("_PaletteBaseBlend", 0f);
				}
				yield return new WaitForEndOfFrame();
				checkRenderer.sharedMaterial.SetVector("_Transformation", new Vector4(0f, 0f, 1f, 0f));
			}
		}
	}

	public void SwapUISprite(Image image)
	{
		if (!(image != null))
		{
			return;
		}
		bool flag = false;
		bool flag2 = false;
		if (cosmeticData.globalMaterialSwap != null && cosmeticData.forceGlobalMaterialOntoHands)
		{
			image.material = cosmeticData.globalMaterialSwap;
		}
		if (cosmeticData.useGlobalSecondary && cosmeticData.globalSecondary != null && cosmeticData.globalSecondary.Count > 0)
		{
			foreach (SwapSprite.SecondaryTextures item in cosmeticData.globalSecondary)
			{
				if (item.secondaryTextureSprites.Count > 0)
				{
					image.material.SetTexture(item.name, item.secondaryTextureSprites[0].texture);
					flag2 = true;
				}
			}
		}
		if (cosmeticData.palettes != null && cosmeticData.palettes.Count > 0)
		{
			image.material.SetTexture("_PaletteBase", cosmeticData.palettes[currentPaletteId].texture);
			image.material.SetFloat("_PaletteBaseBlend", 1f);
		}
		string text = image.sprite.name;
		if (image.sprite != null)
		{
			Debug.Log("Setting Sprite: " + text);
			SwapSprite swapSprite = null;
			if (swapDict != null && swapDict.ContainsKey(text))
			{
				swapSprite = swapDict[text];
			}
			if (swapSprite != null)
			{
				Debug.Log("Swap found!");
				if (text == swapSprite.spriteName)
				{
					int num = 0;
					if (swapSprite.replacementSprites != null && swapSprite.replacementSprites.Count > 0)
					{
						if (swapSprite.replacementSprites.Count > 0)
						{
							num = Mathf.FloorToInt(Mathf.Repeat(Time.time * swapSprite.framerate, swapSprite.replacementSprites.Count));
						}
						Sprite sprite = swapSprite.replacementSprites[num];
						if (image.sprite != sprite)
						{
							image.sprite = sprite;
						}
					}
					if (swapSprite.secondaryTextures != null)
					{
						if (swapSprite.material != null)
						{
							image.material = swapSprite.material;
						}
						else if (cosmeticData.globalMaterialSwap != null)
						{
							image.material = cosmeticData.globalMaterialSwap;
						}
					}
					if (swapSprite.secondaryTextures != null && swapSprite.secondaryTextures.Count > 0)
					{
						foreach (SwapSprite.SecondaryTextures secondaryTexture in swapSprite.secondaryTextures)
						{
							if (secondaryTexture != null && secondaryTexture.secondaryTextureSprites.Count > 0 && (secondaryTexture.secondaryTextureSprites.Count > num || num == 0) && secondaryTexture.secondaryTextureSprites[num].texture != null)
							{
								image.material.SetTexture(secondaryTexture.name, secondaryTexture.secondaryTextureSprites[num].texture);
							}
						}
					}
					flag = true;
				}
			}
		}
		if ((flag || flag2) && image.sprite != null && image.material.HasVector("_OverlayRect"))
		{
			Vector4 value = new Vector4(image.sprite.textureRect.x, image.sprite.textureRect.y, image.sprite.textureRect.width, image.sprite.textureRect.height);
			value.x /= image.sprite.texture.width;
			value.y /= image.sprite.texture.height;
			value.z /= image.sprite.texture.width;
			value.w /= image.sprite.texture.height;
			image.material.SetVector("_OverlayRect", value);
		}
	}

	public Sprite GetInteractSwap(Sprite sprite)
	{
		foreach (InteractSwap interactSwap in cosmeticData.interactSwaps)
		{
			if (interactSwap.spriteName == sprite.name)
			{
				return interactSwap.replacementSprite;
			}
		}
		return null;
	}

	public Color GetCustomStaminaColor()
	{
		return cosmeticData.customStaminaColor;
	}

	public Sprite GetHandSettingsSprite()
	{
		return handSettingsSprite;
	}

	public void AddPalette(string id, Texture2D tex)
	{
		Cosmetic_HandItem_Data.ColorPalette colorPalette = new Cosmetic_HandItem_Data.ColorPalette();
		colorPalette.id = id;
		colorPalette.title = id;
		colorPalette.texture = tex;
		foreach (Cosmetic_HandItem_Data.ColorPalette palette in cosmeticData.palettes)
		{
			if (palette.id == id)
			{
				return;
			}
		}
		cosmeticData.palettes.Add(colorPalette);
	}

	public Cosmetic_HandItem_Data.HandEmote GetEmoteForHand(ENT_Player.Hand hand)
	{
		if (currentEmoteIds != null && currentEmoteIds.Count > hand.id && cosmeticData.emotes != null && currentEmoteIds[hand.id] < cosmeticData.emotes.Count)
		{
			return cosmeticData.emotes[currentEmoteIds[hand.id]];
		}
		return null;
	}
}
