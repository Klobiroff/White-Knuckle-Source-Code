using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class UT_Timer : MonoBehaviour
{
	[Serializable]
	public class IntermediateEvent
	{
		public float time;

		public UnityEvent timeEvent;

		public bool hasRun;

		public bool timeFromStart;

		private UT_Timer parentTimer;

		public void SetParentTimer(UT_Timer t)
		{
			parentTimer = t;
		}

		public float GetTime()
		{
			if (!timeFromStart)
			{
				return time;
			}
			return parentTimer.time - time;
		}
	}

	public string description;

	public float time = 60f;

	public float startDelay;

	private float curTime;

	private bool running;

	public bool runOnAwake;

	public bool repeat;

	public bool unscaledTime;

	public UnityEvent endEvent;

	public List<IntermediateEvent> otherEvents = new List<IntermediateEvent>();

	private void Start()
	{
		curTime = time + startDelay;
		SetupEvents();
	}

	private void Awake()
	{
		if (runOnAwake)
		{
			running = true;
		}
	}

	private void OnValidate()
	{
		SetupEvents();
	}

	private void SetupEvents()
	{
		foreach (IntermediateEvent otherEvent in otherEvents)
		{
			otherEvent.SetParentTimer(this);
		}
	}

	private void Update()
	{
		if (CL_GameManager.gMan.isPaused || !running)
		{
			return;
		}
		if (unscaledTime)
		{
			curTime -= Time.unscaledDeltaTime;
		}
		else
		{
			curTime -= Time.deltaTime;
		}
		foreach (IntermediateEvent otherEvent in otherEvents)
		{
			if (curTime <= otherEvent.time && !otherEvent.hasRun)
			{
				otherEvent.hasRun = true;
				otherEvent.timeEvent.Invoke();
			}
		}
		if (curTime <= 0f)
		{
			running = false;
			endEvent.Invoke();
			if (repeat)
			{
				Play(reset: true);
			}
		}
	}

	public void Play(bool reset = false)
	{
		running = true;
		if (reset)
		{
			Reset();
		}
	}

	public void Pause()
	{
		running = false;
	}

	public void Reset()
	{
		curTime = time;
		foreach (IntermediateEvent otherEvent in otherEvents)
		{
			otherEvent.hasRun = false;
		}
	}

	public void Stop()
	{
		running = false;
		Reset();
	}

	public void AddTime(float t)
	{
		curTime += t;
	}
}
