using UnityEngine;

public class GenContllorer : MonoBehaviour
{
	[Header("Move Settings")]
	public float maxSpeed = 5f;
	public float acceleration = 10f;
	public float deceleration = 15f;

	[Header("Move Limit (円形範囲)")]
	public float radius = 2f;          // 半径
	public float centerOffsetZ = 1f;   // ★ 円の中心を奥にずらす量（ローカルZ）

	public Transform cameraRig;

	float currentSpeed = 0f;
	float fixedY;
	float buttonInput = 0f;
	void Start()
	{
		fixedY = transform.position.y;
	}

	void Update()
	{
		float input = Input.GetAxisRaw("Vertical") + buttonInput;
		input = Mathf.Clamp(input, -1f, 1f);
		// 加速・減速
		if (input != 0)
			currentSpeed += input * acceleration * Time.deltaTime;
		else
			currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * Time.deltaTime);

		currentSpeed = Mathf.Clamp(currentSpeed, -maxSpeed, maxSpeed);

		// CameraRig の forward（水平化）
		Vector3 forward = cameraRig.forward;
		forward.y = 0f;
		forward.Normalize();

		// ワールド座標で移動
		Vector3 pos = transform.position;
		pos += forward * currentSpeed * Time.deltaTime;

		// ローカル座標に変換
		Vector3 localPos = cameraRig.InverseTransformPoint(pos);

		// ★ 円の中心をオフセットする
		Vector3 offsetPos = localPos;
		offsetPos.z -= centerOffsetZ;

		// ★ 円形制限（X² + Z² <= radius²）
		float sqr = offsetPos.x * offsetPos.x + offsetPos.z * offsetPos.z;
		if (sqr > radius * radius)
		{
			Vector3 dir = new Vector3(offsetPos.x, 0f, offsetPos.z).normalized;
			offsetPos.x = dir.x * radius;
			offsetPos.z = dir.z * radius;

			currentSpeed = 0f;
		}

		// ★ オフセットを戻す
		localPos.x = offsetPos.x;
		localPos.z = offsetPos.z + centerOffsetZ;

		// ローカル座標をワールドに戻す
		pos = cameraRig.TransformPoint(localPos);

		// Y固定
		pos.y = fixedY;

		transform.position = pos;
	}
	public void StartMoveUp()
	{
		buttonInput = 1f;
	}

	public void StartMoveDown()
	{
		buttonInput = -1f;
	}

	public void StopMove()
	{
		buttonInput = 0f;
	}
}
