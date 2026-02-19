using System;
using Drawing;
using UnityEngine;

public class M_Chamber : MonoBehaviourGizmos
{
	public Transform playerSpawn;

	private UT_ChamberLoader parentLoader;

	private void OnEnable()
	{
		CL_GameManager._onPlayerDeath = (Action)Delegate.Combine(CL_GameManager._onPlayerDeath, new Action(LeaveChamber));
	}

	private void OnDisable()
	{
		CL_GameManager._onPlayerDeath = (Action)Delegate.Remove(CL_GameManager._onPlayerDeath, new Action(LeaveChamber));
	}

	public void SetParentLoader(UT_ChamberLoader p)
	{
		parentLoader = p;
	}

	public void EnterChamber()
	{
		WorldLoader.SetCurrentNonLevelParent(base.transform);
	}

	public void LeaveChamber()
	{
		if (parentLoader != null)
		{
			parentLoader.LeaveChamber();
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public override void DrawGizmos()
	{
		if ((bool)playerSpawn)
		{
			Draw.WireCapsule(playerSpawn.position - Vector3.up * 0.75f, playerSpawn.position + Vector3.up * 0.75f, 0.5f, Color.red);
		}
	}
}
