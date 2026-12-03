using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SpaceMatchState { Menu, LevelSelect, Playing, Paused, Won, Lost }

public sealed class SpaceMatchGame : MonoBehaviour {
    public static readonly (string Name, int Target, int Moves)[] Levels = {
        ("First Contact", 1800, 20),
        ("Robot Rescue", 3600, 22),
        ("Galaxy Finale", 5800, 24)
    };

    private SpaceMatchScreen screen;
    private SpaceMatchEffects effects;
    private Match3Board board;
    private SpaceMatchTile[,] tiles;
    private BoardCell? selected, hintA, hintB;
    private int level, score, moves, unlocked = 1;
    private bool busy;

    public Match3Board Board => board;
    public int Score => score;
    public int MovesLeft => moves;
    public SpaceMatchState State { get; private set; }
    public bool IsBusy => busy;
    public bool CanAcceptInput => State == SpaceMatchState.Playing && !busy;
    public Sprite TileSprite => screen.TileSprite;
    public Sprite SelectedTileSprite => screen.SelectedTileSprite;

    private void Awake() {
        Application.targetFrameRate = 120;
        QualitySettings.vSyncCount = 0;
        screen = new SpaceMatchScreen();
        screen.Build(this);
        effects = gameObject.AddComponent<SpaceMatchEffects>();
        effects.Setup(screen.Font);
        unlocked = Mathf.Clamp(PlayerPrefs.GetInt("SpaceMatch.Unlocked", 1), 1, Levels.Length);
        effects.SoundOn = PlayerPrefs.GetInt("SpaceMatch.Sound", 1) == 1;
        screen.ShowSound(effects.SoundOn);
        ShowMenu();
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
    }

    private void Back() {
        if (State == SpaceMatchState.Playing) PauseGame();
        else if (State == SpaceMatchState.Paused) ResumeGame();
        else if (State == SpaceMatchState.Menu || State == SpaceMatchState.LevelSelect) Application.Quit();
    }

    public void ShowMenu() {
        State = SpaceMatchState.Menu;
        selected = null;
        ClearHint();
        screen.RefreshMissions(unlocked);
        screen.Show(screen.Menu);
        effects.Play("Button");
    }

    public void ShowLevelSelect() {
        if (busy) return;
        State = SpaceMatchState.LevelSelect;
        selected = null;
        ClearHint();
        screen.RefreshMissions(unlocked);
        screen.Show(screen.Menu);
        effects.Play("Button");
    }

    public void ToggleSound() {
        effects.SoundOn = !effects.SoundOn;
        PlayerPrefs.SetInt("SpaceMatch.Sound", effects.SoundOn ? 1 : 0);
        PlayerPrefs.Save();
        screen.ShowSound(effects.SoundOn);
        if (effects.SoundOn) effects.Play("Button");
    }

    public void Restart() { StartLevel(level); }

    public void StartLevel(int index, int? seed = null) {
        if (busy) return;
        level = index;
        board = new Match3Board(seed ?? Environment.TickCount + index * 7919);
        score = 0;
        moves = Levels[index].Moves;
        selected = null;
        hintA = null;
        hintB = null;
        State = SpaceMatchState.Playing;
        screen.Show(screen.Game);
        tiles = screen.MakeTiles(this, board);
        screen.UpdateHud(MissionText(), score, Levels[index].Target, moves, 0f);
        effects.Float(screen.Grid, new Vector2(0f, 160f), MissionText(), SpaceMatchEffects.Gold, 56);
        effects.Play("Select");
    }

    public void SelectTile(BoardCell cell) {
        if (!CanAcceptInput) return;
        ClearHint();
        if (selected.HasValue) {
            BoardCell first = selected.Value;
            tiles[first.X, first.Y].SetSelected(false);
            selected = null;
            if (first.Equals(cell)) return;
            if (Match3Board.AreNeighbours(first, cell)) { BeginSwap(first, cell); return; }
        }
        selected = cell;
        tiles[cell.X, cell.Y].SetSelected(true);
        effects.Play("Select");
    }

    public void SwipeTile(BoardCell cell, int dx, int dy) {
        BoardCell target = new BoardCell(cell.X + dx, cell.Y + dy);
        if (!CanAcceptInput || !Match3Board.IsInside(target.X, target.Y)) return;
        if (selected.HasValue) tiles[selected.Value.X, selected.Value.Y].SetSelected(false);
        selected = null;
        ClearHint();
        BeginSwap(cell, target);
    }

    private void BeginSwap(BoardCell a, BoardCell b) {
        busy = true;
        StartCoroutine(SwapRoutine(a, b));
    }

