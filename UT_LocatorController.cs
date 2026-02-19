using System.Collections.Generic;
using UnityEngine;

public class UT_LocatorController : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
	}

	public void InvokeLocatorGroup(string locatorID)
	{
		_ = ENT_Player.playerObject.transform.position;
		UT_Locator.LocatorGroup locatorGroup = UT_Locator.GetLocatorGroup(locatorID);
		if (locatorGroup != null)
		{
			InvokeLocators(locatorGroup.GetAllLocators());
		}
	}

	private static void InvokeLocators(List<UT_Locator> locators)
	{
		if (locators == null || locators.Count == 0)
		{
			return;
		}
		foreach (UT_Locator locator in locators)
		{
			locator.RunEvent();
		}
	}
}
