using System;
using System.Collections.Generic;

public readonly struct BoardCell : IEquatable<BoardCell>
{
    public readonly int X, Y;

    public BoardCell(int x, int y) { X = x; Y = y; }

    public bool Equals(BoardCell other) => X == other.X && Y == other.Y;

    public override int GetHashCode() => X * 31 + Y;
}

public sealed class Match3Board
{
    public const int Size = 8;
    public const int TypeCount = 6;

    private readonly Random random;
    public int[,] Values { get; private set; }

    public Match3Board(int seed)
    {
        random = new Random(seed);
        Values = new int[Size, Size];
        FillWithoutMatches();
    }

    public static bool IsInside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;

    public static bool AreNeighbours(BoardCell a, BoardCell b)
        => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

    public HashSet<BoardCell> FindMatches()
    {
        HashSet<BoardCell> matches = new HashSet<BoardCell>();
        for (int y = 0; y < Size; y++)
        {
            int run = 1;
            for (int x = 1; x <= Size; x++)
            {
                if (x < Size && Values[x, y] == Values[x - 1, y]) { run++; continue; }
                if (run >= 3 && Values[x - 1, y] >= 0)
                    for (int k = x - run; k < x; k++) matches.Add(new BoardCell(k, y));
                run = 1;
            }
        }
        for (int x = 0; x < Size; x++)
        {
            int run = 1;
            for (int y = 1; y <= Size; y++)
            {
                if (y < Size && Values[x, y] == Values[x, y - 1]) { run++; continue; }
                if (run >= 3 && Values[x, y - 1] >= 0)
                    for (int k = y - run; k < y; k++) matches.Add(new BoardCell(x, k));
                run = 1;
            }
        }
        return matches;
    }

    public bool TrySwap(BoardCell a, BoardCell b)
    {
        if (!IsInside(a.X, a.Y) || !IsInside(b.X, b.Y) || !AreNeighbours(a, b)) return false;
        Swap(a, b);
        if (FindMatches().Count > 0) return true;
        Swap(a, b);
        return false;
    }

    public void RemoveMatchesAndRefill(HashSet<BoardCell> matches)
    {
        foreach (BoardCell cell in matches) Values[cell.X, cell.Y] = -1;
        for (int x = 0; x < Size; x++)
        {
            int write = 0;
            for (int y = 0; y < Size; y++)
                if (Values[x, y] >= 0) Values[x, write++] = Values[x, y];
            while (write < Size) Values[x, write++] = random.Next(TypeCount);
        }
    }

    public bool TryFindPossibleMove(out BoardCell first, out BoardCell second)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                BoardCell cell = new BoardCell(x, y);
                if (HasMatchAfterSwap(cell, new BoardCell(x + 1, y), out BoardCell other) ||
                    HasMatchAfterSwap(cell, new BoardCell(x, y + 1), out other))
                {
                    first = cell;
                    second = other;
                    return true;
                }
            }
        }
        first = default;
        second = default;
        return false;
    }

    private bool HasMatchAfterSwap(BoardCell a, BoardCell b, out BoardCell found)
    {
        found = b;
        if (!IsInside(b.X, b.Y)) return false;
        Swap(a, b);
        bool match = FindMatches().Count > 0;
        Swap(a, b);
        return match;
    }

    public void Shuffle()
    {
        int[] pieces = new int[Size * Size];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = Values[i % Size, i / Size];
        for (int attempt = 0; attempt < 250; attempt++)
        {
            for (int i = pieces.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
            }
            for (int i = 0; i < pieces.Length; i++) Values[i % Size, i / Size] = pieces[i];
            if (FindMatches().Count == 0 && TryFindPossibleMove(out _, out _)) return;
        }
        FillWithoutMatches();
    }

    private void FillWithoutMatches()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    List<int> choices = new List<int>(TypeCount);
                    for (int type = 0; type < TypeCount; type++)
                    {
                        bool across = x >= 2 && Values[x - 1, y] == type && Values[x - 2, y] == type;
                        bool down = y >= 2 && Values[x, y - 1] == type && Values[x, y - 2] == type;
                        if (!across && !down) choices.Add(type);
                    }
                    Values[x, y] = choices[random.Next(choices.Count)];
                }
            }
            if (TryFindPossibleMove(out _, out _)) return;
        }
        throw new InvalidOperationException("No playable board.");
    }

    private void Swap(BoardCell a, BoardCell b)
        => (Values[a.X, a.Y], Values[b.X, b.Y]) = (Values[b.X, b.Y], Values[a.X, a.Y]);
}
