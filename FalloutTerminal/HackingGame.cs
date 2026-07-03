using System.Text;

namespace FalloutTerminal
{
    internal enum TokenType { Filler, Word, Bracket }

    internal sealed class Token
    {
        public TokenType Type;
        public string Text = "";
        public bool IsSolution;
        public bool Removed;   // word turned into dots (dud removed)
        public bool Used;      // bracket already spent
        public readonly List<(int col, int row, int x)> Cells = new();
    }

    internal enum HackResult { Success, LockedOut, Quit }

    /// <summary>
    /// The Fallout-style hacking minigame. Renders a two-column memory dump,
    /// lets the player navigate tokens with the arrow keys, and enforces the
    /// classic rules: 4 attempts, likeness feedback, and bracket tricks that
    /// remove duds or replenish attempts.
    /// </summary>
    internal sealed class HackingGame
    {
        // Board geometry (per column).
        private const int Rows = 16;
        private const int Width = 12;
        private const int Columns = 2;
        private const int MaxAttempts = 4;

        // Screen layout.
        private const int MarginLeft = 2;
        private const int AddrWidth = 6;      // e.g. "0xF964"
        private const int ContentTop = 5;
        private const int ColGap = 3;
        private const int LogWidth = 22;

        private static readonly char[] Fillers =
            "!@#$%^&*-_+=?|;:,.\\/'\"".ToCharArray();
        private static readonly (char open, char close)[] BracketPairs =
            { ('(', ')'), ('[', ']'), ('{', '}'), ('<', '>') };

        private readonly char[,,] _chars = new char[Columns, Rows, Width];
        private readonly int[,,] _tokenAt = new int[Columns, Rows, Width];
        private readonly List<Token> _tokens = new();
        private readonly int[] _addresses = new int[Columns * Rows];
        private readonly List<string> _log = new();

        private readonly Difficulty _difficulty;
        private string _solution = "";
        private int _attempts = MaxAttempts;
        private int _cursorRow;
        private int _cursorGCol; // 0 .. Columns*Width-1
        private int _highlightToken = -1;

        public HackingGame(Difficulty difficulty) => _difficulty = difficulty;

        public HackResult Run()
        {
            BuildBoard();
            Console.CursorVisible = false;
            Console.Clear();
            DrawFrame();
            DrawAllContent();
            AddLog("WELCOME TO ROBCO");
            AddLog("INDUSTRIES (TM)");
            AddLog(">SET TERMINAL/INQUIRE");
            RedrawLog();

            MoveCursorToFirstToken();
            UpdateHighlight(force: true);

            while (true)
            {
                var key = Console.ReadKey(true).Key;
                switch (key)
                {
                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.A:
                        _cursorGCol = Math.Max(0, _cursorGCol - 1);
                        break;
                    case ConsoleKey.RightArrow:
                    case ConsoleKey.D:
                        _cursorGCol = Math.Min(Columns * Width - 1, _cursorGCol + 1);
                        break;
                    case ConsoleKey.UpArrow:
                    case ConsoleKey.W:
                        _cursorRow = Math.Max(0, _cursorRow - 1);
                        break;
                    case ConsoleKey.DownArrow:
                    case ConsoleKey.S:
                        _cursorRow = Math.Min(Rows - 1, _cursorRow + 1);
                        break;
                    case ConsoleKey.Enter:
                    case ConsoleKey.Spacebar:
                        var result = Activate();
                        if (result is HackResult r)
                            return Finish(r);
                        break;
                    case ConsoleKey.Escape:
                        return Finish(HackResult.Quit);
                }
                TerminalUI.Beep(1200, 12);
                UpdateHighlight();
            }
        }

        private HackResult Finish(HackResult result)
        {
            Console.CursorVisible = false;
            switch (result)
            {
                case HackResult.Success:
                    AddLog(">Exact match!");
                    AddLog(">Please wait");
                    AddLog(">while system");
                    AddLog(">is accessed.");
                    RedrawLog();
                    TerminalUI.Beep(660, 80);
                    TerminalUI.Beep(880, 120);
                    break;
                case HackResult.LockedOut:
                    AddLog(">TERMINAL");
                    AddLog(">LOCKED");
                    AddLog(">PLEASE CONTACT");
                    AddLog(">AN ADMIN");
                    RedrawLog();
                    TerminalUI.ErrorBeep();
                    break;
            }
            DrawPromptLine("");
            return result;
        }

