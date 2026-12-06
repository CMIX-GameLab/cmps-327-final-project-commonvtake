using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs the open field: restores the player after battles, removes defeated enemies,
// starts battles on contact (flash + fade), and shows the "all cleared" window.
public class OverworldManager : MonoBehaviour
{
    public static OverworldManager Instance { get; private set; }

    [Header("Scene references")]
    public PlayerController player;
    public CameraFollow cameraFollow;
    public List<OverworldEnemy> enemies = new List<OverworldEnemy>();
    public ScreenFader fader;
    public string battleSceneName = "Battle";

    [Header("UI")]
    public Text objectiveText;
    public GameObject clearedWindow;
    public Text clearedBody;
    public MenuOption playAgainOption;

    [Header("Feel")]
    [Tooltip("Seconds after the field loads before enemies can start a fight (so you aren't re-caught right after a battle).")]
    public float gracePeriod = 1.2f;
    [Tooltip("Camera zoom (orthographic size multiplier) during the battle transition.")]
    public float battleZoom = 0.65f;

    public bool IsTransitioning { get; private set; }
    public bool InGracePeriod => Time.timeSinceLevelLoad < gracePeriod;

    void Awake()
    {
        Instance = this;
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();
        if (clearedWindow != null) clearedWindow.SetActive(false);
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (GameSession.playerPosition.HasValue && player != null)
            player.transform.position = GameSession.playerPosition.Value;
        if (cameraFollow != null) cameraFollow.SnapToTarget();

        foreach (OverworldEnemy e in enemies)
            if (e != null && GameSession.IsDefeated(e.enemyId)) e.gameObject.SetActive(false);

        RefreshObjective();

        // Autosave after returning from a won battle.
        if (GameSession.autosavePending)
        {
            GameSession.autosavePending = false;
            if (player != null) GameSession.playerPosition = player.transform.position;
            SaveSystem.Write(0);
        }

        if (DefeatedCount() >= enemies.Count && enemies.Count > 0) ShowCleared();
    }

    void Update()
    {
        if (Time.timeScale > 0f && !IsTransitioning) GameSession.playTime += Time.unscaledDeltaTime;
    }

    int DefeatedCount()
    {
        int n = 0;
        foreach (OverworldEnemy e in enemies) if (e != null && GameSession.IsDefeated(e.enemyId)) n++;
        return n;
    }

    void RefreshObjective()
    {
        if (objectiveText != null)
            objectiveText.text = $"Defeat the Red Army\n{DefeatedCount()} / {enemies.Count} defeated";
    }

    public void StartBattle(OverworldEnemy enemy)
    {
        if (IsTransitioning || enemy == null) return;
        IsTransitioning = true;
        if (player != null)
        {
            player.Freeze();
            // Return the player a little away from where the fight started.
            Vector3 away = (player.transform.position - enemy.transform.position).normalized;
            GameSession.playerPosition = player.transform.position + away * 0.5f;
        }
        GameSession.pendingEncounter = enemy.encounterIndex;
        GameSession.pendingEnemyId = enemy.enemyId;
        GameAudio.StopMusic();
        GameAudio.Play(a => a.encounter);
        StartCoroutine(BattleTransition());
    }

    IEnumerator BattleTransition()
    {
        Camera cam = Camera.main;
        if (cam != null) StartCoroutine(Zoom(cam, cam.orthographicSize * battleZoom, 0.9f));
        if (fader != null) yield return fader.BattleTransition();
        SceneManager.LoadScene(battleSceneName);
    }

    IEnumerator Zoom(Camera cam, float target, float duration)
    {
        float start = cam.orthographicSize;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            cam.orthographicSize = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
    }

    void ShowCleared()
    {
        if (player != null) player.Freeze();
        IsTransitioning = true; // stops any remaining enemies
        if (clearedWindow == null) return;
        clearedWindow.SetActive(true);
        if (clearedBody != null) clearedBody.text = "The Red Army has been defeated!\nThanks for playing the prototype.";
        if (playAgainOption != null)
        {
            playAgainOption.Setup("Play Again", "", true, Restart, null);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(playAgainOption.gameObject);
        }
    }

    void Restart()
    {
        GameSession.ResetAll();
        if (fader != null) fader.LoadScene(SceneManager.GetActiveScene().name);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
