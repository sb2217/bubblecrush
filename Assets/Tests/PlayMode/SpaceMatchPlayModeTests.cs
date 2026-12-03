using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class SpaceMatchPlayModeTests
{
    [UnityTest]
    public IEnumerator GameCreatesInterfaceAndStartsMission()
    {
        SpaceMatchGame game = FindGame();
        yield return new WaitUntil(() => !game.IsBusy);
        game.ShowMenu();
        yield return null;
        game.StartLevel(0, 1234);
        yield return null;

        Assert.AreEqual(SpaceMatchState.Playing, game.State);
        Assert.AreEqual(0, game.Score);
        Assert.AreEqual(20, game.MovesLeft);
        Assert.IsNotNull(game.Board);
        Assert.IsEmpty(game.Board.FindMatches());
        Assert.IsTrue(game.Board.TryFindPossibleMove(out BoardCell first, out BoardCell second));

        Image[] images = Object.FindObjectsByType<Image>(FindObjectsSortMode.None);
        int characterPictures = 0;
        foreach (Image image in images)
        {
            if (image.name == "Character Picture")
            {
                characterPictures++;
            }
        }
        Assert.AreEqual(64, characterPictures);
    }

    [UnityTest]
    public IEnumerator TapSelectionThenValidSwapScoresAndUsesOneMove()
    {
        SpaceMatchGame game = FindGame();
        yield return new WaitUntil(() => !game.IsBusy);
        game.ShowMenu();
        yield return null;
        game.StartLevel(0, 4567);
        yield return null;
        Assert.IsTrue(game.Board.TryFindPossibleMove(out BoardCell first, out BoardCell second));

        game.SelectTile(first);
        yield return null;
        game.SelectTile(second);
        yield return new WaitUntil(() => !game.IsBusy);

        Assert.AreEqual(19, game.MovesLeft);
        Assert.Greater(game.Score, 0);
        Assert.IsTrue(game.State == SpaceMatchState.Playing || game.State == SpaceMatchState.Won);
    }

    [UnityTest]
    public IEnumerator PauseAndResumeProtectTheBoard()
    {
        SpaceMatchGame game = FindGame();
        yield return new WaitUntil(() => !game.IsBusy);
        game.ShowMenu();
        yield return null;
        game.StartLevel(1, 8910);
        yield return null;
        game.PauseGame();
        Assert.AreEqual(SpaceMatchState.Paused, game.State);
        Assert.IsFalse(game.CanAcceptInput);
        game.ResumeGame();
        Assert.AreEqual(SpaceMatchState.Playing, game.State);
        Assert.IsTrue(game.CanAcceptInput);
        yield return null;
    }

    [UnityTest]
    public IEnumerator LevelSelectBuildsThreeMissionCards()
    {
        SpaceMatchGame game = FindGame();
        yield return new WaitUntil(() => !game.IsBusy);
        game.ShowMenu();
        yield return null;
        game.ShowLevelSelect();
        yield return null;
        Assert.AreEqual(SpaceMatchState.LevelSelect, game.State);

        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        int missionCards = 0;
        foreach (Button button in buttons)
        {
            if (button.name.StartsWith("Mission "))
            {
                missionCards++;
            }
        }
        Assert.AreEqual(3, missionCards);
    }

    [UnityTest]
    public IEnumerator WinModalShowsTitleButtonsAndStars()
    {
        SpaceMatchGame game = FindGame();
        yield return new WaitUntil(() => !game.IsBusy);
        game.ShowMenu();
        yield return null;
        game.StartLevel(0, 2222);
        yield return null;
        typeof(SpaceMatchGame).GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);
        yield return null;

        Assert.AreEqual(SpaceMatchState.Won, game.State);
        Text title = FindText("Modal Title");
        Assert.IsNotNull(title);
        Assert.AreEqual("MISSION COMPLETE!", title.text);

        int starImages = 0;
        int modalButtons = 0;
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (!button.name.StartsWith("Modal Button")) continue;
            Text label = button.GetComponentInChildren<Text>();
            Assert.IsNotNull(label, button.name + " has no label");
            Assert.IsNotEmpty(label.text, button.name + " label is empty");
            Assert.Greater(label.rectTransform.rect.width, 100f, button.name + " label is too narrow");
            modalButtons++;
        }
        foreach (Image image in Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            if (image.name.StartsWith("Star ")) starImages++;
        Assert.AreEqual(2, modalButtons);
        Assert.AreEqual(3, starImages);
    }

    private static Text FindText(string name)
    {
        foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            if (text.name == name) return text;
        return null;
    }

    private static SpaceMatchGame FindGame()
    {
        SpaceMatchGame game = Object.FindFirstObjectByType<SpaceMatchGame>();
        if (game == null)
        {
            game = new GameObject("Test Space Match Game").AddComponent<SpaceMatchGame>();
        }
        return game;
    }
}
