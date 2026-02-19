using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
	public class ButtonInput
	{
		public string name;

		public InputAction action;

		public bool Pressed { get; set; }

		public bool Down { get; set; }

		public bool Up { get; set; }
	}

	public class VectorInput
	{
		public string name;

		public InputAction action;

		public Vector2 vector;

		public float axis;

		public bool Pressed { get; set; }

		public bool Down { get; set; }

		public bool Up { get; set; }
	}

	[Serializable]
	public class SpriteIcon
	{
		public string controlScheme;

		public string bindingDisplayName;

		public string assetID;

		public string spriteid;
	}

	public List<SpriteIcon> buttonInputSprites;

	public static InputManager instance;

	private List<ButtonInput> buttonInputs;

	private Dictionary<string, ButtonInput> buttons;

	private List<VectorInput> vectorInputs;

	private Dictionary<string, VectorInput> vectors;

	public static List<string> controlSchemes = new List<string> { "KeyboardMouse", "Gamepad" };

	public AnimationCurve gamepadLookCurve;

	public float gamepadSpeedAdjust = 0.8f;

	public AnimationCurve gamepadLookAccelerationCurve;

	public float gamepadLookAcceleration = 1f;

	private static Vector2 lastGamepadLook;

	private static UnityEngine.InputSystem.Gyroscope gyroscope;

	private PlayerInput playerInput;

	public static Dictionary<string, string> actionDisplayStringDict;

	public Vector2 MoveInput { get; private set; }

	private void Awake()
	{
		if (instance == null)
		{
			instance = this;
		}
		SetupActions();
	}

	private void Start()
	{
		if (UnityEngine.InputSystem.Gyroscope.current != null && !UnityEngine.InputSystem.Gyroscope.current.enabled)
		{
			Debug.Log("Attempting to Enable Gyro");
			InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
		}
	}

	private void OnEnable()
	{
	}

	private void OnDisable()
	{
	}

	private void Update()
	{
		UpdateInputs();
		UpdateCursorVisibility();
	}

	public void SetupActions()
	{
		playerInput = GetComponent<PlayerInput>();
		buttonInputs = new List<ButtonInput>();
		buttons = new Dictionary<string, ButtonInput>();
		vectorInputs = new List<VectorInput>();
		vectors = new Dictionary<string, VectorInput>();
		foreach (InputActionMap actionMap in playerInput.actions.actionMaps)
		{
			foreach (InputAction action in actionMap.actions)
			{
				if (action.type == InputActionType.Button || (action.type == InputActionType.PassThrough && action.expectedControlType == "Button"))
				{
					ButtonInput buttonInput = new ButtonInput();
					buttonInput.name = action.name;
					buttonInput.action = action;
					buttonInputs.Add(buttonInput);
					buttons.Add(buttonInput.name, buttonInput);
				}
				else if (action.type == InputActionType.Value || (action.type == InputActionType.PassThrough && action.expectedControlType == "Vector2"))
				{
					VectorInput vectorInput = new VectorInput();
					vectorInput.name = action.name;
					vectorInput.action = action;
					vectorInputs.Add(vectorInput);
					vectors.Add(vectorInput.name, vectorInput);
				}
			}
		}
	}

	public void UpdateInputs()
	{
		if (buttonInputs == null)
		{
			return;
		}
		foreach (ButtonInput buttonInput in buttonInputs)
		{
			buttonInput.Pressed = buttonInput.action.IsPressed();
			buttonInput.Down = buttonInput.action.WasPressedThisFrame();
			buttonInput.Up = buttonInput.action.WasReleasedThisFrame();
		}
		foreach (VectorInput vectorInput in vectorInputs)
		{
			vectorInput.vector = vectorInput.action.ReadValue<Vector2>();
			vectorInput.Pressed = vectorInput.action.IsPressed();
			vectorInput.Down = vectorInput.action.WasPressedThisFrame();
			vectorInput.Up = vectorInput.action.WasReleasedThisFrame();
		}
	}

	public static ButtonInput GetButton(string name)
	{
		if (instance.buttons.ContainsKey(name))
		{
			return instance.buttons[name];
		}
		Debug.LogWarning("Warning: No button " + name + " found in list. Suppling Fake");
		return new ButtonInput
		{
			Down = false,
			Up = false,
			Pressed = false,
			action = null
		};
	}

	public static VectorInput GetVector(string name)
	{
		if (instance.vectors.ContainsKey(name))
		{
			return instance.vectors[name];
		}
		Debug.LogError("Missing Vector Input: " + name);
		return null;
	}

	public static PlayerInput GetPlayerInput()
	{
		return instance.playerInput;
	}

	public static void RefreshActionStringDict()
	{
		actionDisplayStringDict = new Dictionary<string, string>();
		foreach (InputAction action in GetPlayerInput().user.actions)
		{
			foreach (string controlScheme in controlSchemes)
			{
				actionDisplayStringDict.Add(controlScheme + action.name, GetBindingDisplayStringOrCompositeName(controlScheme, action));
			}
		}
	}

	public static string QuickGetBindingDisplayString(string scheme, InputAction action)
	{
		if (actionDisplayStringDict == null)
		{
			RefreshActionStringDict();
		}
		if (actionDisplayStringDict.ContainsKey(scheme + action.name))
		{
			return actionDisplayStringDict[scheme + action.name];
		}
		return "";
	}

	public static string GetBindingDisplayStringOrCompositeName(string scheme, InputAction action)
	{
		int count = action.bindings.Count;
		for (int i = 0; i < count; i++)
		{
			InputBinding binding = action.bindings[i];
			if (InputBinding.MaskByGroup(scheme).Matches(binding) && !binding.isComposite && !binding.isPartOfComposite)
			{
				string bindingDisplayString = action.GetBindingDisplayString(i);
				if (!string.IsNullOrEmpty(bindingDisplayString))
				{
					return instance.GetTMPSpriteForButton(bindingDisplayString, scheme);
				}
			}
			if (i + 1 >= count || !binding.isComposite)
			{
				continue;
			}
			InputBinding binding2 = action.bindings[i + 1];
			if (InputBinding.MaskByGroup(scheme).Matches(binding2))
			{
				string bindingDisplayString2 = action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontUseShortDisplayNames);
				if (!string.IsNullOrEmpty(bindingDisplayString2))
				{
					return bindingDisplayString2;
				}
			}
		}
		return "[" + action.name + "]";
	}

	public static void SetControlScheme(string schemeName)
	{
		if (!(instance == null))
		{
			instance.playerInput.user.ActivateControlScheme(schemeName);
		}
	}

	public static void SetAutoSwitchControlSchemes(bool b)
	{
		if (!(instance == null))
		{
			instance.playerInput.neverAutoSwitchControlSchemes = !b;
		}
	}

	public static List<string> GetControlSchemes()
	{
		return controlSchemes;
	}

	public static AnimationCurve GetGamepadLookCurve()
	{
		return instance.gamepadLookCurve;
	}

	public static Vector2 GetLookVector()
	{
		Vector2 result = GetVector("Look").vector;
		if (instance.playerInput.currentControlScheme == "Gamepad")
		{
			result = result.normalized * GetGamepadLookCurve().Evaluate(result.magnitude) * Time.deltaTime * 150f;
			result *= instance.gamepadSpeedAdjust;
			float num = (1f - instance.gamepadLookAccelerationCurve.Evaluate((float)SettingsManager.settings.controllerAcceleration) + 0.01f) * 5f;
			result = (lastGamepadLook = Vector2.Lerp(lastGamepadLook, result, Time.deltaTime * (instance.gamepadLookAcceleration * num)));
		}
		return result;
	}

	public string GetTMPSpriteForButton(string buttonID, string scheme)
	{
		foreach (SpriteIcon buttonInputSprite in buttonInputSprites)
		{
			if (buttonInputSprite.bindingDisplayName == buttonID && buttonInputSprite.controlScheme == scheme)
			{
				return "<sprite=\"" + buttonInputSprite.assetID + "\" name=\"" + buttonInputSprite.spriteid + "\">";
			}
		}
		return buttonID;
	}

	public static bool IsGamepad()
	{
		return instance.playerInput.currentControlScheme == "Gamepad";
	}

	internal static void ActivateMap(int v)
	{
		instance.playerInput.actions.actionMaps[v].Enable();
	}

	internal static void DeactivateMap(int v)
	{
		instance.playerInput.actions.actionMaps[v].Disable();
	}

	internal static void UpdateCursorVisibility()
	{
		if (CL_GameManager.showCursor || CommandConsole.IsConsoleVisible())
		{
			if (IsGamepad() && !SettingsManager.settings.allowCombinedInput)
			{
				Cursor.visible = false;
			}
			else
			{
				Cursor.visible = true;
			}
		}
		else
		{
			Cursor.visible = false;
		}
	}

	public static UnityEngine.InputSystem.Gyroscope GetGyroscope()
	{
		if (gyroscope == null)
		{
			Debug.Log("Are we even fucking getting here " + UnityEngine.InputSystem.Gyroscope.current);
			Debug.Log("Are we even fucking getting here aaaa " + Input.gyro);
			if (UnityEngine.InputSystem.Gyroscope.current != null && !UnityEngine.InputSystem.Gyroscope.current.enabled)
			{
				Debug.Log("Are we even fucking getting here 2");
				InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
			}
			gyroscope = UnityEngine.InputSystem.Gyroscope.current;
		}
		return gyroscope;
	}
}
