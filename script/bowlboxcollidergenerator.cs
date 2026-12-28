using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// WebGLビルドで非ConvexのMeshColliderが機能しない問題を回避するため、
/// お椀（器）の内側に沿ったBoxColliderの複合コライダーを自動生成するコンポーネント。
/// ・Sceneビュー上でプレビュー（Gizmo）を見ながらサイズや丸みを調整可能
/// ・右クリックメニュー（ContextMenu）から子オブジェクトとして一括生成／削除
/// ・生成された子ColliderはTitleManager.csのGetComponentsInChildren&lt;Collider&gt;(true)にそのまま対応
/// </summary>
public class BowlBoxColliderGenerator : MonoBehaviour
{
	private const string ContainerName = "_GeneratedBowlColliders";

	[Header("お椀の形状（ローカル座標）")]
	[Tooltip("お椀の内側の底面中心オフセット（ローカル座標）")]
	[SerializeField] private Vector3 centerOffset = Vector3.zero;

	[Tooltip("底の半径")]
	[SerializeField, Min(0f)] private float bottomRadius = 0.45f;

	[Tooltip("フチ（上部）の半径")]
	[SerializeField, Min(0.05f)] private float topRadius = 1.2f;

	[Tooltip("お椀の高さ（深さ）")]
	[SerializeField, Min(0.05f)] private float height = 1.0f;

	[Tooltip("側面の丸み（0：直線的な円錐カップ、1：お椀のような丸い曲面）")]
	[SerializeField, Range(0f, 1f)] private float bowlRoundness = 0.75f;

	[Tooltip("底付近の立ち上がり具合（1：通常、1より大きい：底を広く平らにして途中から急に立ち上げる、1より小さい：底から早めに立ち上げる）")]
	[SerializeField, Range(0.25f, 3f)] private float bottomCurveExponent = 1f;

	[Tooltip("底板だけの高さ微調整（壁はそのままに、底板の上面だけを上下させます）")]
	[SerializeField] private float bottomPlateOffsetY = 0f;

	[Tooltip("底板だけの半径微調整（底の壁とのすき間・はみ出しを個別に調整）")]
	[SerializeField] private float bottomPlateRadiusOffset = 0f;

	[Tooltip("現在のカーブを崩さずに、フチより上の部分だけ追加で伸ばす高さ（0で延長なし）")]
	[SerializeField, Min(0f)] private float topExtensionHeight = 0f;

	[Tooltip("上部延長壁の上端半径の微調整（0で真上に延長、マイナスで内側へすぼめる、プラスで外側へ広げる）")]
	[SerializeField] private float topExtensionTopRadiusOffset = 0f;

	[Header("分割数（精度と軽量さのバランス）")]
	[Tooltip("円周方向の分割数（12〜20程度が滑らかで軽量）")]
	[SerializeField, Range(6, 36)] private int segmentCount = 16;

	[Tooltip("高さ方向の段数（お椀の丸みに合わせるなら3〜6段がおすすめ）")]
	[SerializeField, Range(1, 12)] private int ringCount = 4;

	[Tooltip("底板を構成するBox数（1：正方形、3：六角形、4：八角形、6：十二角形 ※2は正方形が重なるため非推奨）")]
	[SerializeField, Range(1, 6)] private int bottomBoxCount = 4;

	[Header("厚み・すき間防止")]
	[Tooltip("壁と底の厚み（すり抜け防止のためやや厚め推奨。外側に張り出します）")]
	[SerializeField, Min(0.01f)] private float wallThickness = 0.15f;

	[Tooltip("段どうしの重なり余白（小さなすき間からの抜け防止）")]
	[SerializeField, Min(0f)] private float heightOverlap = 0.04f;

	[Tooltip("隣り合う壁どうしの重なり余白（円周方向のすき間防止）")]
	[SerializeField, Min(0f)] private float widthOverlap = 0.03f;

	[Header("生成オプション")]
	[Tooltip("生成時に親・子の既存MeshColliderを自動で無効化する")]
	[SerializeField] private bool disableExistingMeshColliders = true;

	[Tooltip("親オブジェクトのTagとLayerを生成した子Colliderにも引き継ぐ")]
	[SerializeField] private bool copyTagAndLayer = true;

