using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Native screen pixels. Atlas rectangles use top-left coordinates.
public sealed class PixelCanvas : MonoBehaviour
{
    public static readonly string[] Languages = "en ru zh hi es ar bn pt id nl tr pl ko ja".Split(' ');
    public static string Language => PlayerPrefs.GetString("gui.lang", Application.systemLanguage switch {
        SystemLanguage.Russian=>"ru",SystemLanguage.Chinese=>"zh",SystemLanguage.ChineseSimplified=>"zh",
        SystemLanguage.ChineseTraditional=>"zh",SystemLanguage.Hindi=>"hi",SystemLanguage.Spanish=>"es",
        SystemLanguage.Arabic=>"ar",SystemLanguage.Portuguese=>"pt",SystemLanguage.Indonesian=>"id",
        SystemLanguage.Dutch=>"nl",SystemLanguage.Turkish=>"tr",SystemLanguage.Polish=>"pl",
        SystemLanguage.Korean=>"ko",SystemLanguage.Japanese=>"ja",
        _=>System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="bn"?"bn":"en"
    });
    public static void Save(string key,int value){PlayerPrefs.SetInt(key,value);PlayerPrefs.Save();}
    public static bool Sound => PlayerPrefs.GetInt("gui.sound",1)!=0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitSound()=>AudioListener.volume=Sound?1:0;

    sealed class Atlas
    {
        public readonly Texture2D texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
        public readonly Dictionary<string,Rect> items=new Dictionary<string,Rect>();
        public Atlas(string code)
        {
            string path="Pixel/"+code;
            texture.LoadImage(Resources.Load<TextAsset>(path).bytes,true);
            texture.filterMode=FilterMode.Point;
            texture.wrapMode=TextureWrapMode.Clamp;
            foreach(string line in Resources.Load<TextAsset>(path+"Index").text.Trim().Split('\n'))
            {
                var a=line.Split(' ');
                items.Add(a[0],new Rect(int.Parse(a[1]),int.Parse(a[2]),int.Parse(a[3]),int.Parse(a[4])));
            }
        }
    }
    Atlas common, local;
    string code;
    readonly List<RawImage> pool=new List<RawImage>();
    int used;
    public int scale, cx, cy;
    public Rect safe;
    public static readonly Color Gold=new Color32(255,208,64,255), Red=new Color32(245,35,32,255),
        Ink=new Color32(0,0,0,255), Panel=new Color32(31,40,61,255), Edge=new Color32(84,106,135,255),
        Mint=new Color32(92,233,193,255);
    public static PixelCanvas Create()
    {
        var go=new GameObject("Pixel UI",typeof(RectTransform),typeof(Canvas));
        var canvas=go.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect=true;
        canvas.sortingOrder=90;
        var ui=go.AddComponent<PixelCanvas>();
        ui.common=new Atlas("common");
        ui.Icons=Resources.Load<TankIcons>("Pixel/TankIcons");
        return ui;
    }
    static void Release(Texture2D t) { if(Application.isPlaying) Destroy(t); else DestroyImmediate(t); }
    void OnDestroy()
    {
        if(counterIcons) Release(counterIcons);
        if(common!=null) Release(common.texture);
        if(local!=null) Release(local.texture);
    }

    // Scale artwork in whole pixels, distribute spare height between rows.
    public void Fit(Rect area,int width=470)
    {
        safe=area;
        cx=Mathf.RoundToInt(area.center.x);
        cy=Mathf.RoundToInt(area.center.y);
        scale=Mathf.Max(1,Mathf.FloorToInt(Mathf.Min(area.width/width,area.height/360)));
    }
    public float RowPitch => Mathf.Min(safe.height/360f,scale*(safe.height>safe.width?1.65f:1.18f));
    public int RowY(float y)=>cy+Mathf.RoundToInt(y*RowPitch);
    public void Begin(string language=null)
    {
        used=0;
        Fit(Screen.safeArea);

        string lang=language??Language;
        if(lang!=code)
        {
            if(local!=null) Release(local.texture);
            local=new Atlas(code=lang);
        }
    }
    public void End()
    {
        for(int i=used;i<pool.Count && pool[i].enabled;i++)pool[i].enabled=false;
    }
    public void Box(float x,float y,float w,float h,Color color,Texture texture=null,Rect uv=default)
    {
        if(used==pool.Count)
        {
            var obj=new GameObject("Pixel",typeof(RectTransform),typeof(RawImage));
            obj.transform.SetParent(transform,false);
            var img=obj.GetComponent<RawImage>();
            img.raycastTarget=false;
            img.rectTransform.anchorMin=img.rectTransform.anchorMax=img.rectTransform.pivot=Vector2.zero;
            pool.Add(img);
        }
        var image=pool[used++];
        image.enabled=true;
        image.texture=texture;
        image.uvRect=texture?uv:new Rect(0,0,1,1);
        image.color=color;
        image.rectTransform.sizeDelta=new Vector2(Mathf.Round(w),Mathf.Round(h));
        image.rectTransform.anchoredPosition=new Vector2(Mathf.Round(x-w/2),Mathf.Round(y-h/2));
    }
    public Vector2 LabelSize(string key)
    {
        return local.items[key].size;
    }

