using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class UT_Counter : MonoBehaviour
{
	[Serializable]
	public class CounterEvent
	{
		public string name;

		public int activateCount = 1;

		public UnityEvent countEvent;

		public bool hasRun;
	}

	public int maxCount = 5;

	public int count;

	public List<CounterEvent> counterEvents;

	public virtual void AddCount(int i)
	{
		count = Mathf.Min(count + i, maxCount);
		foreach (CounterEvent counterEvent in counterEvents)
		{
			if (!counterEvent.hasRun && counterEvent.activateCount <= count)
			{
				counterEvent.countEvent.Invoke();
				counterEvent.hasRun = true;
			}
		}
	}

	public virtual void Reset()
	{
		foreach (CounterEvent counterEvent in counterEvents)
		{
			counterEvent.hasRun = false;
		}
		count = 0;
	}
}
