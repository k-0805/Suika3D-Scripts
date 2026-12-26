using System.Collections;
using UnityEngine;

public class TitleManager : MonoBehaviour
{
	[Header("遊び方パネル")]
	[SerializeField] private GameObject panel;

	[Header("タイトルボタン")]
	[SerializeField] private CanvasGroup startButton;
	[SerializeField] private CanvasGroup howToButton;

	[Header("タイトルUI")]
	[SerializeField] private CanvasGroup titleCanvas;

	[Header("タイトル演出")]
	[SerializeField] private TitleFruitRain titleFruitRain;

	[Header("ゲームUI")]
	[SerializeField] private CanvasGroup gameCanvas;

	[Header("ゲーム関連")]
	[SerializeField] private GameObject bowl;
	[SerializeField] private GameObject fruitGenerator;
	[SerializeField] private GameObject evolutionRing;
	[SerializeField] private GameObject nextFruitDisplay;

	[Header("ライト")]
	[SerializeField] private GameObject titleLight;

	[Header("カメラ")]
	[SerializeField] private CameraRigRotate cameraController;

	private Coroutine currentRoutine;
	private bool isStarting = false;
	private Vector3 bowlOriginalScale;
	private Vector3 generatorOriginalPosition;
	private Vector3 nextFruitOriginalScale;
	private void Start()
	{
		// 遊び方パネル
		panel.SetActive(false);

		// タイトルUI表示
		titleCanvas.alpha = 1f;
		titleCanvas.interactable = true;
		titleCanvas.blocksRaycasts = true;

		// ゲームUI非表示
		gameCanvas.alpha = 0f;
		gameCanvas.interactable = false;
		gameCanvas.blocksRaycasts = false;

		// お椀
		bowl.SetActive(false);
		bowlOriginalScale = bowl.transform.localScale;
		panel.SetActive(false);
		// ジェネレータ停止
		fruitGenerator.SetActive(false);
		generatorOriginalPosition = fruitGenerator.transform.localPosition;

		// 進化の輪非表示
		evolutionRing.SetActive(false);

		// NEXTフルーツ非表示
		nextFruitDisplay.SetActive(false);
		nextFruitOriginalScale = nextFruitDisplay.transform.localScale;

		// カメラ操作禁止
		cameraController.canControl = false;

		// タイトルライトON
		titleLight.SetActive(true);
		// BGM再生
		AudioManager.Instance.PlayBGMWithDelay(AudioManager.Instance.titleBGM,0.15f);
	}

	#region ゲーム開始

	public void StartGame()
	{
		AudioManager.Instance.PlaySE(AudioManager.Instance.buttonSE);
		if (isStarting) return;

		isStarting = true;

		StartCoroutine(GameStartSequence());
	}

	IEnumerator GameStartSequence()
	{
		startButton.interactable = false;
		howToButton.interactable = false;

		// タイトルUI消える
		yield return StartCoroutine(
			FadeCanvas(titleCanvas, 1f, 0f, 0.4f));

		titleCanvas.gameObject.SetActive(false);

		// BGMクロスフェード開始
		AudioManager.Instance.CrossFadeBGM(
			AudioManager.Instance.gameBGM,
			1.0f);

		// フルーツ生成停止
		titleFruitRain.StopRain();

		// タイトルフルーツ消滅
		RemoveTitleFruits();

		// 場が空く
		yield return new WaitForSeconds(0.35f);

		// お椀
		yield return StartCoroutine(BowlAppear());

		// NEXT表示
		yield return StartCoroutine(
			PopObject(nextFruitDisplay));

		// タイトルライト消灯
		titleLight.SetActive(false);

		// ジェネレータ降下
		yield return StartCoroutine(
			GeneratorAppear());

		// 進化の輪
		evolutionRing.SetActive(true);

		// ゲームUI
		yield return StartCoroutine(
			FadeCanvas(gameCanvas, 0f, 1f, 0.3f));

		gameCanvas.interactable = true;
		gameCanvas.blocksRaycasts = true;

		// カメラ解禁
		cameraController.canControl = true;
	}
	void RemoveTitleFruits()
	{
		GameObject[] fruits =
			GameObject.FindGameObjectsWithTag("TitleFruit");

		foreach (GameObject fruit in fruits)
		{
			TitleFruit titleFruit =
				fruit.GetComponent<TitleFruit>();

			if (titleFruit != null)
			{
				titleFruit.Disappear();
			}
			else
			{
				Destroy(fruit);
			}
		}
	}
	IEnumerator BowlAppear()
	{
		bowl.SetActive(true);

		bowl.transform.localScale = Vector3.zero;

		float timer = 0f;
		float duration = 0.3f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;

			bowl.transform.localScale =
				Vector3.Lerp(
					Vector3.zero,
					bowlOriginalScale * 1.15f,
					t);

			yield return null;
		}

