using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas), typeof(GraphicRaycaster))]
public sealed class MobileControls : MonoBehaviour
{
    const string Key = "touch.layout.v1";
    [System.Serializable]
    class Settings
    {
        public bool pad;
        public float movement = .26f, fire = .235f, deadZone = .06f;
        public Vector2 left = new Vector2(.1f, .20f), right = new Vector2(.9f, .20f);
    }

    Settings settings;
    TankTouchControl stick, shot;
    TMP_FontAsset font;
    Image backdrop, open, toolbar, mode, sensitivity;
    TMP_Text moveValue, fireValue;
    Rect safe;
    float unit;
    public bool Editing { get; private set; }
    public float DeadZone => settings.deadZone;
    static string T(string en, string ru) => Application.systemLanguage == SystemLanguage.Russian ? ru : en;

    public static Image Picture(string label, Transform parent, Sprite sprite = null)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        return image;
    }

    public static MobileControls Create(Sprite ring, Sprite handle, Sprite fire, TMP_FontAsset font)
    {
        var root = new GameObject("Mobile controls", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var ui = root.AddComponent<MobileControls>();
        ui.font = font;
        ui.Load();
        ui.Build();
        ui.stick = TankTouchControl.Create(ui, ring, handle);
        ui.shot = TankTouchControl.Create(ui, fire);
        ui.Refresh();
        return ui;
    }

    void Load() => settings = PlayerPrefs.HasKey(Key)
        ? JsonUtility.FromJson<Settings>(PlayerPrefs.GetString(Key)) ?? new Settings() : new Settings();

    public void Show(bool playing, bool paused)
    {
        if (Editing) Load();
        Editing = false;
        gameObject.SetActive(playing);
        open.gameObject.SetActive(paused);
        toolbar.gameObject.SetActive(false);
        backdrop.gameObject.SetActive(false);
        stick.gameObject.SetActive(!paused);
        shot.gameObject.SetActive(!paused);
        if (playing) Refresh();
    }

    void Edit()
    {
        Editing = true;
        open.gameObject.SetActive(false);
        toolbar.gameObject.SetActive(true);
        backdrop.gameObject.SetActive(true);
        stick.gameObject.SetActive(true);
        shot.gameObject.SetActive(true);
        Refresh();
    }

    void Save()
    {
        settings.left = Rect.PointToNormalized(safe,stick.Rect.position);
        settings.right = Rect.PointToNormalized(safe,shot.Rect.position);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(settings));
        PlayerPrefs.Save();
        Editing = false;
        Show(true, true);
    }

    static void Fill(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = new Vector2(x,y);
        rect.anchorMax = new Vector2(x+w,y+h);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    TMP_Text Label(Transform parent, string text)
    {
        var tmp = new GameObject("Caption", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        tmp.transform.SetParent(parent, false);
        tmp.font = font;
        tmp.raycastTarget = false;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 6;
        tmp.fontSizeMax = 96;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.text = text;
        Fill(tmp.rectTransform,.04f,.16f,.92f,.68f);
        return tmp;
    }

    Image ButtonAt(string name, float x, float y, float w, UnityEngine.Events.UnityAction click)
    {
        var image = Picture(name, toolbar.transform);
        Fill(image.rectTransform,x,y,w,.29f);
        image.color = new Color32(38,75,108,255);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
        Label(image.transform,name);
        return image;
    }

    TMP_Text SizeRow(float x, bool movement)
    {
        void Resize(float delta)
        {
            if (movement) settings.movement = Mathf.Clamp(settings.movement+delta,.16f,.4f);
            else settings.fire = Mathf.Clamp(settings.fire+delta,.16f,.4f);
            Refresh();
        }
        ButtonAt("-",x,.035f,.09f,()=>Resize(-.025f));
        ButtonAt("+",x+.39f,.035f,.09f,()=>Resize(.025f));
        var text = Label(toolbar.transform,"");
        Fill(text.rectTransform,x+.095f,.07f,.29f,.22f);
        return text;
    }

    void Build()
    {
        backdrop = Picture("Dim",transform);
        backdrop.color = new Color32(8,15,32,220);
        Fill(backdrop.rectTransform,0,0,1,1);
        open = Picture("Controls",transform);
        open.color = new Color32(18,115,126,255);
        var edit = open.gameObject.AddComponent<Button>();
        edit.targetGraphic = open;
        edit.onClick.AddListener(Edit);
        Label(open.transform,T("Controls","Управление"));
        toolbar = Picture("Layout",transform);
        toolbar.color = new Color32(13,19,40,255);
        mode = ButtonAt("Mode",.01f,.68f,.24f,()=>{settings.pad=!settings.pad;Refresh();});
        sensitivity = ButtonAt("Sensitivity",.26f,.68f,.28f,()=>{
            settings.deadZone = settings.deadZone < .05f ? .06f : settings.deadZone < .09f ? .12f : .03f;
            Refresh();
        });
        ButtonAt(T("Reset","Сброс"),.55f,.68f,.20f,()=>{settings=new Settings();Refresh();});
        ButtonAt(T("Done","Готово"),.76f,.68f,.23f,Save).color = new Color32(14,123,118,255);
        var hint = Label(toolbar.transform,T("Drag controls to position","Перетащите кнопки на нужное место"));
        hint.color = new Color32(255,200,94,255);
        Fill(hint.rectTransform,.01f,.38f,.72f,.21f);
        ButtonAt(T("Swap","Поменять"),.75f,.355f,.24f,()=>{
            (settings.left,settings.right) = (settings.right,settings.left);
            Refresh();
        });
        moveValue = SizeRow(.01f,true);
        fireValue = SizeRow(.51f,false);
    }

    void Update()
    {
        if (safe != Screen.safeArea) Refresh();
    }

    void Refresh()
    {
        safe = Screen.safeArea;
        unit = Mathf.Min(safe.width,safe.height);
        if (unit <= 0) return;
        open.rectTransform.sizeDelta = new Vector2(unit*.41f,unit*.108f);
        open.rectTransform.position = new Vector2(safe.center.x,safe.yMin+unit*.08f);
        toolbar.rectTransform.sizeDelta = new Vector2(safe.width,unit*.32f);
        toolbar.rectTransform.position = new Vector2(safe.center.x,safe.yMax-unit*.16f);
        mode.GetComponentInChildren<TMP_Text>(true).text = settings.pad ? T("D-pad","Крестовина") : T("Stick","Стик");
        sensitivity.gameObject.SetActive(!settings.pad);
        sensitivity.GetComponentInChildren<TMP_Text>(true).text = T("Dead zone ","Мёртвая зона ") + Mathf.RoundToInt(settings.deadZone*100)+"%";
        moveValue.text = T("Move ","Ход ")+Mathf.RoundToInt(settings.movement*100)+"%";
        fireValue.text = T("Fire ","Огонь ")+Mathf.RoundToInt(settings.fire*100)+"%";
        stick.Configure(unit*settings.movement,settings.pad);
        shot.Configure(unit*settings.fire,false);
        stick.Rect.position = Clamp(stick,Rect.NormalizedToPoint(safe,settings.left));
        shot.Rect.position = Clamp(shot,Rect.NormalizedToPoint(safe,settings.right));
        if (Overlap(stick.Rect.position,shot.Rect.position))
        {
            float side = settings.left.x <= settings.right.x ? 1 : -1;
            stick.Rect.position = Clamp(stick,new Vector2(safe.center.x-side*unit*.22f,stick.Rect.position.y));
            shot.Rect.position = Clamp(shot,new Vector2(safe.center.x+side*unit*.22f,shot.Rect.position.y));
        }
    }

    Vector2 Clamp(TankTouchControl control, Vector2 p)
    {
        float margin = control.Rect.sizeDelta.x*.5f+unit*.015f;
        return new Vector2(Mathf.Clamp(p.x,safe.xMin+margin,safe.xMax-margin),
            Mathf.Clamp(p.y,safe.yMin+margin,safe.yMax-unit*.32f-margin));
    }

    bool Overlap(Vector2 a, Vector2 b)
    {
        float gap = (stick.Rect.sizeDelta.x+shot.Rect.sizeDelta.x)*.5f+unit*.01f;
        return Mathf.Abs(a.x-b.x)<gap && Mathf.Abs(a.y-b.y)<gap;
    }

    public void Move(TankTouchControl control, Vector2 position)
    {
        var p = Clamp(control,position);
        var other = control == stick ? shot : stick;
        if (Overlap(p,other.Rect.position)) return;
        control.Rect.position = p;
        settings.left = Rect.PointToNormalized(safe,stick.Rect.position);
        settings.right = Rect.PointToNormalized(safe,shot.Rect.position);
    }
}