    private IEnumerator SwapRoutine(BoardCell a, BoardCell b) {
        SpaceMatchTile first = tiles[a.X, a.Y];
        SpaceMatchTile second = tiles[b.X, b.Y];
        if (!board.TrySwap(a, b)) {
            effects.Play("Invalid");
            yield return effects.Nudge(first.Rect, second.Rect);
            busy = false;
            yield break;
        }
        moves--;
        screen.UpdateHud(MissionText(), score, Levels[level].Target, moves, (float)score / Levels[level].Target);
        effects.Play("Swap");
        yield return effects.Slide(first.Rect, second.Rect);
        first.MoveTo(b);
        second.MoveTo(a);
        tiles[a.X, a.Y] = second;
        tiles[b.X, b.Y] = first;
        yield return Resolve();
        busy = false;
        if (score >= Levels[level].Target) Complete();
        else if (moves <= 0) Lose();
    }

    private IEnumerator Resolve() {
        for (int combo = 1; ; combo++) {
            HashSet<BoardCell> matches = board.FindMatches();
            if (matches.Count == 0) break;
            int gained = matches.Count * 60 * combo;
            score += gained;
            screen.UpdateHud(MissionText(), score, Levels[level].Target, moves, (float)score / Levels[level].Target);
            effects.MatchBurst(screen.Grid, tiles, board, matches, gained, combo);
            yield return new WaitForSeconds(0.2f);
            board.RemoveMatchesAndRefill(matches);
            screen.Refresh(tiles, board);
            yield return new WaitForSeconds(0.18f);
        }
        if (!board.TryFindPossibleMove(out _, out _)) {
            board.Shuffle();
            screen.Refresh(tiles, board);
            effects.Float(screen.Grid, Vector2.zero, "CREW SHUFFLE!", SpaceMatchEffects.Cyan, 44);
            yield return new WaitForSeconds(0.3f);
        }
    }

    private string MissionText() => "MISSION " + (level + 1) + "\n" + Levels[level].Name;

    private void Complete() {
        State = SpaceMatchState.Won;
        int stars = 1 + (score >= Levels[level].Target * 1.35f ? 1 : 0) + (moves >= Levels[level].Moves / 3 ? 1 : 0);
        unlocked = Mathf.Max(unlocked, Mathf.Min(Levels.Length, level + 2));
        string starKey = "SpaceMatch.Stars." + level;
        PlayerPrefs.SetInt(starKey, Mathf.Max(PlayerPrefs.GetInt(starKey), stars));
        PlayerPrefs.SetInt("SpaceMatch.Unlocked", unlocked);
        PlayerPrefs.Save();
        effects.Play("Win");
        bool next = level < Levels.Length - 1;
        screen.ShowModal(next ? "MISSION COMPLETE!" : "GALAXY SAVED!", score + " points\n" + stars + " of 3 stars", stars,
            (next ? "NEXT MISSION" : "REPLAY", (Action)(() => StartLevel(next ? level + 1 : 0)), true),
            ("MISSION LIST", (Action)ShowLevelSelect, false));
        effects.PopStars(screen.ModalStars);
    }

    private void Lose() {
        State = SpaceMatchState.Lost;
        effects.Play("Lose");
        screen.ShowModal("OUT OF MOVES", "Score " + score + "\nTarget " + Levels[level].Target, -1,
            ("TRY AGAIN", (Action)Restart, true), ("MISSION LIST", (Action)ShowLevelSelect, false));
    }

    public void PauseGame() {
        if (State != SpaceMatchState.Playing || busy) return;
        State = SpaceMatchState.Paused;
        screen.ShowModal("PAUSED", "Take a short space break.", -1,
            ("RESUME", (Action)ResumeGame, true), ("RESTART", (Action)Restart, false), ("MISSION LIST", (Action)ShowLevelSelect, false));
    }

    public void ResumeGame() {
        if (State != SpaceMatchState.Paused) return;
        State = SpaceMatchState.Playing;
        screen.HideModal();
        effects.Play("Button");
    }

    public void ShowHint() {
        if (!CanAcceptInput || !board.TryFindPossibleMove(out BoardCell a, out BoardCell b)) return;
        ClearHint();
        hintA = a;
        hintB = b;
        tiles[a.X, a.Y].SetSelected(true);
        tiles[b.X, b.Y].SetSelected(true);
        effects.Float(screen.Grid, new Vector2(0f, 100f), "TRY THIS PAIR!", SpaceMatchEffects.Cyan, 42);
    }

    private void ClearHint() {
        if (tiles != null && hintA.HasValue) tiles[hintA.Value.X, hintA.Value.Y].SetSelected(false);
        if (tiles != null && hintB.HasValue) tiles[hintB.Value.X, hintB.Value.Y].SetSelected(false);
        hintA = null;
        hintB = null;
    }

    private void OnApplicationPause(bool paused) {
        if (paused) PauseGame();
    }
}
