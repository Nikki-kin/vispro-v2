using UnityEngine;
using System.Collections.Generic;

public class TemperatureGraphController : MonoBehaviour
{

    [Header("Hotsopt Visualization")]
    public RectTransform HotspotLabelPrefab;

    [Header("References")]
    public AxialProfileGenerator profile;
    public RectTransform plotArea;
    public RectTransform graphPointPrefab;

    [Header("Graph Settings")]
    public float maxTemperature = 600f;

    private readonly List<GameObject> points = new List<GameObject>();

    public void UpdateGraph()
    {
        if (!IsReady() || !profile.IsActive())
        {
            ClearGraph();
            return;
        }

        ClearGraph();

        float width = plotArea.rect.width;
        float height = plotArea.rect.height;

        int count = profile.T.Length;

        int hotspotIndex = 0;
        float maxTemp = float.MinValue;

        for (int i = 0; i < count; i++)
        {
        if (profile.T[i] > maxTemp)
        {
        maxTemp = profile.T[i];
        hotspotIndex = i;
        }
        }

        for (int i = 0; i < count; i++)
        {
            float xNorm = i / (float)(count - 1);
            float temperature = profile.T[i];

            float xPos = xNorm * width;
            float yPos = Mathf.Clamp01(temperature / maxTemperature) * height;

            RectTransform point = Instantiate(graphPointPrefab, plotArea);
            point.anchoredPosition = new Vector2(xPos, yPos);
            point.gameObject.SetActive(true);

            points.Add(point.gameObject);
        }

        float hotspotXNorm = hotspotIndex / (float)(count - 1);
        float hotspotXPos = hotspotXNorm * width;

if (HotspotLabelPrefab != null)
{
    RectTransform label = Instantiate(HotspotLabelPrefab, plotArea);

    // Correct Y position (same logic as graph points)
    float hotspotYPos =
        Mathf.Clamp01(maxTemp / maxTemperature) * height;

    label.anchoredPosition =
        new Vector2(hotspotXPos, hotspotYPos + 6f);

    var tmp = label.GetComponent<TMPro.TextMeshProUGUI>();
    if (tmp != null)
    {
        tmp.text = $"{maxTemp:0.0} °C";
    }
    else
    {
        var legacy = label.GetComponent<UnityEngine.UI.Text>();
        if (legacy != null)
            legacy.text = $"{maxTemp:0.0} °C";
    }

    label.gameObject.SetActive(true);
    points.Add(label.gameObject);
}
    }

    public void ClearGraph()
    {
        foreach (var p in points)
            Destroy(p);
        points.Clear();
    }

    bool IsReady()
    {
        return profile != null && plotArea != null && graphPointPrefab != null;
    }

}
