using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class GraphCosmetics : MonoBehaviour
{
    [Header("Graph Size")]
    public float graphWidth = 600f;
    public float graphHeight = 200f;

    [Header("Axis Range")]
    public float xMin = 0f;
    public float xMax = 20f;

    public float yMin = 0f;
    public float yMax = 1f;

    [Header("Grid Settings")]
    public int xDivisions = 10;
    public int yDivisions = 5;

    [Header("Labels")]
    public string xLabel = "Time (s)";
    public string yLabel = "Fraction";
    public Font font;

    [Header("Colors")]
    public Color axisColor = Color.white;
    public Color gridColor = new Color(1, 1, 1, 0.15f);
    public Color labelColor = Color.white;

    void OnEnable()
    {
        Clear();
        DrawGrid();
        DrawAxes();
        DrawLabels();
    }

    // ---------------- GRID ----------------
    void DrawGrid()
    {
        for (int i = 0; i <= xDivisions; i++)
        {
            float x = i * graphWidth / xDivisions;
            DrawLine(new Vector2(x, 0), new Vector2(x, graphHeight), gridColor, 1f);

            float value = Mathf.Lerp(xMin, xMax, i / (float)xDivisions);
            DrawText(value.ToString("0"), new Vector2(x, -18));
        }

        for (int j = 0; j <= yDivisions; j++)
        {
            float y = j * graphHeight / yDivisions;
            DrawLine(new Vector2(0, y), new Vector2(graphWidth, y), gridColor, 1f);

            float value = Mathf.Lerp(yMin, yMax, j / (float)yDivisions);
            DrawText(value.ToString("0.0"), new Vector2(-25, y));
        }
    }

    // ---------------- AXES ----------------
    void DrawAxes()
    {
        DrawLine(Vector2.zero, new Vector2(graphWidth, 0), axisColor, 2f);
        DrawLine(Vector2.zero, new Vector2(0, graphHeight), axisColor, 2f);
    }

    // ---------------- LABELS ----------------
    void DrawLabels()
    {
        DrawText(xLabel, new Vector2(graphWidth / 2f, -40), 14);
        DrawText(yLabel, new Vector2(-45, graphHeight / 2f), 14, true);
    }

    // ---------------- HELPERS ----------------
    void DrawLine(Vector2 start, Vector2 end, Color col, float thickness)
    {
        GameObject go = new GameObject("Line", typeof(Image));
        go.transform.SetParent(transform, false);

        Image img = go.GetComponent<Image>();
        img.color = col;

        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0, 0.5f);

        float length = Vector2.Distance(start, end);
        float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;

        rt.sizeDelta = new Vector2(length, thickness);
        rt.anchoredPosition = start;
        rt.localRotation = Quaternion.Euler(0, 0, angle);
    }

    void DrawText(string txt, Vector2 pos, int size = 12, bool vertical = false)
    {
        GameObject go = new GameObject("Label_" + txt, typeof(Text));
        go.transform.SetParent(transform, false);

        Text t = go.GetComponent<Text>();
        t.text = txt;
        t.font = font != null
            ? font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = labelColor;
        t.alignment = TextAnchor.MiddleCenter;

        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.anchoredPosition = pos;

        if (vertical)
            rt.localRotation = Quaternion.Euler(0, 0, 90);
    }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}
