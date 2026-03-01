using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TicTacToeLab
{
    public partial class MainWindow : Window
    {
        private char[] board = new char[9];
        private char currentPlayer = 'X';
        private bool isGameActive = false;
        private bool isPvE = false;
        private bool isHardMode = false;

        // Счётчик побед
        private int scoreX = 0;
        private int scoreO = 0;

        // Кастомные символы
        private string currentSymbolX = "X";
        private string currentSymbolO = "O";

        private Button[] cells;

        public MainWindow()
        {
            InitializeComponent();
            cells = new Button[] { Cell0, Cell1, Cell2, Cell3, Cell4, Cell5, Cell6, Cell7, Cell8 };

            // Подписка на события
            ModeCombo.SelectionChanged += ModeCombo_SelectionChanged;
            DifficultyCombo.SelectionChanged += (s, e) => {
                isHardMode = DifficultyCombo.SelectedIndex == 1;
            };

            // Обработка выбора символов
            SymbolX.SelectionChanged += (s, e) => {
                if (SymbolX.SelectedItem is ComboBoxItem item)
                    currentSymbolX = item.Content.ToString();
            };

            SymbolO.SelectionChanged += (s, e) => {
                if (SymbolO.SelectedItem is ComboBoxItem item)
                    currentSymbolO = item.Content.ToString();
            };

            InitGame();
        }

        private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            isPvE = ModeCombo.SelectedIndex == 1;
            if (DifficultyPanel != null)
            {
                DifficultyPanel.Visibility = isPvE ? Visibility.Visible : Visibility.Collapsed;
            }
            InitGame();
        }

        private void InitGame()
        {
            for (int i = 0; i < 9; i++) board[i] = '\0';
            currentPlayer = 'X';
            isGameActive = true;

            StatusText.Text = "Ходит: X";
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
            GameOverOverlay.Visibility = Visibility.Collapsed;

            foreach (var btn in cells)
            {
                btn.Content = "";
                btn.IsEnabled = true;
                var border = FindVisualChild<Border>(btn);
                if (border != null)
                    border.Background = new SolidColorBrush(Color.FromRgb(43, 43, 64));
            }
        }

        private void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (!isGameActive) return;
            Button btn = sender as Button;
            int index = int.Parse(btn.Tag.ToString());

            if (board[index] != '\0') return;

            MakeMove(index, currentPlayer);

            if (isGameActive && isPvE && currentPlayer == 'O')
            {
                SetBoardEnabled(false);
                System.Threading.Thread.Sleep(300);
                Dispatcher.Invoke(() => {
                    ComputerMove();
                    SetBoardEnabled(true);
                });
            }
        }

        private void SetBoardEnabled(bool enabled)
        {
            foreach (var btn in cells) btn.IsEnabled = enabled;
        }

        private void MakeMove(int index, char player)
        {
            board[index] = player;

            // Используем кастомные символы
            string symbol = (player == 'X') ? currentSymbolX : currentSymbolO;
            cells[index].Content = symbol;

            cells[index].Foreground = player == 'X' ?
                new SolidColorBrush(Color.FromRgb(255, 121, 198)) :
                new SolidColorBrush(Color.FromRgb(139, 233, 253));

            cells[index].IsEnabled = false;

            var border = FindVisualChild<Border>(cells[index]);
            if (border != null)
            {
                border.Background = new SolidColorBrush(Color.FromRgb(30, 30, 50));
            }

            int[] winningLine = CheckWin(player);
            if (winningLine != null)
            {
                EndGame(player, winningLine);
                return;
            }

            if (CheckDraw())
            {
                StatusText.Text = "Ничья!";
                GameOverOverlay.Visibility = Visibility.Visible;
                WinnerText.Text = "НИЧЬЯ!";
                WinnerText.Foreground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                isGameActive = false;
                return;
            }

            currentPlayer = (currentPlayer == 'X') ? 'O' : 'X';
            StatusText.Text = $"Ходит: {currentPlayer}";
        }

        private void EndGame(char winner, int[] line)
        {
            isGameActive = false;
            StatusText.Text = $"Победил: {winner}";

            foreach (int i in line)
            {
                var border = FindVisualChild<Border>(cells[i]);
                if (border != null)
                {
                    border.Background = new SolidColorBrush(Color.FromRgb(50, 205, 50));
                    cells[i].Foreground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                }
            }

            GameOverOverlay.Visibility = Visibility.Visible;
            WinnerText.Text = $"ПОБЕДИЛ {winner}!";
            WinnerText.Foreground = winner == 'X' ?
                new SolidColorBrush(Color.FromRgb(255, 121, 198)) :
                new SolidColorBrush(Color.FromRgb(139, 233, 253));

            // Обновляем счётчик
            UpdateScore(winner);
        }

        private void UpdateScore(char winner)
        {
            if (winner == 'X')
            {
                scoreX++;
                ScoreX.Text = scoreX.ToString();
            }
            else
            {
                scoreO++;
                ScoreO.Text = scoreO.ToString();
            }
        }

        private void ComputerMove()
        {
            if (!isGameActive) return;
            int moveIndex = isHardMode ? GetBestMove() : GetRandomMove();
            MakeMove(moveIndex, 'O');
        }

        private int GetRandomMove()
        {
            Random rand = new Random();
            int move;
            do
            {
                move = rand.Next(0, 9);
            } while (board[move] != '\0');
            return move;
        }

        private int GetBestMove()
        {
            int bestScore = int.MinValue;
            int move = -1;
            for (int i = 0; i < 9; i++)
            {
                if (board[i] == '\0')
                {
                    board[i] = 'O';
                    int score = Minimax(board, 0, false);
                    board[i] = '\0';
                    if (score > bestScore)
                    {
                        bestScore = score;
                        move = i;
                    }
                }
            }
            return move;
        }

        private int Minimax(char[] board, int depth, bool isMaximizing)
        {
            if (CheckWinState('O') != null) return 10 - depth;
            if (CheckWinState('X') != null) return depth - 10;
            if (CheckDrawState()) return 0;

            if (isMaximizing)
            {
                int bestScore = int.MinValue;
                for (int i = 0; i < 9; i++)
                {
                    if (board[i] == '\0')
                    {
                        board[i] = 'O';
                        int score = Minimax(board, depth + 1, false);
                        board[i] = '\0';
                        bestScore = Math.Max(score, bestScore);
                    }
                }
                return bestScore;
            }
            else
            {
                int bestScore = int.MaxValue;
                for (int i = 0; i < 9; i++)
                {
                    if (board[i] == '\0')
                    {
                        board[i] = 'X';
                        int score = Minimax(board, depth + 1, true);
                        board[i] = '\0';
                        bestScore = Math.Min(score, bestScore);
                    }
                }
                return bestScore;
            }
        }

        private int[] CheckWin(char player) => CheckWinState(player);

        private int[] CheckWinState(char player)
        {
            int[,] wins = { { 0, 1, 2 }, { 3, 4, 5 }, { 6, 7, 8 }, { 0, 3, 6 }, { 1, 4, 7 }, { 2, 5, 8 }, { 0, 4, 8 }, { 2, 4, 6 } };
            for (int i = 0; i < 8; i++)
            {
                if (board[wins[i, 0]] == player && board[wins[i, 1]] == player && board[wins[i, 2]] == player)
                    return new int[] { wins[i, 0], wins[i, 1], wins[i, 2] };
            }
            return null;
        }

        private bool CheckDraw() => CheckDrawState();
        private bool CheckDrawState()
        {
            foreach (char c in board) if (c == '\0') return false;
            return true;
        }

        private void Restart_Click(object sender, RoutedEventArgs e) => InitGame();

        private T FindVisualChild<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj != null)
            {
                for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(depObj); i++)
                {
                    DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(depObj, i);
                    if (child is T) return (T)child;
                    T childOfChild = FindVisualChild<T>(child);
                    if (childOfChild != null) return childOfChild;
                }
            }
            return null;
        }
    }
}