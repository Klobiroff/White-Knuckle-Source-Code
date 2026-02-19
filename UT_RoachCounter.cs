using System.Collections.Generic;
using UnityEngine;

public class UT_RoachCounter : MonoBehaviour
{
	public Transform[] counters;

	private int lastRoaches;

	private int[] digits;

	private void Update()
	{
		RollCounters();
	}

	private void RollCounters()
	{
		if (lastRoaches != CL_GameManager.roaches)
		{
			digits = GetDigits(CL_GameManager.roaches);
			lastRoaches = CL_GameManager.roaches;
		}
		if (digits == null)
		{
			digits = new int[3];
		}
		for (int i = 0; i < counters.Length; i++)
		{
			Transform obj = counters[i];
			int num = 0;
			if (digits.Length > i)
			{
				num = digits[i] * -36;
			}
			obj.localRotation = Quaternion.Lerp(obj.localRotation, Quaternion.Euler(num, 0f, 0f), Time.deltaTime * 8f);
		}
	}

	public static int[] GetDigits(int number)
	{
		List<int> list = new List<int>();
		while (number > 0)
		{
			list.Add(number % 10);
			number /= 10;
		}
		return list.ToArray();
	}
}
