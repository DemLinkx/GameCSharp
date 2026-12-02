using System.Drawing;

namespace GameCSharp.Core;

internal enum DrawReason { Agreement, Repetition, KingMoves }

public sealed class Game
{
    private const int QuietKingMoveLimit = 30; // 15 ходов каждого игрока.
    private readonly Board board = new();
    private readonly Player whitePlayer;
    private readonly Player blackPlayer;
    private readonly Dictionary<string, int> repetitions = [];
    private readonly List<string> history = [];
    private readonly List<Point> currentRoute = [];
    private Player currentPlayer;
    private List<Move> legalMoves = [];
    private int quietKingMoves;

    internal Player CurrentPlayer => currentPlayer;
    internal Player? Winner { get; private set; }
    internal DrawReason? Draw { get; private set; }
    internal bool IsFinished => Winner is not null || Draw is not null;
    internal bool IsCaptureInProgress => currentRoute.Count > 0;
    internal List<string> MoveHistory => new List<string>(history);

    public Game(string whiteName = "Белые", string blackName = "Чёрные")
    {
        whitePlayer = new Player(whiteName, isWhite: true);
        blackPlayer = new Player(blackName, isWhite: false);
        currentPlayer = whitePlayer;
        StartGame();
    }

    public void StartGame()
    {
        board.Initialize();
        currentPlayer = whitePlayer;
        Winner = null;
        Draw = null;
        quietKingMoves = 0;
        currentRoute.Clear();
        history.Clear();
        repetitions.Clear();
        legalMoves = FindLegalMoves();
        RecordPosition();
    }

    public List<Move> GetLegalMoves() => new List<Move>(legalMoves);

    internal Checker? PieceAt(Point point) => board.GetPiece(point.X, point.Y);

    internal bool WasCapturedThisTurn(Point point) => board.WasCaptured(point);

    internal int CountPieces(bool isWhite) => OccupiedCells().Count(cell => cell.Figure.GetColor() == isWhite);

    public bool MakeMove(Point from, Point to)
    {
        foreach (Move move in legalMoves)
        {
            if (move.From != from || move.To != to)
                continue;

            Apply(move);
            return true;
        }

        return false;
    }

    internal bool AgreeDraw()
    {
        if (IsFinished || IsCaptureInProgress)
            return false;

        FinishDraw(DrawReason.Agreement);
        return true;
    }

    private void SwitchPlayer() => currentPlayer = currentPlayer.IsWhite() ? blackPlayer : whitePlayer;

    private void Apply(Move move)
    {
        Checker checker = PieceAt(move.From)!;
        board.MovePiece(move.From, move.To);

        if (currentRoute.Count == 0)
            currentRoute.Add(move.From);
        currentRoute.Add(move.To);

        if (move.Captured is Point captured)
        {
            // Взятые шашки остаются препятствиями до конца серии.
            board.MarkCaptured(captured);
            List<Move> nextCaptures = MovesFor(PieceAt(move.To)!, move.To).Where(step => step.Captured is not null).ToList();
            if (nextCaptures.Count > 0)
            {
                legalMoves = nextCaptures;
                return;
            }

            board.RemoveCapturedPieces();
        }

        bool quietKingMove = checker is King && move.Captured is null;
        quietKingMoves = quietKingMove ? quietKingMoves + 1 : 0;
        if (!quietKingMove)
            repetitions.Clear();

        Player mover = currentPlayer;
        RecordMove(mover, move.Captured is not null);
        SwitchPlayer();
        legalMoves = FindLegalMoves();
        if (legalMoves.Count == 0)
            Winner = mover;
        else if (RecordPosition() == 3)
            FinishDraw(DrawReason.Repetition);
        else if (quietKingMoves == QuietKingMoveLimit)
            FinishDraw(DrawReason.KingMoves);
    }

    private void RecordMove(Player mover, bool isCapture)
    {
        string separator = isCapture ? ":" : "–";
        string route = string.Join(separator, currentRoute.Select(FormatSquare));
        history.Add($"{history.Count + 1}. {mover.GetName()}  {route}");
        currentRoute.Clear();
    }

    private static string FormatSquare(Point point) => $"{(char)('a' + point.X)}{Board.Size - point.Y}";

    private IEnumerable<(Point Cell, Checker Figure)> OccupiedCells()
    {
        for (int y = 0; y < Board.Size; y++)
        for (int x = (y + 1) % 2; x < Board.Size; x += 2)
        {
            if (board.GetPiece(x, y) is Checker checker)
                yield return (new Point(x, y), checker);
        }
    }

    private IEnumerable<Move> MovesFor(Checker checker, Point from) =>
        checker.GetPossibleMoves(board, from).Select(to => new Move(from, to, board.FindJumpedPiece(from, to)));

    private List<Move> FindLegalMoves()
    {
        List<Move> moves = OccupiedCells()
            .Where(cell => cell.Figure.GetColor() == currentPlayer.IsWhite())
            .SelectMany(cell => MovesFor(cell.Figure, cell.Cell)).ToList();
        List<Move> captures = moves.Where(move => move.Captured is not null).ToList();
        return captures.Count == 0 ? moves : captures;
    }

    private int RecordPosition()
    {
        Span<char> key = stackalloc char[Board.Size * Board.Size + 1];
        key.Fill('.');
        key[0] = currentPlayer.IsWhite() ? 'w' : 'b';
        foreach (var (cell, figure) in OccupiedCells())
        {
            char side = figure.GetColor() ? 'w' : 'b';
            key[cell.Y * Board.Size + cell.X + 1] = figure is King ? char.ToUpperInvariant(side) : side;
        }

        string position = new(key);
        int count = repetitions.GetValueOrDefault(position) + 1;
        repetitions[position] = count;
        return count;
    }

    private void FinishDraw(DrawReason reason)
    {
        Draw = reason;
        legalMoves.Clear();
    }
}
