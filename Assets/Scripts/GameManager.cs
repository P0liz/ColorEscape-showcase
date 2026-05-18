using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;


public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public LevelManager Level { get; private set; }
    public MapManager Map;

    public OrtoMovement Player;
    public enum CameraFacing { XZ, negXZ, XnegZ, negXnegZ };
    public CameraFacing currentCF;
    public List<Vector3> playerSpawnPointsList = new List<Vector3>();

    public EnemyController enemy;
    private float enemySpeed;
    private int enemiesNumber;
    private int maxEnemies;
    public List<Vector3> enemySpawnPointsList = new List<Vector3>();

    private const int INITIAL_ENEMIES_NUMBER = 5;

    public Canvas gameLostUI;
    public Canvas watchAdUI;
    public Canvas inGameUI;
    public Canvas pauseMenu;
    public Canvas settingsUI;
    private EditSettings editSettings;

    private int currentLevel;
    public bool isRewarded = false; // Set to true when the player watches a rewarded ad
    public const int GAMES_FOR_ADS = 5;

    [Header("Editor")]
    public bool showEnemySpawns = true; // Editor toggle for enemy spawn points
    public bool showPlayerSpawns = true; // Editor toggle for player spawn points

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        Level = new LevelManager();
        Level.OnTick += OnLevelHappen;
        enemySpeed = enemy.defaultSpeed;
        maxEnemies = enemySpawnPointsList.Count;
        editSettings = settingsUI.GetComponent<EditSettings>();
        StartNewGame();
    }

    /// <summary>
    /// Event handler triggered when a level is completed.
    /// Increases enemy count and speed progressively, with diminishing increments at higher levels.
    /// </summary>
    private void OnLevelHappen()
    {
        currentLevel++;
        inGameUI.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "Current level: " + currentLevel;

        // Increment rate slows down as levels increase
        int increment = Mathf.Max(1, 2 - currentLevel / 10);
        enemiesNumber = Mathf.Min(enemiesNumber + increment, maxEnemies);
        enemySpeed = enemy.IncreaseEnemySpeed();
    }

    /// <summary>
    /// Initializes a new game session: resets level counter, spawns enemies and player,
    /// and conditionally shows interstitial ads based on play count.
    /// </summary>
    /// <param name="isPlayAgain">If true, always shows an ad (user clicked "Play Again")</param>
    public void StartNewGame(bool isPlayAgain = false)
    {
        Time.timeScale = 1f;

        currentLevel = 1;
        inGameUI.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "Current level: " + currentLevel;
        editSettings.SetVolume(SettingsData.Instance.settings.mainVolume);

        enemiesNumber = INITIAL_ENEMIES_NUMBER;

        if (Player.testing)
        {
            enemiesNumber = 30;
        }

        Map.Clean();
        Map.Init(enemySpawnPointsList, enemiesNumber, enemySpeed);

        currentCF = (CameraFacing)Random.Range(0, System.Enum.GetValues(typeof(CameraFacing)).Length);
        Player.Init(currentCF);
        Player.Spawn(playerSpawnPointsList[Random.Range(0, playerSpawnPointsList.Count)]);
        Player.GetComponentInChildren<PlayerCaught>().hasBeenCaught = false;

        inGameUI.gameObject.SetActive(true);
        gameLostUI.gameObject.SetActive(false);
        watchAdUI.gameObject.SetActive(false);
        pauseMenu.gameObject.SetActive(false);
        settingsUI.gameObject.SetActive(false);

        SettingsData.Instance.playedGames += 1;
        SettingsData.Instance.SaveSettings();

        // Show ads only after a certain number of played games
        if (SettingsData.Instance.playedGames > GAMES_FOR_ADS)
        {
            if (isPlayAgain)
            {
                AdsManager.Instance.ShowInterstitial();
            }
            else
            {
                if (Random.Range(0f, 1f) < 0.3f) // 30% chance
                {
                    AdsManager.Instance.ShowInterstitial();
                }
            }
        }
        AdsManager.Instance.HideBanner();
    }

    /// <summary>
    /// Advances to the next level: cleans the map, spawns new enemies, and repositions the player.
    /// </summary>
    public void NewLevel()
    {
        Map.Clean();
        Map.Init(enemySpawnPointsList, enemiesNumber, enemySpeed);

        currentCF = (CameraFacing)Random.Range(0, System.Enum.GetValues(typeof(CameraFacing)).Length);
        Player.Init(currentCF);
        Player.Spawn(playerSpawnPointsList[Random.Range(0, playerSpawnPointsList.Count)]);
    }

    /// <summary>
    /// Respawns all enemies at their designated spawn points with current difficulty settings.
    /// Used when the player watches a rewarded ad to continue after losing.
    /// </summary>
    public void RespawnEnemies()
    {
        Map.RespawnEnemies(enemySpawnPointsList, enemiesNumber, enemySpeed);
    }

    /// <summary>
    /// Handles game over state: disables player controls, stops animations, mutes audio, and saves best score.
    /// </summary>
    public void GameLost()
    {
        Player.ControllerEnDis(false);
        Player.GetComponentInChildren<Animator>().SetFloat("SpeedP", 0f);
        editSettings.ChangeVolumePercentage(0, false);
        SettingsData.Instance.bestScore = Mathf.Max(SettingsData.Instance.bestScore, currentLevel - 1);
        SettingsData.Instance.SaveSettings();
    }

    public void DisplayGameLostUI()
    {
        inGameUI.gameObject.SetActive(false);
        watchAdUI.gameObject.SetActive(false);
        gameLostUI.gameObject.SetActive(true);
        if (currentLevel - 1 > 1)
        {
            gameLostUI.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "You have escaped " + (currentLevel - 1) + " levels";
        }
        else
        {
            gameLostUI.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = "You have escaped " + (currentLevel - 1) + " level";
        }
        AdsManager.Instance.ShowBanner();
    }

    public void BackToMainMenu()
    {
        SettingsData.Instance.bestScore = Mathf.Max(SettingsData.Instance.bestScore, currentLevel - 1);
        SettingsData.Instance.SaveSettings();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    /// <summary>
    /// Toggles pause state: freezes time, shows/hides pause menu, and manages banner ads.
    /// </summary>
    public void PauseGame()
    {
        if (Time.timeScale == 1f)
        {
            Time.timeScale = 0f;
            inGameUI.gameObject.SetActive(false);
            pauseMenu.gameObject.SetActive(true);
            AdsManager.Instance.ShowBanner();
        }
        else
        {
            Time.timeScale = 1f;
            inGameUI.gameObject.SetActive(true);
            pauseMenu.gameObject.SetActive(false);
            AdsManager.Instance.HideBanner();
        }
    }

    /// <summary>
    /// Resumes gameplay after watching a rewarded ad, or shows game over UI if no ad was watched.
    /// </summary>
    public void ResumeGameAfterLoss()
    {
        if (isRewarded)
        {
            isRewarded = false;
            editSettings.SetVolume(SettingsData.Instance.settings.mainVolume);
            RespawnEnemies();
            Player.ControllerEnDis(true);
            Player.GetComponentInChildren<PlayerCaught>().hasBeenCaught = false;
            watchAdUI.gameObject.SetActive(false);
            inGameUI.gameObject.SetActive(true);
        }
        else
        {
            DisplayGameLostUI();
        }
    }

    public void ModifySettings()
    {
        settingsUI.gameObject.SetActive(!settingsUI.gameObject.activeSelf);
    }
}
