using System.Collections;
using UnityEngine;

public class TitleFruit : MonoBehaviour
{
	public void Disappear()
	{
		StartCoroutine(DisappearRoutine());
	}

	IEnumerator DisappearRoutine()
	{
		Vector3 startScale = transform.localScale;

		float timer = 0f;
		float duration = 0.25f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			transform.localScale =
				Vector3.Lerp(
					startScale,
					Vector3.zero,
					timer / duration);

			yield return null;
		}

		Destroy(gameObject);
	}
}