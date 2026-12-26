using UnityEngine;

public class DeadZone : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		if (!other.CompareTag("Ball"))
			return;

		GameManager.Instance.GameOver();
	}
}