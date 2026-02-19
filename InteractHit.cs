using UnityEngine;

public class InteractHit
{
	public Vector3 point;

	public float distance;

	public Collider collider;

	public Vector3 normal;

	public Transform transform;

	public Rigidbody rigidbody;

	public void Initialize(RaycastHit hit)
	{
		point = hit.point;
		distance = hit.distance;
		collider = hit.collider;
		normal = hit.normal;
		transform = hit.transform;
		rigidbody = hit.rigidbody;
	}
}
