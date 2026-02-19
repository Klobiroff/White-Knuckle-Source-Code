using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DebugMenu : MonoBehaviour
{
	public class DebugText
	{
		public string name;

		public string text;

		public TMP_Text textObject;
	}

	private GameObject defaultText;

	public static Action<string, string> CreateDebugText;

	public static Action<string, string> UpdateDebugText;

	public static Action<string> DeleteDebugText;

	private Dictionary<string, DebugText> debugTextDictionary = new Dictionary<string, DebugText>();

	public static bool initialized;

	public static bool visible;

	private void Start()
	{
		CreateDebugText = (Action<string, string>)Delegate.Combine(CreateDebugText, new Action<string, string>(RegisterDebugText));
		UpdateDebugText = (Action<string, string>)Delegate.Combine(UpdateDebugText, new Action<string, string>(SetDebugText));
		DeleteDebugText = (Action<string>)Delegate.Combine(DeleteDebugText, new Action<string>(RemoveDebugText));
		defaultText = base.transform.GetChild(0).gameObject;
		defaultText.SetActive(value: false);
		base.gameObject.SetActive(value: false);
		initialized = true;
	}

	private void OnDestroy()
	{
		CreateDebugText = (Action<string, string>)Delegate.Remove(CreateDebugText, new Action<string, string>(RegisterDebugText));
		UpdateDebugText = (Action<string, string>)Delegate.Remove(UpdateDebugText, new Action<string, string>(SetDebugText));
		DeleteDebugText = (Action<string>)Delegate.Remove(DeleteDebugText, new Action<string>(RemoveDebugText));
		initialized = false;
	}

	public void RegisterDebugText(string name, string content)
	{
		DebugText debugText = new DebugText
		{
			name = name,
			text = content,
			textObject = UnityEngine.Object.Instantiate(defaultText, base.transform).GetComponent<TMP_Text>()
		};
		debugText.textObject.gameObject.SetActive(value: true);
		debugText.textObject.text = content;
		debugTextDictionary.Add(name, debugText);
	}

	public void SetDebugText(string name, string content)
	{
		if (!debugTextDictionary.ContainsKey(name))
		{
			RegisterDebugText(name, content);
		}
		debugTextDictionary[name].text = content;
		debugTextDictionary[name].textObject.text = content;
	}

	public void RemoveDebugText(string name)
	{
		if (debugTextDictionary.ContainsKey(name))
		{
			UnityEngine.Object.Destroy(debugTextDictionary[name].textObject.gameObject);
			debugTextDictionary.Remove(name);
		}
	}
}
