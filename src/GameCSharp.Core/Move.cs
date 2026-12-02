using System.Drawing;

namespace GameCSharp.Core;

public struct Move(Point from, Point to, Point? captured)
{
    public Point From = from;
    public Point To = to;
    public Point? Captured = captured;
}