	[Tooltip("未指定の場合、既存MeshColliderの物理マテリアルを自動で引き継ぎます")]
#if UNITY_6000_0_OR_NEWER
	[SerializeField] private PhysicsMaterial physicsMaterial;
#else
	[SerializeField] private PhysicMaterial physicsMaterial;
#endif

	[Header("エディタ表示")]
	[Tooltip("オブジェクト選択時にSceneビューへコライダーの配置プレビューを表示する")]
	[SerializeField] private bool showPreviewGizmos = true;

	[SerializeField] private Color gizmoFillColor = new Color(0.15f, 0.85f, 1f, 0.2f);
	[SerializeField] private Color gizmoWireColor = new Color(0.1f, 0.9f, 1f, 0.85f);

	[Tooltip("底板（オレンジ）・最下段の壁（黄緑）・断面カーブ（赤線）を強調表示する")]
	[SerializeField] private bool highlightBottomGizmo = true;

	// 前回生成したコンテナの参照（再生成時に確実に差し替えるため保持）
	[SerializeField, HideInInspector] private Transform colliderRoot;

	/// <summary>
	/// 1つのBoxColliderの配置情報（プレビュー描画と実生成で同一ロジックを共有する）
	/// </summary>
	private struct BoxSpec
	{
		public string name;
		public Vector3 localPosition;
		public Quaternion localRotation;
		public Vector3 size;
		// -1：底板、0以上：側面リング番号（Gizmoの色分けに使用）
		public int ringIndex;
	}

	/// <summary>
	/// 子オブジェクトのMeshFilterからローカル空間のバウンディングボックスを取得し、
	/// 形状パラメータのたたき台を自動入力する（微調整はGizmoを見ながら行う）
	/// </summary>
	[ContextMenu("Meshからサイズを自動推定")]
	public void EstimateSizeFromMesh()
	{
		try
		{
			MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
			Transform existingContainer = FindExistingContainer();

			bool hasBounds = false;
			Bounds localBounds = new Bounds();

			for (int i = 0; i < meshFilters.Length; i++)
			{
				MeshFilter mf = meshFilters[i];
				if (mf == null || mf.sharedMesh == null) continue;
				// 生成済みコライダー配下は無視する
				if (existingContainer != null && mf.transform.IsChildOf(existingContainer)) continue;

				Bounds meshBounds = mf.sharedMesh.bounds;
				Vector3 min = meshBounds.min;
				Vector3 max = meshBounds.max;

				// メッシュのローカル8頂点をこのオブジェクトのローカル空間へ変換して合成
				for (int x = 0; x <= 1; x++)
				{
					for (int y = 0; y <= 1; y++)
					{
						for (int z = 0; z <= 1; z++)
						{
							Vector3 cornerLocalToMesh = new Vector3(
								x == 0 ? min.x : max.x,
								y == 0 ? min.y : max.y,
								z == 0 ? min.z : max.z);
							Vector3 cornerWorld = mf.transform.TransformPoint(cornerLocalToMesh);
							Vector3 cornerLocal = transform.InverseTransformPoint(cornerWorld);

							if (!hasBounds)
							{
								localBounds = new Bounds(cornerLocal, Vector3.zero);
								hasBounds = true;
							}
							else
							{
								localBounds.Encapsulate(cornerLocal);
							}
						}
					}
				}
			}

			if (!hasBounds)
			{
				Debug.LogWarning("[BowlBoxColliderGenerator] 推定対象のMeshFilterが見つかりませんでした。", this);
				return;
			}

#if UNITY_EDITOR
			Undo.RecordObject(this, "Estimate Bowl Collider Size");
#endif
			// 外底から少し上げた位置を内底の仮オフセットに設定
			centerOffset = new Vector3(
				localBounds.center.x,
				localBounds.min.y + wallThickness * 0.5f,
				localBounds.center.z);
			topRadius = Mathf.Max(0.05f, Mathf.Max(localBounds.extents.x, localBounds.extents.z));
			bottomRadius = Mathf.Max(0.01f, topRadius * 0.45f);
			height = Mathf.Max(0.05f, localBounds.size.y);

#if UNITY_EDITOR
			EditorUtility.SetDirty(this);
#endif
			Debug.Log(
				$"[BowlBoxColliderGenerator] サイズを自動推定しました (topRadius={topRadius:F2}, bottomRadius={bottomRadius:F2}, height={height:F2})。" +
				"Sceneビューの青い枠を見ながら微調整してください。",
				this);
		}
		catch (Exception ex)
		{
			Debug.LogError($"[BowlBoxColliderGenerator] サイズ自動推定中にエラーが発生しました: {ex.Message}", this);
		}
	}

