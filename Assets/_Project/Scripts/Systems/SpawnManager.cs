using System.Collections.Generic;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject[] enemyPrefabs;
    [SerializeField] private Transform enemyParent;

    [Header("Spawn Area")]
    [SerializeField] private Transform spawnAreaCenter;
    [SerializeField]
    private Vector2 spawnAreaSize =
        new Vector2(80f, 80f);

    [Header("Spawn Rules")]
    [SerializeField] private float offscreenPadding = 0.05f;
    [SerializeField] private float minimumEnemySpacing = 1.5f;
    [SerializeField] private float enemyClearanceRadius = 0.75f;
    [SerializeField] private int maxSpawnAttempts = 50;
    [SerializeField] private LayerMask blockingLayers;

    [Header("Wave Scaling")]
    [SerializeField] private int startingEnemyCount = 3;
    [SerializeField] private int enemiesAddedPerWave = 1;
    [SerializeField] private int maxEnemiesPerSector = 15;
    [SerializeField] private int maxActiveEnemies = 40;

    [Header("Chaser Formations")]
    [SerializeField, Range(1, 4)]
    private int followersPerLeader = 2;

    [SerializeField] private float formationSpacing = 2f;

    [Header("References")]
    [SerializeField] private Camera gameplayCamera;

    [Header("Settings")]
    [SerializeField] private bool activated = true;


    private void Awake()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (spawnAreaCenter == null)
            spawnAreaCenter = transform;
    }


    // =========================================================
    // AUTOMATIC WAVE SPAWNING
    // =========================================================

    public void SpawnSector(int sectorIndex)
    {
        if (!CanSpawn())
            return;

        List<Vector2> existingPositions =
            GetExistingEnemyPositions();

        int availableCapacity = Mathf.Max(
            0,
            maxActiveEnemies - existingPositions.Count
        );

        int requestedEnemies = Mathf.Clamp(
            startingEnemyCount +
            Mathf.Max(0, sectorIndex) * enemiesAddedPerWave,
            0,
            maxEnemiesPerSector
        );

        int remainingBudget = Mathf.Min(
            requestedEnemies,
            availableCapacity
        );

        Physics2D.SyncTransforms();

        while (remainingBudget > 0)
        {
            List<GameObject> availablePrefabs =
                GetAvailablePrefabs(remainingBudget);

            bool spawned = false;

            while (availablePrefabs.Count > 0)
            {
                int randomIndex = Random.Range(
                    0,
                    availablePrefabs.Count
                );

                GameObject prefab =
                    availablePrefabs[randomIndex];

                availablePrefabs.RemoveAt(randomIndex);

                int spawnedCount = TrySpawnEnemy(
                    prefab,
                    remainingBudget,
                    existingPositions
                );

                if (spawnedCount > 0)
                {
                    remainingBudget -= spawnedCount;

                    spawned = true;
                    break;
                }
            }

            // Stop if nothing can be spawned safely.
            if (!spawned)
                break;
        }
    }


    // =========================================================
    // ENEMY SELECTION
    // =========================================================

    private List<GameObject> GetAvailablePrefabs(
        int remainingBudget)
    {
        List<GameObject> available =
            new List<GameObject>();

        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null)
                continue;

            if (prefab.GetComponent<BaseEnemy>() == null)
                continue;

            if (IsLeader(prefab))
            {
                // A formation requires a leader and
                // at least one follower.
                if (remainingBudget < 2 ||
                    FindChaserPrefab() == null)
                {
                    continue;
                }
            }

            available.Add(prefab);
        }

        return available;
    }

    private bool IsLeader(GameObject prefab)
    {
        return prefab.GetComponent<ChaserLeaderEnemy>()
            != null;
    }

    private GameObject FindChaserPrefab()
    {
        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null)
                continue;

            if (prefab.GetComponent<ChaserEnemy>() != null &&
                !IsLeader(prefab))
            {
                return prefab;
            }
        }

        return null;
    }


    // =========================================================
    // INDIVIDUAL ENEMY SPAWNING
    // =========================================================

    private int TrySpawnEnemy(
        GameObject prefab,
        int remainingBudget,
        List<Vector2> existingPositions)
    {
        if (IsLeader(prefab))
        {
            return TrySpawnFormation(
                prefab,
                remainingBudget,
                existingPositions
            );
        }

        for (int attempt = 0;
             attempt < maxSpawnAttempts;
             attempt++)
        {
            Vector2 position =
                GetRandomPointInSpawnArea();

            if (!IsValidSpawnPosition(
                position,
                existingPositions))
            {
                continue;
            }

            Instantiate(
                prefab,
                position,
                Quaternion.identity,
                enemyParent
            );

            existingPositions.Add(position);

            return 1;
        }

        return 0;
    }


    // =========================================================
    // AUTOMATIC CHASER FORMATIONS
    // =========================================================

    private int TrySpawnFormation(
        GameObject leaderPrefab,
        int remainingBudget,
        List<Vector2> existingPositions)
    {
        GameObject chaserPrefab = FindChaserPrefab();

        if (chaserPrefab == null)
            return 0;

        int followerCount = Mathf.Min(
            followersPerLeader,
            remainingBudget - 1
        );

        if (followerCount <= 0)
            return 0;

        List<Vector2> offsets =
            GenerateFormationOffsets(followerCount);

        for (int attempt = 0;
             attempt < maxSpawnAttempts;
             attempt++)
        {
            Vector2 center =
                GetRandomPointInSpawnArea();

            List<Vector2> positions =
                new List<Vector2>();

            bool validFormation = true;

            foreach (Vector2 offset in offsets)
            {
                Vector2 candidate = center + offset;

                if (!IsValidSpawnPosition(
                    candidate,
                    existingPositions))
                {
                    validFormation = false;
                    break;
                }

                if (!HasEnoughSpacing(
                    candidate,
                    positions))
                {
                    validFormation = false;
                    break;
                }

                positions.Add(candidate);
            }

            if (!validFormation)
                continue;

            // Spawn the formation leader.
            GameObject leaderObject = Instantiate(
                leaderPrefab,
                positions[0],
                Quaternion.identity,
                enemyParent
            );

            ChaserLeaderEnemy leader =
                leaderObject.GetComponent<ChaserLeaderEnemy>();

            leader.BeginSpawnedFormation();

            existingPositions.Add(positions[0]);

            // Spawn and assign the followers.
            for (int i = 1; i < positions.Count; i++)
            {
                GameObject followerObject = Instantiate(
                    chaserPrefab,
                    positions[i],
                    Quaternion.identity,
                    enemyParent
                );

                ChaserEnemy follower =
                    followerObject.GetComponent<ChaserEnemy>();

                leader.AddSpawnedFollower(
                    follower,
                    offsets[i]
                );

                existingPositions.Add(positions[i]);
            }

            return positions.Count;
        }

        return 0;
    }

    private List<Vector2> GenerateFormationOffsets(
        int followerCount)
    {
        List<Vector2> offsets =
            new List<Vector2>();

        // Leader occupies the centre.
        offsets.Add(Vector2.zero);

        float spacing = Mathf.Max(
            formationSpacing,
            minimumEnemySpacing,
            enemyClearanceRadius * 2f
        );

        for (int i = 0; i < followerCount; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;

            int row = (i / 2) + 1;

            Vector2 offset = new Vector2(
                side * spacing * row,
                -spacing * row
            );

            offsets.Add(offset);
        }

        return offsets;
    }


    // =========================================================
    // OPTIONAL MANUAL SPAWNING
    // =========================================================

    public bool SpawnGroup(string prefabName)
    {
        if (!CanSpawn())
            return false;

        List<Vector2> existingPositions =
            GetExistingEnemyPositions();

        int remainingBudget = Mathf.Max(
            0,
            maxActiveEnemies - existingPositions.Count
        );

        if (remainingBudget == 0)
            return false;

        Physics2D.SyncTransforms();

        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null ||
                prefab.name != prefabName ||
                prefab.GetComponent<BaseEnemy>() == null)
            {
                continue;
            }

            return TrySpawnEnemy(
                prefab,
                remainingBudget,
                existingPositions
            ) > 0;
        }

        Debug.LogWarning(
            $"Enemy prefab '{prefabName}' was not found."
        );

        return false;
    }


    // =========================================================
    // SPAWN VALIDATION
    // =========================================================

    private bool IsValidSpawnPosition(
        Vector2 position,
        List<Vector2> existingPositions)
    {
        if (!IsInsideSpawnArea(position))
            return false;

        if (IsInsideCameraView(position))
            return false;

        if (!HasEnoughSpacing(
            position,
            existingPositions))
        {
            return false;
        }

        // Prevent enemies from spawning inside planets.
        if (Physics2D.OverlapCircle(
            position,
            enemyClearanceRadius,
            blockingLayers) != null)
        {
            return false;
        }

        return true;
    }

    private bool IsInsideSpawnArea(Vector2 position)
    {
        Bounds bounds = GetSpawnBounds();

        float radius = enemyClearanceRadius;

        return
            position.x - radius >= bounds.min.x &&
            position.x + radius <= bounds.max.x &&
            position.y - radius >= bounds.min.y &&
            position.y + radius <= bounds.max.y;
    }

    private bool IsInsideCameraView(Vector2 position)
    {
        Vector3 cameraPosition =
            gameplayCamera.transform.position;

        Vector2 nearestPosition = position;

        // Account for world wrapping.
        if (ToroidalWorld.TryGetBounds(out Bounds bounds))
        {
            float width = bounds.size.x;
            float height = bounds.size.y;

            if (width > 0f)
            {
                nearestPosition.x =
                    cameraPosition.x +
                    Mathf.Repeat(
                        position.x -
                        cameraPosition.x +
                        width * 0.5f,
                        width
                    ) - width * 0.5f;
            }

            if (height > 0f)
            {
                nearestPosition.y =
                    cameraPosition.y +
                    Mathf.Repeat(
                        position.y -
                        cameraPosition.y +
                        height * 0.5f,
                        height
                    ) - height * 0.5f;
            }
        }

        Vector3 viewportPosition =
            gameplayCamera.WorldToViewportPoint(
                nearestPosition
            );

        float cameraHeight =
            gameplayCamera.orthographicSize * 2f;

        float cameraWidth =
            cameraHeight * gameplayCamera.aspect;

        float horizontalPadding =
            offscreenPadding +
            enemyClearanceRadius / cameraWidth;

        float verticalPadding =
            offscreenPadding +
            enemyClearanceRadius / cameraHeight;

        return
            viewportPosition.z > 0f &&
            viewportPosition.x >= -horizontalPadding &&
            viewportPosition.x <= 1f + horizontalPadding &&
            viewportPosition.y >= -verticalPadding &&
            viewportPosition.y <= 1f + verticalPadding;
    }

    private bool HasEnoughSpacing(
        Vector2 candidate,
        List<Vector2> existingPositions)
    {
        float requiredSpacing = Mathf.Max(
            minimumEnemySpacing,
            enemyClearanceRadius * 2f
        );

        foreach (Vector2 position in existingPositions)
        {
            float distance = ToroidalWorld.Distance(
                candidate,
                position
            );

            if (distance < requiredSpacing)
                return false;
        }

        return true;
    }


    // =========================================================
    // WORLD BOUNDS
    // =========================================================

    private Bounds GetSpawnBounds()
    {
        // Automatically match the playable world.
        if (ToroidalWorld.TryGetBounds(out Bounds bounds))
            return bounds;

        Vector3 center = spawnAreaCenter != null
            ? spawnAreaCenter.position
            : transform.position;

        return new Bounds(
            center,
            new Vector3(
                spawnAreaSize.x,
                spawnAreaSize.y,
                0f
            )
        );
    }

    private Vector2 GetRandomPointInSpawnArea()
    {
        Bounds bounds = GetSpawnBounds();

        return new Vector2(
            Random.Range(bounds.min.x, bounds.max.x),
            Random.Range(bounds.min.y, bounds.max.y)
        );
    }


    // =========================================================
    // HELPERS
    // =========================================================

    private List<Vector2> GetExistingEnemyPositions()
    {
        List<Vector2> positions =
            new List<Vector2>();

        BaseEnemy[] enemies =
            FindObjectsByType<BaseEnemy>(
                FindObjectsSortMode.None
            );

        foreach (BaseEnemy enemy in enemies)
        {
            positions.Add(enemy.transform.position);
        }

        return positions;
    }

    private bool CanSpawn()
    {
        if (!activated || !isActiveAndEnabled)
            return false;

        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null ||
            !gameplayCamera.orthographic)
        {
            Debug.LogWarning(
                "SpawnManager requires an orthographic camera."
            );

            return false;
        }

        return enemyPrefabs != null &&
               enemyPrefabs.Length > 0;
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Bounds bounds = GetSpawnBounds();

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            bounds.center,
            bounds.size
        );
    }
}