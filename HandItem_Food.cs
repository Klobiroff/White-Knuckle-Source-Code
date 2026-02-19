public class HandItem_Food : HandItem
{
	public Item_Object usedObject;

	private bool inUse;

	public float gripAmountAdded = 10f;

	public bool useBuff;

	public BuffContainer buff;

	private void Start()
	{
	}

	private new void Update()
	{
	}

	public override void Initialize(Item i, ENT_Player.Hand h)
	{
		base.Initialize(i, h);
		if (used)
		{
			anim.SetBool("Empty", value: true);
		}
	}

	public void Eat()
	{
		hand.GetPlayer().AddGripStrength(gripAmountAdded);
		hand.GetPlayer().OnEat("food");
		item.SetUsed(b: true);
		item.SetItemAsset(usedObject);
		if (useBuff)
		{
			buff.Initialize();
		}
		CL_GameManager.gMan.localPlayer.Buff(buff);
		UpdateStats();
	}

	public override void Use()
	{
		base.Use();
		if (used)
		{
			anim.SetBool("Empty", value: true);
		}
		else
		{
			anim.SetTrigger("Eat");
			anim.SetBool("Empty", value: true);
			used = true;
			inUse = true;
		}
		if (active)
		{
			_ = used;
		}
	}

	public void FinishEating()
	{
		inUse = false;
	}

	public override bool CanDrop()
	{
		return !inUse;
	}
}