	/// <summary>
	/// 現在のパラメータをもとに、底板と円周壁のBoxColliderを子オブジェクトとして一括生成する
	/// </summary>
	[ContextMenu("コライダーを生成")]
	public void GenerateColliders()
	{
		try
		{
			// 既存の生成コンテナがあれば先に削除して重複を防ぐ
			ClearColliders();

			List<BoxSpec> specs = BuildAllBoxSpecs();
			if (specs.Count == 0)
			{
				Debug.LogWarning("[BowlBoxColliderGenerator] 生成するBoxColliderが0個でした。半径や高さを確認してください。", this);
				return;
			}

			// 物理マテリアルの解決（未指定時は既存MeshColliderから引き継ぐ）
#if UNITY_6000_0_OR_NEWER
			PhysicsMaterial targetMaterial = physicsMaterial;
#else
			PhysicMaterial targetMaterial = physicsMaterial;
#endif
			if (targetMaterial == null)
			{
				MeshCollider existingMesh = GetComponentInChildren<MeshCollider>(true);
				if (existingMesh != null)
				{
					targetMaterial = existingMesh.sharedMaterial;
				}
			}

			// 動的Rigidbodyが付いていると複合コライダーでも意図せず動くことがあるため注意喚起
			Rigidbody rb = GetComponent<Rigidbody>();
			if (rb != null && !rb.isKinematic)
			{
				Debug.LogWarning(
					"[BowlBoxColliderGenerator] お椀に非KinematicなRigidbodyが付いています。固定された器の場合はRigidbodyを外すかIs Kinematicをオンにしてください。",
					this);
			}

			// コンテナ用の空オブジェクトを作成し、親のローカル原点に揃える
			GameObject containerObj = new GameObject(ContainerName);
#if UNITY_EDITOR
			Undo.RegisterCreatedObjectUndo(containerObj, "Generate Bowl Box Colliders");
#endif
			containerObj.transform.SetParent(transform, false);
			containerObj.transform.localPosition = Vector3.zero;
			containerObj.transform.localRotation = Quaternion.identity;
			containerObj.transform.localScale = Vector3.one;
			ApplyTagAndLayer(containerObj);

			colliderRoot = containerObj.transform;

			// 計算済みの配置リストからBoxColliderを順次生成
			for (int i = 0; i < specs.Count; i++)
			{
				BoxSpec spec = specs[i];
				GameObject boxObj = new GameObject(spec.name);
#if UNITY_EDITOR
				Undo.RegisterCreatedObjectUndo(boxObj, "Create Bowl BoxCollider");
#endif
				boxObj.transform.SetParent(colliderRoot, false);
				boxObj.transform.localPosition = spec.localPosition;
				boxObj.transform.localRotation = spec.localRotation;
				boxObj.transform.localScale = Vector3.one;
				ApplyTagAndLayer(boxObj);

				BoxCollider col = boxObj.AddComponent<BoxCollider>();
				col.center = Vector3.zero;
				col.size = spec.size;
				if (targetMaterial != null)
				{
					col.sharedMaterial = targetMaterial;
				}
			}

			// 二重判定やWebGL側の不具合を防ぐため、既存のMeshColliderを無効化
			if (disableExistingMeshColliders)
			{
				MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>(true);
				for (int i = 0; i < meshColliders.Length; i++)
				{
					if (meshColliders[i] == null || !meshColliders[i].enabled) continue;
#if UNITY_EDITOR
					Undo.RecordObject(meshColliders[i], "Disable MeshCollider");
#endif
					meshColliders[i].enabled = false;
#if UNITY_EDITOR
					EditorUtility.SetDirty(meshColliders[i]);
#endif
				}
			}

#if UNITY_EDITOR
			EditorUtility.SetDirty(this);
			EditorUtility.SetDirty(gameObject);
#endif
			Debug.Log($"[BowlBoxColliderGenerator] {specs.Count}個のBoxColliderを生成しました。", this);
		}
		catch (Exception ex)
		{
			Debug.LogError($"[BowlBoxColliderGenerator] コライダー生成中にエラーが発生しました: {ex.Message}", this);
		}
	}

