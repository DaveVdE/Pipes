using System.Runtime.InteropServices;

namespace Pipes;

internal static class RenderLoop
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public IntPtr Handle;
        public uint Msg;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public System.Drawing.Point Point;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool PeekMessage(out NativeMessage msg, IntPtr hWnd, uint messageFilterMin, uint messageFilterMax, uint flags);

    public static void Run(Form window, Action<float> update)
    {
        var lastTime = DateTime.UtcNow;

        void OnIdle(object? sender, EventArgs e)
        {
            while (!PeekMessage(out _, IntPtr.Zero, 0, 0, 0))
            {
                var now = DateTime.UtcNow;
                float deltaTime = (float)(now - lastTime).TotalSeconds;
                lastTime = now;

                update(deltaTime);
            }
        }

        Application.Idle += OnIdle;
        try
        {
            Application.Run(window);
        }
        finally
        {
            Application.Idle -= OnIdle;
        }
    }
}
