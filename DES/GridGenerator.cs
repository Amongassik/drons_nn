using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GridGenerator
{
    private readonly DeliverySettings _config;
    private readonly System.Random _rng;

    public GridGenerator(DeliverySettings config)
    {
        _config = config;
        int seed = new System.Random().Next(0,10);
        _rng = new System.Random(seed);
    }

    /// <param name="persistToAsset">
    /// true — сохранить результат в ассет на диск (только в редакторе).
    /// false — только в память (runtime-копия, исчезнет при выходе из Play Mode).
    /// </param>
    public void GenerateNodes(bool persistToAsset = false)
    {
        int total = CellsCount();
        int central = CenterCell();
        int availableCount = total - 1;

        int wantedHouses = Mathf.Min(_config.houseCount, availableCount);
        int hotCount  = Mathf.Min(_config.hotCount, wantedHouses);
        int coldCount = _config.coldCount;

        // 1. Пул без центра
        var pool = new List<int>(availableCount);
        for (int i = 0; i < total; i++)
            if (i != central) pool.Add(i);

        // 2. Fisher-Yates
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        // 3. Разделяем
        var hot  = new List<int>(hotCount);
        var cold = new List<int>(coldCount);

        for (int i = 0; i < hotCount; i++)
            hot.Add(pool[i]);

        for (int i = hotCount; i < hotCount + coldCount; i++)
            cold.Add(pool[i]);

        // 4. Записываем — переиспользуем существующие списки (ссылки не меняются)
        _config.HotPoints.Clear();
        _config.HotPoints.AddRange(hot);

        _config.ColdPoints.Clear();
        _config.ColdPoints.AddRange(cold);

        _config.nodesWithHouses.Clear();
        _config.nodesWithHouses.AddRange(hot);
        _config.nodesWithHouses.AddRange(cold);

#if UNITY_EDITOR
        if (persistToAsset)
        {
            UnityEditor.EditorUtility.SetDirty(_config);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[GridGenerator] Сохранено в ассет: hot={hot.Count}, cold={cold.Count}");
        }
#endif
    }

    private int CellsCount()
    {
        int n = _config.cellsPerSide + 1;
        return n * n;
    }

    private int CenterCell()
    {
        return (CellsCount() - 1) / 2;
    }
}