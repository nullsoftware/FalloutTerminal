using System.Text;

namespace FalloutTerminal
{
    /// <summary>
    /// Low-level helpers for the CRT / phosphor look: colours, typewriter output,
    /// and safe beeps (Console.Beep is Windows-only, so it is guarded for the Pi).
    /// </summary>
    internal static class TerminalUI
    {
        public static readonly Random Rng = new();

        public const ConsoleColor Foreground = ConsoleColor.White;
        public const ConsoleColor Dim = ConsoleColor.Gray;
        public const ConsoleColor Background = ConsoleColor.Black;

        public static void Init()
        {
            Console.OutputEncoding = Encoding.UTF8;
            try { Console.Title = "ROBCO Termlink"; } catch { /* no title on Pi TTY */ }
            Console.BackgroundColor = Background;
            Console.ForegroundColor = Foreground;
            Console.Clear();
            Console.CursorVisible = false;
        }

        /// <summary>Prints text one character at a time for that terminal feel.</summary>
        public static void SlowWrite(string text, int msPerChar = 8)
        {
            foreach (char c in text)
            {
                Console.Write(c);
                if (msPerChar > 0 && c != ' ')
                    Thread.Sleep(msPerChar);
            }
        }

        public static void SlowLine(string text = "", int msPerChar = 8)
        {
            SlowWrite(text, msPerChar);
            Console.WriteLine();
        }

        public static void Beep(int frequency = 900, int durationMs = 40)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                    Console.Beep(frequency, durationMs);
                else
                    Console.Write('\a'); // terminal bell on Linux/Pi
            }
            catch { /* headless / unsupported */ }
        }

        public static void ErrorBeep()
        {
            Beep(220, 120);
        }

        /// <summary>Blocks until any key is pressed (key not echoed).</summary>
        public static void WaitForKey()
        {
            while (Console.KeyAvailable) Console.ReadKey(true);
            Console.ReadKey(true);
        }
    }
}
