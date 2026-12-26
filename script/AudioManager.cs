using System.Collections;
using UnityEngine;
public class AudioManager : MonoBehaviour
{
	public static AudioManager Instance;

	[Header("Audio Source")]
	[SerializeField] private AudioSource bgmSource;
	[SerializeField] private AudioSource seSource;

	[Header("BGM")]
	public AudioClip titleBGM;
	public AudioClip gameBGM;

	[Header("SE")]
	public AudioClip buttonSE;
	public AudioClip dropSE;
	public AudioClip mergeSE;
	public AudioClip cancelSE;
	public AudioClip gameOverSE;
	private float bgmVolume = 1f;
	private float seVolume = 1f;
	private Coroutine bgmCoroutine;
	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
		else
		{
			Destroy(gameObject);
		}
	}

	public void PlayBGM(AudioClip clip)
	{
		if (bgmSource.clip == clip) return;

		bgmSource.clip = clip;
		bgmSource.Play();
	}

	public void PlaySE(AudioClip clip)
	{
		seSource.PlayOneShot(clip,seVolume);
	}
	public void CrossFadeBGM(AudioClip nextClip, float fadeTime = 1f)
	{
		if (bgmCoroutine != null)
		{
			StopCoroutine(bgmCoroutine);
		}

		bgmCoroutine = StartCoroutine(
			CrossFadeRoutine(nextClip, fadeTime));
	}
	public void SetBGMVolume(float volume)
	{
		bgmVolume = volume;

		bgmSource.volume = volume;
	}
	public void SetSEVolume(float volume)
	{
		seVolume = volume;

		seSource.volume = volume;
	}

	IEnumerator CrossFadeRoutine(
	AudioClip nextClip,
	float fadeTime)
	{
		float bgmVolume = bgmSource.volume;

		float timer = 0f;

		// フェードアウト
		while (timer < fadeTime)
		{
			timer += Time.deltaTime;

			bgmSource.volume =
				Mathf.Lerp(
					bgmVolume,
					0f,
					timer / fadeTime);

			yield return null;
		}

		bgmSource.Stop();

		bgmSource.clip = nextClip;

		bgmSource.Play();

		timer = 0f;

		// フェードイン
		while (timer < fadeTime)
		{
			timer += Time.deltaTime;

			bgmSource.volume =
				Mathf.Lerp(
					0f,
					bgmVolume,
					timer / fadeTime);

			yield return null;
		}

		bgmSource.volume = bgmVolume;

		bgmCoroutine = null;
	}
	public void PlayBGMWithDelay(
	AudioClip clip,
	float delay)
	{
		StartCoroutine(
			PlayBGMWithDelayRoutine(
				clip,
				delay));
	}
	IEnumerator PlayBGMWithDelayRoutine(
	AudioClip clip,
	float delay)
	{
		yield return new WaitForSeconds(delay);

		PlayBGM(clip);
	}
}