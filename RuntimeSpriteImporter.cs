using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class RuntimeSpriteImporter
{
	private static readonly HashSet<string> validExtensions = new HashSet<string> { ".png", ".jpg", ".jpeg" };

	public static (List<Sprite> spriteList, Dictionary<string, Sprite> spriteDict) LoadSpritesFromFolder(string folderPath, bool pathIsRelativeToPersistentData = true, float pixelsPerUnit = 100f, FilterMode filterMode = FilterMode.Point, bool loadLinear = false)
	{
		Dictionary<string, Sprite> dictionary = new Dictionary<string, Sprite>();
		List<Sprite> list = new List<Sprite>();
		string text = ResolveFolderPath(folderPath, pathIsRelativeToPersistentData);
		if (!Directory.Exists(text))
		{
			Debug.LogWarning("[RuntimeSpriteImporter] Folder does not exist: " + text);
			return (spriteList: list, spriteDict: dictionary);
		}
		string[] files = Directory.GetFiles(text);
		foreach (string text2 in files)
		{
			if (IsValidImageExtension(text2))
			{
				Sprite sprite = LoadSpriteFromFile(text2, pixelsPerUnit, filterMode, mipmap: false, loadLinear);
				if (sprite == null)
				{
					Debug.LogWarning("[RuntimeSpriteImporter] Failed to load sprite from file: " + text2);
					continue;
				}
				string key = (sprite.name = Path.GetFileNameWithoutExtension(text2));
				dictionary[key] = sprite;
				list.Add(sprite);
			}
		}
		return (spriteList: list, spriteDict: dictionary);
	}

	public static Sprite LoadSpriteFromFile(string filePath, float pixelsPerUnit = 100f, FilterMode filterMode = FilterMode.Point, bool mipmap = false, bool linear = false)
	{
		if (string.IsNullOrEmpty(filePath))
		{
			Debug.LogError("[RuntimeSpriteImporter] LoadSpriteFromFile: filePath is null/empty.");
			return null;
		}
		if (!File.Exists(filePath))
		{
			Debug.LogError("[RuntimeSpriteImporter] LoadSpriteFromFile: file doesn't exist: " + filePath);
			return null;
		}
		if (!IsValidImageExtension(filePath))
		{
			Debug.LogWarning("[RuntimeSpriteImporter] LoadSpriteFromFile: unsupported extension: " + filePath);
			return null;
		}
		try
		{
			byte[] data = File.ReadAllBytes(filePath);
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipmap, linear);
			if (!texture2D.LoadImage(data))
			{
				Debug.LogWarning("[RuntimeSpriteImporter] Texture2D.LoadImage failed on: " + filePath);
				UnityEngine.Object.Destroy(texture2D);
				return null;
			}
			texture2D.filterMode = filterMode;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.Apply();
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0u, SpriteMeshType.FullRect);
		}
		catch (Exception ex)
		{
			Debug.LogError("[RuntimeSpriteImporter] Exception loading \"" + filePath + "\":\n" + ex);
			return null;
		}
	}

	private static string ResolveFolderPath(string folderPath, bool pathIsRelativeToPersistentData)
	{
		if (pathIsRelativeToPersistentData)
		{
			return Path.Combine(Application.persistentDataPath, folderPath);
		}
		return folderPath;
	}

	private static bool IsValidImageExtension(string filePath)
	{
		string extension = Path.GetExtension(filePath);
		if (string.IsNullOrEmpty(extension))
		{
			return false;
		}
		extension = extension.ToLower();
		return validExtensions.Contains(extension);
	}
}
