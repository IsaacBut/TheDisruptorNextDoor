using UnityEngine;

public class Goal : MonoBehaviour
{
    public GameObject effectPrefab;
    public SfxData sfxData;

    private float time = 0f;
    private const float cooltime = 10f;
    private bool isGoal = false;

    private void Update()
    {
        if (isGoal)
        {
            time += Time.deltaTime;
            if(time > cooltime)
            {
                isGoal = false;
                time = 0f;
            }
        }
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if (isGoal) return;
        if (other.gameObject.layer == UseLayerName.runnerLayer)
        {
            if (effectPrefab != null)
            {
                GameObject effect = Instantiate(effectPrefab, transform.position, Quaternion.identity);
                AudioManager.Instance.PlaySfx(sfxData);
            }
            StartCoroutine(InGame.Instance.ThroughGoal());
            isGoal = true;
        }
    }
}
