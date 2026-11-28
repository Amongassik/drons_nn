using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem; 
using UnityEngine.InputSystem.UI; 

public class SimulationUI : MonoBehaviour
{
    [Header("Ссылки (оставьте пустыми для авто-создания)")]
    public DelivaryManager manager;
    public GameObject uiPanel;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI deliveredText;
    public TextMeshProUGUI generatedText;
    public TextMeshProUGUI profitText;
    public Slider speedSlider;
    public Button strategyButton;
    public TextMeshProUGUI strategyText;
    public UILineGraph graph;

    private float _nextGraphPointTime = 0f;
    private const float GraphInterval = 10f; 

    private void Start()
    {
        if (manager == null) manager = FindAnyObjectByType<DelivaryManager>();

        if (uiPanel == null) GenerateDefaultUI();

        uiPanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            uiPanel.SetActive(!uiPanel.activeSelf);
        }

        if (uiPanel.activeSelf && manager != null)
        {
            UpdateStatsUI();
            UpdateGraphLogic();
        }
    }

    private void UpdateStatsUI()
    {
        float totalMinutes = manager.CurrentTime;
        int hours = Mathf.FloorToInt(totalMinutes / 60f);
        int minutes = Mathf.FloorToInt(totalMinutes % 60f);
        timeText.text = $"Время: {hours:00}:{minutes:00}";

        deliveredText.text = $"Доставлено: {manager.config.CountOfDeliverdOrders}";
        generatedText.text = $"Сгенерировано: {manager.config.CountOfGeneratedOrders}";
        profitText.text = $"Прибыль: {manager.config.profit:F0} $";
    }

    private void UpdateGraphLogic()
    {
        if (manager.CurrentTime >= _nextGraphPointTime && graph != null)
        {
            graph.AddPoint(
                manager.CurrentTime, 
                manager.config.CountOfDeliverdOrders, 
                manager.config.CountOfGeneratedOrders, 
                manager.config.profit
            );
            
            _nextGraphPointTime += GraphInterval;
        }
    }

    public void OnStartClicked() { manager.StartSim(); }
    public void OnPauseClicked() { manager.PauseSim(); }
    public void OnResetClicked() 
    { 
        manager.ResetSim(); 
        graph?.ClearGraph();
        _nextGraphPointTime = 0f;
    }
    
    public void OnSpeedChanged(float value)
    {
        manager.timeScale = value;
    }

    public void OnStrategyClicked()
    {
        
        if (manager.config.strategy == StrategyEnum.Greedy)
            manager.config.strategy = StrategyEnum.Profit;
        else
            manager.config.strategy = StrategyEnum.Greedy;

        
        strategyText.text = $"Стратегия: {manager.config.strategy}";
        
        
        manager.ResetSim();
        graph?.ClearGraph();
        _nextGraphPointTime = 0f;
    }

    private void GenerateDefaultUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>(); 
        }

        GameObject canvasObj = new GameObject("SimulationUICanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; 
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 1f;
        
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        uiPanel = new GameObject("Panel");
        uiPanel.transform.SetParent(canvasObj.transform, false);
        Image panelImg = uiPanel.AddComponent<Image>();
        panelImg.color = new Color(0, 0, 0, 0.85f);
        RectTransform panelRect = uiPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(0.35f, 1); 
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI CreateText(string name, string defaultText, float yPos, float height = 0.05f) {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(uiPanel.transform, false);
            TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
            txt.text = defaultText;
            txt.fontSize = 24;
            txt.color = Color.white;
            RectTransform rect = txt.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.05f, yPos);
            rect.anchorMax = new Vector2(0.95f, yPos + height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return txt;
        }

        timeText = CreateText("TimeText", "Время: 00:00", 0.90f);
        deliveredText = CreateText("DeliveredText", "Доставлено: 0", 0.85f);
        generatedText = CreateText("GeneratedText", "Сгенерировано: 0", 0.80f);
        profitText = CreateText("ProfitText", "Прибыль: 0 $", 0.75f);

        Button CreateButton(string name, string label, float yPos, UnityEngine.Events.UnityAction action) {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(uiPanel.transform, false);
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.2f, 1f);
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(action);
            
            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 20;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            RectTransform txtRect = txt.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.05f, yPos);
            rect.anchorMax = new Vector2(0.45f, yPos + 0.06f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return btn;
        }

        CreateButton("StartBtn", "Старт", 0.65f, OnStartClicked);
        CreateButton("PauseBtn", "Пауза", 0.58f, OnPauseClicked);
        CreateButton("ResetBtn", "Сброс", 0.51f, OnResetClicked);

        
        GameObject sliderObj = new GameObject("SpeedSlider");
        sliderObj.transform.SetParent(uiPanel.transform, false);
        speedSlider = sliderObj.AddComponent<Slider>();
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.05f, 0.42f);
        sliderRect.anchorMax = new Vector2(0.95f, 0.46f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0, 0.25f); bgRect.anchorMax = new Vector2(1, 0.75f);
        bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;

        
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0, 0.25f); fillAreaRect.anchorMax = new Vector2(1, 0.75f);
        fillAreaRect.offsetMin = new Vector2(0, 0); fillAreaRect.offsetMax = new Vector2(0, 0);
        
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.color = new Color(0.3f, 0.8f, 0.3f, 1f); 
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        
        speedSlider.fillRect = fillRect;
        speedSlider.targetGraphic = bgImg;
        speedSlider.direction = Slider.Direction.LeftToRight;
        speedSlider.minValue = 1f;
        speedSlider.maxValue = 10000f;
        speedSlider.value = manager.timeScale;
        speedSlider.onValueChanged.AddListener(OnSpeedChanged);

        strategyButton = CreateButton("StrategyBtn", $"Стратегия: {manager.config.strategy}", 0.35f, OnStrategyClicked);
        strategyText = strategyButton.GetComponentInChildren<TextMeshProUGUI>();

        GameObject graphAreaObj = new GameObject("GraphArea");
        graphAreaObj.transform.SetParent(uiPanel.transform, false);
        RectTransform graphRect = graphAreaObj.AddComponent<RectTransform>();
        graphRect.anchorMin = new Vector2(0.05f, 0.12f);
        graphRect.anchorMax = new Vector2(0.95f, 0.30f);
        graphRect.offsetMin = Vector2.zero;
        graphRect.offsetMax = Vector2.zero;

        graph = graphAreaObj.AddComponent<UILineGraph>();
        graph.Init(graphRect);

        
        CreateText("LegendGreen", "<color=green>■</color> Доставлено", 0.08f, 0.03f);
        CreateText("LegendRed", "<color=red>■</color> Сгенерировано", 0.05f, 0.03f);
        CreateText("LegendYellow", "<color=yellow>■</color> Прибыль", 0.02f, 0.03f);
    }
}