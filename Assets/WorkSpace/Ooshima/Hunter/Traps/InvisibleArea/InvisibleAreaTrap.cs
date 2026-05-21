using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// インビジブルエリア（Invisible Area）トラップ
/// 指定した範囲内にランナーが入ると不可視化効果を付与する。
/// このトラップ自体の寿命は8秒。
/// 退出してから5秒間、効果が継続する。
/// </summary>
public class InvisibleAreaTrap : Trap
{
    [Tooltip("エリアから出てからの不可視化継続時間")]
    public float effectDurationAfterExit = 5f;

    private float _timer = 0f;

    [Header("Visual Effects")]
    public GameObject activeEffectPrefab;
    private GameObject spawnedEffect;

    [Header("Affected Runner Effects")]
    public GameObject affectedRunnerEffectPrefab;
    public Vector3 affectedRunnerEffectOffset = Vector3.zero;

    // エリア内にいるランナーにアタッチしたModifierを保持しておくためのリスト
    private List<InvisibleEffectModifier> activeModifiers = new List<InvisibleEffectModifier>();

    public override void Init()
    {
        base.Init();

        trapName = TrapName.InvisibleArea;

        if (trapCollider is BoxCollider2D boxCol)
        {
            boxCol.isTrigger = true;
        }

        if (trapCollider != null)
        {
            trapCollider.enabled = false;
        }
    }

    public override void SetUp()
    {
        base.SetUp();

        // エリア本体の発動VFX
        if (activeEffectPrefab != null)
        {
            spawnedEffect = Instantiate(activeEffectPrefab, transform.position, Quaternion.identity);
        }
    }

    protected override void OnSetupComplete()
    {
        base.OnSetupComplete();

        _timer = 0f;

        if (trapCollider != null)
        {
            trapCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Static;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in renderers)
        {
            Color c = sr.color;
            c.a = 0.5f;
            sr.color = c;
        }
    }

    public override void OnTriggerEnter2D(Collider2D collision)
    {
        // ※このトラップではRunnerをキルしないため base.OnTriggerEnter2D は呼ばない
        if (!isSetup) return;

        if (IsGameObjectLayer(collision, UseLayerName.runnerLayer))
        {
            if (collision.TryGetComponent<Runner>(out var runner))
            {
                InvisibleEffectModifier modifier = runner.GetComponent<InvisibleEffectModifier>();

                if (modifier == null)
                {
                    modifier = runner.gameObject.AddComponent<InvisibleEffectModifier>();
                }

                // Runnerに付く不可視化中VFXを渡す
                modifier.SetVisualEffect(
                    affectedRunnerEffectPrefab,
                    affectedRunnerEffectOffset
                );

                modifier.EnterArea();

                if (!activeModifiers.Contains(modifier))
                {
                    activeModifiers.Add(modifier);
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!isSetup) return;

        if (IsGameObjectLayer(collision, UseLayerName.runnerLayer))
        {
            if (collision.TryGetComponent<Runner>(out var runner))
            {
                InvisibleEffectModifier modifier = runner.GetComponent<InvisibleEffectModifier>();

                if (modifier != null)
                {
                    modifier.ExitArea(effectDurationAfterExit);
                    activeModifiers.Remove(modifier);
                }
            }
        }
    }

    public override void BrakeTheTrap()
    {
        ForceExitAllModifiers();

        // エリア本体のVFXを自然停止
        ParticleEffectStopper.StopAndDestroyAfterFinished(spawnedEffect);
        spawnedEffect = null;

        base.BrakeTheTrap();
    }

    protected override void OnDestroy()
    {
        ForceExitAllModifiers();

        ParticleEffectStopper.StopAndDestroyAfterFinished(spawnedEffect);
        spawnedEffect = null;

        base.OnDestroy();
    }

    private void ForceExitAllModifiers()
    {
        foreach (var modifier in activeModifiers.ToArray())
        {
            if (modifier != null)
            {
                modifier.ExitArea(effectDurationAfterExit);
            }
        }

        activeModifiers.Clear();
    }
}