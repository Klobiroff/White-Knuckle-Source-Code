using System;
using System.Threading.Tasks;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

public class SteamManager : MonoBehaviour
{
	public static bool initialized;

	public static SteamManager instance;

	public static bool hasShutdown;

	public static bool connected;

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		instance = this;
		initialized = true;
		try
		{
			SteamClient.Init(3195790u);
			connected = true;
		}
		catch (Exception ex)
		{
			connected = false;
			Debug.Log(ex.Message);
		}
	}

	private void Update()
	{
		SteamClient.RunCallbacks();
	}

	private void OnDestroy()
	{
		if (instance == this)
		{
			Shutdown();
		}
	}

	public static void Shutdown()
	{
		if (!hasShutdown)
		{
			hasShutdown = true;
			SteamClient.RunCallbacks();
		}
	}

	public static Texture2D ConvertSteamIcon(Image image)
	{
		Texture2D texture2D = new Texture2D((int)image.Width, (int)image.Height, TextureFormat.ARGB32, mipChain: false);
		texture2D.filterMode = FilterMode.Trilinear;
		for (int i = 0; i < image.Width; i++)
		{
			for (int j = 0; j < image.Height; j++)
			{
				Steamworks.Data.Color pixel = image.GetPixel(i, j);
				texture2D.SetPixel(i, (int)image.Height - j, new UnityEngine.Color((float)(int)pixel.r / 255f, (float)(int)pixel.g / 255f, (float)(int)pixel.b / 255f, (float)(int)pixel.a / 255f));
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	public static async Task<Image?> GetAvatar(SteamId targetID)
	{
		try
		{
			return await SteamFriends.GetLargeAvatarAsync(targetID);
		}
		catch (Exception message)
		{
			Debug.Log(message);
			return null;
		}
	}
}
