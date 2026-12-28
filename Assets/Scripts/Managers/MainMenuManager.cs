using UnityEngine;
using UnityEngine.Assertions;

public class MainMenuManager : Singleton<MainMenuManager>
{
    [SerializeField]
    private GameObject _mainMenuCanvas;
    [SerializeField]
    private GameObject _settingCanvas;
    [SerializeField]
    private SelectLevelPanel _selectLevelPanel;
    [SerializeField]
    private TMPro.TMP_Text _bestScoreText;

    private enum CanvasType
    { 
        MainMenu,
        SelectLevel,
    };
    CanvasType _currentCanvas;

    override protected void Awake()
    {
        base.Awake();
        Assert.IsNotNull(_mainMenuCanvas);
        Assert.IsNotNull(_settingCanvas);
        Assert.IsNotNull(_selectLevelPanel);
    }


    private PixelCanvas pixels;
    private PixelMenu menu;
    private void Start()
    {
        HideAllCanvases();
        pixels=PixelCanvas.Create();
        menu=new PixelMenu(pixels);
    }

    private void LateUpdate()
    {
        pixels.Begin();
        menu.Draw();
        pixels.End();
    }

    protected override void OnDestroy() { menu?.Dispose(); base.OnDestroy(); }

    public void OnePlayerGameClicked()
    {
        LevelsManager.s_Instance.CurrentGameInfo = new GameInfo();
        LevelsManager.s_Instance.CurrentGameInfo.PlayersCount = 1;
        LevelsManager.s_Instance.StartGame();
    }

    public void TwoPlayerGameClicked()
    {
        LevelsManager.s_Instance.CurrentGameInfo = new GameInfo();
        LevelsManager.s_Instance.CurrentGameInfo.PlayersCount = 2;
        LevelsManager.s_Instance.StartGame();
    }
    public void ThreePlayerGameClicked()
    {
        LevelsManager.s_Instance.CurrentGameInfo = new GameInfo();
        LevelsManager.s_Instance.CurrentGameInfo.PlayersCount = 3;
        LevelsManager.s_Instance.StartGame();
    }
    public void FourPlayerGameClicked()
    {
        LevelsManager.s_Instance.CurrentGameInfo = new GameInfo();
        LevelsManager.s_Instance.CurrentGameInfo.PlayersCount = 4;
        LevelsManager.s_Instance.StartGame();
    }

    public void OnBackButtonClicked()
    {
        switch (_currentCanvas)
        {
            case CanvasType.MainMenu:
                Application.Quit();
                break;
            case CanvasType.SelectLevel:
                OpenMainMenu();
                break;
        }
    }

    public void OnStartGameClicked()
    {
        OpenSelectLevelPanel();
    }

    public void OpenSettings()
    {
        HideAllCanvases();
        _settingCanvas.SetActive(true);
    }

    public void OpenMainMenu()
    {
        HideAllCanvases();
        _bestScoreText.text = $"HI- {GameProgress.BestScore}";
        _mainMenuCanvas.SetActive(true);
        _currentCanvas = CanvasType.MainMenu;
    }

    public void OpenSelectLevelPanel()
    {
        HideAllCanvases();
        _selectLevelPanel.Open();
        _currentCanvas = CanvasType.SelectLevel;
    }

    private void HideAllCanvases()
    {
        _settingCanvas.SetActive(false);
        _mainMenuCanvas.SetActive(false);
        _selectLevelPanel.Close();
    }
}

