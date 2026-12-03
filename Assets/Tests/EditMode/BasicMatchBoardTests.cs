using NUnit.Framework;
using UnityEngine.TestTools;

public sealed class BasicMatchBoardTests
{
    [Test]
    public void NewBoardsStartWithoutMatches()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            BasicMatchBoard board = new BasicMatchBoard(seed);
            Assert.IsFalse(HasMatch(board.FindMatches()), "Seed " + seed + " started with a match.");
        }
    }

    [Test]
    public void SwapMovesExactlyTwoPieces()
    {
        BasicMatchBoard board = new BasicMatchBoard(5);
        int[,] before = (int[,])board.Pieces.Clone();
        board.Swap(0, 0, 1, 0);
        Assert.AreEqual(before[0, 0], board.Pieces[1, 0]);
        Assert.AreEqual(before[1, 0], board.Pieces[0, 0]);
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                if (x > 1 || y > 0) Assert.AreEqual(before[x, y], board.Pieces[x, y]);
    }

    [Test]
    public void FindsThreeInARowAndThreeInAColumn()
    {
        BasicMatchBoard board = new BasicMatchBoard(2);
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                board.Pieces[x, y] = (x + 2 * y) % BasicMatchBoard.PieceCount;
        board.Pieces[2, 2] = board.Pieces[3, 2] = board.Pieces[4, 2] = 4;
        board.Pieces[1, 5] = board.Pieces[1, 6] = board.Pieces[1, 7] = 5;
        bool[,] matches = board.FindMatches();
        Assert.IsTrue(matches[2, 2] && matches[3, 2] && matches[4, 2]);
        Assert.IsTrue(matches[1, 5] && matches[1, 6] && matches[1, 7]);
    }

    [Test]
    public void ClearAndRefillLeavesEveryCellFilled()
    {
        BasicMatchBoard board = new BasicMatchBoard(3);
        board.Pieces[0, 0] = board.Pieces[1, 0] = board.Pieces[2, 0] = 4;
        bool[,] matches = board.FindMatches();
        Assert.AreEqual(3, board.ClearAndRefill(matches));
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                Assert.IsTrue(board.Pieces[x, y] >= 0 && board.Pieces[x, y] < BasicMatchBoard.PieceCount);
    }

    private static bool HasMatch(bool[,] matches)
    {
        for (int y = 0; y < BasicMatchBoard.Size; y++)
            for (int x = 0; x < BasicMatchBoard.Size; x++)
                if (matches[x, y]) return true;
        return false;
    }
}
