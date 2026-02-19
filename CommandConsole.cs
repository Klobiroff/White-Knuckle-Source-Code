using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class CommandConsole : MonoBehaviour
{
	public class Command
	{
		public string command;

		public bool cheat;

		public Action<string[]> callback;
	}

	public GameObject consoleUI;

	public TMP_Text historyText;

	public TMP_InputField inputField;

	public ScrollRect historyScrollRect;

	public static CommandConsole instance;

	private List<string> commandHistory = new List<string>();

	private List<string> enteredCommands = new List<string>();

	private int commandHistoryIndex = -1;

	private Dictionary<string, Command> commands = new Dictionary<string, Command>();

	private List<Command> commandList = new List<Command>();

	public static bool cheatsEnabled;

	public static bool hasCheated;

	private bool isConsoleVisible;

	private bool buttonPressed;

	private void Awake()
	{
		hasCheated = false;
		if (instance == null)
		{
			instance = this;
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			RegisterCommand("help", HelpCommand, cheat: false);
			RegisterCommand("cheats", EnableCheatsCommand, cheat: false);
		}
		else
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
		HideConsole();
	}

	private void LateUpdate()
	{
		if (Input.GetKey(KeyCode.BackQuote) && Input.GetKey(KeyCode.LeftShift) && !buttonPressed)
		{
			inputField.text = string.Empty;
			buttonPressed = true;
			ToggleConsole();
		}
		if (!Input.GetKey(KeyCode.BackQuote) || (!Input.GetKey(KeyCode.LeftShift) && buttonPressed))
		{
			buttonPressed = false;
		}
		if (isConsoleVisible)
		{
			if (Input.GetKeyDown(KeyCode.Return))
			{
				ExecuteCommand(inputField.text);
				inputField.text = string.Empty;
				inputField.ActivateInputField();
			}
			else if (Input.GetKeyDown(KeyCode.UpArrow))
			{
				NavigateCommandHistory(-1);
			}
			else if (Input.GetKeyDown(KeyCode.DownArrow))
			{
				NavigateCommandHistory(1);
			}
			else if (Input.GetKeyDown(KeyCode.Tab))
			{
				AutocompleteCommand();
			}
			else if (Input.GetKeyDown(KeyCode.Escape))
			{
				HideConsole();
			}
		}
	}

	public static void Log(string message, bool printToConsole = false)
	{
		if (instance != null)
		{
			instance.AddMessageToHistory(message);
			Debug.Log(message);
		}
	}

	public static void LogError(string message)
	{
		if (instance != null)
		{
			instance.AddMessageToHistory("<color=red>" + message + "</color>");
			Debug.LogError(message);
		}
	}

	public static void AddCommand(string command, Action<string[]> callback, bool cheat = true)
	{
		command = command.ToLower();
		if (instance != null)
		{
			instance.RegisterCommand(command, callback, cheat);
		}
	}

	public static void RemoveCommand(string command)
	{
		command = command.ToLower();
		if (instance != null && instance.commands.ContainsKey(command))
		{
			instance.commandList.Remove(instance.commands[command]);
			instance.commands.Remove(command);
		}
	}

	public void RegisterCommand(string command, Action<string[]> callback, bool cheat = true)
	{
		Command command2 = new Command();
		command2.command = command;
		command2.callback = callback;
		command2.cheat = cheat;
		command = command.ToLower();
		if (!commands.ContainsKey(command))
		{
			commands.Add(command, command2);
		}
		else
		{
			command2.callback = (Action<string[]>)Delegate.Combine(command2.callback, callback);
			Command command3 = commands[command];
			command3.callback = (Action<string[]>)Delegate.Combine(command3.callback, callback);
		}
		if (!commandList.Contains(command2))
		{
			commandList.Add(command2);
		}
		commandList.Sort((Command x, Command y) => x.command.CompareTo(y.command));
	}

	private void ToggleConsole()
	{
		isConsoleVisible = !isConsoleVisible;
		consoleUI.SetActive(isConsoleVisible);
		if (isConsoleVisible)
		{
			inputField.ActivateInputField();
			Cursor.lockState = CursorLockMode.None;
		}
		else if (!CL_GameManager.isDead() && !CL_GameManager.gMan.isPaused)
		{
			Cursor.lockState = CursorLockMode.Locked;
		}
		CL_GameManager.gMan.lockPlayerInput = isConsoleVisible;
	}

	public static void HideConsole()
	{
		if (instance.isConsoleVisible)
		{
			instance.ToggleConsole();
		}
	}

	public static bool IsConsoleVisible()
	{
		if (instance == null)
		{
			return false;
		}
		return instance.isConsoleVisible;
	}

	public void ExecuteCommand(string input)
	{
		AddMessageToHistory(input);
		commandHistory.Add(input);
		commandHistoryIndex = commandHistory.Count;
		string[] array = input.Split(' ');
		string text = array[0];
		string[] array2 = new string[array.Length - 1];
		Array.Copy(array, 1, array2, 0, array2.Length);
		if (commands.ContainsKey(text))
		{
			if (!cheatsEnabled && commands[text].cheat)
			{
				AddMessageToHistory("Unknown command: " + text);
				return;
			}
			if (commands[text].cheat && !CL_GameManager.gamemode.allowCheats)
			{
				AddMessageToHistory("Hey, cheats are blocked here. Stop it!");
				return;
			}
			commands[text].callback(array2);
		}
		else
		{
			AddMessageToHistory("Unknown command: " + text);
		}
		if (!hasCheated && commands[text].cheat)
		{
			hasCheated = true;
			CL_UIManager.instance.cheatTracker.SetActive(value: true);
			Log("WARNING: Cheat activated. Saving of stats has been disabled for this session.");
		}
	}

	private void AddMessageToHistory(string message)
	{
		historyText.text = historyText.text + "\n" + message;
		if (base.gameObject.activeInHierarchy)
		{
			StartCoroutine(WaitForScrollToBottom());
		}
	}

	private IEnumerator WaitForScrollToBottom()
	{
		yield return new WaitForNextFrameUnit();
		historyScrollRect.verticalNormalizedPosition = -1f;
	}

	private void HelpCommand(string[] args)
	{
		string text = "---\nAvailable commands:\n";
		foreach (Command command in commandList)
		{
			if (!command.cheat)
			{
				text = text + command.command + "\n";
			}
			else if (cheatsEnabled && command.cheat && CL_GameManager.gamemode.allowCheats)
			{
				text = text + command.command + "\n";
			}
		}
		AddMessageToHistory(text);
	}

	private void EnableCheatsCommand(string[] args)
	{
		if (args.Length == 0)
		{
			cheatsEnabled = !cheatsEnabled;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false/0/1).");
				return;
			}
			cheatsEnabled = Convert.ToBoolean(args[0]);
		}
		if (cheatsEnabled)
		{
			AddMessageToHistory("Cheats Enabled");
			AddMessageToHistory("WARNING: Cheat activated. Saving of stats has been disabled for this session.");
			hasCheated = true;
			CL_UIManager.instance.cheatTracker.SetActive(value: true);
		}
		else
		{
			AddMessageToHistory("Cheats Disabled");
		}
	}

	private void NavigateCommandHistory(int direction)
	{
		if (commandHistory.Count != 0)
		{
			commandHistoryIndex = Mathf.Clamp(commandHistoryIndex + direction, 0, commandHistory.Count - 1);
			inputField.text = commandHistory[commandHistoryIndex];
			inputField.caretPosition = inputField.text.Length;
		}
	}

	private void AutocompleteCommand()
	{
		string text = inputField.text;
		foreach (Command command in commandList)
		{
			if (command.command.StartsWith(text, StringComparison.OrdinalIgnoreCase))
			{
				inputField.text = command.command;
				inputField.caretPosition = command.command.Length;
				break;
			}
		}
	}

	public List<string> GetCommandHistory()
	{
		return commandHistory;
	}
}
