using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SEVolumeSlider :
	MonoBehaviour
{
	[SerializeField] private Slider slider;

	private void Start()
	{
		float volume =
			PlayerPrefs.GetFloat(
				"SEVolume",
				0.8f);

		slider.value = volume;

		AudioManager.Instance.SetSEVolume(volume);

		slider.onValueChanged.AddListener(SetVolume);
	}

	void SetVolume(float value)
	{
		AudioManager.Instance.SetSEVolume(value);

		PlayerPrefs.SetFloat(
			"SEVolume",
			value);
	}

	public void PlayTestSE()
	{
		AudioManager.Instance.PlaySE(
			AudioManager.Instance.buttonSE);
	}
}