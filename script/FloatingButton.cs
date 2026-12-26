using UnityEngine;

public class FloatingButton : MonoBehaviour
{
	[SerializeField] private float moveAmount = 10f;
	[SerializeField] private float speed = 2f;

	private Vector3 startPos;

	private void Start()
	{
		startPos = transform.localPosition;
	}

	private void Update()
	{
		float y = Mathf.Sin(Time.time * speed) * moveAmount;
		transform.localPosition = startPos + new Vector3(0, y, 0);
	}
}