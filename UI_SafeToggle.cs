using UnityEngine;

public class UI_SafeToggle : MonoBehaviour
{
	public enum SafeToggleType
	{
		onSafe,
		onHasSession
	}

	public SafeToggleType type;

	public GameObject toggleObject;

	public bool invertCheck;

	private void OnEnable()
	{
		if (type == SafeToggleType.onSafe)
		{
			toggleObject.SetActive(CL_GameManager.IsSafe() ? (!invertCheck) : invertCheck);
			return;
		}
		bool flag = CL_SaveManager.GetMostRecentSaveStateWithFlag("session", contains: true) != null;
		bool flag2 = CL_SaveManager.GetMostRecentSaveStateWithFlag("disk", contains: true) != null;
		Debug.Log("Safe Toggle: " + toggleObject?.ToString() + " : " + ((flag || flag2) ? (!invertCheck) : invertCheck) + " Has Session: " + flag);
		toggleObject.SetActive((flag || flag2) ? (!invertCheck) : invertCheck);
	}
}
