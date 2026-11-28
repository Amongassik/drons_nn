using System;
using UnityEngine;

public class DelivaryManager : MonoBehaviour
{
    [Header("Конфиг")]
    public DeliverySettings config;
    
    [Header("Ускорение времени")]
    [Range(1,1000)]
    public float timeScale = 100f;

    [Header("Визуализаторы")]
    public DroneVizualizer droneVizualizer;
    public OrderVisualizer orderVisualizer;

    [SerializeField] private float targetTime;
    [SerializeField] private bool isRunning = false;

    public DeliveryDES deliveryDES { get; private set; }
    
    // Свойства для UI
    public float CurrentTime => targetTime;
    public bool IsRunning => isRunning;

    [SerializeField]private  float endTimeGeneration = 7200f;

    private void Start()
    {
        InitSimulation();
    }
    
    public void InitSimulation()
    {
        deliveryDES = new DeliveryDES(config);
        deliveryDES.Start();
    }

    public void StartSim() { isRunning = true; }
    public void PauseSim() { isRunning = false; }

    public void ResetSim()
    {
        isRunning = false;
        targetTime = 0f;
        
        // Сброс статистики
        config.CountOfDeliverdOrders = 0;
        config.CountOfGeneratedOrders = 0;
        config.profit = 0f;

        // Пересоздаем ядро
        InitSimulation();

        // Очищаем визуализаторы
        if (droneVizualizer != null) droneVizualizer.ClearVisuals();
        if (orderVisualizer != null) orderVisualizer.ClearVisuals();
    }

    public void SetStrategy(StrategyEnum newStrategy)
    {
        config.strategy = newStrategy;
        ResetSim(); // При смене стратегии логично сбрасывать симуляцию
    }

    private void FixedUpdate()
    {
        if (!isRunning) return;
        
        float virtualDeltaTime = Time.fixedDeltaTime * timeScale;
        targetTime += virtualDeltaTime / 60;

        var occurredEvents = deliveryDES.Tick(targetTime);

        if (occurredEvents.Count > 0)
        {
            if (orderVisualizer != null) orderVisualizer.VisualEvents(occurredEvents);
            if (droneVizualizer != null) droneVizualizer.VisualizeEvents(occurredEvents);
        }

        if (droneVizualizer != null)
        {
            droneVizualizer.UpdateMovement(targetTime);
        }

        if( targetTime >= endTimeGeneration)
        {
            PauseSim();
        }
    }
}