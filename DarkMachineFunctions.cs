using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public class DarkMachineFunctions : MonoBehaviour
{
	public static Action<float> offsetAction;

	public static string SecondsToTimeString(float seconds, string format = "mm\\:ss")
	{
		return TimeSpan.FromSeconds(seconds).ToString(format);
	}

	public static Dictionary<string, string> ParseKeyValueString(string input)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		if (string.IsNullOrWhiteSpace(input))
		{
			return dictionary;
		}
		string[] array = input.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(':');
			if (array2.Length == 2)
			{
				string key = array2[0].Trim();
				string value = array2[1].Trim();
				if (!dictionary.ContainsKey(key))
				{
					dictionary[key] = value;
				}
			}
		}
		return dictionary;
	}

	public static List<string> ParseStringArray(string input, string splitString = "/")
	{
		List<string> list = new List<string>();
		list.AddRange(input.Split(splitString));
		return list;
	}

	public static string ProcessText(string input)
	{
		string text = FillData(input, delegate(string content)
		{
			string[] array = content.Split(":");
			string text2 = array[0];
			bool num = array.Length > 1;
			Debug.Log("text: " + content);
			if (num)
			{
				Debug.Log("text: " + array[0] + " :: " + array[1]);
				Debug.Log("textb: " + text2);
				if (text2 == "flagData")
				{
					return CL_GameManager.GetGameFlag(array[1]).data;
				}
				if (text2 == "flag")
				{
					if (!CL_GameManager.HasActiveFlag(array[1]))
					{
						return array[2];
					}
					return array[1];
				}
			}
			return content;
		});
		Debug.Log(text);
		return text;
		static string FillData(string input2, Func<string, string> replacer)
		{
			return Regex.Replace(input2, "\\{(.*?)\\}", delegate(Match match)
			{
				string value = match.Groups[1].Value;
				return replacer(value);
			});
		}
	}

	public static int PackBools(bool[] values)
	{
		int num = 0;
		for (int i = 0; i < values.Length && i < 32; i++)
		{
			if (values[i])
			{
				num |= 1 << i;
			}
		}
		return num;
	}

	public static bool[] UnpackBools(int mask, int count)
	{
		bool[] array = new bool[count];
		for (int i = 0; i < count && i < 32; i++)
		{
			array[i] = (mask & (1 << i)) != 0;
		}
		return array;
	}

	public static float GetManhattanDistance(Vector3 start, Vector3 end)
	{
		return Mathf.Max(Mathf.Max(Mathf.Abs(start.x - end.x), Mathf.Abs(start.y - end.y)), Mathf.Abs(start.z - end.z));
	}

	public static Texture2D ResizeNearest(Texture2D src, int newW, int newH, bool sRGB, FilterMode filterMode, TextureWrapMode wrapMode, bool mipmap = false)
	{
		Texture2D texture2D = new Texture2D(newW, newH, TextureFormat.RGBA32, mipmap, !sRGB);
		texture2D.filterMode = filterMode;
		texture2D.wrapMode = wrapMode;
		Color32[] pixels = src.GetPixels32();
		Color32[] array = new Color32[newW * newH];
		int width = src.width;
		int height = src.height;
		for (int i = 0; i < newH; i++)
		{
			int num = Mathf.Clamp(Mathf.FloorToInt(((float)i + 0.5f) / (float)newH * (float)height), 0, height - 1) * width;
			for (int j = 0; j < newW; j++)
			{
				int num2 = Mathf.Clamp(Mathf.FloorToInt(((float)j + 0.5f) / (float)newW * (float)width), 0, width - 1);
				array[i * newW + j] = pixels[num + num2];
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(mipmap, makeNoLongerReadable: false);
		return texture2D;
	}
}
