namespace FalloutTerminal
{
    internal class Program
    {
        static void Main(string[] args)
        {
            TerminalUI.Init();
            try
            {
                BootSequence();
                MainMenu();
            }
            finally
            {
                Console.CursorVisible = true;
                Console.ResetColor();
                Console.Clear();
            }
        }

        private static void BootSequence()
        {
            Console.Clear();
            TerminalUI.SlowLine("ROBCO INDUSTRIES (TM) TERMLINK PROTOCOL", 4);
            TerminalUI.SlowLine("ESTABLISHING UPLINK...", 4);
            Thread.Sleep(250);
            TerminalUI.SlowLine("COPYRIGHT 2075-2077 ROBCO INDUSTRIES", 4);
            TerminalUI.SlowLine("-Server 1-", 4);
            TerminalUI.SlowLine();
            TerminalUI.SlowLine("LOADING SYS!CONFIG...", 4);
            for (int i = 0; i <= 100; i += TerminalUI.Rng.Next(9, 26))
            {
                if (i > 100) i = 100;
                Console.Write($"\r  MEM CHECK: {i,3}% ");
                Console.Write(new string('█', i / 5));
                Thread.Sleep(60);
            }
            Console.WriteLine();
            TerminalUI.SlowLine();
            TerminalUI.SlowLine("PRESS ANY KEY TO CONTINUE", 4);
            TerminalUI.WaitForKey();
        }

        private static void MainMenu()
        {
            while (true)
            {
                Console.CursorVisible = false;
                Console.Clear();
                Console.ForegroundColor = TerminalUI.Foreground;
                Console.WriteLine();
                Console.WriteLine("  WELCOME TO ROBCO INDUSTRIES (TM) TERMLINK");
                Console.WriteLine("  =========================================");
                Console.WriteLine();
                Console.WriteLine("  Select difficulty to begin password override:");
                Console.WriteLine();
                Console.WriteLine("    [1] NOVICE");
                Console.WriteLine("    [2] ADVANCED");
                Console.WriteLine("    [3] EXPERT");
                Console.WriteLine("    [4] MASTER");
                Console.WriteLine();
                Console.WriteLine("    [Q] LOG OUT");
                Console.WriteLine();
                Console.Write("  > ");

                var key = Console.ReadKey(true).Key;
                Difficulty? diff = key switch
                {
                    ConsoleKey.D1 or ConsoleKey.NumPad1 => Difficulty.Novice,
                    ConsoleKey.D2 or ConsoleKey.NumPad2 => Difficulty.Advanced,
                    ConsoleKey.D3 or ConsoleKey.NumPad3 => Difficulty.Expert,
                    ConsoleKey.D4 or ConsoleKey.NumPad4 => Difficulty.Master,
                    _ => null
                };

                if (key == ConsoleKey.Q || key == ConsoleKey.Escape)
                    return;

                if (diff is Difficulty d)
                    PlayRound(d);
            }
        }

        private static void PlayRound(Difficulty difficulty)
        {
            var result = new HackingGame(difficulty).Run();

            int y = Console.WindowHeight - 2;
            try { Console.SetCursorPosition(2, Math.Max(0, y)); } catch { }
            Console.ForegroundColor = TerminalUI.Foreground;

            string msg = result switch
            {
                HackResult.Success   => "  ACCESS GRANTED.  Press any key.",
                HackResult.LockedOut => "  TERMINAL LOCKED.  Press any key.",
                _                    => "  SESSION ENDED.  Press any key."
            };
            Console.Write(msg);
            TerminalUI.WaitForKey();
        }
    }
}
