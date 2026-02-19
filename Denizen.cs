using UnityEngine;

public class Denizen : AIGameEntity, Blinkable
{
	public int fixedTickRate = 5;

	private int tickCounter;

	private bool tickFrame;

	public bool canBlinkFrag = true;

	public bool canListen;

	internal Listener_Core listener = new Listener_Core();

	public virtual void OnEnable()
	{
		if (canListen)
		{
			listener.Activate();
			listener.GetPosition = GetThisPosition;
		}
		Vector3 GetThisPosition()
		{
			if (base.transform == null)
			{
				return Vector3.zero;
			}
			return base.transform.position;
		}
	}

	public virtual void OnDisable()
	{
		if (canListen)
		{
			listener.Deactivate();
		}
	}

	private void OnDestroy()
	{
		if (canListen)
		{
			listener.Deactivate();
		}
	}

	public override void Start()
	{
		tickCounter = Random.Range(-10, 0);
		Initialize();
		base.Start();
	}

	public virtual void Initialize()
	{
	}

	public virtual void FixedUpdate()
	{
		tickCounter++;
		if (tickCounter == fixedTickRate)
		{
			tickFrame = true;
			tickCounter = 0;
		}
		else
		{
			tickFrame = false;
		}
	}

	public bool CanSeeTarget(Transform t, float dist = 10f)
	{
		return sight.CanSeeTarget(base.transform.position, t, dist);
	}

	public override void Kill(string type = "")
	{
		base.Kill(type);
		CL_GameTracker.AddEventToSession(CL_GameTracker.CreateEvent(base.name, base.gameObject.GetInstanceID().ToString(), objectType, CL_GameTracker.Session.Tick.Event.EventType.kill, base.transform.position));
	}

	public bool IsTickFrame()
	{
		return tickFrame;
	}

	public override void SessionUpdate()
	{
		base.SessionUpdate();
	}

	public virtual void OnBlinkStart()
	{
	}

	public virtual void OnBlinkEnd()
	{
	}

	public virtual void OnBlinkTeleport()
	{
	}

	public virtual bool CanBlinkFrag()
	{
		return canBlinkFrag;
	}

	public virtual GameObject GetBlinkableGameObject()
	{
		return base.gameObject;
	}
}
