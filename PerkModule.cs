using System;

[Serializable]
public class PerkModule
{
	public string name;

	internal Perk perk;

	public virtual void Initialize(Perk p)
	{
		perk = p;
	}

	public virtual void AddModule(int amount = 1)
	{
	}

	public virtual void Update()
	{
	}

	public virtual void OnDestroy()
	{
	}

	public virtual void LoadSaveData(PerkModule m)
	{
	}
}
