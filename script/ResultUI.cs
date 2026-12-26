using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultUI : MonoBehaviour
{
	[Header("UI")]
	[SerializeField] private GameObject panel;
	[SerializeField] private TextMeshProUGUI scoreText;
	public void Show()
	{
		panel.SetActive(true);

		if (ScoreManager.instance != null)
		{
			scoreText.text = ScoreManager.instance.score.ToString();
		}
	}

	public void Retry()
	{
		SceneManager.LoadScene(
			SceneManager.GetActiveScene().buildIndex);
	}

}