using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class UI_TextHints : MonoBehaviour
{
	private TMP_Text text;

	private string originalText;

	private string currentScheme;

	private PlayerInput input;

	public bool hideUnlessGamepad;

	public string forceSchemeName = "";

	private void Awake()
	{
		input = InputManager.GetPlayerInput();
		currentScheme = input.currentControlScheme;
		SettingsManager._OnRefreshAllSettings = (Action)Delegate.Combine(SettingsManager._OnRefreshAllSettings, new Action(ReloadText));
	}

	private void OnEnable()
	{
		if (text == null)
		{
			text = GetComponent<TMP_Text>();
			originalText = text.text;
			if (text == null)
			{
				return;
			}
		}
		ReloadText();
	}

	private void Update()
	{
		if (hideUnlessGamepad && !InputManager.IsGamepad())
		{
			text.enabled = false;
			text.renderMode = TextRenderFlags.DontRender;
			return;
		}
		text.enabled = true;
		text.renderMode = TextRenderFlags.Render;
		if (input.currentControlScheme != currentScheme)
		{
			currentScheme = input.currentControlScheme;
			ReloadText();
		}
	}

	public void ReloadText()
	{
		text.text = originalText;
		string scheme = ((forceSchemeName == "") ? input.currentControlScheme : forceSchemeName);
		if (!input.user.valid)
		{
			return;
		}
		foreach (InputAction action in input.user.actions)
		{
			if (input.user.valid)
			{
				string newValue = InputManager.QuickGetBindingDisplayString(scheme, action);
				text.text = text.text.Replace("{" + action.name + "}", newValue);
			}
		}
	}

	public void RefreshText()
	{
		originalText = text.text;
		string scheme = ((forceSchemeName == "") ? input.currentControlScheme : forceSchemeName);
		foreach (InputAction action in input.user.actions)
		{
			string newValue = InputManager.QuickGetBindingDisplayString(scheme, action);
			text.text = text.text.Replace("{" + action.name + "}", newValue);
		}
	}

	public static string GetHintText(string s)
	{
		foreach (InputAction action in InputManager.GetPlayerInput().user.actions)
		{
			string newValue = InputManager.QuickGetBindingDisplayString(InputManager.GetPlayerInput().currentControlScheme, action);
			s = s.Replace("{" + action.name + "}", newValue);
		}
		return s;
	}
}
