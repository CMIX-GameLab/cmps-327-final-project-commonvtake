using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs the catacombs: puts the player back after battles, removes defeated enemies, moves between rooms
// (doors, camera bounds, room names), starts battles on contact (flash + fade), autosaves,
// and shows the ending window when the quest is complete.
public class OverworldManager : MonoBehaviour
{
    public static OverworldManager Instance { get; private set; }

    [Header("Scene references")]
    public PlayerController player;
    public CameraFollow cameraFollow;
    public PartyRoster roster;
    public List<OverworldEnemy> enemies = new List<OverworldEnemy>();
    public List<FieldRoom> rooms = new List<FieldRoom>();
    [Tooltip("Room the game starts in (New Game).")]
    public FieldRoom startRoom;
    public ScreenFader fader;
    public string battleSceneName = "Battle";
    public string titleSceneName = "MainMenu";

    [Header("UI")]
    public GameObject roomNameWindow;
    public Text roomNameText;
    public float roomNameTime = 2.2f;
    public GameObject clearedWindow;
    public Text clearedTitle;
    public Text clearedBody;
    public MenuOption playAgainOption;
    public MenuOption titleOption;

    [Header("Ending")]
    [Tooltip("When this flag is set (after the dialogue), the ending window appears.")]
    public string endingFlag = "quest_complete";
    [TextArea] public string endingText = "The stardust is yours, and the dead of Vellmoor sleep once more.\n\nThanks for playing!";

    [Header("Feel")]
    [Tooltip("Seconds after the scene loads before enemies can start a fight (so you aren't re-caught right after a battle).")]
    public float gracePeriod = 1.2f;
    [Tooltip("Camera zoom (orthographic size multiplier) during the battle transition.")]
    public float battleZoom = 0.65f;
    public float doorFadeTime = 0.3f;

    public bool IsTransitioning { get; private set; }
    // True while walking through a door or after the ending (stops the player, enemies and menus).
    public bool IsBusy { get; private set; }
    public bool InGracePeriod => Time.timeSinceLevelLoad < gracePeriod;
    public FieldRoom CurrentRoom { get; private set; }

    float roomNameTimer;
    bool endingShown;
    Vector3 shakeOffset;

    void Awake()
    {
        Instance = this;
        if (fader == null) fader = FindFirstObjectByType<ScreenFader>();
        if (clearedWindow != null) clearedWindow.SetActive(false);
        if (roomNameWindow != null) roomNameWindow.SetActive(false);
    }

    void Start()
    {
        Time.timeScale = 1f;
        if (roster != null) roster.EnsureSession();
        if (GameSession.playerPosition.HasValue && player != null)
        {
            player.transform.position = GameSession.playerPosition.Value;
            player.Face(GameSession.playerFacing);
        }
        else if (player != null) player.Face(Vector2.up);

        FieldRoom room = FindRoom(GameSession.currentRoom);
        if (room == null && player != null) room = RoomAt(player.transform.position);
        if (room == null) room = startRoom;
        EnterRoom(room, true, !GameSession.playerPosition.HasValue);

        foreach (OverworldEnemy e in enemies)
            if (e != null && GameSession.IsDefeated(e.enemyId)) e.gameObject.SetActive(false);

        // Autosave after returning from a won battle.
        if (GameSession.autosavePending)
        {
            GameSession.autosavePending = false;
            RememberPlayer();
            SaveSystem.Write(0);
        }
        endingShown = GameSession.HasFlag(endingFlag);
    }

    void Update()
    {
        if (Time.timeScale > 0f && !IsTransitioning) GameSession.playTime += Time.unscaledDeltaTime;

        if (roomNameTimer > 0f)
        {
            roomNameTimer -= Time.unscaledDeltaTime;
            if (roomNameTimer <= 0f && roomNameWindow != null) roomNameWindow.SetActive(false);
        }

        if (!endingShown && GameSession.HasFlag(endingFlag) && !DialogueBox.IsOpen)
        {
            endingShown = true;
            StartCoroutine(ShowEnding());
        }
    }

    void LateUpdate()
    {
        if (shakeOffset != Vector3.zero && cameraFollow != null)
        {
            cameraFollow.transform.position += shakeOffset;
            shakeOffset = Vector3.zero;
        }
    }

    public void RememberPlayer()
    {
        if (player == null) return;
        GameSession.playerPosition = player.transform.position;
        GameSession.playerFacing = player.FacingDir;
        if (CurrentRoom != null) GameSession.currentRoom = CurrentRoom.roomName;
    }

