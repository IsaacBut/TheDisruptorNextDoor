using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class InvisibleEffectModifier : MonoBehaviour
{
    private class SpriteState
    {
        public SpriteRenderer renderer;
        public int originalLayer;
        public Color originalColor;
    }

    private List<SpriteState> spriteStates = new List<SpriteState>();
    private Runner runner;

    private Coroutine durationCoroutine;

    private RunnerEffectController effectController;
    private bool isInArea = false;

    [Header("Visual Effect")]
    private GameObject affectedEffectPrefab;
    private Vector3 affectedEffectOffset;
    private GameObject spawnedAffectedEffect;

    private bool isReverted = false;

    private void Awake()
    {
        runner = GetComponent<Runner>();
        effectController = GetComponentInChildren<RunnerEffectController>();
    }

    public void SetVisualEffect(GameObject prefab, Vector3 offset)
    {
        affectedEffectPrefab = prefab;
        affectedEffectOffset = offset;
    }

    public void EnterArea()
    {
        isInArea = true;
        isReverted = false;

        SpawnAffectedEffect();

        if (effectController != null)
        {
            effectController.forceShowFootstep = true;
        }

        // もしカウントダウン中なら止める
        if (durationCoroutine != null)
        {
            StopCoroutine(durationCoroutine);
            durationCoroutine = null;
        }

        // 初回の場合に元の状態を保存して不可視化
        if (spriteStates.Count == 0)
        {
            ApplyInvisible();
        }
    }

    public void ExitArea(float exitDuration = 5f)
    {
        isInArea = false;

        // 持続時間開始
        if (durationCoroutine != null)
        {
            StopCoroutine(durationCoroutine);
        }

        durationCoroutine = StartCoroutine(CountDownAndRevert(exitDuration));
    }

    private void ApplyInvisible()
    {
        spriteStates.Clear();

        // Runnerとその子要素すべてのSpriteRendererを取得
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();

        foreach (var sr in renderers)
        {
            SpriteState state = new SpriteState();
            state.renderer = sr;
            state.originalLayer = sr.gameObject.layer;
            state.originalColor = sr.color;
            spriteStates.Add(state);

            // 「1P(Runner)カメには見えず、2P(Hunter)カメには見える」レイヤーに設定
            sr.gameObject.layer = UseLayerName.runnerCantSeeLayer;

            // Hunterからは「うっすら」見えるようにする
            Color newColor = sr.color;
            newColor.a = 0.3f;
            sr.color = newColor;
        }
    }

    private void RevertInvisible()
    {
        if (isReverted) return;
        isReverted = true;

        foreach (var state in spriteStates)
        {
            if (state.renderer != null)
            {
                state.renderer.gameObject.layer = state.originalLayer;
                state.renderer.color = state.originalColor;
            }
        }

        spriteStates.Clear();

        if (effectController != null)
        {
            effectController.forceShowFootstep = false;
        }

        StopAffectedEffectNaturally();
    }

    private IEnumerator CountDownAndRevert(float duration)
    {
        float t = duration;

        while (t > 0f)
        {
            t -= Time.deltaTime;
            yield return null;
        }

        RevertInvisible();

        // 用済みになったら自分自身を削除
        Destroy(this);
    }

    private void SpawnAffectedEffect()
    {
        if (spawnedAffectedEffect != null) return;
        if (affectedEffectPrefab == null) return;

        spawnedAffectedEffect = Instantiate(
            affectedEffectPrefab,
            transform
        );

        spawnedAffectedEffect.transform.localPosition = affectedEffectOffset;
        spawnedAffectedEffect.transform.localRotation = Quaternion.identity;
        spawnedAffectedEffect.transform.localScale = Vector3.one;
    }

    private void StopAffectedEffectNaturally()
    {
        if (spawnedAffectedEffect == null) return;

        ParticleEffectStopper.StopAndDestroyAfterFinished(spawnedAffectedEffect);
        spawnedAffectedEffect = null;
    }

    private void OnDestroy()
    {
        // 途中で削除された場合は安全のため元に戻す
        RevertInvisible();
    }
}