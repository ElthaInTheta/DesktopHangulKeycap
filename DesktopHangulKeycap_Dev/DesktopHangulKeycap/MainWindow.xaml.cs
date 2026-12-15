using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.ComponentModel;

namespace KoreanKeyboardMonitor
{
    public partial class MainWindow : Window
    {
        // Windowsのキーボードフックに関する定数
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private bool _isExiting = false;

        // キーボードフックを保持する変数
        private IntPtr _hookID = IntPtr.Zero;
        private LowLevelKeyboardProc _proc;

        // 入力言語を定期的に確認するタイマー
        private DispatcherTimer _languageTimer;

        // 画面上のキーと実際のキー入力を対応させる
        private Dictionary<Key, Button> _keyButtons;

        // Shiftキーが押されているかどうか
        private bool _isShiftPressed = false;

        // 通常時のハングル文字
        private Dictionary<Key, string> _normalHangul;

        // Shift押下時のハングル文字
        private Dictionary<Key, string> _shiftHangul;

        // キーの通常時と押下時の色
        private readonly Brush _normalBrush =
            new SolidColorBrush(Color.FromRgb(52, 59, 72));

        private readonly Brush _pressedBrush =
            new SolidColorBrush(Color.FromRgb(40, 150, 220));

        // コンストラクタ
        public MainWindow()
        {
            InitializeComponent();

            // キーと画面上のボタンを対応させる
            _keyButtons = new Dictionary<Key, Button>
            {
                [Key.Q] = KeyQ,
                [Key.W] = KeyW,
                [Key.E] = KeyE,
                [Key.R] = KeyR,
                [Key.T] = KeyT,
                [Key.Y] = KeyY,
                [Key.U] = KeyU,
                [Key.I] = KeyI,
                [Key.O] = KeyO,
                [Key.P] = KeyP,

                [Key.A] = KeyA,
                [Key.S] = KeyS,
                [Key.D] = KeyD,
                [Key.F] = KeyF,
                [Key.G] = KeyG,
                [Key.H] = KeyH,
                [Key.J] = KeyJ,
                [Key.K] = KeyK,
                [Key.L] = KeyL,

                [Key.Z] = KeyZ,
                [Key.X] = KeyX,
                [Key.C] = KeyC,
                [Key.V] = KeyV,
                [Key.B] = KeyB,
                [Key.N] = KeyN,
                [Key.M] = KeyM
            };

            // 通常時のハングル文字
            _normalHangul = new Dictionary<Key, string>
            {
                [Key.Q] = "ㅂ",
                [Key.W] = "ㅈ",
                [Key.E] = "ㄷ",
                [Key.R] = "ㄱ",
                [Key.T] = "ㅅ",
                [Key.Y] = "ㅛ",
                [Key.U] = "ㅕ",
                [Key.I] = "ㅑ",
                [Key.O] = "ㅐ",
                [Key.P] = "ㅔ",

                [Key.A] = "ㅁ",
                [Key.S] = "ㄴ",
                [Key.D] = "ㅇ",
                [Key.F] = "ㄹ",
                [Key.G] = "ㅎ",
                [Key.H] = "ㅗ",
                [Key.J] = "ㅓ",
                [Key.K] = "ㅏ",
                [Key.L] = "ㅣ",

                [Key.Z] = "ㅋ",
                [Key.X] = "ㅌ",
                [Key.C] = "ㅊ",
                [Key.V] = "ㅍ",
                [Key.B] = "ㅠ",
                [Key.N] = "ㅜ",
                [Key.M] = "ㅡ"
            };

            // Shift押下時に変化する文字
            _shiftHangul = new Dictionary<Key, string>
            {
                [Key.Q] = "ㅃ",
                [Key.W] = "ㅉ",
                [Key.E] = "ㄸ",
                [Key.R] = "ㄲ",
                [Key.T] = "ㅆ",
                [Key.O] = "ㅒ",
                [Key.P] = "ㅖ"
            };

            // キーボードフックを設定
            _proc = HookCallback;
            _hookID = SetHook(_proc);

        // 0.3秒ごとに入力言語を確認する
            _languageTimer = new DispatcherTimer();
            _languageTimer.Interval = TimeSpan.FromMilliseconds(300);
            _languageTimer.Tick += CheckKeyboardLanguage;
            _languageTimer.Start();
        }


