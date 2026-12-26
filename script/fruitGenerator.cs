using UnityEngine;
using System.Collections.Generic;

public class fruitGenerator : MonoBehaviour
{
    [System.Serializable]
    public class GradeEntry
    {
        public GameObject prefab;
        public int weight;
    }

    [Header("fruit Settings")]
    public List<GradeEntry> gradeEntries = new List<GradeEntry>();
    public Vector3 holdOffset = new Vector3(0, -0.5f, 0);

    [Header("Cooldown Settings")]
    public float dropCooldown = 0.3f;      // 投下クールタイム
    public float spawnDelay = 0.2f;         // 次ボール生成遅延

    GameObject heldfruit;
    bool canDrop = true;

    void Start()
    {
		CreateNextfruit();
    }

	void Update()
	{
		if (GameManager.Instance.isGameOver)
			return;

		if (Input.GetKeyDown(KeyCode.Space))
		{
			OnDropButton();
		}
	}

	public void OnDropButton()
	{
		if (GameManager.Instance.isGameOver)
			return;

		if (canDrop)
		{
			AudioManager.Instance.PlaySE(AudioManager.Instance.dropSE);
			StartCoroutine(DropSequence());
		}
	}
	// 投下 → クールタイム → 次生成 の一連処理
	System.Collections.IEnumerator DropSequence()
    {
        canDrop = false;

		DropFruit();

        // 投下直後の干渉防止
        yield return new WaitForSeconds(spawnDelay);

		CreateNextfruit();

        // 入力クールタイム
        yield return new WaitForSeconds(dropCooldown);

        canDrop = true;
    }

	void CreateNextfruit()
{
    if (heldfruit != null) return;

    // ★ 抽選は FruitQueueManager に任せる
    GameObject prefab = FruitQueueManager.instance.GetNextFruit();
    if (prefab == null) return;

    heldfruit = Instantiate(prefab, transform);
    heldfruit.transform.localPosition = holdOffset;

    Rigidbody rb = heldfruit.GetComponent<Rigidbody>();
    if (rb != null)
    {
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }
}

	public void DropFruit()
	{
        if (heldfruit == null) return;

        heldfruit.transform.parent = null;

        Rigidbody rb = heldfruit.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
        }

        heldfruit = null;
    }
}
