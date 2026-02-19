using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LocatorManager : MonoBehaviour
{
	internal List<UT_Locator> locators = new List<UT_Locator>();

	[Header("Tuning")]
	[SerializeField]
	private float cellSize = 10f;

	[SerializeField]
	private int batchPerFrame = 50;

	[SerializeField]
	private int maxShells = 3;

	private readonly Dictionary<Vector3Int, List<UT_Locator>> _grid = new Dictionary<Vector3Int, List<UT_Locator>>();

	private readonly Dictionary<UT_Locator, Vector3Int> _locToCell = new Dictionary<UT_Locator, Vector3Int>();

	private int _indexCursor;

	public static LocatorManager instance;

	private void Awake()
	{
		instance = this;
	}

	private void OnEnable()
	{
		StartCoroutine(GridUpdateLoop());
	}

	public List<UT_Locator> GetClosestLocatorsFast(Vector3 pos, int count, bool onlyActive = true)
	{
		if (count <= 0)
		{
			return new List<UT_Locator>();
		}
		List<UT_Locator> list = new List<UT_Locator>(count);
		Vector3Int center = WorldToCell(pos);
		for (int i = 0; i <= maxShells; i++)
		{
			if (list.Count >= count)
			{
				break;
			}
			foreach (Vector3Int item in Shell(center, i))
			{
				if (!_grid.TryGetValue(item, out var value))
				{
					continue;
				}
				foreach (UT_Locator item2 in value)
				{
					if (!(item2 == null) && (!onlyActive || item2.gameObject.activeInHierarchy))
					{
						list.Add(item2);
					}
				}
			}
		}
		if (list.Count < count)
		{
			list.AddRange(GetClosestLocatorsFullScan(pos, count, onlyActive));
			return (from l in list.Distinct()
				orderby (l.transform.position - pos).sqrMagnitude
				select l).Take(count).ToList();
		}
		return list.OrderBy((UT_Locator l) => (l.transform.position - pos).sqrMagnitude).Take(count).ToList();
	}

	public List<UT_Locator> GetClosestLocatorsFullScan(Vector3 pos, int count, bool onlyActive = true)
	{
		return (from l in locators
			where l != null && (!onlyActive || l.gameObject.activeInHierarchy)
			orderby (l.transform.position - pos).sqrMagnitude
			select l).Take(count).ToList();
	}

	private IEnumerator GridUpdateLoop()
	{
		while (true)
		{
			int num = 0;
			while (num < batchPerFrame && locators.Count > 0)
			{
				if (_indexCursor >= locators.Count)
				{
					_indexCursor = 0;
				}
				UT_Locator uT_Locator = locators[_indexCursor];
				_indexCursor++;
				num++;
				if (uT_Locator == null)
				{
					continue;
				}
				Vector3Int vector3Int = WorldToCell(uT_Locator.transform.position);
				if (_locToCell.TryGetValue(uT_Locator, out var value))
				{
					if (vector3Int == value)
					{
						continue;
					}
					RemoveFromCell(value, uT_Locator);
				}
				AddToCell(vector3Int, uT_Locator);
				_locToCell[uT_Locator] = vector3Int;
			}
			yield return null;
		}
	}

	private Vector3Int WorldToCell(Vector3 p)
	{
		return new Vector3Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.y / cellSize), Mathf.FloorToInt(p.z / cellSize));
	}

	private void AddToCell(Vector3Int cell, UT_Locator loc)
	{
		if (!_grid.TryGetValue(cell, out var value))
		{
			value = (_grid[cell] = new List<UT_Locator>(4));
		}
		value.Add(loc);
	}

	private void RemoveFromCell(Vector3Int cell, UT_Locator loc)
	{
		if (_grid.TryGetValue(cell, out var value))
		{
			value.Remove(loc);
			if (value.Count == 0)
			{
				_grid.Remove(cell);
			}
		}
	}

	private static IEnumerable<Vector3Int> Shell(Vector3Int center, int r)
	{
		if (r == 0)
		{
			yield return center;
			yield break;
		}
		int x = -r;
		while (x <= r)
		{
			int num;
			for (int y = -r; y <= r; y = num)
			{
				for (int z = -r; z <= r; z = num)
				{
					if (Mathf.Abs(x) == r || Mathf.Abs(y) == r || Mathf.Abs(z) == r)
					{
						yield return center + new Vector3Int(x, y, z);
					}
					num = z + 1;
				}
				num = y + 1;
			}
			num = x + 1;
			x = num;
		}
	}
}
