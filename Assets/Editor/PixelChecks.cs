using UnityEditor;
using UnityEngine;
using System.IO;
using System.Reflection;
using static GameConstants;

public static class PixelChecks
{
    static void Check(bool ok,string detail)
    {
        if(!ok)throw new System.Exception(detail);
    }
    [MenuItem("Tools/Verify pixel interface")]
    public static void Run()
    {
        Check(7*GameProgress.Points(EnemyTankType.Power)+6*GameProgress.Points(EnemyTankType.Armor)==4500,"score");
        foreach(int width in new[]{960,1280,1600})
        foreach(float ratio in new[]{.16f,.26f,.4f})
        {
            var a=new BattleLayout(new Rect(30,8,width,720),720*ratio);
            foreach(bool left in new[]{true,false})
                Check(!a.Zone(left).Overlaps(a.field)&&a.Zone(left).width>=720*ratio,"control bounds");
        }
        var ui=PixelCanvas.Create();
        var canvas=ui.GetComponent<Canvas>();
        Check(ui.Icons.cursorA && ui.Icons.cursorB && ui.Icons.player,"Missing player frames");
        foreach(EnemyTankType kind in System.Enum.GetValues(typeof(EnemyTankType)))
            Check(ui.Icons.Enemy(kind).texture.filterMode==FilterMode.Point,"Tank sprite filter");
        var camera=new GameObject("Capture",typeof(Camera)).GetComponent<Camera>();
        var target=new RenderTexture(1280,720,24);
        camera.targetTexture=target;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.black;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=camera;
        canvas.planeDistance=1;
        var shot=new Texture2D(1280,720,TextureFormat.RGB24,false);
        Directory.CreateDirectory("Logs/PixelCaps");
        var prev=RenderTexture.active;
        try
        {
                    void Resize(int w,int h)
                    {
                        RenderTexture.active=prev;
                        camera.targetTexture=null;
                        Object.DestroyImmediate(target);
                        Object.DestroyImmediate(shot);
                        target=new RenderTexture(w,h,24);
                        camera.targetTexture=target;
                        shot=new Texture2D(w,h,TextureFormat.RGB24,false);
                    }
            foreach(var lang in PixelCanvas.Languages)
            {
                var menu=new PixelMenu(ui);
                void Begin()
                {
                    ui.Begin(lang);
                    ui.safe=new Rect(0,0,1280,720);
                    ui.cx=640;ui.cy=360;ui.scale=2;
                }
                void Capture(string page)
                {
                    ui.End();Canvas.ForceUpdateCanvases();camera.Render();
                    RenderTexture.active=target;
                    shot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);shot.Apply();
                    File.WriteAllBytes("Logs/PixelCaps/"+lang+"-"+page+".png",shot.EncodeToPNG());
                }
                foreach(string page in new[]{"main","settings","controls","levels","lang","pause","confirm"})
                {
                    Begin();
                    typeof(PixelMenu).GetField("page",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(menu,page);
                    menu.Draw();Capture(page);
                }
                var info=new GameInfo{PlayersCount=1};
                if(lang=="ru")
                {

                    Begin();HUDController.DrawIntro(ui,1);Capture("intro");
                    var level=Object.Instantiate(Resources.Load<GameObject>("Levels/1"),Vector3.zero,Quaternion.identity);
                    try
                    {
                        camera.orthographic=true;
                        foreach(var sample in new[]{(1280,720,0),(960,720,0),(1600,720,64),(720,1280,0),(640,360,0)})
                        {
                            var (w,h,cut)=sample;
                            Resize(w,h);
                            Begin();
                            ui.safe=new Rect(cut,0,w-cut,h);
                            ui.scale=Mathf.Max(1,Mathf.Min(w/470,h/360));
                            int move=(int)BattleLayout.ButtonSize(ui.safe,.26f,0);
                            int fire=(int)BattleLayout.ButtonSize(ui.safe,.235f,0);
                            var layout=new BattleLayout(ui.safe,move);
                            var f=layout.field;
                            float k=28*CELL_SIZE/f.height;
                            camera.orthographicSize=h*k/2;
                            camera.transform.position=new Vector3((w/2-f.center.x)*k,(h/2-f.center.y)*k,-30);
                            var pause=HUDController.DrawCounters(ui,layout,3,20,info,true);
                            Check(ui.safe.Contains(pause.center)&&pause.xMax<=ui.safe.xMax&&pause.yMax<=ui.safe.yMax&&
                                !pause.Overlaps(f)&&!pause.Overlaps(layout.Zone(false)),"Pause position");
                            void PreviewSprite(Sprite sprite,float x,float y,int size)
                            {
                                sprite.texture.filterMode=FilterMode.Point;
                                ui.Tank(x,y,size,sprite);
                            }
                            int tank=Mathf.RoundToInt(f.width/18);
                            PreviewSprite(ui.Icons.player,f.center.x-f.width/7,f.yMin+f.width*.106f,tank);
                            foreach(int n in new[]{-1,0,1})
                                PreviewSprite(n==0?ui.Icons.fast:ui.Icons.basic,f.center.x+n*f.width*3/7,f.yMax-f.width/14,tank);
                            Sprite Control(string key)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/"+key+".png");
                            Vector2 Position(bool left,int size)
                            {
                                var zone=layout.Zone(left);
                                float m=size/2f+2;
                                var p=Rect.NormalizedToPoint(ui.safe,new Vector2(left?.1f:.9f,.2f));
                                return new Vector2(Mathf.Clamp(p.x,zone.xMin+m,zone.xMax-m),Mathf.Clamp(p.y,zone.yMin+m,zone.yMax-m));
                            }
                            var a=Position(true,move);var b=Position(false,fire);
                            PreviewSprite(Control("StickRing"),a.x,a.y,move);
                            PreviewSprite(Control("StickKnob"),a.x,a.y,Mathf.RoundToInt(move*.4f));
                            PreviewSprite(Control("ShootButton"),b.x,b.y,fire);
                            Capture(w==1280?"hud":"hud-"+w);
                        }
                    }
                    finally{Object.DestroyImmediate(level);Resize(1280,720);}
                }
                info.PlayerScores[0]=20700;
                var stats=new PlayerKillsStatistic();
                stats.tanks[EnemyTankType.Power]=7;
                stats.tanks[EnemyTankType.Armor]=6;
                var score=new ScoreTally(info,new[]{stats},28300,28300);
                typeof(ScoreTally).GetField("row",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(score,4);
                Begin();score.Draw(ui);Capture("score");
                menu.Dispose();
            }

            foreach(var (w,h,cut) in new[]{(1280,720,0),(960,720,0),(1600,720,64),(720,1280,0),(640,360,0)})
            {
                Resize(w,h);
                var sheet=new Texture2D(2*w,2*h,TextureFormat.RGB24,false);
                var area=new Rect(cut,0,w-cut,h);
                foreach(var lang in PixelCanvas.Languages)
                {
                    var menu=new PixelMenu(ui);
                    int cell=0;
                    foreach(string page in new[]{"main","settings","levels","score"})
                    {
                        ui.Begin(lang);
                        ui.Fit(area);
                        if(page=="score")
                        {
                            var game=new GameInfo{PlayersCount=1};
                            game.PlayerScores[0]=20700;
                            var kills=new PlayerKillsStatistic();
                            kills.tanks[EnemyTankType.Power]=7;
                            kills.tanks[EnemyTankType.Armor]=6;
                            var tally=new ScoreTally(game,new[]{kills},28300,28300);
                            typeof(ScoreTally).GetField("row",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(tally,4);
                            tally.Draw(ui);
                        }
                        else
                        {
                            typeof(PixelMenu).GetField("page",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(menu,page);
                            menu.Draw();
                        }
                        ui.End();
                        Canvas.ForceUpdateCanvases();
                        foreach(var image in ui.GetComponentsInChildren<UnityEngine.UI.RawImage>())
                        {
                            if(!image.enabled||!image.texture)continue;
                            var pos=image.rectTransform.anchoredPosition;
                            var max=pos+image.rectTransform.sizeDelta;
                            Check(pos.x>=area.xMin&&pos.y>=area.yMin&&max.x<=area.xMax&&max.y<=area.yMax,
                                $"{lang} {page} {w} {pos} {max}");
                        }
                        if(lang!="ru")continue;
                        camera.Render();
                        RenderTexture.active=target;
                        var source=new Rect(0,0,w,h);
                        sheet.ReadPixels(source,cell%2*w,(1-cell/2)*h);
                        cell++;
                        if(w==1280)
                        {
                            shot.ReadPixels(source,0,0);shot.Apply();
                            File.WriteAllBytes("Logs/PixelCaps/ru-"+page+".png",shot.EncodeToPNG());
                        }
                    }
                    menu.Dispose();
                }
                sheet.Apply();
                File.WriteAllBytes($"Logs/PixelCaps/screens-{w}.png",sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
        }
        finally
        {
            RenderTexture.active=prev;
            camera.targetTexture=null;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(ui.gameObject);
        }
        Debug.Log("Pixel checks passed");
    }
}