    public void Label(string key,float x,float y,float width,float height,Color color)
    {
        var atlas=local.items.ContainsKey(key)?local:common;
        var r=atlas.items[key];
        int s=Mathf.Max(1,Mathf.FloorToInt(Mathf.Min(width/r.width,height/r.height)));
        if(height<=30*scale)s=Mathf.Min(scale,s);
        var t=atlas.texture;
        Box(x,y,r.width*s,r.height*s,color,t,new Rect(r.x/t.width,1-r.yMax/t.height,r.width/t.width,r.height/t.height));
    }
    public void Text(string value,float x,float y,float width,float height,Color color)
    {
        if(string.IsNullOrEmpty(value))return;
        int s=Mathf.Max(1,Mathf.FloorToInt(Mathf.Min(width/(16*value.Length),height/16)));
        x-=8*s*(value.Length-1);
        foreach(char ch in value.ToUpperInvariant())
        {
            string key=ch.ToString();
            if(ch!=' '){
                var r=common.items[common.items.ContainsKey(key)?key:"?"];
                var t=common.texture;
                Box(x,y,r.width*s,r.height*s,color,t,new Rect(r.x/t.width,1-r.yMax/t.height,r.width/t.width,r.height/t.height));
            }
            x+=16*s;
        }
    }


    Texture2D counterIcons;
    static Texture2D CreateCounterIcons()
    {
        // Two 12 x 12 masks, heart and enemy skull. Rows run from top to bottom.
        string[] rows = {
            "...............ssssss...",
            "..rrr..rrr....swwwwwws..",
            ".rhhhrrhhhr..swwwwwwwws.",
            "rhwwhrrhhrhr.swwwwwwwws.",
            "rhwhrrrrrrrd.swwwwwwwws.",
            "rhhrrrrrrrdd.s...ww...s.",
            ".rrrrrrrrdd..s...ww...s.",
            "..rrrrrrdd...swww..wwws.",
            "...rrrrdd.....swwwwwws..",
            "....rrdd......sw.ww.ws..",
            ".....dd.......sw.ww.ws..",
            "........................"
        };
        var t = new Texture2D(24,12,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<12;y++)
            for(int x=0;x<24;x++)
                t.SetPixel(x,11-y,rows[y][x] switch {
                    'r' => new Color32(246,39,52,255),
                    'h' => new Color32(255,111,100,255),
                    'd' => new Color32(165,20,45,255),
                    's' => new Color32(118,159,199,255),
                    'w' => new Color32(235,247,255,255),
                    _ => Color.clear
                });
        t.Apply(false,true);
        return t;
    }
    public void CounterIcon(float x,float y,int pixelSize,bool enemy)
    {
        if(!counterIcons)counterIcons=CreateCounterIcons();
        Box(x,y,12*pixelSize,12*pixelSize,Color.white,counterIcons,new Rect(enemy ? .5f : 0,0,.5f,1));
    }

    public TankIcons Icons { get; private set; }

    public void Tank(float x, float y, int size, Sprite sprite)
    {
        var t = sprite.texture;
        var r = sprite.rect;
        Box(x, y, size, size, Color.white, t,
            new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
    }

    public static bool Tap(Rect rect)
    {
        var mouse=Mouse.current;
        if(mouse!=null&&mouse.leftButton.wasReleasedThisFrame&&rect.Contains(mouse.position.ReadValue()))return true;
        if(Touchscreen.current!=null)
            foreach(var t in Touchscreen.current.touches)
                if(t.press.wasReleasedThisFrame&&rect.Contains(t.position.ReadValue()))return true;
        return false;
    }
}
