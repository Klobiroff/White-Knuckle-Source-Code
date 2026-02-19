using System.Collections.Generic;
using UnityEngine;

public class UT_BranchGenerator : MonoBehaviour
{
	public List<M_GenerationBranch> branch;

	public M_Level currentLevel;

	public Transform startTransform;

	private M_GenerationBranch selectedBranch;

	public bool switchToBranchAfterGenerating = true;

	public bool deleteRootBranch;

	public bool teleportPlayerIntoBranch;

	public void Generate()
	{
		if (WorldLoader.instance == null)
		{
			return;
		}
		selectedBranch = Object.Instantiate(branch[Random.Range(0, branch.Count)]);
		selectedBranch.id += Time.frameCount;
		WorldLoader.instance.GenerateBranchFromLevel(currentLevel, startTransform, selectedBranch, selectedBranch);
		if (teleportPlayerIntoBranch)
		{
			WorldLoader.instance.ChangeBranch(selectedBranch.id);
			WorldLoader.instance.currentBranch.levelTracker[0].level.SetAsCurrentLevel();
			ENT_Player.playerObject.Teleport(WorldLoader.instance.currentBranch.levelTracker[0].level.spawnPosition.position, WorldLoader.instance.currentBranch.levelTracker[0].level.spawnPosition.rotation);
		}
		if (switchToBranchAfterGenerating)
		{
			if (deleteRootBranch)
			{
				WorldLoader.instance.DeleteOtherBranches(selectedBranch.id);
			}
			MovePlayerIntoBranch();
		}
	}

	public void MovePlayerIntoBranch()
	{
		WorldLoader.instance.ChangeBranch(selectedBranch.id);
	}
}
