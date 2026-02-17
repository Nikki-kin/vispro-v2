using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways] // allows Edit Mode execution
public class GraphSetup : MonoBehaviour
{
    [Header("Graph Size (pixels)")]
    public float graphWidth = 600f;
    public float graphHeight = 200f;

    [Header("Y Axis Range")]
    public float yMinValue = 0f;
    public float yMaxValue = 1f;

    [Header("Axis Labels")]
    public string yLabel = "Y";
    public string xLabel = "X";

    public Font textFont;

    void OnEnable()
    {
        // Clear old axes to avoid duplicates
        ClearAxes();

        // Draw in both Edit Mode and Play Mode
        DrawAxes();
    }

    // ================= DRAW AXES =================
    void DrawAxes()
    {
        CreateLine(new Vector2(0, 0), new Vector2(graphWidth, 0));      // X-axis
        CreateLine(new Vector2(0, 0), new Vector2(0, graphHeight));     // Y-axis

        CreateText(yLabel, new Vector2(-30, graphHeight));
        CreateText(xLabel, new Vector2(graphWidth, -20));
    }

    // ================= HELPERS =================
    void CreateLine(Vector2 start, Vector2 end)
    {
        GameObject go = new GameObject("AxisLine", typeof(Image));
        go.transform.SetParent(transform, false);

        Image img = go.GetComponent<Image>();
        img.color = Color.white;

        RectTransform rt = img.rectTransform;
        float len = Vector2.Distance(start, end);
        float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;

        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(len, 2f);
        rt.anchoredPosition = start;
        rt.localRotation = Quaternion.Euler(0, 0, angle);
    }

    void CreateText(string msg, Vector2 pos)
    {
        GameObject go = new GameObject("Label_" + msg, typeof(Text));
        go.transform.SetParent(transform, false);

        Text t = go.GetComponent<Text>();
        t.text = msg;
        t.font = textFont != null
            ? textFont
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 14;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;

        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
    }

    void ClearAxes()
    {
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("Axis") || child.name.StartsWith("Label"))
                DestroyImmediate(child.gameObject);
        }
    }
}