        // ---------------------------------------------------------------- input

        /// <summary>Returns a HackResult when the round ends, otherwise null.</summary>
        private HackResult? Activate()
        {
            int tid = TokenIdAtCursor();
            if (tid < 0) return null;
            var token = _tokens[tid];

            if (token.Type == TokenType.Word && !token.Removed)
                return GuessWord(token);

            if (token.Type == TokenType.Bracket && !token.Used)
            {
                UseBracket(token);
                return null;
            }

            TerminalUI.ErrorBeep();
            return null;
        }

        private HackResult? GuessWord(Token token)
        {
            string guess = token.Text;
            int likeness = Likeness(guess, _solution);
            AddLog(">" + guess);

            if (token.IsSolution)
            {
                RedrawLog();
                return HackResult.Success;
            }

            _attempts--;
            AddLog(">Entry denied");
            AddLog(">Likeness=" + likeness);
            RedrawLog();
            DrawAttempts();
            TerminalUI.ErrorBeep();

            if (_attempts <= 0)
                return HackResult.LockedOut;

            return null;
        }

        private void UseBracket(Token token)
        {
            token.Used = true;
            BlankCells(token.Cells, '.');
            token.Type = TokenType.Filler;

            AddLog(">" + token.Text);

            // Replenish is the rarer, prized outcome; otherwise remove a dud.
            var duds = _tokens.Where(t => t.Type == TokenType.Word && !t.Removed && !t.IsSolution).ToList();
            bool canReplenish = _attempts < MaxAttempts;
            bool replenish = canReplenish && (duds.Count == 0 || TerminalUI.Rng.NextDouble() < 0.22);

            if (replenish)
            {
                _attempts = MaxAttempts;
                AddLog(">Allowance");
                AddLog(">replenished.");
                DrawAttempts();
                TerminalUI.Beep(700, 60);
            }
            else if (duds.Count > 0)
            {
                var dud = duds[TerminalUI.Rng.Next(duds.Count)];
                dud.Removed = true;
                BlankCells(dud.Cells, '.');
                AddLog(">Dud removed.");
                TerminalUI.Beep(500, 60);
            }
            else
            {
                AddLog(">No effect.");
            }
            RedrawLog();
            UpdateHighlight(force: true);
        }

        private static int Likeness(string a, string b)
        {
            int n = Math.Min(a.Length, b.Length);
            int count = 0;
            for (int i = 0; i < n; i++)
                if (a[i] == b[i]) count++;
            return count;
        }

        // ------------------------------------------------------------ highlight

        private void MoveCursorToFirstToken()
        {
            for (int col = 0; col < Columns; col++)
                for (int row = 0; row < Rows; row++)
                    for (int x = 0; x < Width; x++)
                    {
                        var t = _tokens[_tokenAt[col, row, x]];
                        if (t.Type == TokenType.Word)
                        {
                            _cursorRow = row;
                            _cursorGCol = col * Width + x;
                            return;
                        }
                    }
        }

        private (int col, int x) ResolveCursor()
        {
            int col = _cursorGCol / Width;
            int x = _cursorGCol % Width;
            return (col, x);
        }

        private int TokenIdAtCursor()
        {
            var (col, x) = ResolveCursor();
            return _tokenAt[col, _cursorRow, x];
        }

        private void UpdateHighlight(bool force = false)
        {
            int tid = TokenIdAtCursor();
            if (!force && tid == _highlightToken) return;

            if (_highlightToken >= 0)
                PaintToken(_tokens[_highlightToken], highlighted: false);

            _highlightToken = tid;
            PaintToken(_tokens[tid], highlighted: true);

            var token = _tokens[tid];
            string prompt = token.Type == TokenType.Filler ? token.Text : token.Text;
            DrawPromptLine(prompt);
        }

        private void PaintToken(Token token, bool highlighted)
        {
            SetColors(highlighted);
            foreach (var (col, row, x) in token.Cells)
            {
                var (sx, sy) = CellScreenPos(col, row, x);
                Console.SetCursorPosition(sx, sy);
                Console.Write(_chars[col, row, x]);
            }
            ResetColors();
        }

        // -------------------------------------------------------------- drawing

        private void DrawFrame()
        {
            ResetColors();
            Console.SetCursorPosition(MarginLeft, 0);
            Console.Write("ROBCO INDUSTRIES (TM) TERMLINK PROTOCOL");
            Console.SetCursorPosition(MarginLeft, 1);
            Console.Write("ENTER PASSWORD NOW");
            DrawAttempts();
        }