        // 現在の入力言語を確認する
        private void CheckKeyboardLanguage(object sender, EventArgs e)
        {
            // 現在操作しているウィンドウを取得
            IntPtr foregroundWindow = GetForegroundWindow();

            // そのウィンドウのスレッドIDを取得
            uint threadId = GetWindowThreadProcessId(
                foregroundWindow, IntPtr.Zero);

            // スレッドのキーボードレイアウトを取得
            IntPtr keyboardLayout = GetKeyboardLayout(threadId);

            // 言語IDを取得
            int languageId = (int)(keyboardLayout.ToInt64() & 0xFFFF);

            // 韓国語なら表示、それ以外なら非表示
            if (languageId == 0x0412)
            {
                if (!IsVisible)
                    Show();
            }
            else
            {
                if (IsVisible)
                    Hide();
            }
        }

        // ウィンドウを閉じようとしたとき
        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                Hide();
            }

            base.OnClosing(e);
        }

        // タスクトレイアイコンをダブルクリックしたとき
        private void NotifyIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            Show();
        }

        // ウィンドウを表示
        private void ShowMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Show();
        }

        // ウィンドウを非表示
        private void HideMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Hide();
        }

        // タスクトレイの「終了」を選んだとき
        private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
        {
            _isExiting = true;
            Close();
        }

        // Shiftの状態に応じてキーボードの文字を更新する
        private void UpdateKeyboardLabels()
        {
            foreach (var item in _keyButtons)
            {
                Key key = item.Key;
                Button button = item.Value;

                string hangul = _normalHangul[key];

                // Shiftが押されていて、対応する文字があれば変更
                if (_isShiftPressed &&
                    _shiftHangul.TryGetValue(key, out string shifted))
                {
                    hangul = shifted;
                }

                // ボタンの表示を更新
                button.Content = $"{key}\n{hangul}";
            }
        }

        // 透明度スライダーの値が変更されたとき
        private void OpacitySlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            // 初期化前なら何もしない
            if (OpacityText == null)
                return;

            // ウィンドウ全体の透明度を変更
            this.Opacity = e.NewValue / 100.0;

            // 透明度の数値を表示
            OpacityText.Text = $"{(int)e.NewValue}%";
        }

        // サイズスライダーの値が変更されたとき
        private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            double newWidth = e.NewValue;

            Width = newWidth;
            Height = newWidth * 280.0 / 620.0;

            if (SizeText != null)
            {
                SizeText.Text = $"{(int)newWidth}px";
            }
        }

        // ウィンドウをドラッグして移動する
        private void Window_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            // マウスの左ボタンが押されたらウィンドウを移動
            this.DragMove();
        }

        // キーボード入力を検知する
        private IntPtr HookCallback(
            int nCode,
            IntPtr wParam,
            IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int message = wParam.ToInt32();

                bool isDown =
                    message == WM_KEYDOWN ||
                    message == WM_SYSKEYDOWN;

                bool isUp =
                    message == WM_KEYUP ||
                    message == WM_SYSKEYUP;

                if (isDown || isUp)
                {
                    int virtualKeyCode = Marshal.ReadInt32(lParam);

                    Key key = KeyInterop.KeyFromVirtualKey(
                        virtualKeyCode);

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        // Shiftキーの状態を更新
                        if (key == Key.LeftShift || key == Key.RightShift)
                        {
                            _isShiftPressed = isDown;
                            UpdateKeyboardLabels();
                        }

                        // 対応するキーの色を変更
                        if (_keyButtons.TryGetValue(key, out Button button))
                        {
                            button.Background =
                                isDown ? _pressedBrush : _normalBrush;
                        }
                    }));
                }
            }

            return CallNextHookEx(
                _hookID, nCode, wParam, lParam);
        }

        // キーボードフックを設定する
        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (Process currentProcess = Process.GetCurrentProcess())
            using (ProcessModule currentModule = currentProcess.MainModule)
            {
                return SetWindowsHookEx(
                    WH_KEYBOARD_LL,
                    proc,
                    GetModuleHandle(currentModule.ModuleName),
                    0);
            }
        }

        // ウィンドウを閉じるときにフックを解除する
        protected override void OnClosed(EventArgs e)
        {
            _languageTimer.Stop();
            UnhookWindowsHookEx(_hookID);
            NotifyIcon.Dispose();
            base.OnClosed(e);
        }

        // Windows APIとの接続部分
        private delegate IntPtr LowLevelKeyboardProc(
            int nCode,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        // ウィンドウのスレッドIDを取得
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd, IntPtr lpdwProcessId);

        // キーボードレイアウトを取得
        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(
            int idHook,
            LowLevelKeyboardProc callback,
            IntPtr hMod,
            uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(
            IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(
            IntPtr hhk,
            int nCode,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(
            string lpModuleName);
    }
}