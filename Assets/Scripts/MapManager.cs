using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MapManager : MonoBehaviour
{
    public List<GameObject> enemies;
    public GameObject exitPrefab;
    public GameObject wallPrefab;
    public List<PositionRotation> exitPoints;

    [Header("Editor")]
    public bool showExitPoints = true; // Show exit points in editor

    private List<GameObject> spawnedEnemyies;
    private List<GameObject> addedWalls;

    private const float MIN_SPAWN_DIST = 10f;


    /// <summary>
    /// Initializes a new level: spawns the exit, places decoy walls, and spawns enemies at safe distances from the player.
    /// </summary>
    /// <param name="spawnPoints">List of available enemy spawn positions</param>
    /// <param name="enemiesNumber">Number of enemies to spawn this level</param>
    /// <param name="enemySpeed">Movement speed for spawned enemies</param>
    public void Init(List<Vector3> spawnPoints, int enemiesNumber, float enemySpeed)
    {
        // Initialize lists
        spawnedEnemyies = new List<GameObject>();
        addedWalls = new List<GameObject>();

        // Randomly select one exit point and instantiate the exit prefab
        PositionRotation exit = exitPoints[Random.Range(0, exitPoints.Count)];
        GameObject exitObj = Instantiate(exitPrefab, exit.position, Quaternion.Euler(0, exit.yRotation, 0));
        addedWalls.Add(exitObj);

        // Spawn walls at other exit points to create decoys and block paths
        int wallsNumber = Random.Range(1, exitPoints.Count / 2);
        PositionRotation[] nonExitPoints = new PositionRotation[wallsNumber];
        for (int i = 0; i < wallsNumber; i++)
        {
            PositionRotation nonExitPoint = exitPoints[Random.Range(0, exitPoints.Count)];
            if (!nonExitPoint.Equals(exit) && !nonExitPoints.Contains(nonExitPoint))
            {
                nonExitPoints[i] = nonExitPoint;
                GameObject wallObj = Instantiate(wallPrefab, nonExitPoint.position, Quaternion.Euler(0, nonExitPoint.yRotation, 0));
                addedWalls.Add(wallObj);
            }
            else
            {
                i--;    // Retry if the point is the exit or already selected
            }
        }

        Shuffle(spawnPoints);
        RespawnEnemies(spawnPoints, enemiesNumber, enemySpeed);
    }

    /// <summary>
    /// Destroys all existing enemies and spawns new ones at valid spawn points (far enough from player).
    /// Cycles through spawn points to ensure safe spawning distances.
    /// </summary>
    public void RespawnEnemies(List<Vector3> spawnPoints, int number, float speed)
    {
        if (spawnedEnemyies != null)
            foreach (var enemy in spawnedEnemyies)
                Destroy(enemy);

        int enemiesToSpawn = Mathf.Min(number, spawnPoints.Count);
        if (enemiesToSpawn < number)
            Debug.LogWarning($"Not enough spawn points. Spawning {enemiesToSpawn} instead of {number}");

        /// Cycle through spawn points, skipping those too close to the player.
        /// If no valid point is found after checking all points, skip that enemy.
        int spawnPointsTracker = 0;
        for(int i = 0; i < enemiesToSpawn; i++)
        {
            // Ensure enemies do not spawn too close to the player to avoid instant detection
            bool foundValidSpawn = false;
            int attempts = 0;
            while(!foundValidSpawn && attempts < spawnPoints.Count)
            {
                if(Vector3.Distance(spawnPoints[spawnPointsTracker], GameManager.Instance.Player.transform.position) >= MIN_SPAWN_DIST)
                {
                    foundValidSpawn = true;
                }
                else
                {   
                    spawnPointsTracker++;
                    attempts++;
                    if (spawnPointsTracker >= spawnPoints.Count)
                        spawnPointsTracker = 0;
                }
            }
            
            if (!foundValidSpawn)
            {
                Debug.LogWarning("[MapManager] No valid spawn point far enough from the player!");
                continue;
            }
            
            GameObject enemy = Instantiate(enemies[Random.Range(0, enemies.Count)], spawnPoints[spawnPointsTracker], Quaternion.identity);
            spawnedEnemyies.Add(enemy);
            enemy.GetComponent<EnemyController>().defaultSpeed = speed;
            spawnPointsTracker++;
        }
    }

    /// <summary>
    /// Destroys all spawned enemies and walls to prepare for a new level
    /// </summary>
    public void Clean()
    {
        if (addedWalls != null)
            foreach (var wall in addedWalls)
                Destroy(wall);

        if (spawnedEnemyies != null)
            foreach (var enemy in spawnedEnemyies)
                Destroy(enemy);
    }
    
    /// <summary>
    /// Shuffle to randomize spawn point order
    /// </summary>
    void Shuffle(List<Vector3> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rnd = Random.Range(i, list.Count);
            (list[rnd], list[i]) = (list[i], list[rnd]);
        }
    }
}

// Struct to store position and rotation of exit points, editable in the inspector
[System.Serializable]  
public struct PositionRotation
{
    public Vector3 position;
    public float yRotation;

    public PositionRotation(Vector3 pos, float yRot)
    {
        position = pos;
        yRotation = yRot;
    }

    public bool Equals(PositionRotation a)
    {
        if (this.position == a.position && this.yRotation == a.yRotation)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}
