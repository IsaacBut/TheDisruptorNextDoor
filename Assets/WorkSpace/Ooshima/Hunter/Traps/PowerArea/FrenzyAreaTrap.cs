using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FrenzyAreaTrap : Trap
{
    [Header("Power Area Settings")]
    [Tooltip("移動速度の倍率 (例: 3.0で300%)")]
    public float speedMultiplier = 3.0f;

    [Tooltip("Damping(慣性)の値 (小さいほど滑る)")]
    public float dampingValue = 1.0f;

    [Tooltip("エリアを出た後、効果が持続する時間(秒)")]
    public float durationAfterExit = 3.0f;

    [Header("Visual Effects")]
    public GameObject activeEffectPrefab;
    private GameObject spawnedEffect;

    [Header("Affected Runner Effects")]
    public GameObject affectedRunnerEffectPrefab;
    public Vector3 affectedRunnerEffectOffset = Vector3.zero;

    private List<PowerAreaEffect> activeEffects = new List<PowerAreaEffect>();

    public override void Init()
    {
        base.Init();

        if (trapCollider != null)
        {
            trapCollider.isTrigger = true;
            trapCollider.enabled = false;
        }
    }

    public override void SetUp()
    {
        base.SetUp();

        if (activeEffectPrefab != null)
        {
            spawnedEffect = Instantiate(activeEffectPrefab, transform.position, Quaternion.identity);
        }
    }

    protected override void OnSetupComplete()
    {
        base.OnSetupComplete();

        if (rb != null)
        {
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Static;
        }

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
                    effect = runner.gameObject.AddComponent<PowerAreaEffect>();
                    effect.Init(runner, this, durationAfterExit, speedMultiplier, dampingValue);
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

        // エリア本体のループVFXも自然停止
        ParticleEffectStopper.StopAndDestroyAfterFinished(spawnedEffect);
        spawnedEffect = null;

        foreach (var effect in activeEffects.ToArray())
        {
            if (effect != null)
            {
                effect.NotifyExit();
            }
        }
    }

    public void RemoveEffectRecord(PowerAreaEffect effect)
    {
        activeEffects.Remove(effect);
    }
}

public class PowerAreaEffect : MonoBehaviour, IPlayerMovementModifier
{
    public Runner Runner { get; private set; }

    private FrenzyAreaTrap trap;
    private float durationAfterExit;
    private float speedMultiplier;
    private float dampingValue;

    private bool isExited = false;
    private float exitTimer = 0f;

    private GameObject spawnedEffect;
    private bool isCleanedUp = false;

    public void Init(
        Runner runner,
        FrenzyAreaTrap trap,
        float durationAfterExit,
        float speedMultiplier,
        float dampingValue)
    {
        this.Runner = runner;
        this.trap = trap;
        this.durationAfterExit = durationAfterExit;
        this.speedMultiplier = speedMultiplier;
        this.dampingValue = dampingValue;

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

        exitTimer -= Time.deltaTime;

        if (exitTimer <= 0f)
        {
            RemoveEffect();
        }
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

        // プレイヤーに付いているループVFXを自然停止
        ParticleEffectStopper.StopAndDestroyAfterFinished(spawnedEffect);
        spawnedEffect = null;
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    public float ModifyRunSpeed(float baseSpeed)
    {
        return baseSpeed * speedMultiplier;
    }

    public float ModifyDamping(float baseDamping)
    {
        return dampingValue;
    }
}

public class ParticleEffectStopper : MonoBehaviour
{
    public static void StopAndDestroyAfterFinished(GameObject effectObject)
    {
        if (effectObject == null) return;

        var stopper = effectObject.GetComponent<ParticleEffectStopper>();

        if (stopper == null)
        {
            stopper = effectObject.AddComponent<ParticleEffectStopper>();
        }

        stopper.StopAndDestroy();
    }

    private void StopAndDestroy()
    {
        ParticleSystem[] particleSystems = GetComponentsInChildren<ParticleSystem>();

        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        StartCoroutine(DestroyAfterParticlesFinished());
    }

    private IEnumerator DestroyAfterParticlesFinished()
    {
        ParticleSystem[] particleSystems = GetComponentsInChildren<ParticleSystem>();

        bool isAlive = true;

        while (isAlive)
        {
            isAlive = false;

            foreach (var ps in particleSystems)
            {
                if (ps != null && ps.IsAlive(true))
                {
                    isAlive = true;
                    break;
                }
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}