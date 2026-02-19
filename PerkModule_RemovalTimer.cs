using UnityEngine;

public class PerkModule_RemovalTimer : PerkModule
{
	private float startTime;

	public float removeTime;

	private bool halfWayTick;

	private bool hasRemoved;

	public override void Initialize(Perk p)
	{
		base.Initialize(p);
		startTime = removeTime;
	}

	public override void Update()
	{
		base.Update();
		if (!CL_GameManager.gMan.isPaused)
		{
			removeTime -= Time.deltaTime;
			DebugMenu.UpdateDebugText("perkremoval:" + perk.id, "Removing Perk - " + perk.id + " :" + removeTime);
			perk.SetBarValue(removeTime / startTime);
			if (removeTime <= startTime / 2f && !halfWayTick)
			{
				halfWayTick = true;
				ENT_Player.playerObject.clipHandler.PlaySound("perk:timerhalf");
			}
			if (removeTime <= 0f && !hasRemoved)
			{
				hasRemoved = true;
				ENT_Player.playerObject.clipHandler.PlaySound("perk:loss");
				perk.RemoveFromPlayer();
				DebugMenu.DeleteDebugText("perkremoval:" + perk.id);
			}
		}
	}

	public override void LoadSaveData(PerkModule m)
	{
		base.LoadSaveData(m);
		removeTime = (m as PerkModule_RemovalTimer).removeTime;
	}
}
