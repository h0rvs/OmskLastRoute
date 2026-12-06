using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public enum GameState { Menu, Playing, Crashed, Win, Lose }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Маршрут")]
    public float routeLength = 600f;
    public float timeLimit = 120f;

    [Header("Скорость (W/S или стрелки вверх/вниз)")]
    public float minSpeed = 3f;
    public float maxSpeed = 10f;
    public float menuSpeed = 2.5f;
    public float speedChangeRate = 4f;
    public float brakeRate = 15f;
    public float speedToKmh = 8f;

    [Header("Деньги")]
    public int fare = 50;
    public int targetMoney = 1000;
    public int maxPassengersPerStop = 3;
    [Range(0f, 1f)] public float payImmediatelyChance = 0.6f;
    public float payTimeMin = 2.5f;
    public float payTimeMax = 5f;

    [Header("Звёзды за прохождение")]
    [Tooltip("Звезда за время: нужно доехать не дольше, чем за столько секунд")]
    public float starTimeMaxSeconds = 360f;
    [Tooltip("Включено: если не набрали нужную выручку — поражение. Выключено: победа, но без звезды за деньги")]
    public bool loseIfNotEnoughMoney = false;

    [Header("Сугроб")]
    public float snowdriftSlowTime = 1.5f;

    [Header("Остановка")]
    public float stopDuration = 4f;      
    public float emptyStopDuration = 1.5f;
    public float boardingDelay = 1.5f;    
    public float stopBrake = 10f;         

    [Header("ДПС")]
    public Transform bus;
    public GameObject dpsPrefab;         
    public float dpsSpeed = 7f;
    public float dpsSideOffset = 1.8f;
    [Tooltip("Левая граница дороги по X: дальше ДПС не поедет")]
    public float dpsMinX = -3f;
    [Tooltip("Правая граница дороги по X")]
    public float dpsMaxX = 3f;

    [Header("Панели UI")]
    public GameObject startPanel;
    public GameObject hudPanel;
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject crashPanel;       

    [Header("HUD (все поля необязательные)")]
    public TMP_Text moneyText;
    public TMP_Text timerText;
    public TMP_Text speedText;
    public TMP_Text routeText;
    public Slider routeSlider;
    public TMP_Text locationText;
    public TMP_Text toastText;

    [Header("Напоминание об оплате")]
    public Image payCircle;             
    public TMP_Text payText;

    [Header("Финальные тексты")]
    public TMP_Text winText;
    public TMP_Text loseText;
    public TMP_Text crashText;

    [Header("Локации")]
    public RoadScroller roadScroller;
    public Color sunsetRoadTint = new Color(1f, 0.8f, 0.65f);
    public SpriteRenderer roadRenderer;
    public Sprite sunsetRoadSprite;
    public Color sunsetCameraColor = new Color(0.35f, 0.18f, 0.25f);
    public string location1Name = "Любинский проспект";
    public string location2Name = "Набережная Иртыша";

    [Header("Реплики пассажиров")]
    public string[] payPhrases =
    {
        "Передайте за проезд!",
        "Ой, а у меня только крупные...",
        "Я за проезд платил? Не помню...",
        "Водитель, а карту принимаете?"
    };

    public GameState State { get; private set; }
    public float RoadSpeed => currentSpeed;
    public int Money { get; private set; }
    public float Distance { get; private set; }
    public float TimeLeft { get; private set; }
    public bool IsStopped => isStopped; 

    
    public bool StarFinish { get; private set; }   
    public bool StarTime { get; private set; }    
    public bool StarMoney { get; private set; }
    public int StarCount => (StarFinish ? 1 : 0) + (StarTime ? 1 : 0) + (StarMoney ? 1 : 0);

    bool isStopped;
    bool crashEnding;
    float slowTimer;

    float currentSpeed, targetSpeed;
    int unpaid;
    float payTimer, payTimerMax;
    float toastTimer;
    bool secondLocation;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        currentSpeed = menuSpeed;
        SetPayUi(false);
        SetState(GameState.Menu);
    }

    void Update()
    {
        UpdateSpeed();

        if (State == GameState.Playing)
        {
            Distance += currentSpeed * Time.deltaTime;
            TimeLeft -= Time.deltaTime;

            HandlePayInput();
            UpdatePayTimer();

            if (!secondLocation && Distance >= routeLength * 0.5f)
            {
                secondLocation = true;
                ApplyLocation(true);
            }

            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                End(false, "Не успели по расписанию!\nВыручка: " + Money + " р");
            }
            else if (Distance >= routeLength)
            {
                Finish();
            }

            RefreshHud();
        }

        if (toastText != null && toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f) toastText.text = "";
        }
    }

    
    void UpdateSpeed()
    {
        if (State == GameState.Menu)
        {
            currentSpeed = menuSpeed;
        }
        else if (State == GameState.Playing)
        {
            if (isStopped)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, stopBrake * Time.deltaTime);
            }
            else
            {
                float input = 0f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input = 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input = -1f;

                targetSpeed = Mathf.Clamp(targetSpeed + input * speedChangeRate * Time.deltaTime, minSpeed, maxSpeed);
                if (slowTimer > 0f) { slowTimer -= Time.deltaTime; targetSpeed = minSpeed; }
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 6f * Time.deltaTime);
            }
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, brakeRate * Time.deltaTime);
        }
    }

    public void StartGame()
    {
        Money = 0;
        Distance = 0f;
        TimeLeft = timeLimit;
        unpaid = 0;
        isStopped = false;
        slowTimer = 0f;
        crashEnding = false;
        StarFinish = StarTime = StarMoney = false;
        secondLocation = false;
        targetSpeed = Mathf.Lerp(minSpeed, maxSpeed, 0.3f);
        currentSpeed = targetSpeed;
        ApplyLocation(false);
        SetPayUi(false);
        SetState(GameState.Playing);
        RefreshHud();
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    
    public void HitHole()
    {
        if (State != GameState.Playing) return;
        targetSpeed = minSpeed;
        currentSpeed = minSpeed;
        Toast("Бух! Яма!");
        if (EffectsManager.Instance != null) EffectsManager.Instance.OnHole();
        if (PassengerReactions.Instance != null) PassengerReactions.Instance.OnBump();
    }

    public void HitSnowdrift()
    {
        if (State != GameState.Playing) return;
        targetSpeed = minSpeed;
        currentSpeed = minSpeed;
        slowTimer = snowdriftSlowTime;
        Toast("Сугроб! Буксуем...");
        if (EffectsManager.Instance != null) EffectsManager.Instance.OnSnowdrift();
        if (PassengerReactions.Instance != null) PassengerReactions.Instance.OnBump();
    }

    public void Crash()
    {
        if (State != GameState.Playing) return;
        if (debugInvincible) return;
        SetState(GameState.Crashed);
        if (EffectsManager.Instance != null) EffectsManager.Instance.OnCrash();
        SetPayUi(false);
        Toast("");
        StartCoroutine(CrashRoutine());
    }

    public void ArriveAtStop(BusStopVisual visual)
    {
        if (State != GameState.Playing || isStopped) return;
        StartCoroutine(StopRoutine(visual));
    }

    IEnumerator StopRoutine(BusStopVisual visual)
    {
        isStopped = true;
        if (EffectsManager.Instance != null) EffectsManager.Instance.OnBrake();

        int count = visual != null
            ? visual.WaitingCount
            : Random.Range(0, maxPassengersPerStop + 1);

        while (currentSpeed > 0.05f && State == GameState.Playing) yield return null;

        float total = count > 0 ? stopDuration : emptyStopDuration;
        float elapsed = 0f;

        if (count > 0)
        {
            if (visual != null && bus != null) visual.PlayBoarding(bus.position);

            float wait = Mathf.Min(boardingDelay, total);
            yield return new WaitForSeconds(wait);
            elapsed += wait;
            if (State != GameState.Playing) { isStopped = false; yield break; }

            ApplyBoarding(count);
        }
        else
        {
            Toast("На остановке никого...");
        }

        yield return new WaitForSeconds(Mathf.Max(0f, total - elapsed));
        isStopped = false;
        if (EffectsManager.Instance != null && State == GameState.Playing) EffectsManager.Instance.OnDepart();
    }

    void ApplyBoarding(int count)
    {
        int notPaid = 0;
        for (int i = 0; i < count; i++)
        {
            if (Random.value < payImmediatelyChance) Money += fare;
            else notPaid++;
        }

        if (notPaid > 0)
        {
            unpaid += notPaid;
            payTimerMax = Random.Range(payTimeMin, payTimeMax);
            payTimer = payTimerMax;
            SetPayUi(true);
            Toast(payPhrases[Random.Range(0, payPhrases.Length)]);
        }
        else
        {
            Toast("Зашло: " + count + ". Все оплатили!");
        }
        RefreshHud();
    }

    void HandlePayInput()
    {
        if (unpaid > 0 && Input.GetKeyDown(KeyCode.Space))
        {
            Money += unpaid * fare;
            unpaid = 0;
            SetPayUi(false);
            Toast("Спасибо! +" + fare + " р");
        }
    }

    void UpdatePayTimer()
    {
        if (unpaid <= 0) return;

        payTimer -= Time.deltaTime;
        if (payCircle) payCircle.fillAmount = Mathf.Clamp01(payTimer / payTimerMax);

        if (payTimer <= 0f)
        {
            unpaid = 0;
            SetPayUi(false);
            Toast("Не заплатили и ушли!");
        }
    }

    void SetPayUi(bool on)
    {
        if (payCircle) payCircle.gameObject.SetActive(on);
        if (payText)
        {
            payText.gameObject.SetActive(on);
            if (on) payText.text = "ПРОБЕЛ — напомнить об оплате (" + unpaid + ")";
        }
    }

    void Finish()
    {
        float elapsed = timeLimit - TimeLeft;

        StarFinish = true;
        StarTime = elapsed <= starTimeMaxSeconds;
        StarMoney = Money >= targetMoney;

        int t = Mathf.RoundToInt(elapsed);
        string timeStr = (t / 60) + ":" + (t % 60).ToString("00");

        if (loseIfNotEnoughMoney && !StarMoney)
            End(false, "Не хватило на план!\nВыручка: " + Money + " из " + targetMoney + " р");
        else
            End(true, "Маршрут пройден!\nВыручка: " + Money + " из " + targetMoney + " р\nВремя: " + timeStr);
    }

    void End(bool win, string message, bool crash = false)
    {
        SetPayUi(false);
        crashEnding = !win && crash && crashPanel != null;

        if (win)
        {
            if (winText) winText.text = message;
            SetState(GameState.Win);
        }
        else
        {
            if (crashEnding) { if (crashText) crashText.text = message; }
            else             { if (loseText) loseText.text = message; }
            SetState(GameState.Lose);
        }
    }

    IEnumerator CrashRoutine()
    {
        if (dpsPrefab != null && bus != null)
        {
            float side = bus.position.x > 0.8f ? 1f : -1f;
            float x = bus.position.x + side * dpsSideOffset;

            if (x < dpsMinX || x > dpsMaxX)
            {
                side = -side;
                x = bus.position.x + side * dpsSideOffset;
            }
            x = Mathf.Clamp(x, dpsMinX, dpsMaxX);
            Vector3 target = new Vector3(x, bus.position.y + 0.3f, 0f);
            GameObject dps = Instantiate(dpsPrefab, new Vector3(x, -8f, 0f), Quaternion.identity);

            while (Vector3.Distance(dps.transform.position, target) > 0.05f)
            {
                dps.transform.position = Vector3.MoveTowards(
                    dps.transform.position, target, dpsSpeed * Time.deltaTime);
                yield return null;
            }
        }
        yield return new WaitForSeconds(1.5f);
        End(false, "Вы врезались!\nДПС оформляет протокол.", true);
    }

    
    [HideInInspector] public bool debugInvincible;

    public void DebugAddDistance(float d)
    {
        if (State != GameState.Playing) return;
        Distance = Mathf.Clamp(Distance + d, 0f, routeLength - 1f);
        RefreshHud();
    }

    public void DebugSetDistance(float d)
    {
        if (State != GameState.Playing) return;
        Distance = Mathf.Clamp(d, 0f, routeLength - 1f);
        RefreshHud();
    }

    public void DebugAddMoney(int amount)
    {
        if (State != GameState.Playing) return;
        Money = Mathf.Max(0, Money + amount);
        RefreshHud();
    }

    public void DebugSetTimeLeft(float t)
    {
        if (State != GameState.Playing) return;
        TimeLeft = Mathf.Max(0.1f, t);
        RefreshHud();
    }

    public void DebugForceFinish()
    {
        if (State == GameState.Playing) Finish();
    }

    public void DebugForceCrash()
    {
        bool prev = debugInvincible;
        debugInvincible = false;
        Crash();
        debugInvincible = prev;
    }

    
    public void Toast(string text)
    {
        if (toastText == null) return;
        toastText.text = text;
        toastTimer = 2.2f;
    }

    void SetState(GameState s)
    {
        State = s;
        if (startPanel) startPanel.SetActive(s == GameState.Menu);
        if (hudPanel)   hudPanel.SetActive(s == GameState.Playing || s == GameState.Crashed);
        if (winPanel)   winPanel.SetActive(s == GameState.Win);
        if (losePanel)  losePanel.SetActive(s == GameState.Lose && !crashEnding);
        if (crashPanel) crashPanel.SetActive(s == GameState.Lose && crashEnding);
    }

    void ApplyLocation(bool second)
    {
        if (roadScroller) roadScroller.SetTint(second ? sunsetRoadTint : Color.white);
        if (locationText) locationText.text = second ? location2Name : location1Name;
        if (second)
        {
            if (Camera.main) Camera.main.backgroundColor = sunsetCameraColor;
            if (roadRenderer && sunsetRoadSprite) roadRenderer.sprite = sunsetRoadSprite;
        }
    }

    void RefreshHud()
    {
        if (moneyText) moneyText.text = Money + " / " + targetMoney + " р";
        if (timerText)
        {
            int t = Mathf.CeilToInt(TimeLeft);
            timerText.text = (t / 60) + ":" + (t % 60).ToString("00");
        }
        if (speedText) speedText.text = Mathf.RoundToInt(currentSpeed * speedToKmh) + " км/ч";
        float p = Mathf.Clamp01(Distance / routeLength);
        if (routeText) routeText.text = "Пр.: " + Mathf.RoundToInt(p * 100f) + "%";
        if (routeSlider) routeSlider.value = p;
    }
}