	/// <summary>
	/// このスクリプトで生成したBoxColliderコンテナをまとめて削除する
	/// </summary>
	[ContextMenu("生成したコライダーを削除")]
	public void ClearColliders()
	{
		Transform existingContainer = FindExistingContainer();
		if (existingContainer != null)
		{
#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				Undo.DestroyObjectImmediate(existingContainer.gameObject);
			}
			else
			{
				Destroy(existingContainer.gameObject);
			}
#else
			Destroy(existingContainer.gameObject);
#endif
		}

		colliderRoot = null;
#if UNITY_EDITOR
		EditorUtility.SetDirty(this);
#endif
	}

	/// <summary>
	/// 保持している参照または名前検索から既存コンテナを見つける
	/// </summary>
	private Transform FindExistingContainer()
	{
		if (colliderRoot != null)
		{
			return colliderRoot;
		}
		return transform.Find(ContainerName);
	}

	/// <summary>
	/// 親のTagとLayerを子オブジェクトへコピーする（Tag衝突判定やLayerMatrixの維持用）
	/// </summary>
	private void ApplyTagAndLayer(GameObject target)
	{
		if (!copyTagAndLayer) return;

		target.layer = gameObject.layer;
		if (!string.IsNullOrEmpty(gameObject.tag))
		{
			target.tag = gameObject.tag;
		}
	}

	/// <summary>
	/// 断面プロファイル上の点（x：半径, y：高さ）を返す。
	/// s=0が底、s=1がフチ。円弧と直線をbowlRoundnessでブレンドして等間隔に近い分割を得る。
	/// </summary>
	private Vector2 EvaluateProfilePoint(float s)
	{
		float angle = s * Mathf.PI * 0.5f;

		float linearR = s;
		float linearY = s;

		// 角度等間隔の円弧にすることで、底付近とフチ付近の壁長さをほぼ均一に保つ
		float roundR = Mathf.Sin(angle);
		float roundY = 1f - Mathf.Cos(angle);

		float normR = Mathf.Lerp(linearR, roundR, bowlRoundness);
		float normY = Mathf.Lerp(linearY, roundY, bowlRoundness);

		// 底付近の丸み・平らさだけを独立して調整（1fのときは従来と完全一致）
		normY = Mathf.Pow(Mathf.Clamp01(normY), Mathf.Max(0.05f, bottomCurveExponent));

		float r = Mathf.Lerp(Mathf.Max(0f, bottomRadius), Mathf.Max(0.05f, topRadius), normR);
		float y = normY * Mathf.Max(0.05f, height);

		return new Vector2(r, y);
	}

	/// <summary>
	/// 現在のパラメータから底板＋全リング分のBoxCollider配置リストを計算する
	/// </summary>
	private List<BoxSpec> BuildAllBoxSpecs()
	{
		List<BoxSpec> specs = new List<BoxSpec>();
		float safeThickness = Mathf.Max(0.01f, wallThickness);
		float safeHeightOverlap = Mathf.Max(0f, heightOverlap);
		float safeWidthOverlap = Mathf.Max(0f, widthOverlap);

		// 1. 底板コライダー（上面がcenterOffset.y + bottomPlateOffsetYに一致し、厚み分だけ下方向へ張り出す）
		float safeBottomRadius = Mathf.Max(0f, bottomRadius);
		float spanRadius = safeBottomRadius + safeHeightOverlap + bottomPlateRadiusOffset;
		bool shouldCreateBottom = (safeBottomRadius > 0.001f || bottomPlateRadiusOffset > 0.001f) && spanRadius > 0.001f;
		if (shouldCreateBottom)
		{
			int safeBottomCount = Mathf.Clamp(bottomBoxCount, 1, 6);
			Vector3 bottomCenter = centerOffset + Vector3.up * bottomPlateOffsetY + Vector3.down * (safeThickness * 0.5f);

			if (safeBottomCount == 1)
			{
				specs.Add(new BoxSpec
				{
					name = "Bottom_0",
					localPosition = bottomCenter,
					localRotation = Quaternion.identity,
					size = new Vector3(spanRadius * 2f, safeThickness, spanRadius * 2f),
					ringIndex = -1
				});
			}
			else
			{
				// 複数の平たいスラブを放射状に重ねて正2N角形の円盤に近い底を作る
				float stepDeg = 180f / safeBottomCount;
				float halfSectorRad = Mathf.PI / (2f * safeBottomCount);
				float slabWidth = 2f * spanRadius * Mathf.Tan(halfSectorRad) + safeWidthOverlap;

				for (int i = 0; i < safeBottomCount; i++)
				{
					specs.Add(new BoxSpec
					{
						name = $"Bottom_{i}",
						localPosition = bottomCenter,
						localRotation = Quaternion.Euler(0f, stepDeg * i, 0f),
						size = new Vector3(spanRadius * 2f, safeThickness, slabWidth),
						ringIndex = -1
					});
				}
			}
		}

		// 2. 側面リングコライダー（内面が断面カーブに一致し、厚み分だけ外側へ張り出す）
		int safeSegments = Mathf.Clamp(segmentCount, 6, 36);
		int safeRings = Mathf.Clamp(ringCount, 1, 12);
		float halfArcRad = Mathf.PI / safeSegments;

		for (int ring = 0; ring < safeRings; ring++)
		{
			Vector2 p0 = EvaluateProfilePoint((float)ring / safeRings);
			Vector2 p1 = EvaluateProfilePoint((float)(ring + 1) / safeRings);

			float dr = p1.x - p0.x;
			float dy = p1.y - p0.y;
			float segLen = Mathf.Sqrt(dr * dr + dy * dy);
			if (segLen < 0.0001f) continue;

			float rMid = (p0.x + p1.x) * 0.5f;
			float yMid = (p0.y + p1.y) * 0.5f;
			// 一番広い側の半径基準で幅を決めることで、内面側にすき間が出ないようにする
			float rMax = Mathf.Max(p0.x, p1.x);
			float segWidth = 2f * rMax * Mathf.Tan(halfArcRad) + safeWidthOverlap;
			float segHeight = segLen + safeHeightOverlap;

			for (int seg = 0; seg < safeSegments; seg++)
			{
				float yawRad = (Mathf.PI * 2f / safeSegments) * seg;
				Vector3 radialDir = new Vector3(Mathf.Cos(yawRad), 0f, Mathf.Sin(yawRad));

				// (dr, dy)が断面上の接線(+Y軸)なので、90度外側に倒した(dy, -dr)が外向き法線(+Z軸)
				Vector3 slopeUp = (radialDir * dr + Vector3.up * dy).normalized;
				Vector3 outwardNormal = (radialDir * dy - Vector3.up * dr).normalized;

				Vector3 innerMid = centerOffset + radialDir * rMid + Vector3.up * yMid;
				// 内面がぴったりカーブに沿うよう、厚み半分だけ外側へ中心をずらす
				Vector3 boxCenter = innerMid + outwardNormal * (safeThickness * 0.5f);
				Quaternion boxRot = Quaternion.LookRotation(outwardNormal, slopeUp);

				specs.Add(new BoxSpec
				{
					name = $"Wall_R{ring}_S{seg}",
					localPosition = boxCenter,
					localRotation = boxRot,
					size = new Vector3(segWidth, segHeight, safeThickness),
					ringIndex = ring
				});
			}
		}

		// 3. 上部の延長リング（下側のカーブを一切変えずにフチの上だけ伸ばす）
		if (topExtensionHeight > 0.001f)
		{
			Vector2 p0 = EvaluateProfilePoint(1f);
			Vector2 p1 = new Vector2(
				Mathf.Max(0.05f, p0.x + topExtensionTopRadiusOffset),
				p0.y + topExtensionHeight);

			float dr = p1.x - p0.x;
			float dy = p1.y - p0.y;
			float segLen = Mathf.Sqrt(dr * dr + dy * dy);

			if (segLen >= 0.0001f)
			{
				float rMid = (p0.x + p1.x) * 0.5f;
				float yMid = (p0.y + p1.y) * 0.5f;
				float rMax = Mathf.Max(p0.x, p1.x);
				float segWidth = 2f * rMax * Mathf.Tan(halfArcRad) + safeWidthOverlap;
				float segHeight = segLen + safeHeightOverlap;

				for (int seg = 0; seg < safeSegments; seg++)
				{
					float yawRad = (Mathf.PI * 2f / safeSegments) * seg;
					Vector3 radialDir = new Vector3(Mathf.Cos(yawRad), 0f, Mathf.Sin(yawRad));

					Vector3 slopeUp = (radialDir * dr + Vector3.up * dy).normalized;
					Vector3 outwardNormal = (radialDir * dy - Vector3.up * dr).normalized;

					Vector3 innerMid = centerOffset + radialDir * rMid + Vector3.up * yMid;
					Vector3 boxCenter = innerMid + outwardNormal * (safeThickness * 0.5f);
					Quaternion boxRot = Quaternion.LookRotation(outwardNormal, slopeUp);

					specs.Add(new BoxSpec
					{
						name = $"Wall_TopExt_S{seg}",
						localPosition = boxCenter,
						localRotation = boxRot,
						size = new Vector3(segWidth, segHeight, safeThickness),
						ringIndex = safeRings
					});
				}
			}
		}

		return specs;
	}

	/// <summary>
	/// 選択中にBoxColliderの配置プレビューをSceneビューへリアルタイム描画する
	/// </summary>
	private void OnDrawGizmosSelected()
	{
		if (!showPreviewGizmos) return;

		List<BoxSpec> specs = BuildAllBoxSpecs();
		Matrix4x4 prevMatrix = Gizmos.matrix;
		Color prevColor = Gizmos.color;

		for (int i = 0; i < specs.Count; i++)
		{
			BoxSpec spec = specs[i];
			Matrix4x4 boxLocalMatrix = Matrix4x4.TRS(spec.localPosition, spec.localRotation, Vector3.one);
			Gizmos.matrix = transform.localToWorldMatrix * boxLocalMatrix;

			Color fill = gizmoFillColor;
			Color wire = gizmoWireColor;
			if (highlightBottomGizmo)
			{
				if (spec.ringIndex == -1)
				{
					// 底板はオレンジ系で強調表示
					fill = new Color(1f, 0.65f, 0.1f, 0.35f);
					wire = new Color(1f, 0.78f, 0.15f, 0.95f);
				}
				else if (spec.ringIndex == 0)
				{
					// 最下段の壁は黄緑系で強調表示
					fill = new Color(0.25f, 1f, 0.45f, 0.25f);
					wire = new Color(0.25f, 1f, 0.45f, 0.9f);
				}
			}

			Gizmos.color = fill;
			Gizmos.DrawCube(Vector3.zero, spec.size);

			Gizmos.color = wire;
			Gizmos.DrawWireCube(Vector3.zero, spec.size);
		}

		// 4方向の断面カーブを赤線で描き、内壁の丸みとのズレを確認しやすくする
		if (highlightBottomGizmo)
		{
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.95f);
			Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
			const int curveSteps = 20;

			for (int d = 0; d < dirs.Length; d++)
			{
				Vector2 pStart = EvaluateProfilePoint(0f);
				Vector3 prevPt = centerOffset + dirs[d] * pStart.x + Vector3.up * pStart.y;
				for (int step = 1; step <= curveSteps; step++)
				{
					Vector2 p = EvaluateProfilePoint((float)step / curveSteps);
					Vector3 nextPt = centerOffset + dirs[d] * p.x + Vector3.up * p.y;
					Gizmos.DrawLine(prevPt, nextPt);
					prevPt = nextPt;
				}

				// 上部延長がある場合は、延長部分の赤い断面線も続けて描画する
				if (topExtensionHeight > 0.001f)
				{
					Vector2 pTop = EvaluateProfilePoint(1f);
					Vector3 extTopPt = centerOffset
						+ dirs[d] * Mathf.Max(0.05f, pTop.x + topExtensionTopRadiusOffset)
						+ Vector3.up * (pTop.y + topExtensionHeight);
					Gizmos.DrawLine(prevPt, extTopPt);
				}
			}
		}

		Gizmos.matrix = prevMatrix;
		Gizmos.color = prevColor;
	}
}