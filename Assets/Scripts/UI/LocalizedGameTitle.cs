using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class LocalizedGameTitle : MonoBehaviour
{
    [System.Serializable]
    public struct Translation
    {
        public SystemLanguage language;
        public string title;
    }

    [SerializeField] private Font font;
    [SerializeField] private string defaultTitle = "Tank City";
    [SerializeField] private Translation[] translations;
    private Text heading;

    private void Awake()
    {
        if (!heading) SetLanguage(Application.systemLanguage);
    }

    private void CreateLabels()
    {
        heading = AddLine("Title", new Vector2(.06f,.39f), new Vector2(.94f,1f));
        AddLine("Year", new Vector2(.34f,.01f), new Vector2(.66f,.44f)).text = "1985";

    }

    public void SetLanguage(SystemLanguage language)
    {
        if (!heading) CreateLabels();
        heading.text = defaultTitle;
        foreach (var item in translations)
        {
            if (item.language != language || string.IsNullOrWhiteSpace(item.title)) continue;
            heading.text = item.title;
            break;
        }
    }

    private Text AddLine(string label, Vector2 min, Vector2 max)
    {
        var line = new GameObject(label, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        line.gameObject.layer = gameObject.layer;
        var rect = line.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        line.font = font;
        line.alignment = TextAnchor.MiddleCenter;
        line.supportRichText = false;
        line.raycastTarget = false;
        line.resizeTextForBestFit = true;
        line.resizeTextMinSize = 12;
        line.resizeTextMaxSize = 148;
        line.color = new Color32(255, 247, 214, 255);
        var shadow = line.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(0, -6);
        shadow.effectColor = new Color32(232, 99, 61, 255);
        return line;
    }
}

