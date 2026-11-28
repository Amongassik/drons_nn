using UnityEngine;
using System.Collections.Generic;

public class DroneVizualizer : MonoBehaviour
{
    [Header("Ссылки")]
    public GridSettings grid;
    public DeliverySettings config;
    public GameObject dronePrefab;
    public List<GameObject> BimBom;
    public Transform dronesParent;

    [Header("Настройки полета")]
    public Vector3 offset;

    [Header("Настройки линий маршрута")]
    [Tooltip("Материал для линий (если пусто, возьмется дефолтный)")]
    public Material lineMaterial;
    [Tooltip("Толщина линии маршрута")]
    public float lineWidth = 0.1f;

    private List<GameObject> _droneObjects = new List<GameObject>();
    [SerializeField]private bool useBimbom = false;

    // Данные текущего полёта для интерполяции
    private struct FlightPath
    {
        public int fromNode;
        public int toNode;
        public float departTime;
        public float arriveTime;
    }
    private Dictionary<int, FlightPath> _activeFlights = new Dictionary<int, FlightPath>();

    // Линия каждого дрона
    private Dictionary<int, LineRenderer> _droneLines = new Dictionary<int, LineRenderer>();

    // Сколько точек уже «зафиксировано» (добавлено по DroneArrive)
    private Dictionary<int, int> _fixedPointCounts = new Dictionary<int, int>();

    private void Start()
    {
        if (dronePrefab == null) return;

        for (int i = 0; i < config.droneCount; i++)
        {
            // 1. Спавним модельку дрона
            Vector3 spawnPos = grid.nodes[config.BaseNodeIndex].position + offset + Vector3.up;
            Transform parent = dronesParent != null ? dronesParent : transform;
            GameObject drone = Instantiate(dronePrefab, spawnPos, Quaternion.identity, parent);
            _droneObjects.Add(drone);

            // 2. Создаем объект для линии
            GameObject lineObj = new GameObject($"DroneLine_{i}");
            lineObj.transform.SetParent(this.transform);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;

            if (lineMaterial != null)
                lr.material = lineMaterial;
            else
                lr.material = new Material(Shader.Find("Sprites/Default"));

            Color droneColor = Color.HSVToRGB((float)i / Mathf.Max(1, config.droneCount), 0.8f, 1f);
            lr.startColor = droneColor;
            lr.endColor = droneColor;

            lr.positionCount = 0;
            _droneLines[i] = lr;
            _fixedPointCounts[i] = 0;
        }
    }

    public void VisualizeEvents(List<SimEvent> events)
    {
        foreach (var ev in events)
        {
            if (ev.type == EventType.DroneMove)
            {
                _activeFlights[ev.droneId] = new FlightPath
                {
                    fromNode = ev.fromNodeId,
                    toNode = ev.nodeId,
                    departTime = ev.time,
                    arriveTime = ev.arrivalTime
                };
                continue;
            }

            if (ev.type == EventType.DroneArrive)
            {
                if (useBimbom && BimBom.Count>0 && ev.nodeId != config.BaseNodeIndex)
                {
                    if (config.nodesWithHouses.Contains(ev.nodeId))
                    {
                        int rand = Random.Range(0, BimBom.Count);
                        Vector3 spawnPosition = grid.nodes[ev.nodeId].position + offset + Vector3.up;
                        GameObject bim = Instantiate(BimBom[rand], spawnPosition, Quaternion.identity);
                    }
                }
                if (!_droneLines.TryGetValue(ev.droneId, out LineRenderer lr)) continue;
                if (!_fixedPointCounts.ContainsKey(ev.droneId))
                    _fixedPointCounts[ev.droneId] = 0;

                int fixedCount = _fixedPointCounts[ev.droneId];

                Vector3 posArrive = grid.nodes[ev.nodeId].position + offset + Vector3.up;

                if (fixedCount == 0)
                {
                    Vector3 posStart = grid.nodes[ev.fromNodeId].position + offset + Vector3.up;
                    lr.positionCount = 2;
                    lr.SetPosition(0, posStart);
                    lr.SetPosition(1, posArrive);
                    _fixedPointCounts[ev.droneId] = 2;
                }
                else
                {
                    lr.positionCount = fixedCount + 1;
                    lr.SetPosition(fixedCount, posArrive);
                    _fixedPointCounts[ev.droneId] = fixedCount + 1;
                }
                continue;
            }

            if (ev.type == EventType.DroneEndCharge)
            {
                if (_droneLines.TryGetValue(ev.droneId, out LineRenderer lr))
                    lr.positionCount = 0;

                if (_fixedPointCounts.ContainsKey(ev.droneId))
                    _fixedPointCounts[ev.droneId] = 0;

                _activeFlights.Remove(ev.droneId);
            }
        }
    }

    public void UpdateMovement(float currentSimTime)
    {
        foreach (var kvp in _activeFlights)
        {
            int droneId = kvp.Key;
            FlightPath path = kvp.Value;

            if (droneId >= _droneObjects.Count) continue;
            if (!_droneObjects[droneId]) continue;
            GameObject droneObj = _droneObjects[droneId];

            // Интерполяция позиции дрона
            float totalTime = path.arriveTime - path.departTime;
            float elapsedTime = currentSimTime - path.departTime;
            float progress = (totalTime > 0) ? Mathf.Clamp01(elapsedTime / totalTime) : 1f;

            Vector3 posA = grid.nodes[path.fromNode].position + offset + Vector3.up;
            Vector3 posB = grid.nodes[path.toNode].position + offset + Vector3.up;
            Vector3 currentPos = Vector3.Lerp(posA, posB, progress);

            droneObj.transform.position = currentPos;

            Vector3 direction = (posB - posA).normalized;
            if (direction != Vector3.zero)
                droneObj.transform.rotation = Quaternion.LookRotation(direction);

            // -------- Шлейф за дроном --------
            if (!_droneLines.TryGetValue(droneId, out LineRenderer lr)) continue;
            int fixedCount = _fixedPointCounts.ContainsKey(droneId) ? _fixedPointCounts[droneId] : 0;

            if (currentSimTime >= path.arriveTime)
            {
                // Дрон прибыл — шлейф «схлопывается», остаётся только маршрут
                if (fixedCount > 0)
                    lr.positionCount = fixedCount;
            }
            else
            {
                // Дрон в полёте — последняя точка линии = текущая позиция
                if (fixedCount == 0)
                {
                    // Ещё нет зафиксированных точек: шлейф от точки отправления
                    lr.positionCount = 2;
                    lr.SetPosition(0, posA);
                    lr.SetPosition(1, currentPos);
                }
                else
                {
                    // Есть зафиксированные точки + динамический «хвост»
                    lr.positionCount = fixedCount + 1;
                    lr.SetPosition(fixedCount, currentPos);
                }
            }
        }
    }

    public void ClearVisuals()
    {
        foreach (var lr in _droneLines.Values) lr.positionCount = 0;
        _activeFlights.Clear();
        _fixedPointCounts.Clear();
        
        for (int i = 0; i < _droneObjects.Count; i++)
        {
            if (_droneObjects[i] != null && grid.nodes.Count > config.BaseNodeIndex)
                _droneObjects[i].transform.position = grid.nodes[config.BaseNodeIndex].position + offset + Vector3.up;
        }
    }
}