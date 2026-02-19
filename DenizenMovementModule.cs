using System;

[Serializable]
public class DenizenMovementModule
{
	internal GameEntity ent;

	public virtual void Initialize(GameEntity gE)
	{
		ent = gE;
	}

	public virtual void Start()
	{
	}

	public virtual void Update()
	{
	}
}
