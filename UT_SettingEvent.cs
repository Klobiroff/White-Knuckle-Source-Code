using UnityEngine;
using UnityEngine.Events;

public class UT_SettingEvent : MonoBehaviour
{
	public string settingName;

	public UnityEvent activeEvent;

	public UnityEvent inactiveEvent;

	private void Start()
	{
		if (bool.Parse(SettingsManager.GetSetting(settingName)))
		{
			activeEvent.Invoke();
		}
		else
		{
			inactiveEvent.Invoke();
		}
	}
}
