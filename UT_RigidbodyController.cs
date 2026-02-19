using UnityEngine;

public class UT_RigidbodyController : MonoBehaviour
{
	private Rigidbody rigid;

	private void Start()
	{
		rigid = GetComponent<Rigidbody>();
	}

	public void AddForce(Vector3 v)
	{
	}

	public void SpinX(float v)
	{
		rigid.AddTorque(new Vector3(v, 0f, 0f));
	}

	public void SpinY(float v)
	{
		rigid.AddTorque(new Vector3(0f, v, 0f));
	}

	public void SpinZ(float v)
	{
		rigid.AddTorque(new Vector3(0f, 0f, v));
	}
}
