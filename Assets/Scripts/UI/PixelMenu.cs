using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static PixelCanvas;
using static GameConstants;

public sealed class PixelMenu
{
    readonly PixelCanvas ui;
    readonly MobileControls mobile;
    readonly bool battle;
    readonly System.Collections.Generic.Stack<(string,int)> history=new System.Collections.Generic.Stack<(string,int)>();
    string page;
    int selected,index,count,stage,languagePage;
    bool accept,back,waiting;
    Action pending;
    MobileControls.Settings prefs;
    Texture2D preview;
    int previewStage=-1;
    public PixelMenu(PixelCanvas canvas,bool inBattle=false,MobileControls touch=null)
    {
        ui=canvas; battle=inBattle; mobile=touch;
        page=battle?"pause":"main";
        prefs=MobileControls.Settings.Load();
        stage=Math.Min(GameProgress.Completed,LEVELS_COUNT-1);
        languagePage=Array.IndexOf(Languages,Language)/7;
    }
    public void Dispose()
    {
        if(preview){if(Application.isPlaying)UnityEngine.Object.Destroy(preview);else UnityEngine.Object.DestroyImmediate(preview);}
        if(waiting)InputPlayerManager.s_Instance.CancelBinding();
    }
    void Open(string next)
    {
        history.Push((page,selected));
        page=next;selected=0;
        if(page=="drag")mobile.Show(true,true,true);
    }
    void Return()
    {
        if(page=="drag"){mobile.Commit();mobile.Show(true,true);prefs=MobileControls.Settings.Load();}
        if(history.Count>0)(page,selected)=history.Pop();
        else if(battle)ClassicGameManager.s_Instance.PauseGame();
        else Application.Quit();
    }
    public static void Start(int players,int level)
    {
        Time.timeScale=1;
        var manager=LevelsManager.s_Instance;
        manager.CurrentGameInfo=new GameInfo{PlayersCount=players,CurrentStage=level};
        manager.StartGame();
    }
    int S=>ui.scale;
    void Label(string k,int x,int y,int w,int h,Color c)=>ui.Label(k,ui.cx+x*S,ui.RowY(y),w*S,h*S,c);
    void Value(string v,int x,int y,int w,Color c)=>ui.Text(v,ui.cx+x*S,ui.RowY(y),w*S,18*S,c);
    bool Row(string key,int y,string value=null,bool enabled=true,int x=0,int width=384)
    {
        bool focus=index++==selected;
        if(page=="main"||page=="settings"||page=="levels")
            width=Mathf.Min(width,Mathf.FloorToInt(ui.safe.width/S)-8);
        int px=ui.cx+x*S, py=ui.RowY(y);
        float hitHeight=34*ui.RowPitch;
        var rect=new Rect(px-width*S/2,py-hitHeight/2,width*S,hitHeight);
        bool tap=enabled&&Tap(rect);
        bool down=Mouse.current?.leftButton.isPressed==true&&rect.Contains(Mouse.current.position.ReadValue());
        if(down){py-=S;y--;}


        if(focus && !key.StartsWith("#"))ui.Tank(px-(page=="main"?130:width/2-16)*S,py,24*S,ui.Icons.Cursor);
        Color ink=enabled?(down||focus&&key.StartsWith("#")?Gold:Color.white):Edge;
        int dx=0;
        if(key.StartsWith("#"))Value(key.Substring(1),x+dx,y,width-48,ink);
        else Label(key,x+(value==null?0:-20)+dx,y,width-(value==null?50:82),29,ink);
        if(value!=null)Value(value,x+width/2-(page=="settings"?20:42),y,88,enabled?Mint:Edge);
        return enabled&&(tap||focus&&accept);
    }
    public void Draw()
    {
        var kb=Keyboard.current;var pad=Gamepad.current;
        bool blocked=waiting;
        if(waiting&&!InputPlayerManager.s_Instance.Listening)waiting=false;
        accept=!blocked&&(kb?.enterKey.wasPressedThisFrame==true||kb?.spaceKey.wasPressedThisFrame==true||
            pad?.buttonSouth.wasPressedThisFrame==true||pad?.startButton.wasPressedThisFrame==true);
        back=!blocked&&(kb?.escapeKey.wasPressedThisFrame==true||pad?.buttonEast.wasPressedThisFrame==true);
        int delta=kb?.downArrowKey.wasPressedThisFrame==true||pad?.dpad.down.wasPressedThisFrame==true?1:
            kb?.upArrowKey.wasPressedThisFrame==true||pad?.dpad.up.wasPressedThisFrame==true?-1:0;
        if(!blocked&&count>0)selected=(selected+count+delta)%count;
        if(back){Return();return;}
        if(page=="main"||page=="levels"||page=="settings")ui.Fit(ui.safe,352);
        string before=page;
        index=0;
        ui.Box(ui.cx,ui.cy,2*Mathf.Max(Screen.width,ui.safe.width),2*Mathf.Max(Screen.height,ui.safe.height),Color.black);
        if(page!="main"&&page!="levels"&&page!="drag")
            Label(page=="lang"?"language":page,0,151,Mathf.Min(430,Mathf.FloorToInt(ui.safe.width/S)-24),36,Red);
        switch(page)
        {
            case "main":
                Label("best",-58,144,222,27,Red);
                Value(GameProgress.BestScore.ToString("D6"),110,144,116,Gold);
                int logoWidth=Mathf.Min(440,Mathf.FloorToInt(ui.safe.width/S)-32);
                Label("logo",0,81,logoWidth,34,Red);
                Label("logo",0,83,logoWidth,34,Gold);
                int y=GameProgress.Completed>0&&GameProgress.Completed<LEVELS_COUNT?12:-6;
                if(GameProgress.Completed>0&&GameProgress.Completed<LEVELS_COUNT)
                {
                    if(Row("resume",y))Start(1,GameProgress.Completed);
                    y-=43;
                }
                if(Row("new",y))Start(1,0);
                if(Row("levels",y-43))Open("levels");

                if(Row("settings",y-86))Open("settings");

                break;
            case "levels":
                Label("stage",-54,152,200,30,Red);
                Value((stage+1)+"/"+LEVELS_COUNT,84,152,125,Gold);
                Preview();
                int arrow=Mathf.Min(160,Mathf.FloorToInt(ui.safe.width/(2*S))-36);
                if(Row("#-",44,null,stage>0,-arrow,68))stage--;
                if(Row("#+",44,null,stage<LEVELS_COUNT-1,arrow,68))stage++;
                if(Row("new",-78,stage<GameProgress.Completed?"+":GameProgress.IsUnlocked(stage)?null:"/",GameProgress.IsUnlocked(stage)))Start(1,stage);
                if(Row("back",-122))Return();
                break;
            case "pause":
                if(Row("resume",90))Return();
                if(Row("settings",42))Open("settings");
                if(Row("retry",-6)){pending=Restart;Open("confirm");}
                if(Row("menu",-54)){pending=Exit;Open("confirm");}
                break;
            case "confirm":
                if(Row("back",28))Return();
                if(Row("yes",-24))pending();
                break;
            case "lang":
                for(int i=0;i<7;i++)
                {
                    string lang=Languages[languagePage*7+i];
                    if(Row(lang,109-i*36))
                    {
                        PlayerPrefs.SetString("gui.lang",lang);PlayerPrefs.Save();Return();
                    }
                }
                if(Row("#"+(languagePage+1)+"/2",-145,null,true,-108,140))languagePage=1-languagePage;
                if(Row("back",-145,null,true,84,224))Return();
                break;
            case "settings":
                if(Row("language",108))Open("lang");
                if(Row("sound",70,Sound?"+":"-")){Save("gui.sound",Sound?0:1);AudioListener.volume=Sound?1:0;}
                if(Row(prefs.pad?"pad":"stick",32)){prefs.pad=!prefs.pad;Apply();}
                if(Row("fast",-6,PlayerPrefs.GetInt("gui.fast")==1?"+":"-"))Save("gui.fast",1-PlayerPrefs.GetInt("gui.fast"));
                if(Row("controls",-44))Open("controls");
                if(Row("keys",-82))Open("keys");
                if(Row("back",-120))Return();
                break;
            case "controls":
                if(Row("move",108,Percent(prefs.movement))){prefs.movement=Next(prefs.movement);Apply();}
                if(Row("fire",70,Percent(prefs.fire))){prefs.fire=Next(prefs.fire);Apply();}
                if(Row("dead",32,Percent(prefs.deadZone),!prefs.pad)){prefs.deadZone=prefs.deadZone<.05f?.06f:prefs.deadZone<.09f?.12f:.03f;Apply();}
                if(Row("swap",-6)){(prefs.left,prefs.right)=(prefs.right,prefs.left);Apply();}
                if(Row("reset",-44)){prefs=new MobileControls.Settings();Apply();}
                if(mobile&&Row("drag",-82))Open("drag");
                if(Row("back",-130))Return();
                break;
            case "drag":
                Label("drag",0,142,400,36,Gold);
                if(Row("back",92))Return();
                break;
            case "keys":
                Label("controls",0,112,320,28,Gold);
                for(int i=0;i<7;i++)
                {
                    var action=(InputPlayerManager.ActionType)i;
                    var input=InputPlayerManager.s_Instance;
                    string path=input.GetPlayerActionCode(0,action).Replace("pad/","").Replace("button","");
                    string key=i<2?"fire":i==6?"pause":"move";
                    if(Row(key,78-i*34,null,true,-107,214)&&!blocked)
                    { input.BindPlayerKeyCode(0,action);waiting=true;selected=i; }
                    Value(new[]{"A","B","L","R","U","D","II"}[i],-15,78-i*34,30,Mint);
                    Value(waiting&&selected==i?"...":path,111,78-i*34,202,Gold);
                }
                if(Row("back",-143))Return();
                break;
        }
        count=before==page?index:0;
    }
    static string Percent(float v)=>Mathf.RoundToInt(v*100)+"%";
    static float Next(float v)=>v>=.39f?.16f:Mathf.Min(.4f,v+.04f);
    void Apply(){prefs.Save();if(mobile)mobile.Refresh(prefs);}
    public static void Restart()
    {
        var info=LevelsManager.s_Instance.CurrentGameInfo;
        Start(info.PlayersCount,info.CurrentStage);
    }
    public static void Exit(){Time.timeScale=1;LevelsManager.s_Instance.OpenMainMenu();}
    void Preview()
    {
        if(stage!=previewStage)
        {
            if(preview){if(Application.isPlaying)UnityEngine.Object.Destroy(preview);else UnityEngine.Object.DestroyImmediate(preview);}
            previewStage=stage;
            int id=new[]{1,3,2,4,5}[stage%5];
            var map=Resources.Load<GameObject>("Levels/"+id).transform.Find("Tilemap");
            preview=new Texture2D(28,28,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            preview.SetPixels(new Color[784]);
            foreach(Transform cell in map)
            {
                var p=cell.localPosition;
                preview.SetPixel(Mathf.FloorToInt(p.x+14),Mathf.FloorToInt(p.y+14),
                    cell.name.Contains("Brick")?Red:cell.name.Contains("Forest")?Mint:Edge);
            }
            preview.Apply();
        }
        int size=28*Mathf.FloorToInt(Mathf.Min(178*ui.RowPitch,ui.safe.width-156*S)/28);
        ui.Box(ui.cx,ui.RowY(44),size+6*S,size+6*S,Panel);
        ui.Box(ui.cx,ui.RowY(44),size,size,Color.white,preview,new Rect(0,0,1,1));
    }
}
