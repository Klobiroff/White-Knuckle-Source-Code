using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Perk_Icon : MonoBehaviour
{
	private Perk perk;

	private Material mat;

	public TMP_Text text;

	public GameObject imageObject;

	public void SetPerk(Perk p)
	{
		perk = p;
		if (imageObject == null)
		{
			imageObject = base.gameObject;
		}
		SpriteRenderer component = imageObject.GetComponent<SpriteRenderer>();
		if (component != null)
		{
			mat = component.material;
			component.sprite = perk.icon;
		}
		else
		{
			Image component2 = imageObject.GetComponent<Image>();
			mat = component2.material;
			component2.sprite = perk.icon;
		}
	}

	private void Update()
	{
		if (perk == null || !perk.IsActive() || !ENT_Player.GetPlayer().HasPerk(perk.id))
		{
			Object.Destroy(base.gameObject);
			return;
		}
		mat.SetFloat("_Amount", perk.GetBarValue());
		Color color = Color.white;
		float value = 0f;
		if (perk.perkType == Perk.PerkType.orange)
		{
			ColorUtility.TryParseHtmlString("#f4cc56", out color);
			value = 3f;
		}
		else if (perk.perkType == Perk.PerkType.unstable)
		{
			ColorUtility.TryParseHtmlString("#ed8e8e", out color);
			value = 2f;
		}
		else if (perk.perkType == Perk.PerkType.delta)
		{
			ColorUtility.TryParseHtmlString("#54FFBD", out color);
			value = 5f;
		}
		mat.SetFloat("_Shimmer", value);
		mat.SetColor("_ShimmerColor", color);
		if (perk.GetStackAmount() > 1)
		{
			text.text = perk.GetStackAmount() + "x";
		}
		else
		{
			text.text = "";
		}
		if (ENT_Player.playerObject.camRoot.CanSeeTarget(base.transform, 3f))
		{
			UI_InventoryPerkText.SetText("<b>" + perk.GetTitle(includeColor: true) + "</b>\n" + perk.GetDescription(adjusted: true, total: true, includeFlavor: false));
		}
	}
}
