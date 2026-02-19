using System;
using UnityEngine;

public class DebugCameraController : MonoBehaviour
{
	public float speed = 10f;

	private float turnSpeed = 1f;

	private Vector3 targetRotation;

	private Vector3 targetMovement;

	private Camera cam;

	private bool active;

	private void Start()
	{
		cam = GetComponent<Camera>();
		CommandConsole.AddCommand("freecam", ToggleActive);
	}

	private void Update()
	{
		if (active)
		{
			float axis = Input.GetAxis("Mouse ScrollWheel");
			if (Input.GetKey(KeyCode.LeftAlt))
			{
				turnSpeed = Mathf.Clamp(turnSpeed + axis * Time.deltaTime * 100f, 0f, 100f);
			}
			else if (Input.GetKey(KeyCode.LeftShift))
			{
				cam.fieldOfView += axis * Time.deltaTime * 10000f;
			}
			else
			{
				speed = Mathf.Max(speed + axis * 1000f * Time.deltaTime, 0f);
			}
			Vector3 vector = new Vector3(InputManager.GetVector("Move").vector.x, InputManager.GetVector("Move").vector.y, 0f);
			Vector3 vector2 = base.transform.forward * vector.y + base.transform.right * vector.x;
			vector2 += Vector3.up * InputManager.GetVector("Fly").vector.y;
			vector2 = Vector3.ClampMagnitude(vector2, 1f);
			targetMovement = Vector3.Lerp(targetMovement, vector2, Time.deltaTime * 4f);
			base.transform.position += targetMovement * Time.deltaTime * speed;
			Vector2 vector3 = new Vector2(InputManager.GetVector("Look").vector.x, InputManager.GetVector("Look").vector.y) * (float)SettingsManager.settings.mouseSensitivity * turnSpeed;
			_ = targetRotation;
			targetRotation = new Vector3(targetRotation.x - vector3.y, targetRotation.y + vector3.x, 0f);
			base.transform.rotation = Quaternion.Lerp(base.transform.rotation, Quaternion.Euler(targetRotation), Time.deltaTime * 2f);
		}
	}

	public void ToggleActive(string[] args)
	{
		if (args.Length == 0)
		{
			active = !active;
		}
		else
		{
			if (!bool.TryParse(args[0], out var _))
			{
				CommandConsole.Log("Unable to parse " + args[0] + " arg needs to be a boolean (true/false).");
				return;
			}
			active = Convert.ToBoolean(args[0]);
		}
		CL_GameManager.gMan.freecam = active;
		cam.enabled = active;
		GetComponent<AudioListener>().enabled = active;
		base.transform.position = Camera.main.transform.position;
		base.transform.rotation = Camera.main.transform.rotation;
		CommandConsole.Log("Free Camera set to " + active);
	}
}
