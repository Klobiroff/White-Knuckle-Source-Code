using Unity.VisualScripting;
using UnityEngine;

public class UT_SoftParent : MonoBehaviour
{
	public Transform parent;

	private Vector3 parentPosition;

	private Vector3 parentLookVector;

	private Vector3 rotationOffset;

	public GameObject destroyEffect;

	private UT_SoftParentTarget target;

	public bool disableOnNoParent;

	public bool moveOnUpdate;

	public void Initialize(Transform p)
	{
		parent = p;
		parentPosition = parent.InverseTransformPoint(base.transform.position);
		rotationOffset = (Quaternion.Inverse(parent.rotation) * base.transform.rotation).eulerAngles;
		if (!ObjectTagger.TagCheck(parent.gameObject, "ignoresoftparent"))
		{
			target = parent.AddComponent<UT_SoftParentTarget>();
			target.AddChild(this);
		}
	}

	public void ClearParent()
	{
		if (parent != null)
		{
			target.RemoveChild(this);
			parent = null;
		}
	}

	public void SoftMove(Vector3 moveVec)
	{
		parentPosition = parent.InverseTransformPoint(base.transform.position + moveVec);
	}

	private void Update()
	{
		CheckEnable();
	}

	internal void CheckEnable()
	{
		if (parent != null && parent.gameObject.activeInHierarchy)
		{
			if (!base.gameObject.activeSelf)
			{
				base.gameObject.SetActive(value: true);
			}
			base.transform.position = parent.TransformPoint(parentPosition);
			base.transform.rotation = parent.rotation * Quaternion.Euler(rotationOffset);
		}
		else
		{
			if (!(parent == null) && parent.gameObject.activeInHierarchy)
			{
				return;
			}
			if (disableOnNoParent)
			{
				base.gameObject.SetActive(value: false);
				if ((bool)destroyEffect)
				{
					Object.Instantiate(destroyEffect, base.transform.position, base.transform.rotation);
				}
			}
			else
			{
				parent = null;
			}
		}
	}

	internal void DestroySelf()
	{
		if (disableOnNoParent)
		{
			if ((bool)destroyEffect)
			{
				Object.Instantiate(destroyEffect, base.transform.position, base.transform.rotation);
			}
			Object.Destroy(base.gameObject);
		}
		else
		{
			parent = null;
		}
	}
}
