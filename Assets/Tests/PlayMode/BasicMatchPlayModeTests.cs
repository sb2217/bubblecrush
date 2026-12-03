using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class BasicMatchPlayModeTests
{
    [UnityTest]
    public IEnumerator MenuPlayAndRestartAreTheOnlyButtons()
    {
        BasicMatchGame game = FindGame();
        yield return null;
        Assert.IsFalse(game.IsPlaying);
        Assert.IsNotNull(GameObject.FindGameObjectWithTag("Play"));
        Assert.IsNull(GameObject.FindGameObjectWithTag("Restart"));
        game.StartGame(1234);
        yield return null;
        Assert.IsTrue(game.IsPlaying);
        Assert.IsNotNull(GameObject.FindGameObjectWithTag("Restart"));
        int tiles = 0;
        foreach (Transform child in game.GetComponentsInChildren<Transform>(true))
            if (child.name == "Tile" && child.CompareTag("Tile")) tiles++;
        Assert.AreEqual(64, tiles);
    }

    [UnityTest]
    public IEnumerator ValidTapSwapScoresAndRestartResetsTheLevel()
    {
        BasicMatchGame game = FindGame();
        yield return null;
        game.StartGame(4567);
        yield return null;
        Assert.IsFalse(HasMatch(game.Board.FindMatches()));
        Assert.IsTrue(FindMove(game.Board, out int ax, out int ay, out int bx, out int by));
        game.TapTile(ax, ay);
        game.TapTile(bx, by);
        Assert.Greater(game.Score, 0);
        game.RestartLevel();
        Assert.AreEqual(0, game.Level);
        Assert.AreEqual(0, game.Score);
        Assert.IsFalse(HasMatch(game.Board.FindMatches()));
        yield break;
    }

    [UnityTest]
    public IEnumerator ThreeScoreTargetsAdvanceToTheWinScreen()
    {
        BasicMatchGame game = FindGame();
        yield return null;
        int[] targets = { 600, 1200, 1800 };
        game.StartGame(8910);
        yield return null;
        FieldInfo scoreField = typeof(BasicMatchGame).GetField("score", BindingFlags.Instance | BindingFlags.NonPublic);
        for (int expectedLevel = 0; expectedLevel < targets.Length; expectedLevel++)
        {
            Assert.AreEqual(expectedLevel, game.Level);
            Assert.IsTrue(FindMove(game.Board, out int ax, out int ay, out int bx, out int by));
            scoreField.SetValue(game, targets[expectedLevel] - 60);
            game.TapTile(ax, ay);
            game.TapTile(bx, by);
            if (expectedLevel < 2)
            {
                Assert.AreEqual(expectedLevel + 1, game.Level);
                Assert.AreEqual(0, game.Score);
                Assert.IsTrue(game.IsPlaying);
            }
        }
        Assert.IsFalse(game.IsPlaying);
        Button play = GameObject.FindGameObjectWithTag("Play").GetComponent<Button>();
        Assert.AreEqual("PLAY AGAIN", play.GetComponentInChildren<Text>().text);
        yield break;
    }

    private static BasicMatchGame FindGame()
    {
        BasicMatchGame game = Object.FindAnyObjectByType<BasicMatchGame>();
        if (game == null) game = new GameObject("Test Basic Match Game").AddComponent<BasicMatchGame>();
        return game;
    }

    private static bool FindMove(BasicMatchBoard board, out int ax, out int ay, out int bx, out int by)
    {
        int[,] directions = { { 1, 0 }, { 0, 1 } };
        for (int y = 0; y < BasicMatchBoard.Size; y++)
        {
            for (int x = 0; x < BasicMatchBoard.Size; x++)
            {
                for (int d = 0; d < directions.GetLength(0); d++)
                {
                    int nx = x + directions[d, 0];
                    int ny = y + directions[d, 1];
                    if (nx >= BasicMatchBoard.Size || ny >= BasicMatchBoard.Size) continue;
                    board.Swap(x, y, nx, ny);
                    bool valid = HasMatch(board.FindMatches());
                    board.Swap(x, y, nx, ny);
                    if (!valid) continue;
                    ax = x; ay = y; bx = nx; by = ny;
                    return true;
                }
            }
        }
        ax = ay = bx = by = -1;
        return false;
    }

    private static bool HasMatch(bool[,] matches)
    {
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                if (matches[x, y]) return true;
        return false;
    }
}
