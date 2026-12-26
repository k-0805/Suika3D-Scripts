using UnityEngine;
using UnityEngine.SceneManagement;

public class fruit : MonoBehaviour
{
	public int level;
	public GameObject nextfruitPrefab;
	int GetScoreByLevel(int level)
	{
		// ★ レベルに応じたスコア設定
		switch (level)
		{
			case 1: return 1;
			case 2: return 3;
			case 3: return 6;
			case 4: return 10;
			case 5: return 15;
			case 6: return 21;
			case 7: return 28;
			case 8: return 36;
			case 9: return 45;
			case 10: return 55;
			default: return 0;
		}
	}

	bool isMerging = false;

	void Awake()
	{
		// 合体生成された場合でも必ず物理有効
		Rigidbody rb = GetComponent<Rigidbody>();
		if (rb != null)
		{
			rb.isKinematic = false;
		}
	}

	void OnCollisionEnter(Collision collision)
	{
		fruit other = collision.gameObject.GetComponent<fruit>();
		if (other == null) return;

		if (other.level != level) return;
		if (isMerging || other.isMerging) return;

		isMerging = true;
		other.isMerging = true;

		Merge(other);
	}

	void Merge(fruit other)
	{
		if (nextfruitPrefab == null) return;

		Vector3 mergePos = (transform.position + other.transform.position) / 2f;

		GameObject newfruit = Instantiate(
			nextfruitPrefab,
			mergePos,
			Quaternion.identity
		);

		// ★ 合体スコア加算
		fruit newfruitScript = newfruit.GetComponent<fruit>();
		if (newfruitScript != null)
		{
			int score = GetScoreByLevel(newfruitScript.level);
			if (ScoreManager.instance != null)
			{
				ScoreManager.instance.AddScore(score);
			}
		}
		AudioManager.Instance.PlaySE(AudioManager.Instance.mergeSE);
		Destroy(other.gameObject);
		Destroy(gameObject);
	}
}
