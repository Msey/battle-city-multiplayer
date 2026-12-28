using UnityEngine;
using UnityEngine.InputSystem;
using static GameConstants;
using static PixelCanvas;

public sealed class ScoreTally
{
    static readonly EnemyTankType[] Types={EnemyTankType.Basic,EnemyTankType.Fast,EnemyTankType.Power,EnemyTankType.Armor};
    readonly int[,] counts=new int[MAX_PLAYERS,4];
    readonly int[] scores;
    readonly GameInfo info;
    readonly bool record;
    readonly int best;
    int row,step,page;
    float next;
    bool Complete=>row==4;
    public ScoreTally(GameInfo game,PlayerKillsStatistic[] stats,int oldBest,int bestScore)
    {
        info=game;
        scores=(int[])game.PlayerScores.Clone();
        best=bestScore;
        record=best>oldBest;
        for(int p=0;p<info.PlayersCount;p++)
            for(int i=0;i<4;i++)stats[p].tanks.TryGetValue(Types[i],out counts[p,i]);
        next=Time.unscaledTime+.25f;
    }
    void Tick()
    {
        if(Complete||Time.unscaledTime<next)return;
        next=Time.unscaledTime+(PlayerPrefs.GetInt("gui.fast")==1?.055f:.25f);
        for(int p=0;p<info.PlayersCount;p++)
            if(counts[p,row]>step)
            {
                step++;
                AudioManager.s_Instance.PlayFxClip(AudioManager.AudioClipType.ScoreUp);
                return;
            }
        row++;step=0;
    }
    public void Draw(PixelCanvas ui)
    {
        int s=ui.scale,x=ui.cx,y=ui.cy;
        void L(string key,int dx,int dy,int width,Color color)=>ui.Label(key,x+dx*s,y+dy*s,width*s,29*s,color);
        void N(int n,int dx,int dy,Color color)=>ui.Text(n.ToString(),x+dx*s,y+dy*s,110*s,18*s,color);
        bool Button(string key,int dx,int width)
        {
            var r=new Rect(x+(dx-width/2)*s,y-174*s,width*s,36*s);

            L(key,dx,-156,width-6,Gold);
            return Tap(r);
        }
        bool action=Keyboard.current?.enterKey.wasPressedThisFrame==true||
            Keyboard.current?.spaceKey.wasPressedThisFrame==true||Gamepad.current?.buttonSouth.wasPressedThisFrame==true||
            Gamepad.current?.startButton.wasPressedThisFrame==true;
        ui.Box(x,y,2*Mathf.Max(Screen.width,ui.safe.width),2*Mathf.Max(Screen.height,ui.safe.height),Color.black);
        L(record?"record":"best",-75,161,228,Red);N(best,109,161,Gold);
        bool final=info.CurrentStage==LEVELS_COUNT-1;
        L(info.IsGameOver?"lost":final?"won":"stage",-46,130,248,Color.white);
        N(info.CurrentStage+1,108,130,Color.white);
        int perPage=ui.safe.width/s>=680?2:1;
        int pages=(info.PlayersCount+perPage-1)/perPage;
        page=Mathf.Min(page,pages-1);
        int first=page*perPage, end=Mathf.Min(first+perPage,info.PlayersCount);
        for(int p=first;p<end;p++)
        {
            int dx=end-first==1?0:p==first?-168:168;
            ui.Text((p+1)+"P",x+(dx-85)*s,y+96*s,56*s,26*s,Red);
            N(scores[p],dx+54,96,Gold);
            int total=0,points=0;
            for(int i=0;i<4;i++)
            {
                int dy=61-i*36;
                ui.Tank(x+(dx+119)*s,y+dy*s,32*s,ui.Icons.Enemy(Types[i]));
                for(int line=0;line<5;line++)
                    ui.Box(x+(dx+87+line)*s,y+dy*s,s,(1+line*2)*s,i==row?Gold:Color.white);
                ui.Box(x+(dx+95)*s,y+dy*s,7*s,3*s,i==row?Gold:Color.white);
                if(i>row)continue;
                int n=i==row?Mathf.Min(counts[p,i],step):counts[p,i];
                int value=n*GameProgress.Points(Types[i]);
                total+=n;points+=value;
                N(value,dx-108,dy,Color.white);
                L("points",dx-18,dy,86,Color.white);
                N(n,dx+65,dy,Color.white);
            }
            if(Complete)
            {
                ui.Box(x+dx*s,y-69*s,286*s,2*s,Color.white);
                L("total",dx-65,-89,157,Color.white);N(total,dx+65,-89,Color.white);
                L("points",dx-65,-119,154,Gold);N(points,dx+65,-119,Gold);
            }
        }
        if(!Complete)
        {
            if(Button("skip",0,216)||action)row=4;
            else Tick();
            return;
        }
        if(pages>1&&page+1<pages)
        {
            if(Button("resume",0,216)||action)page++;
            return;
        }
        if(info.IsGameOver)
        {
            if(Button("retry",-113,212)||action)PixelMenu.Restart();
            else if(Button("menu",113,212))PixelMenu.Exit();
        }
        else if(Button(final?"menu":"resume",0,250)||action)
        {
            if(final)PixelMenu.Exit();
            else
            {
                info.IsFirstGame=false;
                info.CurrentStage++;
                LevelsManager.s_Instance.OpenClassicGame();
            }
        }
    }
}




