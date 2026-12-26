using UnityEngine;

public class DeadZone : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		if (!other.CompareTag("furit"))
			return;

		GameManager.Instance.GameOver();
	}
}