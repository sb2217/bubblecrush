using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;

public sealed class Match3BoardTests
{
    [Test]
    public void NewBoardHasNoMatchesAndHasAPlayableMove()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            Match3Board board = new Match3Board(seed);
            Assert.IsEmpty(board.FindMatches());
            Assert.IsTrue(board.TryFindPossibleMove(out BoardCell first, out BoardCell second));
            Assert.IsTrue(Match3Board.AreNeighbours(first, second));
        }
    }

    [Test]
    public void InvalidSwapIsRejectedAndBoardIsUnchanged()
    {
        Match3Board board = new Match3Board(12);
        int[,] before = (int[,])board.Values.Clone();
        Assert.IsFalse(board.TrySwap(new BoardCell(0, 0), new BoardCell(2, 2)));
        for (int y = 0; y < Match3Board.Size; y++)
        {
            for (int x = 0; x < Match3Board.Size; x++)
            {
                Assert.AreEqual(before[x, y], board.Values[x, y]);
            }
        }
    }

    [Test]
    public void SwapThatDoesNotMakeAMatchIsRejected()
    {
        Match3Board board = new Match3Board(31);
        for (int y = 0; y < Match3Board.Size; y++)
        {
            for (int x = 0; x < Match3Board.Size; x++)
            {
                board.Values[x, y] = (x + 2 * y) % Match3Board.TypeCount;
            }
        }

        int[,] before = (int[,])board.Values.Clone();
        Assert.IsFalse(board.TrySwap(new BoardCell(0, 0), new BoardCell(1, 0)));
        for (int y = 0; y < Match3Board.Size; y++)
        {
            for (int x = 0; x < Match3Board.Size; x++)
            {
                Assert.AreEqual(before[x, y], board.Values[x, y]);
            }
        }
    }

    [Test]
    public void ValidHintSwapCreatesAMatch()
    {
        Match3Board board = new Match3Board(77);
        Assert.IsTrue(board.TryFindPossibleMove(out BoardCell first, out BoardCell second));
        int[,] before = (int[,])board.Values.Clone();
        Assert.IsTrue(board.TrySwap(first, second));
        Assert.Greater(board.FindMatches().Count, 0);
        Assert.AreEqual(before[first.X, first.Y], board.Values[second.X, second.Y]);
        Assert.AreEqual(before[second.X, second.Y], board.Values[first.X, first.Y]);
    }

    [Test]
    public void ClearingMatchesRefillsEveryCell()
    {
        Match3Board board = new Match3Board(90);
        Assert.IsTrue(board.TryFindPossibleMove(out BoardCell first, out BoardCell second));
        Assert.IsTrue(board.TrySwap(first, second));
        HashSet<BoardCell> matches = board.FindMatches();
        Assert.Greater(matches.Count, 0);
        board.RemoveMatchesAndRefill(matches);

        for (int y = 0; y < Match3Board.Size; y++)
        {
            for (int x = 0; x < Match3Board.Size; x++)
            {
                Assert.IsTrue(board.Values[x, y] >= 0 && board.Values[x, y] < Match3Board.TypeCount);
            }
        }
    }

    [Test]
    public void ShuffleLeavesAStablePlayableBoard()
    {
        Match3Board board = new Match3Board(123);
        board.Shuffle();
        Assert.IsEmpty(board.FindMatches());
        Assert.IsTrue(board.TryFindPossibleMove(out BoardCell first, out BoardCell second));
        Assert.IsTrue(Match3Board.AreNeighbours(first, second));
    }
}
