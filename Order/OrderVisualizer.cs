using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class OrderVisualizer : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Ссылка на сетку для получения координат узлов")]
    public GridSettings grid;

    [Tooltip("Префаб маркера (внутри должен быть TextMeshPro)")]
    public GameObject markerPrefab;

    [Tooltip("Родительский объект для созданных префабов")]
    public Transform ordersParent;

    private Dictionary<int, int> _countOrdersByNode = new Dictionary<int, int>();
    private Dictionary<int, GameObject> _markerByNode = new Dictionary<int, GameObject>();

    [Header("Офсет")]
    public Vector3 offset = Vector3.zero;

    public void VisualEvents(List<SimEvent> events)
    {
        if (markerPrefab == null || grid == null) return;

        foreach (var ev in events)
        {
            if (ev.type == EventType.OrderSpawn)
                SpawnOrder(ev.nodeId);

            if (ev.type == EventType.OrderDelivared)
                DeleteOrder(ev.nodeId);
        }
    }

    private void SpawnOrder(int nodeId)
    {
        if (!_countOrdersByNode.ContainsKey(nodeId))
            _countOrdersByNode[nodeId] = 0;

        _countOrdersByNode[nodeId] += 1;
        int currentCount = _countOrdersByNode[nodeId];

        if (currentCount > 1)
        {
            if (_markerByNode.TryGetValue(nodeId, out GameObject existingMarker))
            {
                UpdateOrdersCount(currentCount, existingMarker);
            }
            return;
        }

        Vector3 spawnPosition = grid.nodes[nodeId].position + offset;
        Transform parent = ordersParent != null ? ordersParent : transform;
        GameObject newMarker = Instantiate(markerPrefab, spawnPosition, Quaternion.identity, parent);

        _markerByNode[nodeId] = newMarker;

        UpdateOrdersCount(currentCount, newMarker);
    }

    private void DeleteOrder(int nodeId)
    {
        if (!_countOrdersByNode.ContainsKey(nodeId)) return;
        if (!_markerByNode.TryGetValue(nodeId, out GameObject markerInNode)) return;

        _countOrdersByNode[nodeId] -= 1;
        int currentCount = _countOrdersByNode[nodeId];

        if (currentCount <= 0)
        {
            _countOrdersByNode[nodeId] = 0;

            if (markerInNode != null)
                Destroy(markerInNode);

            _markerByNode.Remove(nodeId);
        }
        else
        {
            UpdateOrdersCount(currentCount, markerInNode);
        }
    }

    private void UpdateOrdersCount(int newCount, GameObject marker)
    {
        if (marker == null) return;

        TextMeshPro textComponent = marker.GetComponentInChildren<TextMeshPro>();

        if (textComponent != null)
        {
            textComponent.text = newCount.ToString();
        }
        else
        {
            Debug.LogWarning($"[OrderVisualizer] На префабе маркера не найден TextMeshPro!");
        }
    }

    public void ClearVisuals()
    {
        foreach (var marker in _markerByNode.Values)
            if (marker != null) Destroy(marker);
            
        _markerByNode.Clear();
        _countOrdersByNode.Clear();
    }
}