using UnityEngine;
using System.Collections.Generic;

public class ConfuseAreaTrap : Trap
{
    [Header("Reverse Area Settings")]
    [Tooltip("エリアを出た後、効果が持続する時間(秒)")]
    public float durationAfterExit = 0f; // デフォルトはエリア内のみなど、必要に応じて調整

    [Header("Visual Effects")]
    public GameObject activeEffectPrefab; // ★追加：発動時のエフェクト
    private GameObject spawnedEffect;     // ★追加：生成したエフェクトの保持用

    [Header("Affected Runner Effects")]
    public GameObject affectedRunnerEffectPrefab;
    public Vector3 affectedRunnerEffectOffset = Vector3.zero;

    private List<ReverseAreaEffect> activeEffects = new List<ReverseAreaEffect>();

    public override void Init()
    {
        base.Init();
        // Area系なのでColliderをTriggerにする
        if (trapCollider != null)
        {
            trapCollider.isTrigger = true;
            trapCollider.enabled = false; // 設置前・フェードイン中の誤検知防止
        }
    }

    public override void SetUp()
    {
        base.SetUp();
        // --- 発動エフェクトの生成 ---
        if (activeEffectPrefab != null)
        {
            spawnedEffect = Instantiate(activeEffectPrefab, transform.position, Quaternion.identity);
        }
    }

    protected override void OnSetupComplete()
    {
        base.OnSetupComplete();
        
        // 物理計算(Trigger判定)を復活させるため、RigidbodyをStatic化してONにする
        if (rb != null)
        {
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Static; // 落ちないように固定
        }

        // 設置完了（フェードイン完了）後に判定をオンにする
        if (trapCollider != null)
        {
            trapCollider.enabled = true;
        }


    }

    public override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isSetup) return;

        if (IsGameObjectLayer(collision, UseLayerName.runnerLayer))
        {
            if (collision.TryGetComponent<Runner>(out var runner))
            {
                var effect = activeEffects.Find(e => e.Runner == runner);
                if (effect == null)
                {
                    effect = runner.gameObject.AddComponent<ReverseAreaEffect>();
                    effect.Init(runner, this, durationAfterExit);
                    activeEffects.Add(effect);
                }
                effect.NotifyEnter();
            }
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        if (!isSetup) return;

        if (IsGameObjectLayer(collision, UseLayerName.runnerLayer))
        {
            if (collision.TryGetComponent<Runner>(out var runner))
            {
                var effect = activeEffects.Find(e => e.Runner == runner);
                if (effect != null)
                {
                    effect.NotifyExit();
                }
            }
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        // トラップが寿命で消えるか壊された場合、中立のプレイヤーには効果終了のカウントダウンを始めさせる
        foreach (var effect in activeEffects)
        {
            if (effect != null)
            {
                effect.NotifyExit();
            }
        }
    }

    public void RemoveEffectRecord(ReverseAreaEffect effect)
    {
        activeEffects.Remove(effect);
    }
}

public class ReverseAreaEffect : MonoBehaviour, IPlayerMovementModifier
{
    public Runner Runner { get; private set; }

    private ConfuseAreaTrap trap;
    private float durationAfterExit;

    private bool isExited = false;
    private float exitTimer = 0f;

    private GameObject spawnedEffect;
    private bool isCleanedUp = false;

    public void Init(Runner runner, ConfuseAreaTrap trap, float durationAfterExit)
    {
        this.Runner = runner;
        this.trap = trap;
        this.durationAfterExit = durationAfterExit;

        runner.AddModifier(this);

        SpawnEffect();
    }

    private void SpawnEffect()
    {
        if (Runner == null) return;
        if (trap == null) return;
        if (trap.affectedRunnerEffectPrefab == null) return;

        spawnedEffect = Instantiate(
            trap.affectedRunnerEffectPrefab,
            Runner.transform
        );

        spawnedEffect.transform.localPosition = trap.affectedRunnerEffectOffset;
        spawnedEffect.transform.localRotation = Quaternion.identity;
        spawnedEffect.transform.localScale = Vector3.one;
    }

    public void NotifyEnter()
    {
        isExited = false;
    }

    public void NotifyExit()
    {
        if (!isExited)
        {
            isExited = true;
            exitTimer = durationAfterExit;
        }
    }

    private void Update()
    {
        if (!isExited) return;

        if (exitTimer <= 0f)
        {
            RemoveEffect();
            return;
        }

        exitTimer -= Time.deltaTime;
    }

    private void RemoveEffect()
    {
        Cleanup();

        if (this != null)
        {
            Destroy(this);
        }
    }

    private void Cleanup()
    {
        if (isCleanedUp) return;
        isCleanedUp = true;

        if (Runner != null)
        {
            Runner.RemoveModifier(this);
        }

        if (trap != null)
        {
            trap.RemoveEffectRecord(this);
        }

        StopEffectNaturally();
    }

    private void StopEffectNaturally()
    {
        if (spawnedEffect == null) return;

        ParticleSystem[] particleSystems = spawnedEffect.GetComponentsInChildren<ParticleSystem>();

        foreach (var ps in particleSystems)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    public void ModifyInput(ref Vector2 moveInput, ref bool isJumpPressed)
    {
        moveInput.x = -moveInput.x;
    }
}