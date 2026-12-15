using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SectorRunManager : MonoBehaviour
{
    public static SectorRunManager Instance
    {
        get;
        private set;
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private SpawnManager spawnManager;
    [SerializeField] private Transform environmentParent;

    [Header("Survival")]
    [SerializeField] private int pointsPerSecond = 10;

    [Header("Difficulty")]
    [SerializeField] private float reinforcementInterval = 25f;
    [SerializeField] private float minimumInterval = 8f;
    [SerializeField] private float intervalReduction = 1.5f;
    [SerializeField] private int maximumEnemies = 40;
    [SerializeField] private int maximumDifficultyIndex = 10;

    [Header("Generation")]
    [SerializeField] private float playerSafeRadius = 10f;
    [SerializeField] private int maxPlacementAttempts = 100;

    [Header("Planets")]
    [SerializeField] private GameObject planetPrefab;
    [SerializeField] private int planetCount = 3;
    [SerializeField] private float planetClearance = 8f;

    [Header("Nebulae")]
    [SerializeField] private GameObject nebulaPrefab;
    [SerializeField] private int nebulaCount = 4;
    [SerializeField] private float nebulaClearance = 6f;

    [Header("HUD")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text waveText;

    [Header("Death Screen")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;

    private float survivalTime;
    private float nextWaveTime;

    private int waveIndex;
    private int awardedSurvivalPoints;

    private bool runStarted;
    private bool runEnded;

    private Bounds worldBounds;

    private readonly List<ReservedArea> reservedAreas =
        new List<ReservedArea>();

    private struct ReservedArea
    {
        public Vector2 position;
        public float radius;

        public ReservedArea(Vector2 position, float radius)
        {
            this.position = position;
            this.radius = radius;
        }
    }

    public float SurvivalTime => survivalTime;
    public int CurrentWave => waveIndex + 1;
    public bool IsRunEnded => runEnded;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private IEnumerator Start()
    {
        Time.timeScale = 1f;

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.ResetScore();

        // Allow the camera and world to initialize.
        yield return null;

        if (player == null ||
            spawnManager == null ||
            !ToroidalWorld.TryGetBounds(out worldBounds))
        {
            Debug.LogError(
                "Survival manager has missing references.",
                this
            );

            yield break;
        }

        GenerateEnvironment();

        Physics2D.SyncTransforms();

        SpawnWave();

        ScheduleNextWave();

        runStarted = true;

        UpdateHUD();
    }


    private void Update()
    {
        if (!runStarted || runEnded)
            return;

        if (player == null ||
            !player.gameObject.activeInHierarchy)
        {
            PlayerDied();
            return;
        }

        survivalTime += Time.deltaTime;

        UpdateSurvivalScore();
        UpdateReinforcements();
        UpdateHUD();
    }


    // SURVIVAL SCORE

    private void UpdateSurvivalScore()
    {
        if (ScoreManager.Instance == null)
            return;

        int totalPoints =
            Mathf.FloorToInt(survivalTime) * pointsPerSecond;

        int newPoints =
            totalPoints - awardedSurvivalPoints;

        if (newPoints <= 0)
            return;

        ScoreManager.Instance.AddScore(newPoints);

        awardedSurvivalPoints += newPoints;
    }


    // ENEMY REINFORCEMENTS

    private void UpdateReinforcements()
    {
        if (survivalTime < nextWaveTime)
            return;

        int activeEnemies =
            FindObjectsByType<BaseEnemy>(
                FindObjectsSortMode.None
            ).Length;

        if (activeEnemies >= maximumEnemies)
        {
            nextWaveTime = survivalTime + 2f;
            return;
        }

        waveIndex++;

        SpawnWave();

        ScheduleNextWave();
    }

    private void SpawnWave()
    {
        int difficulty = Mathf.Min(
            waveIndex,
            maximumDifficultyIndex
        );

        spawnManager.SpawnSector(difficulty);
    }

    private void ScheduleNextWave()
    {
        float interval = Mathf.Max(
            minimumInterval,
            reinforcementInterval -
            waveIndex * intervalReduction
        );

        nextWaveTime = survivalTime + interval;
    }


    // ENVIRONMENT GENERATION

    private void GenerateEnvironment()
    {
        reservedAreas.Clear();

        GenerateObjects(
            planetPrefab,
            planetCount,
            planetClearance
        );

        GenerateObjects(
            nebulaPrefab,
            nebulaCount,
            nebulaClearance
        );
    }

    private void GenerateObjects(
        GameObject prefab,
        int count,
        float clearance)
    {
        if (prefab == null)
            return;

        for (int i = 0; i < count; i++)
        {
            if (!TryFindPosition(
                clearance,
                out Vector2 position))
            {
                Debug.LogWarning(
                    $"Could not place {prefab.name}."
                );

                continue;
            }

            Instantiate(
                prefab,
                position,
                Quaternion.identity,
                environmentParent
            );
        }
    }

    private bool TryFindPosition(
        float radius,
        out Vector2 position)
    {
        radius = Mathf.Max(0.01f, radius);

        float minX = worldBounds.min.x + radius;
        float maxX = worldBounds.max.x - radius;

        float minY = worldBounds.min.y + radius;
        float maxY = worldBounds.max.y - radius;

        if (minX > maxX || minY > maxY)
        {
            position = Vector2.zero;
            return false;
        }

        for (int attempt = 0;
             attempt < maxPlacementAttempts;
             attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(minX, maxX),
                Random.Range(minY, maxY)
            );

            if (ToroidalWorld.Distance(
                candidate,
                player.position
            ) < playerSafeRadius + radius)
            {
                continue;
            }

            bool overlaps = false;

            foreach (ReservedArea area in reservedAreas)
            {
                float distance =
                    ToroidalWorld.Distance(
                        candidate,
                        area.position
                    );

                if (distance < radius + area.radius)
                {
                    overlaps = true;
                    break;
                }
            }

            if (overlaps)
                continue;

            reservedAreas.Add(
                new ReservedArea(candidate, radius)
            );

            position = candidate;

            return true;
        }

        position = Vector2.zero;

        return false;
    }


    // USER INTERFACE

    private void UpdateHUD()
    {
        if (timerText != null)
        {
            timerText.text = FormatTime(survivalTime);
        }

        if (waveText != null)
        {
            waveText.text =
                $"WAVE {CurrentWave:00}";
        }
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);

        return $"{minutes:00}:{seconds:00}";
    }


    // DEATH

    public void PlayerDied()
    {
        if (runEnded)
            return;

        runEnded = true;

        if (resultPanel != null)
            resultPanel.SetActive(true);

        int score = ScoreManager.Instance != null
            ? ScoreManager.Instance.CurrentScore
            : awardedSurvivalPoints;

        if (resultText != null)
        {
            resultText.text =
                $"SURVIVAL TIME: {FormatTime(survivalTime)}\n\n" +
                $"WAVE REACHED: {CurrentWave:00}\n\n" +
                $"FINAL SCORE: {score:D6}";
        }

        Time.timeScale = 0f;
    }


    // NAVIGATION

    public void RestartRun()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}