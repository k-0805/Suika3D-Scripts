using UnityEngine;
using System.Collections.Generic;

public class GameOverLine : MonoBehaviour
{
	public float gameOverTime = 2f;

	private Dictionary<Collider, float> stayTimers =
		new Dictionary<Collider, float>();

	private void OnTriggerStay(Collider other)
	{
		if (!other.CompareTag("fruit"))
			return;

		if (!stayTimers.ContainsKey(other))
			stayTimers.Add(other, 0f);

		stayTimers[other] += Time.deltaTime;

		if (stayTimers[other] >= gameOverTime)
		{
			GameManager.Instance.GameOver();
		}
	}

	private void OnTriggerExit(Collider other)
	{
		stayTimers.Remove(other);
	}
}