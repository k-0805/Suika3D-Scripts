using UnityEngine;

public class DropPredictor : MonoBehaviour
{
	public Transform generator;
	public LayerMask hitMask;
	public Transform marker;

	void Update()
	{
		// ★ ワールドの真下に Raycast
		Ray ray = new Ray(generator.position, Vector3.down);

		if (Physics.Raycast(ray, out RaycastHit hit, 100f, hitMask))
		{
			Vector3 pos = hit.point;
			pos.y += 0.01f; // めり込み防止
			marker.position = pos;
		}
	}
}
