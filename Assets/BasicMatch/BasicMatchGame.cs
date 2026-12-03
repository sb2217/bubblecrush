using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class BasicMatchGame : MonoBehaviour
{
    private const int LevelCount = 3;
    private static readonly int[] Targets = { 600, 1200, 1800 };
    private static readonly string[] CharacterNames =
    {
        "Alien", "Astronaut", "Comet", "Robot", "Star", "Ufo"
    };

    private BasicMatchBoard board;
    private Sprite[] characters;
    private Sprite tileSprite;
    private Sprite buttonSprite;
    private Font font;
    private Image[,] pictures;
    private Outline[,] outlines;
    private GameObject menu;
    private GameObject gameScreen;
    private Text titleText;
    private Text playLabel;
    private Text levelText;
    private Text scoreText;
    private Text messageText;
    private int level;
    private int score;
    private int selectedX = -1;
    private int selectedY;

    public BasicMatchBoard Board => board;
    public int Level => level;
    public int Score => score;
    public bool IsPlaying => gameScreen != null && gameScreen.activeSelf;

    private void Start()
    {
        Application.targetFrameRate = 120;
        QualitySettings.vSyncCount = 0;
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tileSprite = LoadSprite("UI/Tile");
        buttonSprite = LoadSprite("UI/Button");
        characters = new Sprite[CharacterNames.Length];
        for (int i = 0; i < CharacterNames.Length; i++)
            characters[i] = LoadSprite("Characters/" + CharacterNames[i]);
        BuildInterface();
        ShowMenu(false);
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject("Basic Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1700f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Transform root = canvasObject.transform;
        root.SetParent(transform, false);

        RawImage sky = NewRect("Space Background", root, 10f, 10f, 0f).gameObject.AddComponent<RawImage>();
        sky.texture = Resources.Load<Texture2D>("SpaceMatch/UI/SpaceBackground");
        sky.raycastTarget = false;
        Stretch(sky.rectTransform);

        menu = NewRect("Main Menu", root, 1080f, 1700f, 0f).gameObject;
        menu.tag = "Menu";
        titleText = MakeText("Title", menu.transform, "SPACE MATCH\nBASIC", 76, 1000f, 220f);
        MakeText("Rule", menu.transform, "Tap two neighbours\nMatch three pictures", 38, 700f, 130f);
        Button play = MakeButton("Play", menu.transform, "PLAY", 250f, () => StartGame());
        playLabel = play.GetComponentInChildren<Text>();

        gameScreen = NewRect("Game", root, 1080f, 1700f, 0f).gameObject;
        gameScreen.tag = "Game";
        levelText = MakeText("Level", gameScreen.transform, "LEVEL 1 / 3", 44, 650f, 80f);
        scoreText = MakeText("Score", gameScreen.transform, "SCORE 0 / 600", 54, 550f, 90f);
        messageText = MakeText("Message", gameScreen.transform, "", 34, -620f, 70f);
        MakeButton("Restart", gameScreen.transform, "RESTART", -780f, RestartLevel);
        GameObject boardObject = NewRect("Board", gameScreen.transform, 936f, 936f, 0f).gameObject;
        boardObject.tag = "Board";
        GridLayoutGroup grid = boardObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(110f, 110f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = BasicMatchBoard.Size;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.startCorner = GridLayoutGroup.Corner.LowerLeft;
        BuildTiles(grid.transform);
    }

    private void BuildTiles(Transform parent)
    {
        pictures = new Image[BasicMatchBoard.Size, BasicMatchBoard.Size];
        outlines = new Outline[BasicMatchBoard.Size, BasicMatchBoard.Size];
        for (int y = 0; y < BasicMatchBoard.Size; y++)
        {
            for (int x = 0; x < BasicMatchBoard.Size; x++)
            {
                GameObject tile = new GameObject("Tile", typeof(Image), typeof(Button), typeof(Outline));
                tile.transform.SetParent(parent, false);
                tile.tag = "Tile";
                Image background = tile.GetComponent<Image>();
                background.sprite = tileSprite;
                Button button = tile.GetComponent<Button>();
                button.targetGraphic = background;
                button.transition = Selectable.Transition.None;
                Outline outline = tile.GetComponent<Outline>();
                outline.effectColor = new Color(1f, 0.85f, 0.35f);
                outline.effectDistance = new Vector2(7f, 7f);
                outline.enabled = false;
                Image picture = NewRect("Character", tile.transform, 110f, 110f, 0f).gameObject.AddComponent<Image>();
                picture.raycastTarget = false;
                int column = x;
                int row = y;
                button.onClick.AddListener(() => TapTile(column, row));
                pictures[x, y] = picture;
                outlines[x, y] = outline;
            }
        }
    }

    public void StartGame(int seed = -1)
    {
        level = 0;
        menu.SetActive(false);
        gameScreen.SetActive(true);
        NewLevel(seed);
    }

    public void RestartLevel()
    {
        NewLevel();
    }

    private void NewLevel(int seed = -1)
    {
        board = new BasicMatchBoard(seed < 0 ? Environment.TickCount + level : seed);
        score = 0;
        Deselect();
        messageText.text = "MATCH 3 TO REACH " + Targets[level];
        RefreshAllPictures();
        UpdateHud();
    }

    public void TapTile(int x, int y)
    {
        if (!IsPlaying || x < 0 || y < 0 || x >= BasicMatchBoard.Size || y >= BasicMatchBoard.Size) return;
        if (selectedX < 0) { Select(x, y); return; }
        if (selectedX == x && selectedY == y) { Deselect(); return; }
        if (Mathf.Abs(selectedX - x) + Mathf.Abs(selectedY - y) != 1) { Select(x, y); return; }

        int firstX = selectedX;
        int firstY = selectedY;
        Deselect();
        board.Swap(firstX, firstY, x, y);
        RefreshPair(firstX, firstY, x, y);
        bool[,] matches = board.FindMatches();
        int count = Count(matches);
        if (count == 0)
        {
            board.Swap(firstX, firstY, x, y);
            RefreshPair(firstX, firstY, x, y);
            messageText.text = "NO MATCH";
            return;
        }

        score += count * 60;
        board.ClearAndRefill(matches);
        RefreshAllPictures();
        UpdateHud();
        messageText.text = "+" + count * 60;
        if (score < Targets[level]) return;
        if (level < LevelCount - 1)
        {
            level++;
            NewLevel();
        }
        else ShowMenu(true);
    }

    private void Select(int x, int y)
    {
        Deselect();
        selectedX = x;
        selectedY = y;
        outlines[x, y].enabled = true;
    }

    private void Deselect()
    {
        if (selectedX >= 0) outlines[selectedX, selectedY].enabled = false;
        selectedX = -1;
    }

    private void RefreshPair(int ax, int ay, int bx, int by)
    {
        pictures[ax, ay].sprite = characters[board.Pieces[ax, ay]];
        pictures[bx, by].sprite = characters[board.Pieces[bx, by]];
    }

    private void RefreshAllPictures()
    {
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                pictures[x, y].sprite = characters[board.Pieces[x, y]];
    }

    private void UpdateHud()
    {
        levelText.text = "LEVEL " + (level + 1) + " / " + LevelCount;
        scoreText.text = "SCORE " + score + " / " + Targets[level];
    }

    private void ShowMenu(bool won)
    {
        gameScreen.SetActive(false);
        menu.SetActive(true);
        titleText.text = won ? "YOU WIN!\nSPACE MATCH BASIC" : "SPACE MATCH\nBASIC";
        playLabel.text = won ? "PLAY AGAIN" : "PLAY";
    }

    private int Count(bool[,] matches)
    {
        int count = 0;
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                if (matches[x, y]) count++;
        return count;
    }

    private RectTransform NewRect(string name, Transform parent, float width, float height, float y)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0f, y);
        return rect;
    }

    private Text MakeText(string name, Transform parent, string value, int size, float y, float height)
    {
        Text text = NewRect(name, parent, 1000f, height, y).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        return text;
    }

    private Button MakeButton(string name, Transform parent, string label, float y, Action action)
    {
        GameObject item = NewRect(name, parent, 560f, 110f, y).gameObject;
        item.tag = name;
        Image image = item.AddComponent<Image>();
        image.sprite = buttonSprite;
        Button button = item.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => action());
        Text text = MakeText(name + " Text", item.transform, label, 36, 0f, 110f);
        text.rectTransform.sizeDelta = new Vector2(560f, 110f);
        return button;
    }

    private Sprite LoadSprite(string path)
    {
        Texture2D texture = Resources.Load<Texture2D>("SpaceMatch/" + path);
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