    // ---------- Rooms ----------

    FieldRoom FindRoom(string roomName)
    {
        if (string.IsNullOrEmpty(roomName)) return null;
        foreach (FieldRoom r in rooms) if (r != null && r.roomName == roomName) return r;
        return null;
    }

    FieldRoom RoomAt(Vector3 p)
    {
        foreach (FieldRoom r in rooms) if (r != null && r.Contains(p)) return r;
        return null;
    }

    void EnterRoom(FieldRoom room, bool snap, bool showName)
    {
        CurrentRoom = room;
        if (room == null) return;
        GameSession.currentRoom = room.roomName;
        QuestGuide.Ping(room.roomName);
        if (cameraFollow != null)
        {
            cameraFollow.SetBounds(room.boundsMin, room.boundsMax);
            if (snap) cameraFollow.SnapToTarget();
        }
        if (showName && roomNameWindow != null)
        {
            roomNameWindow.SetActive(true);
            if (roomNameText != null) roomNameText.text = room.roomName;
            roomNameTimer = roomNameTime;
        }
    }

    public void UseDoor(Door door)
    {
        if (IsBusy || IsTransitioning || door == null || door.destination == null) return;
        StartCoroutine(DoorRoutine(door));
    }

    IEnumerator DoorRoutine(Door door)
    {
        IsBusy = true;
        if (player != null) player.Freeze();
        GameAudio.Play(a => a.menuOpen);
        if (fader != null) yield return fader.Fade(0f, 1f, doorFadeTime);
        if (player != null)
        {
            player.transform.position = door.destination.position;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = door.destination.position;
            player.Face(door.exitFacing);
        }
        FieldRoom room = door.destinationRoom != null ? door.destinationRoom : RoomAt(door.destination.position);
        EnterRoom(room, true, room != CurrentRoom);
        yield return null;
        if (fader != null) yield return fader.Fade(1f, 0f, doorFadeTime);
        if (player != null) player.canMove = true;
        IsBusy = false;
    }

    // ---------- Battles ----------

    public void StartBattle(OverworldEnemy enemy)
    {
        if (IsTransitioning || IsBusy || enemy == null) return;
        IsTransitioning = true;
        if (player != null)
        {
            player.Freeze();
            // Return the player a little away from where the fight started.
            Vector3 away = (player.transform.position - enemy.transform.position).normalized;
            RememberPlayer();
            GameSession.playerPosition = player.transform.position + away * 0.6f;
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

    public void ShakeCamera(float strength)
    {
        if (!GameSettings.screenShake) return;
        StartCoroutine(Shake(strength));
    }

    IEnumerator Shake(float strength)
    {
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            shakeOffset = (Vector3)(Random.insideUnitCircle * strength * (1f - t / 0.2f));
            yield return null;
        }
    }

    // ---------- Ending ----------

    IEnumerator ShowEnding()
    {
        yield return new WaitForSeconds(0.6f);
        IsBusy = true;
        if (player != null) player.Freeze();
        RememberPlayer();
        SaveSystem.Write(0);
        if (clearedWindow == null) yield break;
        clearedWindow.SetActive(true);
        clearedWindow.transform.SetAsLastSibling();
        GameAudio.StopMusic();
        GameAudio.Play(a => a.victory);
        if (clearedTitle != null) clearedTitle.text = "Quest Complete!";
        if (clearedBody != null) clearedBody.text = GameSession.Fill(endingText);
        if (playAgainOption != null)
        {
            playAgainOption.Setup("Keep Exploring", "", true, KeepExploring, null);
            playAgainOption.SetExtras(KeepExploring);
        }
        if (titleOption != null)
        {
            titleOption.Setup("Return to Title", "", true, ToTitle, null);
            titleOption.SetExtras(KeepExploring);
        }
        if (EventSystem.current != null && playAgainOption != null) EventSystem.current.SetSelectedGameObject(playAgainOption.gameObject);
    }

    void KeepExploring()
    {
        PlayerController.BlockInput();
        clearedWindow.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        IsBusy = false;
        if (player != null) player.canMove = true;
        if (GameAudio.Instance != null) GameAudio.PlayMusic(GameAudio.Instance.music, true);
    }

    void ToTitle()
    {
        if (fader != null) fader.LoadScene(titleSceneName);
        else SceneManager.LoadScene(titleSceneName);
    }
}
