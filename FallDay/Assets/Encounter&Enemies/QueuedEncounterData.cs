using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QueuedEncounterData", menuName = "Encounter/QueuedEncounterData")]
public class QueuedEncounterData : EncounterData
{

    // Runtime-only spawn order. This lives on the shared ScriptableObject asset, so it survives between
    // encounters, scene loads and (with domain reload off) play sessions. It must be rebuilt from scratch
    // every time the encounter starts.
    [System.NonSerialized]
    public Queue<EnemyData> spawnQueue = new Queue<EnemyData>();

    public override void SetParameters()
    {
        numberOfZombies = enemies.Count;

        // Clear leftovers from a previous run of this encounter (e.g. the player died or left the level
        // mid-encounter). Previously the new wave was appended behind them, so old enemies spawned first.
        spawnQueue.Clear();

        if (enemies.Count == 0)
        {
            Debug.LogWarning($"QueuedEncounterData '{name}' has no enemies; no zombies will spawn.");
            return;
        }

        foreach (var enemy in enemies)
        {
            spawnQueue.Enqueue(enemy);
        }
    }

    public override EnemyData ReturnTheEnemyType()
    {
        if (spawnQueue.Count == 0)
        {
            // Should not happen (GameHandler spawns numberOfZombies == enemies.Count), but never throw from the spawner.
            Debug.LogWarning($"QueuedEncounterData '{name}' spawn queue was empty; falling back to a random enemy.");
            return RandomEnemy();
        }

        return spawnQueue.Dequeue();

    }


}
