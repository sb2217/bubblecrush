using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SpaceMatchScreen {
    public RectTransform Menu, Game, Overlay, Grid, ModalStars;
    public Text Mission, Score, Moves;
    public Image Progress;
    public Font Font;
    public Sprite TileSprite, SelectedTileSprite;
    public Sprite[] Pieces;

    private static readonly Color Muted = new Color(0.75f, 0.80f, 1f);
    private static readonly Color DimColor = new Color(0.01f, 0.01f, 0.04f, 0.9f);
    private SpaceMatchGame game;
    private Font font;
    private RectTransform root, modal, modalButtons;
    private Text modalTitle, modalMessage;
    private Button[] missions;

    public void Build(SpaceMatchGame owner) {
        game = owner;
        GameObject canvasObject = new GameObject("Space Match Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1700f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = canvasObject.GetComponent<RectTransform>();
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));

        font = Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Pieces = new[] {
            SpaceArt.Load("Characters/Alien"), SpaceArt.Load("Characters/Astronaut"), SpaceArt.Load("Characters/Comet"),
            SpaceArt.Load("Characters/Robot"), SpaceArt.Load("Characters/Star"), SpaceArt.Load("Characters/Ufo")
        };
        TileSprite = SpaceArt.Load("UI/Tile");
        SelectedTileSprite = SpaceArt.Load("UI/TileSelected");

        RawImage sky = NewRect("Space Background", root, 0f, 0f, 10f, 10f).gameObject.AddComponent<RawImage>();
        sky.texture = Resources.Load<Texture2D>("SpaceMatch/UI/SpaceBackground");
        sky.raycastTarget = false;
        Stretch(sky.rectTransform);

        Menu = NewRect("Main Menu", root, 0f, 0f, 1080f, 1700f);
        Game = NewRect("Game", root, 0f, 0f, 1080f, 1700f);
        Overlay = NewRect("Modal Overlay", root, 0f, 0f, 10f, 10f);
        Stretch(Overlay);
        BuildMenu();
        BuildGame();
        BuildModal();
        Overlay.gameObject.SetActive(false);
    }

    private void BuildMenu() {
        Text title = Label("Title", Menu, "SPACE\nMATCH", 110, Color.white, 0f, 430f, 900f, 300f);
        title.fontStyle = FontStyle.Bold;
        title.lineSpacing = 0.85f;
        AddOutline(title);
        Label("Subtitle", Menu, "Match the crew. Save the galaxy.", 30, Muted, 0f, 240f, 900f, 60f);
        missions = new Button[SpaceMatchGame.Levels.Length];
        for (int i = 0; i < missions.Length; i++) {
            int index = i;
            missions[i] = Btn("Mission " + (i + 1), Menu, "MISSION", () => game.StartLevel(index), "UI/Panel", 26, 0f, 60f - i * 175f, 700f, 150f);
        }
        Btn("Sound Button", Menu, "", game.ToggleSound, "UI/SoundOn", 0, 450f, 780f, 96f, 96f);
        Btn("Quit Button", Menu, "QUIT", Application.Quit, "UI/ButtonSecondary", 22, 0f, -790f, 220f, 70f);
    }

    public void RefreshMissions(int unlocked) {
        for (int i = 0; i < missions.Length; i++) {
            var level = SpaceMatchGame.Levels[i];
            int stars = PlayerPrefs.GetInt("SpaceMatch.Stars." + i);
            missions[i].interactable = i < unlocked;
            missions[i].GetComponentInChildren<Text>().text = i < unlocked
                ? "MISSION " + (i + 1) + " - " + level.Name + "\n" + level.Target + " pts | " + level.Moves + " moves | " + stars + "/3 stars"
                : "MISSION " + (i + 1) + " - LOCKED\nFinish mission " + i + " first";
        }
    }

    public void ShowSound(bool on) {
        Menu.Find("Sound Button").GetComponent<Image>().sprite = SpaceArt.Load(on ? "UI/SoundOn" : "UI/SoundOff");
    }

    private void BuildGame() {
        Btn("Home Button", Game, "HOME", game.ShowLevelSelect, "UI/ButtonSecondary", 22, -420f, 780f, 170f, 72f);
        Btn("Pause Button", Game, "PAUSE", game.PauseGame, "UI/ButtonSecondary", 22, 420f, 780f, 170f, 72f);
        Mission = Label("Mission Label", Game, "", 24, SpaceMatchEffects.Cyan, 0f, 780f, 520f, 80f);
        Mission.fontStyle = FontStyle.Bold;

        RectTransform hud = Img("Hud Panel", Game, "UI/Panel", new Color(0.75f, 0.80f, 1f), 0f, 630f, 960f, 150f).rectTransform;
        Label("Score Label", hud, "SCORE", 20, Muted, -240f, 42f, 440f, 28f);
        Score = Label("Score Value", hud, "0", 42, Color.white, -240f, -14f, 440f, 60f);
        Score.fontStyle = FontStyle.Bold;
        Label("Moves Label", hud, "MOVES", 20, Muted, 240f, 42f, 440f, 28f);
        Moves = Label("Moves Value", hud, "0", 48, Color.white, 240f, -20f, 440f, 66f);
        Moves.fontStyle = FontStyle.Bold;
        RectTransform bar = Img("Progress Background", hud, "UI/ProgressBg", null, 0f, -52f, 880f, 24f).rectTransform;
        Progress = Img("Progress Fill", bar, "UI/ProgressFill", null, 0f, 0f, 0f, 0f);
        Progress.type = Image.Type.Filled;
        Progress.fillMethod = Image.FillMethod.Horizontal;
        Stretch(Progress.rectTransform);

        Img("Board Panel", Game, "UI/Panel", new Color(0.72f, 0.77f, 1f), 0f, -70f, 966f, 966f);
        Grid = NewRect("Character Board", Game, 0f, -70f, 940f, 940f);
        Btn("Hint Button", Game, "HINT", game.ShowHint, "UI/Button", 24, -320f, -730f, 290f, 96f);
        Btn("Restart Button", Game, "RESTART", game.Restart, "UI/Button", 24, 0f, -730f, 290f, 96f);
        Btn("Missions Button", Game, "MISSIONS", game.ShowLevelSelect, "UI/Button", 24, 320f, -730f, 290f, 96f);
    }

    private void BuildModal() {
        Image dim = Img("Dim", Overlay, null, DimColor, 0f, 0f, 0f, 0f);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);
        modal = Img("Modal Panel", Overlay, "UI/Panel", null, 0f, 0f, 720f, 920f).rectTransform;
        modalTitle = Label("Modal Title", modal, "", 48, Color.white, 0f, 350f, 640f, 100f);
        modalTitle.fontStyle = FontStyle.Bold;
        modalMessage = Label("Modal Message", modal, "", 26, Muted, 0f, 210f, 620f, 170f);
        ModalStars = NewRect("Mission Stars", modal, 0f, 55f, 620f, 110f);
        modalButtons = NewRect("Modal Buttons", modal, 0f, -140f, 640f, 600f);
    }

    public void Show(RectTransform screen) {
        Menu.gameObject.SetActive(screen == Menu);
        Game.gameObject.SetActive(screen == Game);
        Overlay.gameObject.SetActive(false);
    }

    public void HideModal() { Overlay.gameObject.SetActive(false); }

    public void UpdateHud(string mission, int score, int target, int movesLeft, float progress) {
        Mission.text = mission;
        Score.text = score + " / " + target;
        Moves.text = movesLeft.ToString();
        Moves.color = movesLeft <= 5 ? new Color(1f, 0.45f, 0.4f) : Color.white;
        Progress.fillAmount = Mathf.Clamp01(progress);
    }

    public SpaceMatchTile[,] MakeTiles(SpaceMatchGame owner, Match3Board board) {
        Clear(Grid);
        SpaceMatchTile[,] tiles = new SpaceMatchTile[Match3Board.Size, Match3Board.Size];
        for (int y = 0; y < Match3Board.Size; y++)
            for (int x = 0; x < Match3Board.Size; x++) {
                RectTransform tile = NewRect("Tile " + x + "," + y, Grid, (x - 3.5f) * 117.5f, (y - 3.5f) * 117.5f, 113f, 113f);
                tile.gameObject.AddComponent<Image>();
                RectTransform picture = NewRect("Character Picture", tile, 0f, 0f, 0f, 0f);
                Stretch(picture);
                picture.gameObject.AddComponent<Image>();
                SpaceMatchTile behaviour = tile.gameObject.AddComponent<SpaceMatchTile>();
                behaviour.Initialise(owner, x, y, TileSprite);
                tiles[x, y] = behaviour;
            }
        Refresh(tiles, board);
        return tiles;
    }

    public void Refresh(SpaceMatchTile[,] tiles, Match3Board board) {
        for (int y = 0; y < Match3Board.Size; y++)
            for (int x = 0; x < Match3Board.Size; x++)
                tiles[x, y].SetPiece(Pieces[board.Values[x, y] % Pieces.Length]);
    }

    public void ShowModal(string title, string message, int stars, params (string Label, Action Action, bool Primary)[] buttons) {
        OpenModal(title, message, stars);
        foreach ((string Label, Action Action, bool Primary) item in buttons)
            AddModalButton("Modal Button " + modalButtons.childCount, item.Label, true, item.Primary, item.Action);
        PlaceModalButtons();
    }

    private void OpenModal(string title, string message, int stars) {
        modalTitle.text = title;
        modalMessage.text = message;
        Clear(ModalStars);
        Clear(modalButtons);
        ModalStars.gameObject.SetActive(stars >= 0);
        for (int i = 0; i < 3 && stars >= 0; i++) AddStar(i, stars);
        Overlay.gameObject.SetActive(true);
        Overlay.SetAsLastSibling();
    }

    private void AddStar(int index, int stars) {
        Place((RectTransform)Img("Star " + index, ModalStars, index < stars ? "UI/Star" : "UI/StarEmpty", null, 0f, 0f, 0f, 0f).transform,
            (index - 1) * 120f, 0f, 100f, 100f);
    }

    private void AddModalButton(string name, string label, bool enabled, bool primary, Action action) {
        Button button = Btn(name, modalButtons, label, action, primary ? "UI/Button" : "UI/ButtonSecondary", label.Contains("\n") ? 24 : 30, 0f, 0f, 560f, 104f);
        button.interactable = enabled;
    }

    private void PlaceModalButtons() {
        int count = modalButtons.childCount;
        float total = count * 112f - 8f;
        for (int i = 0; i < count; i++)
            Place((RectTransform)modalButtons.GetChild(i), 0f, total * 0.5f - 52f - i * 112f, Mathf.Min(560f, modal.rect.width - 80f), 104f);
    }

    private Button Btn(string name, Transform parent, string label, Action action, string sprite, int size, float x, float y, float w, float h) {
        Image image = Img(name, parent, sprite, null, x, y, w, h);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        if (label != "") {
            Text text = Label("Label", image.transform, label, size, Color.white, 0f, 0f, w - 20f, h);
            text.fontStyle = FontStyle.Bold;
        }
        return button;
    }

    private Image Img(string name, Transform parent, string sprite, Color? tint, float x, float y, float w, float h) {
        Image image = NewRect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite == null ? null : SpaceArt.Load(sprite);
        image.color = tint ?? Color.white;
        image.raycastTarget = false;
        return image;
    }

    private Text Label(string name, Transform parent, string value, int size, Color color, float x, float y, float w, float h) {
        Text text = NewRect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void AddOutline(Text text) {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.1f, 0.05f, 0.3f, 0.9f);
        outline.effectDistance = new Vector2(5f, -5f);
    }

    private static RectTransform NewRect(string name, Transform parent, float x, float y, float w, float h) {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float w, float h) {
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private static void Stretch(RectTransform rect) {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Clear(Transform parent) {
        for (int i = parent.childCount - 1; i >= 0; i--) {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            child.transform.SetParent(null);
            UnityEngine.Object.Destroy(child);
        }
    }
}
