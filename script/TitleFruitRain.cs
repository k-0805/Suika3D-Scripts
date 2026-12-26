using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TitleFruitRain : MonoBehaviour
{
	public static TitleFruitRain Instance;

	[Header("フルーツPrefab")]
	public GameObject[] fruitPrefabs;

	[Header("維持したい数")]
	public int targetFruitCount = 15;

	[Header("生成範囲")]
	public float spawnWidth = 8f;
	public float spawnHeight = 5f;

	[Header("補充間隔")]
	public float checkInterval = 1f;

	private readonly List<GameObject> activeFruits = new();
	private bool isRunning = true;
	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		StartCoroutine(MaintainFruitCount());
	}
	public void StopRain()
	{
		isRunning = false;

		StopAllCoroutines();
	}
	IEnumerator MaintainFruitCount()
	{
		while (isRunning)
		{
			activeFruits.RemoveAll(f => f == null);

			while (activeFruits.Count < targetFruitCount)
			{
				SpawnFruit();
				yield return new WaitForSeconds(0.1f);
			}

			yield return new WaitForSeconds(checkInterval);
		}
	}
	void SpawnFruit()
	{
		GameObject prefab =
			fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];

		Vector3 pos = transform.position;

		pos.x += Random.Range(-spawnWidth * 0.5f, spawnWidth * 0.5f);
		pos.z += Random.Range(-spawnWidth * 0.5f, spawnWidth * 0.5f);
		pos.y += spawnHeight;

		GameObject fruit =
			Instantiate(prefab, pos, Random.rotation);

		activeFruits.Add(fruit);

		Rigidbody rb = fruit.GetComponent<Rigidbody>();

		if (rb != null)
		{
			rb.AddTorque(
				Random.insideUnitSphere * 5f,
				ForceMode.Impulse
			);
		}
	}
}