        private void DrawAttempts()
        {
            ResetColors();
            Console.SetCursorPosition(MarginLeft, 3);
            var sb = new StringBuilder();
            sb.Append(_attempts).Append(" ATTEMPT(S) LEFT: ");
            for (int i = 0; i < MaxAttempts; i++)
                sb.Append(i < _attempts ? "█ " : "  ");
            Console.Write(sb.ToString().PadRight(40));
        }

        private void DrawAllContent()
        {
            ResetColors();
            for (int col = 0; col < Columns; col++)
                for (int row = 0; row < Rows; row++)
                {
                    // Address.
                    var (sx, sy) = CellScreenPos(col, row, 0);
                    Console.SetCursorPosition(sx - (AddrWidth + 1), sy);
                    Console.ForegroundColor = TerminalUI.Dim;
                    Console.Write("0x" + _addresses[col * Rows + row].ToString("X4") + " ");
                    Console.ForegroundColor = TerminalUI.Foreground;

                    for (int x = 0; x < Width; x++)
                        Console.Write(_chars[col, row, x]);
                }
            ResetColors();
        }

        private void BlankCells(List<(int col, int row, int x)> cells, char fill)
        {
            ResetColors();
            foreach (var (col, row, x) in cells)
            {
                _chars[col, row, x] = fill;
                var (sx, sy) = CellScreenPos(col, row, x);
                Console.SetCursorPosition(sx, sy);
                Console.Write(fill);
            }
        }

        private void AddLog(string line) => _log.Add(line);

        private void RedrawLog()
        {
            ResetColors();
            int logX = MarginLeft + 2 * (AddrWidth + 1 + Width) + 2 * ColGap;
            int shown = Math.Min(Rows, _log.Count);
            for (int i = 0; i < Rows; i++)
            {
                Console.SetCursorPosition(logX, ContentTop + i);
                Console.Write(new string(' ', LogWidth));
            }
            for (int i = 0; i < shown; i++)
            {
                string line = _log[_log.Count - shown + i];
                if (line.Length > LogWidth) line = line.Substring(0, LogWidth);
                Console.SetCursorPosition(logX, ContentTop + (Rows - shown) + i);
                Console.Write(line);
            }
        }

        private void DrawPromptLine(string tokenText)
        {
            ResetColors();
            int y = ContentTop + Rows + 1;
            Console.SetCursorPosition(MarginLeft, y);
            string line = ">" + tokenText + "█";
            Console.Write(line.PadRight(Width + 6));
        }

        private static (int x, int y) CellScreenPos(int col, int row, int x)
        {
            int blockWidth = AddrWidth + 1 + Width;
            int blockX = MarginLeft + col * (blockWidth + ColGap);
            int contentX = blockX + AddrWidth + 1 + x;
            return (contentX, ContentTop + row);
        }

        private static void SetColors(bool highlighted)
        {
            if (highlighted)
            {
                Console.BackgroundColor = TerminalUI.Foreground;
                Console.ForegroundColor = TerminalUI.Background;
            }
            else
            {
                ResetColors();
            }
        }

        private static void ResetColors()
        {
            Console.BackgroundColor = TerminalUI.Background;
            Console.ForegroundColor = TerminalUI.Foreground;
        }

        // ---------------------------------------------------------- board build

        private void BuildBoard()
        {
            // Random contiguous memory addresses.
            int addr = 0xF000 + TerminalUI.Rng.Next(0x0400);
            for (int i = 0; i < _addresses.Length; i++)
            {
                _addresses[i] = addr & 0xFFFF;
                addr += Width;
            }

            // Fill everything with junk first.
            for (int col = 0; col < Columns; col++)
                for (int row = 0; row < Rows; row++)
                    for (int x = 0; x < Width; x++)
                        _chars[col, row, x] = Fillers[TerminalUI.Rng.Next(Fillers.Length)];

            // Place the candidate words.
            var (_, _, wordCount) = WordBank.Profile(_difficulty);
            var words = WordBank.Pick(_difficulty, wordCount);
            _solution = words[TerminalUI.Rng.Next(words.Count)];

            var placed = new List<(string word, int col, int row, int x)>();
            foreach (var word in words)
            {
                if (TryPlace(word, placed, out var pos))
                    placed.Add((word, pos.col, pos.row, pos.x));
            }
            // Guarantee the solution is on the board.
            if (!placed.Any(p => p.word == _solution))
            {
                _solution = placed.Count > 0 ? placed[0].word : words[0];
            }

            BuildTokens(placed);
        }

