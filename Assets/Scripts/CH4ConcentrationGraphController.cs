using UnityEngine;
using System.Collections.Generic;

public class CH4ConcentrationGraphController : MonoBehaviour
{
    [Header("References")]
    public AxialProfileGenerator profile;
    public RectTransform plotArea;
    public RectTransform graphPointPrefab;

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

        int count = profile.CH4.Length;

        for (int i = 0; i < count; i++)
        {
            float xNorm = i / (float)(count - 1);
            float ch4 = profile.CH4[i];

            float xPos = xNorm * width;
            float yPos = Mathf.Clamp01(ch4) * height;

            RectTransform point = Instantiate(graphPointPrefab, plotArea);
            point.anchoredPosition = new Vector2(xPos, yPos);
            point.gameObject.SetActive(true);

            points.Add(point.gameObject);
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
