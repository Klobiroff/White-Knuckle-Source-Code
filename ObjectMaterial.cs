using UnityEngine;

public class ObjectMaterial : MonoBehaviour
{
	public enum MaterialType
	{
		standard,
		metal,
		vent,
		carpet,
		water,
		sludge,
		acid,
		wood,
		flesh,
		dirt,
		ice,
		chain,
		metafungus,
		barnacle
	}

	public MaterialType type;

	public MaterialType GetMaterialType()
	{
		return type;
	}
}