        private bool TryPlace(string word, List<(string word, int col, int row, int x)> placed, out (int col, int row, int x) pos)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int col = TerminalUI.Rng.Next(Columns);
                int row = TerminalUI.Rng.Next(Rows);
                if (word.Length > Width) break;
                int x = TerminalUI.Rng.Next(Width - word.Length + 1);

                if (RowIsFree(placed, col, row, x, word.Length))
                {
                    for (int i = 0; i < word.Length; i++)
                        _chars[col, row, x + i] = word[i];
                    pos = (col, row, x);
                    return true;
                }
            }
            pos = default;
            return false;
        }

        /// <summary>
        /// A slot is free if no already-placed word overlaps it, keeping a
        /// one-character gap so adjacent words never merge into one token.
        /// </summary>
        private static bool RowIsFree(List<(string word, int col, int row, int x)> placed, int col, int row, int x, int len)
        {
            int start = x - 1;
            int end = x + len; // inclusive gap on both sides
            foreach (var p in placed)
            {
                if (p.col != col || p.row != row) continue;
                int pStart = p.x;
                int pEnd = p.x + p.word.Length - 1;
                if (!(end < pStart || start > pEnd))
                    return false;
            }
            return true;
        }

        private void BuildTokens(List<(string word, int col, int row, int x)> placed)
        {
            // Mark which cells belong to a word.
            var wordCell = new int[Columns, Rows, Width];
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < Rows; r++)
                    for (int x = 0; x < Width; x++)
                        wordCell[c, r, x] = -1;

            foreach (var p in placed)
            {
                var token = new Token
                {
                    Type = TokenType.Word,
                    Text = p.word,
                    IsSolution = p.word == _solution
                };
                int id = _tokens.Count;
                _tokens.Add(token);
                for (int i = 0; i < p.word.Length; i++)
                {
                    wordCell[p.col, p.row, p.x + i] = id;
                    token.Cells.Add((p.col, p.row, p.x + i));
                }
            }

            // Now walk each column-row: assign word tokens, detect bracket pairs,
            // and give every remaining cell its own filler token.
            for (int col = 0; col < Columns; col++)
                for (int row = 0; row < Rows; row++)
                {
                    int x = 0;
                    while (x < Width)
                    {
                        int wid = wordCell[col, row, x];
                        if (wid >= 0)
                        {
                            var t = _tokens[wid];
                            int len = t.Text.Length;
                            for (int i = 0; i < len; i++)
                                _tokenAt[col, row, x + i] = wid;
                            x += len;
                            continue;
                        }

                        // Try a bracket sequence starting here.
                        int bracketEnd = TryBracket(wordCell, col, row, x);
                        if (bracketEnd > x)
                        {
                            var bt = new Token { Type = TokenType.Bracket };
                            int bid = _tokens.Count;
                            _tokens.Add(bt);
                            var sb = new StringBuilder();
                            for (int i = x; i <= bracketEnd; i++)
                            {
                                _tokenAt[col, row, i] = bid;
                                bt.Cells.Add((col, row, i));
                                sb.Append(_chars[col, row, i]);
                            }
                            bt.Text = sb.ToString();
                            x = bracketEnd + 1;
                            continue;
                        }

                        // Plain filler: one selectable-but-inert cell.
                        var ft = new Token { Type = TokenType.Filler, Text = _chars[col, row, x].ToString() };
                        int fid = _tokens.Count;
                        _tokens.Add(ft);
                        ft.Cells.Add((col, row, x));
                        _tokenAt[col, row, x] = fid;
                        x++;
                    }
                }
        }

        /// <summary>
        /// If an opening bracket at (col,row,x) has a matching closing bracket
        /// later in the same row with no letters between them, returns the index
        /// of that closer; otherwise returns x (no sequence).
        /// </summary>
        private int TryBracket(int[,,] wordCell, int col, int row, int x)
        {
            char c = _chars[col, row, x];
            char close = '\0';
            foreach (var pair in BracketPairs)
                if (pair.open == c) { close = pair.close; break; }
            if (close == '\0') return x;

            for (int j = x + 1; j < Width; j++)
            {
                if (wordCell[col, row, j] >= 0) return x; // a word breaks the run
                if (_chars[col, row, j] == close) return j;
            }
            return x;
        }
    }
}
