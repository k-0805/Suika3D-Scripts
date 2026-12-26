using UnityEngine;
using UnityEngine.InputSystem;

public class CameraRigRotate : MonoBehaviour
{
	[Header("Input")]
	public InputActionReference pitchAction;

	[Header("Camera")]
	public Transform pitchPivot;

	[Header("Horizontal")]
	public float rotateSpeed = 60f;

	[Header("Vertical")]
	public float pitchSpeed = 60f;
	public float minPitch = -45f;
	public float maxPitch = 17f;
	[Header("Position")]
	public Vector3 sidePosition = new Vector3(0f, 4f, 2.5f);
	public Vector3 topPosition = new Vector3(0f, 3f, -1.5f);
	private float dragX;
	private float dragY;
	private Vector2 lastPointerPos;
	private bool dragging;
	private float currentPitch;
	private Vector3 defaultPivotPosition;
	private Quaternion defaultPivotRotation;
	public bool canControl = false;
	void Start()
	{
		defaultPivotPosition = pitchPivot.localPosition;
		defaultPivotRotation = pitchPivot.localRotation;
	}
	void Update()
	{
		if (canControl)
		{
			HandleDrag();

			if (Input.GetKeyDown(KeyCode.R))
			{
				ResetCamera();
			}

			float h = Input.GetAxis("Horizontal") + dragX;

			transform.Rotate(
				0f,
				h * rotateSpeed * Time.deltaTime,
				0f
			);

			float pitchInput =
				pitchAction.action.ReadValue<float>() + dragY;

			currentPitch +=
				pitchInput *
				pitchSpeed *
				Time.deltaTime;
		}

		currentPitch = Mathf.Clamp(
			currentPitch,
			minPitch,
			maxPitch
		);

		pitchPivot.localRotation =
			Quaternion.Euler(
				currentPitch,
				0f,
				0f
			);

		float t = Mathf.InverseLerp(
			minPitch,
			maxPitch,
			currentPitch
		);

		pitchPivot.localPosition =
			Vector3.Lerp(
				sidePosition,
				topPosition,
				t
			);
	}
	void HandleDrag()
	{
		if (Input.GetMouseButtonDown(0))
		{
			dragging = true;
			lastPointerPos = Input.mousePosition;
		}

		if (Input.GetMouseButtonUp(0))
		{
			dragging = false;
		}

		dragX = 0f;
		dragY = 0f;

		if (dragging)
		{
			Vector2 current = Input.mousePosition;

			Vector2 delta =
				current - lastPointerPos;

			lastPointerPos = current;

			dragX = delta.x * 1f;
			dragY = delta.y * 1f;
		}
	}

	public void ResetCamera()
	{
		// 横回転リセット
		transform.rotation = Quaternion.identity;

		// 縦回転リセット
		currentPitch = 0f;

		pitchPivot.localRotation = Quaternion.identity;
		pitchPivot.localPosition = new Vector3(0f, 3f, 0f);
	}
}