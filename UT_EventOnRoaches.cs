using UnityEngine;
using UnityEngine.Events;

public class UT_EventOnRoaches : MonoBehaviour
{
	public float roachCount;

	private int lastRoaches;

	public UnityEvent onLessRoaches;

	public UnityEvent onMoreRoaches;

	private void Start()
	{
		if ((float)CL_GameManager.roaches >= roachCount)
		{
			onMoreRoaches.Invoke();
		}
		else if ((float)CL_GameManager.roaches < roachCount)
		{
			onLessRoaches.Invoke();
		}
		lastRoaches = CL_GameManager.roaches;
	}

	private void Update()
	{
		if (CL_GameManager.roaches != lastRoaches)
		{
			if ((float)CL_GameManager.roaches >= roachCount && (float)lastRoaches < roachCount)
			{
				onMoreRoaches.Invoke();
			}
			else if ((float)CL_GameManager.roaches < roachCount && (float)lastRoaches >= roachCount)
			{
				onLessRoaches.Invoke();
			}
			lastRoaches = CL_GameManager.roaches;
		}
	}
}
