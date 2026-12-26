using UnityEngine;

public class GameManager : MonoBehaviour
{
	public static GameManager Instance;

	public bool isGameOver = false;

	[SerializeField] private ResultUI resultUI;

	private void Awake()
	{
		Instance = this;
	}

	public void GameOver()
	{
		if (isGameOver) return;
		AudioManager.Instance.PlaySE(AudioManager.Instance.gameOverSE);
		isGameOver = true;

		Debug.Log("GAME OVER");

		resultUI.Show();
	}
}