using System.Collections.Generic;
using UnityEngine;

public class GridSettings : MonoBehaviour
{
    [Header("Конфиг")]
    public DeliverySettings config;

    [Header("Offset")]
    public Vector3 offset = Vector3.zero;

    [Header("Visuals")]
    private Color gridColor = Color.green;
    private Color centerColor = Color.red;
    private float centerRadius = 0.2f;

    [Tooltip("Координаты узлов")]
    public List<GridNode> nodes = new List<GridNode>();

    [Tooltip("Центр сетки")]
    public GridNode centerOfGrid;

    [Header("Префабы")]
    public GameObject store;
    public GameObject houseHot;
    public GameObject houseCold;

    private GridGenerator _generator;
    private bool _initialized;

    private int CellsPerSide => config != null ? config.cellsPerSide : 10;
    private float CellSize   => config != null ? config.cellSize   : 1f;

    private void Awake()
    {
        if (config == null) { Debug.LogError("Config не назначен!"); return; }

        // 1. Сгенерировать данные ОДИН РАЗ в память (не в ассет)
        _generator = new GridGenerator(config);
        _generator.GenerateNodes(persistToAsset: false);

        // 2. Построить узлы сетки (для позиций)
        BuildNodes();

        // 3. Спавн
        SpawnAll();
        _initialized = true;
    }

    private void OnDestroy()
    {
        // 4. Очистка при выходе из Play Mode / смене сцены
        if (!_initialized) return;
        if (config != null) config.ClearNodes();
        _initialized = false;
    }

    private void BuildNodes()
    {
        int cells = Mathf.Max(2, CellsPerSide);
        if (cells % 2 != 0) cells++;

        float cellSize = CellSize;
        float halfSize = cells * cellSize * 0.5f;
        Vector3 center = transform.position + offset;

        nodes.Clear();
        int index = 0;
        for (int ix = 0; ix <= cells; ix++)
        {
            float x = -halfSize + ix * cellSize;
            for (int iz = 0; iz <= cells; iz++)
            {
                float z = -halfSize + iz * cellSize;
                nodes.Add(new GridNode(index, center + new Vector3(x, 0f, z)));
                index++;
            }
        }

        int n = cells + 1;
        int centerIndex = (n * n) / 2;
        if (centerIndex >= 0 && centerIndex < nodes.Count)
            centerOfGrid = nodes[centerIndex];
    }

    private void SpawnAll()
    {
        SpawnStore();
        SpawnHouses();
    }

    private void SpawnStore()
    {
        if (store == null) { Debug.LogWarning("Нет префаба склада"); return; }
        Instantiate(store, centerOfGrid.position, Quaternion.identity, transform);
        if (config) config.BaseNodeIndex = centerOfGrid.index;
    }

    private void SpawnHouses()
    {
        if (houseHot == null || houseCold == null)
        {
            Debug.LogWarning("Не назначены префабы домиков");
            return;
        }

        foreach (int idx in config.HotPoints)
        {
            if (idx < 0 || idx >= nodes.Count) continue;
            Instantiate(houseHot, nodes[idx].position, Quaternion.identity, transform);
        }

        foreach (int idx in config.ColdPoints)
        {
            if (idx < 0 || idx >= nodes.Count) continue;
            Instantiate(houseCold, nodes[idx].position, Quaternion.identity, transform);
        }
    }

    // ===== Gizmos — только рисование, без изменения nodes =====
    private void OnDrawGizmos()
    {
        if (config == null) return;
        DrawGrid(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null) return;
        DrawGrid(true);
    }

    private void DrawGrid(bool selected)
    {
        int cells = Mathf.Max(2, CellsPerSide);
        if (cells % 2 != 0) cells++;
        float cellSize = CellSize;
        float halfSize = cells * cellSize * 0.5f;
        Vector3 center = transform.position + offset;

        Gizmos.color = selected
            ? new Color(gridColor.r, gridColor.g, gridColor.b, 1f)
            : gridColor;

        for (int i = 0; i <= cells; i++)
        {
            float x = -halfSize + i * cellSize;
            Gizmos.DrawLine(center + new Vector3(x, 0f, -halfSize),
                            center + new Vector3(x, 0f,  halfSize));
        }
        for (int i = 0; i <= cells; i++)
        {
            float z = -halfSize + i * cellSize;
            Gizmos.DrawLine(center + new Vector3(-halfSize, 0f, z),
                            center + new Vector3( halfSize, 0f, z));
        }

        Gizmos.color = centerColor;
        Gizmos.DrawSphere(center, centerRadius);
    }
}