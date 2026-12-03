using System;
using System.Collections.Generic;

public sealed class BasicMatchBoard
{
    public const int Size = 8;
    public const int PieceCount = 6;
    private readonly Random random;
    public int[,] Pieces { get; }

    public BasicMatchBoard(int seed)
    {
        random = new Random(seed);
        Pieces = new int[Size, Size];
        Fill();
    }

    public void Fill()
    {
        do
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    Pieces[x, y] = random.Next(PieceCount);
        } while (HasMatch(FindMatches()));
    }

    public void Swap(int ax, int ay, int bx, int by)
    {
        int piece = Pieces[ax, ay];
        Pieces[ax, ay] = Pieces[bx, by];
        Pieces[bx, by] = piece;
    }

    public bool[,] FindMatches()
    {
        bool[,] matches = new bool[Size, Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size - 2; x++)
            {
                int piece = Pieces[x, y];
                if (Pieces[x + 1, y] == piece && Pieces[x + 2, y] == piece)
                    matches[x, y] = matches[x + 1, y] = matches[x + 2, y] = true;
            }
        }
        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size - 2; y++)
            {
                int piece = Pieces[x, y];
                if (Pieces[x, y + 1] == piece && Pieces[x, y + 2] == piece)
                    matches[x, y] = matches[x, y + 1] = matches[x, y + 2] = true;
            }
        }
        return matches;
    }

    public int ClearAndRefill(bool[,] matches)
    {
        int cleared = 0;
        for (int x = 0; x < Size; x++)
        {
            int writeY = 0;
            for (int y = 0; y < Size; y++)
            {
                if (matches[x, y]) { cleared++; continue; }
                Pieces[x, writeY] = Pieces[x, y];
                writeY++;
            }
            for (; writeY < Size; writeY++)
                Pieces[x, writeY] = random.Next(PieceCount);
        }
        return cleared;
    }

    private bool HasMatch(bool[,] matches)
    {
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (matches[x, y]) return true;
        return false;
    }
}
