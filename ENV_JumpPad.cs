using Drawing;
using UnityEngine;

public class ENV_JumpPad : MonoBehaviourGizmos
{
	public float force = 5f;

	public AudioClip jumpSound;

	public float jumpVolume = 0.5f;

	public void Jump(Transform t)
	{
		AudioManager.PlaySound(jumpSound, base.transform.position, jumpVolume, 1f, 0f);
		GameEntity component = t.GetComponent<GameEntity>();
		if (component != null)
		{
			component.SetDirectionalForce(base.transform.up * force);
		}
		else
		{
			t.GetComponent<Rigidbody>()?.AddForce(base.transform.up * force);
		}
	}

	public override void DrawGizmos()
	{
		Draw.Arrow(base.transform.position, base.transform.position + base.transform.up * force, Color.yellow);
	}
}
