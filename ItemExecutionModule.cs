using System;

[Serializable]
public abstract class ItemExecutionModule
{
	internal Item item;

	public virtual void Initialize(Item i)
	{
		item = i;
	}

	public virtual void Execute()
	{
	}

	public abstract ItemExecutionModule GetCopy();
}
