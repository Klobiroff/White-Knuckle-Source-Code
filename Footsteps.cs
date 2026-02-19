using System.Collections.Generic;
using UnityEngine;

public class Footsteps : MonoBehaviour
{
	public CharacterController cCon;

	public AudioSource aud;

	public List<AudioClip> footsteps;

	public List<AudioClip> jumps;

	public float velocityCutoff = 0.5f;

	public float footstepRate = 0.5f;

	public float footstepRateMult = 1f;

	private float stepTime;

	private Vector3 lastPos;

	public void Footstep()
	{
		aud.clip = footsteps[Random.Range(0, footsteps.Count)];
		aud.Play();
	}
}
