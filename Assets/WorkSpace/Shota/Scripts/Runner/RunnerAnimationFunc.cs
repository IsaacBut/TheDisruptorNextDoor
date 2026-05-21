using UnityEngine;

public class RunnerAnimationFunc : MonoBehaviour
{
    public Runner runner;

    public void StartDieFX()
    {
        runner.StartDieEffect();
    }

    public void Respawn()
    {
        runner.Respawn();
    }

    public void SpawnDustFX()
    {
        runner.SpawnDustEffect();
    }

    public void StartRespawnFX()
    {
        runner.StartSpawnEffect();
    }


    public void ChangeState(Runner.PlayerState state)
    {
        runner.ChangeState(state);
    }

    public void ExecutePunch()
    {
        runner.ExecutePunch();
    }
}
