using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class SurvivalTimer : MonoBehaviour
{
    public static SurvivalTimer instance;

    // Сколько секунд выживать — берётся из LevelData (surviveSeconds), в скрипте числа нет.
    private float t;
    private bool isGameOver = false;

    [Header("UI Элементы")]
    public GameObject winObject;
    public GameObject loseObject;
    public TextMeshProUGUI countdownText;

    [Header("Портал")]
    public GameObject portalEx; // Ссылка на главный объект Portal_ex

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(this);   // на сцене может лежать второй таймер — оставляем один
        }
    }

    // таймер выживания идёт только на уровне с целью SurviveTime
    static LevelData SurviveLevel()
    {
        LevelRunner lr = LevelRunner.Current;
        if (lr != null && lr.Data != null && lr.Data.goal == LevelGoal.SurviveTime) return lr.Data;
        return null;
    }

    void Start()
    {
        if (instance != this) return;
        if (winObject == null)
        {
            GameObject found = GameObject.Find("WinText");
            if (found != null) winObject = found;
        }
        if (loseObject == null)
        {
            GameObject found = GameObject.Find("Lose text");
            if (found != null) loseObject = found;
        }
        if (winObject != null) winObject.SetActive(false);
        if (loseObject != null) loseObject.SetActive(false);

        if (countdownText == null)
        {
            GameObject textObj = GameObject.Find("SurvivalCountdownText");
            if (textObj != null) countdownText = textObj.GetComponent<TextMeshProUGUI>();
        }

        // Принудительно выключаем коллайдер портала в самом начале игры
        SetPortalActive(false);
    }

    void Update()
    {
        if (instance != this) return;
        LevelData level = SurviveLevel();
        if (level == null) return;
        if (isGameOver) return;

        t += Time.deltaTime;
        UpdateCountdownUI(level.surviveSeconds);

        if (t >= level.surviveSeconds)
        {
            WinGame();
        }
    }

    void UpdateCountdownUI(float goal)
    {
        if (countdownText != null)
        {
            float timeLeft = goal - t;
            if (timeLeft < 0f) timeLeft = 0f;
            countdownText.text = "SURVIVE  " + timeLeft.ToString("F1") + "s";
        }
    }

    public void WinGame()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("Время выживания истекло! Открываем портал и останавливаем бомбы.");
        GameAudio.Play("portal", 0.9f);   // цель уровня выполнена: слышно, что портал открылся
        GameObject portalForFx = GameObject.FindWithTag("Portal");
        if (portalForFx != null) Fx.Portal(portalForFx.transform.position);   // Juice: кольцо и искры над порталом

        if (countdownText != null)
        {
            countdownText.text = "PORTAL OPEN!";
        }

        // 1. Включаем коллайдер портала
        SetPortalActive(true);

        // 2. Останавливаем спавн бомб (используем FindAnyObjectByType для современных версий Unity)
        BombSpawner spawner = FindAnyObjectByType<BombSpawner>();
        if (spawner != null)
        {
            spawner.StopSpawning();
        }
    }

    // Метод для включения/выключения коллайдера портала
    void SetPortalActive(bool active)
    {
        if (portalEx == null)
        {
            GameObject foundPortal = GameObject.FindWithTag("Portal");
            if (foundPortal != null) portalEx = foundPortal;
        }

        if (portalEx != null)
        {
            Transform centerTrigger = portalEx.transform.Find("CenterTrigger");
            if (centerTrigger != null)
            {
                Collider2D col = centerTrigger.GetComponent<Collider2D>();
                if (col != null)
                {
                    col.enabled = active;
                    Debug.Log("Состояние коллайдера портала изменено на: " + active);
                }
            }
        }
    }

    public void LoseGame()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("Сработал метод LoseGame() на втором уровне!");

        if (countdownText != null) countdownText.gameObject.SetActive(false);
        if (winObject != null) winObject.SetActive(false);

        if (loseObject != null)
        {
            loseObject.SetActive(true);
        }
    }

    private System.Collections.IEnumerator RestartRoutine()
    {
        // Ждем 4 реальных секунды (даже если timeScale изменен)
        yield return new WaitForSecondsRealtime(4f);

        Time.timeScale = 1f;

        // Перезагружаем текущую активную сцену
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}