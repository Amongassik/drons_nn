using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class UILineGraph : MonoBehaviour
{
    public RectTransform graphArea;
    private LineRenderer _deliveredLine, _generatedLine, _profitLine;

    private struct GraphPoint
    {
        public float time; 
        public float delivered;
        public float generated;
        public float profit;
    }

    private List<GraphPoint> _points = new List<GraphPoint>();
    private const int MaxPoints = 100; 
    private float _maxY = 10f;

    private TextMeshProUGUI[] _xLabels = new TextMeshProUGUI[3]; 
    private TextMeshProUGUI[] _yLabels = new TextMeshProUGUI[2]; 

    public void Init(RectTransform area)
    {
        graphArea = area;
        _deliveredLine = CreateLine("DeliveredLine", Color.green);
        _generatedLine = CreateLine("GeneratedLine", Color.red);
        _profitLine = CreateLine("ProfitLine", Color.yellow);

        for (int i = 0; i < 3; i++)
        {
            _xLabels[i] = CreateLabel(graphArea, "00:00", 14, TextAlignmentOptions.Center);
            RectTransform rt = _xLabels[i].GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(i * 0.5f, -0.25f);
            rt.anchorMax = new Vector2(i * 0.5f, 0f);
            rt.offsetMin = new Vector2(-50, 0); 
            rt.offsetMax = new Vector2(50, 0);
        }

        for (int i = 0; i < 2; i++)
        {
            _yLabels[i] = CreateLabel(graphArea, "0", 14, TextAlignmentOptions.Right);
            RectTransform rt = _yLabels[i].GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(-0.1f, i);
            rt.anchorMax = new Vector2(0f, i);
            rt.offsetMin = new Vector2(-50, -10); 
            rt.offsetMax = new Vector2(0, 10);
        }
    }

    private LineRenderer CreateLine(string name, Color color)
    {
        GameObject lineObj = new GameObject(name);
        lineObj.transform.SetParent(this.transform);
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        
        
        lr.startWidth = 0.02f; 
        lr.endWidth = 0.02f;
        
        
        lr.textureMode = LineTextureMode.Stretch; 
        lr.numCapVertices = 5;       
        lr.numCornerVertices = 5;    
        lr.alignment = LineAlignment.TransformZ; 

        
        lr.material = new Material(Shader.Find("Sprites/Default"));
        
        

        lr.startColor = color;
        lr.endColor = color;
        lr.positionCount = 0;
        lr.sortingOrder = 10; 
        return lr;
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string text, float size, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Label");
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.fontSize = size;
        txt.color = Color.gray;
        txt.alignment = align;
        return txt;
    }

    public void AddPoint(float currentTime, float delivered, float generated, float profit)
    {
        _points.Add(new GraphPoint { time = currentTime, delivered = delivered, generated = generated, profit = profit });

        if (_points.Count > MaxPoints)
        {
            _points.RemoveAt(0);
        }

        float currentMax = Mathf.Max(delivered, generated, profit);
        if (currentMax > _maxY) _maxY = currentMax * 1.2f;

        Redraw();
    }

    private void Redraw()
    {
        if (graphArea == null || _points.Count == 0) return;

        Vector3[] corners = new Vector3[4];
        graphArea.GetWorldCorners(corners);
        Vector3 bottomLeft = corners[0];
        Vector3 topRight = corners[2];

        float width = topRight.x - bottomLeft.x;
        float height = topRight.y - bottomLeft.y;

        float minTime = _points[0].time;
        float maxTime = _points[_points.Count - 1].time;
        float timeRange = maxTime - minTime;

        if (timeRange < 60f) timeRange = 60f; 

        _deliveredLine.positionCount = 0;
        _generatedLine.positionCount = 0;
        _profitLine.positionCount = 0;

        List<Vector3> dlvPos = new List<Vector3>();
        List<Vector3> genPos = new List<Vector3>();
        List<Vector3> prfPos = new List<Vector3>();

        foreach (var p in _points)
        {
            float xNorm = (p.time - minTime) / timeRange;
            float x = bottomLeft.x + xNorm * width;
            
            
            
            float z = bottomLeft.z - 0.1f;

            dlvPos.Add(new Vector3(x, bottomLeft.y + (p.delivered / _maxY) * height, z));
            genPos.Add(new Vector3(x, bottomLeft.y + (p.generated / _maxY) * height, z));
            prfPos.Add(new Vector3(x, bottomLeft.y + (p.profit / _maxY) * height, z));
        }

        ApplyPositions(_deliveredLine, dlvPos);
        ApplyPositions(_generatedLine, genPos);
        ApplyPositions(_profitLine, prfPos);

        UpdateLabels(minTime, maxTime);
    }

    private void UpdateLabels(float minTime, float maxTime)
    {
        _xLabels[0].text = FormatTime(minTime);
        _xLabels[1].text = FormatTime((minTime + maxTime) / 2f);
        _xLabels[2].text = FormatTime(maxTime);

        _yLabels[0].text = "0";
        _yLabels[1].text = Mathf.RoundToInt(_maxY).ToString();
    }

    private string FormatTime(float minutes)
    {
        int h = Mathf.FloorToInt(minutes / 60f);
        int m = Mathf.FloorToInt(minutes % 60f);
        return $"{h:00}:{m:00}";
    }

    private void ApplyPositions(LineRenderer lr, List<Vector3> positions)
    {
        lr.positionCount = positions.Count;
        for (int i = 0; i < positions.Count; i++)
        {
            lr.SetPosition(i, positions[i]);
        }
    }

    public void ClearGraph()
    {
        _points.Clear();
        _maxY = 10f;

        if (_deliveredLine != null) _deliveredLine.positionCount = 0;
        if (_generatedLine != null) _generatedLine.positionCount = 0;
        if (_profitLine != null) _profitLine.positionCount = 0;
        
        if (_xLabels[0] != null) 
        {
            foreach(var lbl in _xLabels) lbl.text = "00:00";
            _yLabels[0].text = "0";
            _yLabels[1].text = "10";
        }
    }
}