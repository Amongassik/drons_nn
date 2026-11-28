using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DeliverySettings", menuName = "DeliverySettings/Config", order = 1)]
public class DeliverySettings : ScriptableObject
{
    [Header("Параметры сетки")]
    public int cellsPerSide = 10;
    public float cellSize = 1f;

    [Header("Параметры эксперента")]
    public float distBtwNodes = 1f; //в км
    public float speedDrone = 5f; // в км/ч
    public float intensityHot = 5f; //интенсивность в горячих точках в грячее время
    public float intensityCold = 0.1f; //Интенсивность обычная
    public int droneCount = 2; //количество дронов

    [Header("Параметры заказа")]
    public float orderCost = 50; //стоимость одного заказа
    public int orderWeight = 1; //в кг

    [Header("Параметры дрона")]
    public float droneSpeed = 10f; //в км/ч
    public float droneCharge = 1000f; // в единицах заряда
    public int droneCapacity = 5; // в кг
    public float droneConsumptionCharge = 5f; // расход дрона ез/ки
    public float costOfConsumption = 1f; // стоимость единицы заряда
    public float droneChargeTime = 60f; // время полной зардки в минутах

    [Header("Параметры заполнения сетки")]
    public int houseCount = 13;
    public int hotCount = 3;
    public int coldCount => Mathf.Max(0, houseCount - hotCount);

    [Header("Стратегия")]
    public StrategyEnum strategy;

    [Header("Время генерции")]
    [Range(1f,10f)]public float timeSimulation = 1f; //в сутках (считать за сутки 24 часа)

    [Header("Не RunTime, результаты симуляции")]
    public int BaseNodeIndex;
    public List<int> nodesWithHouses = new List<int>();
    public List<int> HotPoints = new List<int>();
    public List<int> ColdPoints = new List<int>();

    public int CountOfDeliverdOrders = 0;
    public int CountOfGeneratedOrders = 0;
    public float profit = 0f;

    [ContextMenu("Сгенерировать узлы (в ассет)")]
    private void GenerateInEditor()
    {
#if UNITY_EDITOR
        var gen = new GridGenerator(this);
        gen.GenerateNodes(persistToAsset: true);
#endif
    }

    // Гарантированная очистка — вызывается вручную или из Grid.OnDestroy
    public void ClearNodes()
    {
        BaseNodeIndex = 0;
        nodesWithHouses?.Clear();
        HotPoints?.Clear();
        ColdPoints?.Clear();
        CountOfGeneratedOrders = 0;
        profit = 0;
        CountOfDeliverdOrders = 0;
    }
}