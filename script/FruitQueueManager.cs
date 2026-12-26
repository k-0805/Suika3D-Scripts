using UnityEngine;
using System.Collections.Generic;

public class FruitQueueManager : MonoBehaviour
{
	public static FruitQueueManager instance;

	[System.Serializable]
	public class FruitEntry
	{
		public GameObject prefab;
		public int weight;

		[Header("Next表示用サイズ")]
		public float uiScale = 0.01f;
	}

	public List<FruitEntry> fruitEntries;

	public Transform nextHolder;        // ★ 3Dモデルを置く場所

	Queue<FruitEntry> queue = new Queue<FruitEntry>();

	GameObject nextModel;
	public RectTransform nextAnchor;
	public Camera mainCamera;
	public float nextDistance = 5f;
	void Awake()
	{
		instance = this;

		EnqueueRandom();
		EnqueueRandom();
	}

	void Start()
	{
		UpdateUI();
	}

	void EnqueueRandom()
	{
		int total = 0;
		foreach (var e in fruitEntries)
			total += e.weight;

		int rand = Random.Range(0, total);

		foreach (var e in fruitEntries)
		{
			rand -= e.weight;
			if (rand < 0)
			{
				queue.Enqueue(e);
				return;
			}
		}
	}

	public GameObject GetNextFruit()
	{
		FruitEntry fruit = queue.Dequeue();

		EnqueueRandom();
		UpdateUI();

		return fruit.prefab;
	}
	void UpdateUI()
	{
		var arr = queue.ToArray();

		if (nextModel != null)
			Destroy(nextModel);

		nextModel = Instantiate(arr[0].prefab, nextHolder);

		SetupUIMesh(nextModel, arr[0].uiScale);
	}
	void SetupUIMesh(GameObject obj, float scale)
	{
		obj.transform.localPosition = Vector3.zero;
		obj.transform.localRotation = Quaternion.identity;
		obj.transform.localScale = Vector3.one * scale;

		Rigidbody rb = obj.GetComponent<Rigidbody>();
		if (rb != null)
		{
			rb.isKinematic = true;
			rb.useGravity = false;
		}

		Collider col = obj.GetComponent<Collider>();
		if (col != null)
		{
			col.enabled = false;
		}

		MeshRenderer mr = obj.GetComponent<MeshRenderer>();
		if (mr != null)
		{
			mr.shadowCastingMode =
				UnityEngine.Rendering.ShadowCastingMode.Off;
		}
	}
	void LateUpdate()
	{
		if (nextAnchor == null || nextHolder == null)
			return;

		Vector3 screenPos =
			RectTransformUtility.WorldToScreenPoint(
				null,
				nextAnchor.position
			);

		Vector3 worldPos =
			mainCamera.ScreenToWorldPoint(
				new Vector3(
					screenPos.x,
					screenPos.y,
					nextDistance
				)
			);

		nextHolder.position = worldPos;

		nextHolder.rotation = mainCamera.transform.rotation;
	}

}
