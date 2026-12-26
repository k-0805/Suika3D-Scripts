using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreManager : MonoBehaviour
{
	public static ScoreManager instance;
	public int score = 0;
	public int Score => score;
	public TextMeshProUGUI scoreText;  // ★ UI Text（TMPなら TextMeshProUGUI に変更）

	void Awake()
	{
		if (instance == null)
		{
			instance = this;
		}
		else
		{
			Destroy(gameObject);
		}
	}

	public void AddScore(int amount)
	{
		score += amount;
		UpdateUI();
	}

	void UpdateUI()
	{
		if (scoreText != null)
		{
			scoreText.text = score.ToString();
		}
	}
}
