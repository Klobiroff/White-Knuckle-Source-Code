using UnityEngine;

public class UT_ShatterProp : MonoBehaviour
{
	public float shatterStrength = 1f;

	public float lifeTime = 5f;

	private float curLifetime;

	private Rigidbody[] childRigidbodies;

	private void Start()
	{
		childRigidbodies = GetComponentsInChildren<Rigidbody>();
		Rigidbody[] array = childRigidbodies;
		foreach (Rigidbody obj in array)
		{
			Vector3 normalized = (obj.transform.position - base.transform.position).normalized;
			obj.AddForce(normalized * shatterStrength);
		}
	}

	private void Update()
	{
		curLifetime += Time.deltaTime;
		Rigidbody[] array = childRigidbodies;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.1f, curLifetime / lifeTime);
		}
		if (curLifetime > lifeTime)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
