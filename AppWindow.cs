using System.Drawing;

namespace Pipes;

internal enum WindowMode
{
    Windowed,
    Screensaver,
    Preview,
}

internal sealed class AppWindow : Form
{
    private const int MouseMoveExitThreshold = 8;

    public event Action<int, int>? ClientSizeChangedPx;

    private Point _initialCursorPosition;

    public AppWindow(WindowMode mode = WindowMode.Windowed, IntPtr previewParentHwnd = default)
    {
        switch (mode)
        {
            case WindowMode.Windowed:
                ConfigureWindowed();
                break;
            case WindowMode.Screensaver:
                ConfigureScreensaver();
                break;
            case WindowMode.Preview:
                ConfigurePreview(previewParentHwnd);
                break;
        }

        Resize += OnResize;
    }

    private void ConfigureWindowed()
    {
        Text = "3D Pipes";
        ClientSize = new Size(1280, 800);
        FormBorderStyle = FormBorderStyle.Sizable;
        BackColor = Color.Black;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(320, 240);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };
    }

    private void ConfigureScreensaver()
    {
        Rectangle bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

        Text = "3D Pipes";
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        TopMost = true;
        ShowInTaskbar = false;

        Shown += (_, _) =>
        {
            _initialCursorPosition = Cursor.Position;
            Cursor.Hide();
        };
        FormClosing += (_, _) => Cursor.Show();

        KeyDown += (_, _) => Close();
        MouseDown += (_, _) => Close();
        MouseMove += (_, _) =>
        {
            Point current = Cursor.Position;
            int dx = current.X - _initialCursorPosition.X;
            int dy = current.Y - _initialCursorPosition.Y;
            if (dx * dx + dy * dy > MouseMoveExitThreshold * MouseMoveExitThreshold)
            {
                Close();
            }
        };
    }

    private void ConfigurePreview(IntPtr parentHwnd)
    {
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;

        Load += (_, _) => EmbedInParent(parentHwnd);
    }

    private void EmbedInParent(IntPtr parentHwnd)
    {
        Win32Interop.SetParent(Handle, parentHwnd);

        long style = Win32Interop.GetWindowLongPtr(Handle, Win32Interop.GWL_STYLE).ToInt64();
        style &= ~(long)unchecked((uint)(Win32Interop.WS_POPUP | Win32Interop.WS_CAPTION | Win32Interop.WS_THICKFRAME));
        style |= Win32Interop.WS_CHILD;
        Win32Interop.SetWindowLongPtr(Handle, Win32Interop.GWL_STYLE, new IntPtr(style));

        Win32Interop.GetClientRect(parentHwnd, out Win32Interop.RECT rect);
        Win32Interop.SetWindowPos(Handle, IntPtr.Zero, 0, 0, rect.Width, rect.Height,
            Win32Interop.SWP_NOZORDER | Win32Interop.SWP_NOACTIVATE | Win32Interop.SWP_FRAMECHANGED);
    }

    private void OnResize(object? sender, EventArgs e)
    {
        ClientSizeChangedPx?.Invoke(ClientSize.Width, ClientSize.Height);
    }
}
