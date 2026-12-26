using UnityEngine;
using UnityEngine.UI;

public class BGMVolumeSlider : MonoBehaviour
{
	[SerializeField] private Slider slider;

	private void Start()
	{
		float volume =
			PlayerPrefs.GetFloat(
				"BGMVolume",
				0.7f);

		slider.value = volume;

		AudioManager.Instance.SetBGMVolume(volume);

		slider.onValueChanged.AddListener(SetVolume);
	}

	private void SetVolume(float value)
	{
		AudioManager.Instance.SetBGMVolume(value);

		PlayerPrefs.SetFloat(
			"BGMVolume",
			value);
	}
}