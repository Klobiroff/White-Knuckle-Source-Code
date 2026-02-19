using UnityEngine;

public class UT_SimpleAnimatorController : MonoBehaviour
{
	private Animator animator;

	private void Start()
	{
		animator = GetComponent<Animator>();
		if (!(animator == null))
		{
			animator.keepAnimatorStateOnDisable = true;
		}
	}

	public void SetAnimatorBool(string s)
	{
		if (!(animator == null))
		{
			string[] array = s.Split(":");
			animator.SetBool(array[0], bool.Parse(array[1]));
		}
	}
}
