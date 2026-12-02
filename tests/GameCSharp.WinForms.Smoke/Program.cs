using System.Drawing;
using System.Reflection;

namespace GameCSharp.WinForms.Smoke;

internal static class Program
{
    private const string EmptyHistory = "Здесь появится первый ход.";
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var formType = Assembly.Load("GameCSharp").GetType("GameCSharp.WinForms.GameForm", throwOnError: true)!;
        using var form = (Form)Activator.CreateInstance(formType)!;
        form.Show();
        Application.DoEvents();

        var controls = Descendants(form).ToList();
        var header = controls.OfType<Label>().Single(label => label.Text == "История ходов");
        var history = controls.OfType<RichTextBox>().Single(box => box.AccessibleName == "История ходов");
        var board = controls.Single(control => control.AccessibleName == "Шашечная доска");
        var newGame = controls.OfType<Button>().Single(button => button.Text == "Новая партия");

        CheckSidebar(form, header, history);
        Require(history.Text == EmptyHistory, "The history panel must explain its empty state at startup.");

        ClickSquare(board, 'c', 3);
        Require(history.Text == EmptyHistory, "Selecting a piece must not add a history entry.");
        ClickSquare(board, 'd', 4);
        Require(history.Lines.SequenceEqual(["1. Белые  c3–d4"]), "The first move must appear in the history panel.");

        ClickSquare(board, 'b', 6);
        ClickSquare(board, 'a', 5);
        Require(history.Lines.SequenceEqual(["1. Белые  c3–d4", "2. Чёрные  b6–a5"]),
            "Both moves must appear in order in the history panel.");

        form.Size = form.MinimumSize;
        Application.DoEvents();
        CheckSidebar(form, header, history);

        newGame.PerformClick();
        Application.DoEvents();
        Require(history.Text == EmptyHistory, "Starting a new game must clear the old moves and restore the hint.");
        ClickSquare(board, 'c', 3);
        ClickSquare(board, 'd', 4);
        Require(history.Lines.SequenceEqual(["1. Белые  c3–d4"]), "A new game's history must start at one.");

        Console.WriteLine("WinForms history: visible at startup and minimum size, records board clicks, and resets.");
    }

    private static void ClickSquare(Control board, char file, int rank)
    {
        var type = board.GetType();
        var bounds = (Rectangle)type.GetMethod("BoardBounds", InstancePrivate)!.Invoke(board, null)!;
        int side = bounds.Width / 8;
        Require(side > 0, "The rendered board must have a nonzero cell size.");
        int x = bounds.Left + (file - 'a') * side + side / 2;
        int y = bounds.Top + (8 - rank) * side + side / 2;
        type.GetMethod("OnMouseDown", InstancePrivate)!.Invoke(board,
            [new MouseEventArgs(MouseButtons.Left, 1, x, y, 0)]);
        Application.DoEvents();
    }

    private static void CheckSidebar(Form form, Label header, RichTextBox history)
    {
        foreach (var control in new Control[] { header, history })
        {
            Require(control.Visible && control.ClientSize.Width > 120 && control.ClientSize.Height >= 18,
                "The history header and panel must be visible and have room for text.");
            Require(form.RectangleToScreen(form.ClientRectangle).Contains(control.RectangleToScreen(control.ClientRectangle)),
                "The history header and panel must fit inside the form.");
        }
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control descendant in Descendants(child))
                yield return descendant;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
