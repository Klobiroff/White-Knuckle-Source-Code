using UnityEngine;

public class PerkModule_BuffFromInventory : PerkModule
{
	public string itemTag;

	public BuffContainer buff;

	public float buffMultiplier = 1f;

	public bool useCurve;

	public int curveMax = 10;

	public AnimationCurve itemCurve = AnimationCurve.Constant(0f, 1f, 1f);

	public bool includeHands;

	private BuffContainer currentBuff;

	public override void Initialize(Perk p)
	{
		base.Initialize(p);
		if (buff.id != "")
		{
			currentBuff = perk.player.curBuffs.GetBuffContainer(buff.id);
		}
		if (currentBuff == null)
		{
			perk.player.curBuffs.AddBuff(buff);
			currentBuff = perk.player.curBuffs.GetBuffContainer(buff.id);
		}
		currentBuff.SetMultiplier(1f * buffMultiplier);
	}

	public override void Update()
	{
		base.Update();
		float num = 0f;
		num = (string.IsNullOrWhiteSpace(itemTag) ? ((float)Inventory.instance.GetItemCount(checkBag: true, includeHands)) : ((float)Inventory.instance.GetItemsByTag(itemTag).Count));
		float num2 = num;
		if (useCurve)
		{
			num2 = itemCurve.Evaluate(num2 / (float)curveMax);
		}
		currentBuff.SetMultiplier(num2 * buffMultiplier * (float)perk.GetStackAmount());
	}

	public override void OnDestroy()
	{
		perk.player.curBuffs.RemoveBuffContainer(buff.id);
		base.OnDestroy();
	}
}