		timer = 0f;

		while (timer < 0.15f)
		{
			timer += Time.deltaTime;

			float t = timer / 0.15f;

			bowl.transform.localScale =
				Vector3.Lerp(
					bowlOriginalScale * 1.15f,
					bowlOriginalScale,
					t);

			yield return null;
		}

		bowl.transform.localScale = bowlOriginalScale;
	}
	IEnumerator PopObject(GameObject obj)
	{
		obj.SetActive(true);

		Transform t = obj.transform;

		Vector3 original = t.localScale;

		t.localScale = Vector3.zero;

		float timer = 0f;

		while (timer < 0.2f)
		{
			timer += Time.deltaTime;

			t.localScale =
				Vector3.Lerp(
					Vector3.zero,
					original * 1.2f,
					timer / 0.2f);

			yield return null;
		}

		timer = 0f;

		while (timer < 0.1f)
		{
			timer += Time.deltaTime;

			t.localScale =
				Vector3.Lerp(
					original * 1.2f,
					original,
					timer / 0.1f);

			yield return null;
		}
	}
	IEnumerator FadeCanvas(
		CanvasGroup canvas,
		float startAlpha,
		float targetAlpha,
		float duration)
	{
		float timer = 0f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;

			canvas.alpha =
				Mathf.Lerp(
					startAlpha,
					targetAlpha,
					t);

			yield return null;
		}

		canvas.alpha = targetAlpha;
	}

	#endregion

	#region 遊び方

	public void OpenPanel()
	{
		AudioManager.Instance.PlaySE(AudioManager.Instance.buttonSE);
		if (currentRoutine != null)
			StopCoroutine(currentRoutine);

		currentRoutine = StartCoroutine(OpenSequence());
	}

	public void ClosePanel()
	{
		AudioManager.Instance.PlaySE(AudioManager.Instance.cancelSE);
		if (currentRoutine != null)
			StopCoroutine(currentRoutine);

		currentRoutine = StartCoroutine(CloseSequence());
	}

	IEnumerator OpenSequence()
	{
		yield return StartCoroutine(FadeButtons(0f));

		startButton.interactable = false;
		startButton.blocksRaycasts = false;

		howToButton.interactable = false;
		howToButton.blocksRaycasts = false;

		panel.SetActive(true);

		yield return StartCoroutine(PopupOpen());
	}

	IEnumerator CloseSequence()
	{
		yield return StartCoroutine(PopupClose());

		panel.SetActive(false);

		yield return StartCoroutine(FadeButtons(1f));

		startButton.interactable = true;
		startButton.blocksRaycasts = true;

		howToButton.interactable = true;
		howToButton.blocksRaycasts = true;
	}

	IEnumerator FadeButtons(float targetAlpha)
	{
		float duration = 0.2f;

		float startAlpha = startButton.alpha;

		float timer = 0f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;

			float alpha = Mathf.Lerp(
				startAlpha,
				targetAlpha,
				t);

			startButton.alpha = alpha;
			howToButton.alpha = alpha;

			yield return null;
		}

		startButton.alpha = targetAlpha;
		howToButton.alpha = targetAlpha;
	}

	IEnumerator PopupOpen()
	{
		float duration = 0.2f;
		float timer = 0f;

		panel.transform.localScale = Vector3.zero;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;

			panel.transform.localScale =
				Vector3.Lerp(
					Vector3.zero,
					Vector3.one * 1.1f,
					t);

			yield return null;
		}

		timer = 0f;

		while (timer < 0.1f)
		{
			timer += Time.deltaTime;

			float t = timer / 0.1f;

			panel.transform.localScale =
				Vector3.Lerp(
					Vector3.one * 1.1f,
					Vector3.one,
					t);

			yield return null;
		}

		panel.transform.localScale = Vector3.one;
	}

	IEnumerator PopupClose()
	{
		float duration = 0.15f;

		Vector3 startScale = panel.transform.localScale;

		float timer = 0f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;

			panel.transform.localScale =
				Vector3.Lerp(
					startScale,
					Vector3.zero,
					t);

			yield return null;
		}

		panel.transform.localScale = Vector3.zero;
	}
	IEnumerator GeneratorAppear()
	{
		fruitGenerator.SetActive(true);

		Vector3 startPos =
			generatorOriginalPosition +
			Vector3.up * 5f;

		fruitGenerator.transform.localPosition = startPos;

		float timer = 0f;
		float duration = 0.8f;

		while (timer < duration)
		{
			timer += Time.deltaTime;

			float t = timer / duration;
			t = Mathf.SmoothStep(0f, 1f, t);

			fruitGenerator.transform.localPosition =
				Vector3.Lerp(
					startPos,
					generatorOriginalPosition,
					t);

			yield return null;
		}

		fruitGenerator.transform.localPosition =
			generatorOriginalPosition;
	}
	#endregion
}