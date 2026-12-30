// SleepTimer - 画面付きスリープタイマー
//
// C# + Windows Forms (.NET Framework 4.x) の単一exeです。
// Windows標準のcsc.exeでビルドできるよう、C# 5の範囲で書いています。
// ビルドは build.bat を実行してください。
//
// 使い方:
//   SleepTimer.exe                  画面を開く (30分が入った状態)
//   SleepTimer.exe 30               画面を開いて30分のカウントダウン開始
//   SleepTimer.exe 0.5 --dry-run    30秒のテスト (実際にはスリープしない)
//   SleepTimer.exe 30 --console     画面なしでコンソール表示のまま待つ
//   SleepTimer.exe --help           使い方を表示する

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("SleepTimer")]
[assembly: AssemblyProduct("SleepTimer")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace SleepTimer
{
    /// <summary>
    /// コマンドライン引数の解析結果です。
    /// </summary>
    internal sealed class CommandLineOptions
    {
        /// <summary>指定された分数。未指定なら null です。</summary>
        public double? Minutes;

        /// <summary>実際にはスリープさせないテストモードかどうか。</summary>
        public bool DryRun;

        /// <summary>画面を出さずコンソールで動かすかどうか。</summary>
        public bool ConsoleMode;

        /// <summary>使い方を表示するかどうか。</summary>
        public bool ShowHelp;

        /// <summary>引数が不正なときのエラーメッセージ。正常なら null です。</summary>
        public string ErrorMessage;
    }

    internal static class Program
    {
        private const string UsageText =
            "SleepTimer - スリープタイマー\r\n" +
            "\r\n" +
            "使い方:\r\n" +
            "  SleepTimer.exe [分数] [オプション]\r\n" +
            "\r\n" +
            "引数:\r\n" +
            "  分数          スリープまでの分数。小数も可 (例: 0.5 で30秒)。\r\n" +
            "                指定すると画面が開いてすぐカウントダウンが始まります。\r\n" +
            "                省略すると30分が入った状態で画面が開きます。\r\n" +
            "\r\n" +
            "オプション:\r\n" +
            "  --dry-run     テスト用。実際にはスリープしません。\r\n" +
            "  --console     画面を出さず、コンソール表示でカウントダウンします。\r\n" +
            "                Ctrl+C でキャンセルできます。分数の指定が必要です。\r\n" +
            "  --help, -h    この使い方を表示します。";

        [STAThread]
        private static int Main(string[] args)
        {
            CommandLineOptions options = ParseArguments(args);

            if (options.ErrorMessage != null)
            {
                ShowMessage(options.ErrorMessage + "\r\n\r\n" + UsageText,
                    MessageBoxIcon.Error, options.ConsoleMode);
                return 2;
            }
            if (options.ShowHelp)
            {
                ShowMessage(UsageText, MessageBoxIcon.Information, options.ConsoleMode);
                return 0;
            }
            if (options.ConsoleMode)
            {
                return RunConsole(options);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SleepTimerForm(options));
            return 0;
        }

        /// <summary>
        /// コマンドライン引数を解析します。
        /// </summary>
        private static CommandLineOptions ParseArguments(string[] args)
        {
            CommandLineOptions options = new CommandLineOptions();
            foreach (string argument in args)
            {
                if (argument == "--dry-run")
                {
                    options.DryRun = true;
                }
                else if (argument == "--console")
                {
                    options.ConsoleMode = true;
                }
                else if (argument == "--help" || argument == "-h" || argument == "/?")
                {
                    options.ShowHelp = true;
                }
                else if (argument.StartsWith("-", StringComparison.Ordinal))
                {
                    options.ErrorMessage = "不明なオプションです: " + argument;
                    return options;
                }
                else if (options.Minutes.HasValue)
                {
                    options.ErrorMessage = "分数は1つだけ指定してください。";
                    return options;
                }
                else
                {
                    double minutes;
                    bool parsed = double.TryParse(
                        argument,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out minutes);
                    if (!parsed || double.IsNaN(minutes) || double.IsInfinity(minutes)
                        || minutes <= 0 || minutes > 10080)
                    {
                        options.ErrorMessage =
                            "分数には 0 より大きく 10080 以下の数値を指定してください: "
                            + argument;
                        return options;
                    }
                    options.Minutes = minutes;
                }
            }
            if (options.ConsoleMode && !options.Minutes.HasValue && !options.ShowHelp)
            {
                options.ErrorMessage = "--console には分数の指定が必要です。";
            }
            return options;
        }

        /// <summary>
        /// メッセージを表示します。コンソールから起動されていればコンソールへ、
        /// そうでなければメッセージボックスへ出します。
        /// </summary>
        private static void ShowMessage(string message, MessageBoxIcon icon, bool forceConsole)
        {
            // コンソールへ接続してから出力文字コードを設定しないと、
            // 日本語が文字化けすることがある。
            bool hasConsole = TryAttachConsole();
            if (!hasConsole && forceConsole)
            {
                AllocConsole();
                hasConsole = true;
            }
            if (hasConsole)
            {
                try
                {
                    Console.OutputEncoding = Encoding.UTF8;
                }
                catch (Exception)
                {
                    // 出力先がリダイレクトされている場合は設定できないことがある。
                }
                Console.WriteLine(message);
            }
            else
            {
                MessageBox.Show(message, "SleepTimer",
                    MessageBoxButtons.OK, icon);
            }
        }

        /// <summary>
        /// 画面なしのコンソールモードでカウントダウンします。
        /// </summary>
        private static int RunConsole(CommandLineOptions options)
        {
            EnsureConsole();
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (Exception)
            {
                // 出力先がリダイレクトされている場合は設定できないことがある。
            }

            double totalSeconds = options.Minutes.Value * 60;
            DateTime scheduledTime = DateTime.Now.AddSeconds(totalSeconds);
            Console.WriteLine(string.Format(
                CultureInfo.InvariantCulture,
                "{0} 分後にスリープします (予定時刻: {1})",
                options.Minutes.Value,
                scheduledTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));
            Console.WriteLine("Ctrl+C でキャンセルできます。");

            bool cancelled = false;
            Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs eventArgs)
            {
                eventArgs.Cancel = true;
                cancelled = true;
            };

            Stopwatch stopwatch = Stopwatch.StartNew();
            while (true)
            {
                double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                double remainingSeconds = totalSeconds - elapsedSeconds;
                if (remainingSeconds <= 0)
                {
                    break;
                }
                if (cancelled)
                {
                    Console.WriteLine();
                    Console.WriteLine("キャンセルしました。");
                    return 130;
                }
                int filledCount = (int)Math.Floor(30 * elapsedSeconds / totalSeconds);
                if (filledCount > 30)
                {
                    filledCount = 30;
                }
                string progressBar =
                    new string('#', filledCount) + new string('-', 30 - filledCount);
                Console.Write(
                    "\r経過 {0} / 残り {1} [{2}] {3}%",
                    FormatTimeSpanText(Math.Floor(elapsedSeconds)),
                    FormatTimeSpanText(Math.Ceiling(remainingSeconds)),
                    progressBar,
                    (int)Math.Floor(100 * elapsedSeconds / totalSeconds));
                Thread.Sleep(200);
            }
            Console.WriteLine();
            Console.WriteLine(string.Format(
                "経過 {0} / 残り 00:00:00 [{1}] 100%",
                FormatTimeSpanText(totalSeconds),
                new string('#', 30)));

            if (options.DryRun)
            {
                Console.WriteLine("テスト完了。実際にはスリープしませんでした。");
                return 0;
            }

            Console.WriteLine("スリープします。");
            bool sleepSucceeded = Application.SetSuspendState(
                PowerState.Suspend, false, false);
            if (!sleepSucceeded)
            {
                Console.WriteLine("スリープへの移行に失敗しました。");
                return 1;
            }
            Console.WriteLine("復帰しました: {0}",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            return 0;
        }

        /// <summary>
        /// 秒数を「時:分:秒」形式の文字列にします。時は2桁以上で表示します。
        /// </summary>
        internal static string FormatTimeSpanText(double totalSeconds)
        {
            TimeSpan timeSpan = TimeSpan.FromSeconds(totalSeconds);
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:00}:{1:00}:{2:00}",
                (int)Math.Floor(timeSpan.TotalHours),
                timeSpan.Minutes,
                timeSpan.Seconds);
        }

        // このexeはGUIアプリ (winexe) としてビルドするため、そのままでは
        // コンソールがありません。コンソールモードや使い方表示のときだけ、
        // 親プロセスのコンソールへ接続するか、新しくコンソールを開きます。

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        private const int AttachParentProcess = -1;

        private static bool TryAttachConsole()
        {
            return AttachConsole(AttachParentProcess);
        }

        private static void EnsureConsole()
        {
            if (!TryAttachConsole())
            {
                AllocConsole();
            }
        }
    }

    /// <summary>
    /// スリープタイマーの画面です。
    /// </summary>
    internal sealed class SleepTimerForm : Form
    {
        private readonly NumericUpDown minutesNumericUpDown;
        private readonly Button[] presetButtons;
        private readonly Label remainingLabel;
        private readonly Label elapsedLabel;
        private readonly ProgressBar progressBar;
        private readonly CheckBox dryRunCheckBox;
        private readonly CheckBox topMostCheckBox;
        private readonly Button startButton;
        private readonly Button cancelButton;
        private readonly Label statusLabel;
        // System.Threading.Timer と紛らわしいため、名前空間まで書く。
        private readonly System.Windows.Forms.Timer countdownTimer;

        private readonly bool autoStart;
        private readonly bool closeAfterDryRun;

        private bool isCounting;
        private Stopwatch stopwatch;
        private double totalSeconds;
        private DateTime scheduledTime;

        public SleepTimerForm(CommandLineOptions options)
        {
            double initialMinutes = options.Minutes.HasValue ? options.Minutes.Value : 30;
            autoStart = options.Minutes.HasValue;
            closeAfterDryRun = autoStart && options.DryRun;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(440, 365);
            Font = new Font("Yu Gothic UI", 10);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "SleepTimer";
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                // アイコンが取れなくても動作には影響しない。
            }

            Label minutesLabel = new Label();
            minutesLabel.Location = new Point(20, 23);
            minutesLabel.Size = new Size(150, 24);
            minutesLabel.Text = "スリープまでの分数";
            Controls.Add(minutesLabel);

            minutesNumericUpDown = new NumericUpDown();
            minutesNumericUpDown.DecimalPlaces = 2;
            minutesNumericUpDown.Increment = 1;
            minutesNumericUpDown.Location = new Point(180, 20);
            minutesNumericUpDown.Maximum = 10080;
            minutesNumericUpDown.Minimum = 0.01m;
            minutesNumericUpDown.Size = new Size(110, 28);
            minutesNumericUpDown.TextAlign = HorizontalAlignment.Right;
            minutesNumericUpDown.Value = (decimal)initialMinutes;
            minutesNumericUpDown.ValueChanged += delegate
            {
                UpdateIdleDisplay();
            };
            Controls.Add(minutesNumericUpDown);

            Label minutesUnitLabel = new Label();
            minutesUnitLabel.Location = new Point(300, 23);
            minutesUnitLabel.Size = new Size(40, 24);
            minutesUnitLabel.Text = "分";
            Controls.Add(minutesUnitLabel);

            int[] presetMinutesList = new int[] { 10, 30, 60, 90 };
            presetButtons = new Button[presetMinutesList.Length];
            for (int index = 0; index < presetMinutesList.Length; index++)
            {
                Button presetButton = new Button();
                presetButton.Location = new Point(20 + index * 103, 58);
                presetButton.Size = new Size(92, 32);
                presetButton.Tag = presetMinutesList[index];
                presetButton.Text = presetMinutesList[index] + "分";
                presetButton.Click += delegate(object sender, EventArgs eventArgs)
                {
                    Button clickedButton = (Button)sender;
                    minutesNumericUpDown.Value = (decimal)(int)clickedButton.Tag;
                    UpdateIdleDisplay();
                };
                Controls.Add(presetButton);
                presetButtons[index] = presetButton;
            }

            remainingLabel = new Label();
            remainingLabel.Font = new Font("Yu Gothic UI", 32, FontStyle.Bold);
            remainingLabel.Location = new Point(20, 102);
            remainingLabel.Size = new Size(400, 56);
            remainingLabel.Text = "00:30:00";
            remainingLabel.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(remainingLabel);

            elapsedLabel = new Label();
            elapsedLabel.Location = new Point(20, 164);
            elapsedLabel.Size = new Size(400, 24);
            elapsedLabel.Text = "経過 00:00:00 / 予定 --:--:--";
            elapsedLabel.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(elapsedLabel);

            progressBar = new ProgressBar();
            progressBar.Location = new Point(20, 196);
            progressBar.Maximum = 1000;
            progressBar.Minimum = 0;
            progressBar.Size = new Size(400, 24);
            progressBar.Value = 0;
            Controls.Add(progressBar);

            dryRunCheckBox = new CheckBox();
            dryRunCheckBox.Checked = options.DryRun;
            dryRunCheckBox.Location = new Point(20, 232);
            dryRunCheckBox.Size = new Size(270, 24);
            dryRunCheckBox.Text = "テスト (実際にはスリープしない)";
            Controls.Add(dryRunCheckBox);

            topMostCheckBox = new CheckBox();
            topMostCheckBox.Location = new Point(320, 232);
            topMostCheckBox.Size = new Size(100, 24);
            topMostCheckBox.Text = "最前面";
            topMostCheckBox.CheckedChanged += delegate
            {
                TopMost = topMostCheckBox.Checked;
            };
            Controls.Add(topMostCheckBox);

            startButton = new Button();
            startButton.Font = new Font("Yu Gothic UI", 11);
            startButton.Location = new Point(20, 266);
            startButton.Size = new Size(195, 40);
            startButton.Text = "開始";
            startButton.Click += delegate
            {
                StartCountdown();
            };
            Controls.Add(startButton);
            AcceptButton = startButton;

            cancelButton = new Button();
            cancelButton.Enabled = false;
            cancelButton.Font = new Font("Yu Gothic UI", 11);
            cancelButton.Location = new Point(225, 266);
            cancelButton.Size = new Size(195, 40);
            cancelButton.Text = "キャンセル";
            cancelButton.Click += delegate
            {
                StopCountdown("キャンセルしました。");
            };
            Controls.Add(cancelButton);

            statusLabel = new Label();
            statusLabel.Location = new Point(20, 320);
            statusLabel.Size = new Size(400, 24);
            statusLabel.Text = "分数を選んで開始を押してください。";
            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(statusLabel);

            countdownTimer = new System.Windows.Forms.Timer();
            countdownTimer.Interval = 200;
            countdownTimer.Tick += delegate
            {
                UpdateCountdown();
            };

            FormClosing += delegate
            {
                countdownTimer.Stop();
            };
            Shown += delegate
            {
                UpdateIdleDisplay();
                if (autoStart)
                {
                    StartCountdown();
                }
            };

            ResumeLayout(false);
            PerformLayout();
        }

        /// <summary>
        /// カウントダウン中かどうかで、入力欄とボタンの有効・無効を切り替えます。
        /// </summary>
        private void SetControlsEnabled(bool counting)
        {
            minutesNumericUpDown.Enabled = !counting;
            foreach (Button presetButton in presetButtons)
            {
                presetButton.Enabled = !counting;
            }
            dryRunCheckBox.Enabled = !counting;
            startButton.Enabled = !counting;
            cancelButton.Enabled = counting;
        }

        /// <summary>
        /// カウントダウンしていないときの表示を、入力中の分数に合わせます。
        /// </summary>
        private void UpdateIdleDisplay()
        {
            if (isCounting)
            {
                return;
            }
            double idleTotalSeconds = (double)minutesNumericUpDown.Value * 60;
            remainingLabel.Text =
                Program.FormatTimeSpanText(Math.Ceiling(idleTotalSeconds));
            elapsedLabel.Text = "経過 00:00:00 / 予定 --:--:--";
            progressBar.Value = 0;
            statusLabel.Text = "分数を選んで開始を押してください。";
        }

        /// <summary>
        /// 入力された分数でカウントダウンを始めます。
        /// </summary>
        private void StartCountdown()
        {
            if (isCounting)
            {
                return;
            }
            totalSeconds = (double)minutesNumericUpDown.Value * 60;
            scheduledTime = DateTime.Now.AddSeconds(totalSeconds);
            stopwatch = Stopwatch.StartNew();
            isCounting = true;
            SetControlsEnabled(true);
            statusLabel.Text = "カウントダウン中です。";
            countdownTimer.Start();
            UpdateCountdown();
        }

        /// <summary>
        /// カウントダウンを止めて、入力できる状態に戻します。
        /// </summary>
        private void StopCountdown(string statusText)
        {
            countdownTimer.Stop();
            if (stopwatch != null)
            {
                stopwatch.Stop();
            }
            isCounting = false;
            SetControlsEnabled(false);
            statusLabel.Text = statusText;
        }

        /// <summary>
        /// 経過時間と残り時間の表示を更新し、時間が来たら完了処理を呼びます。
        /// </summary>
        private void UpdateCountdown()
        {
            if (!isCounting)
            {
                return;
            }
            double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
            double remainingSeconds = totalSeconds - elapsedSeconds;
            if (remainingSeconds <= 0)
            {
                CompleteCountdown();
                return;
            }
            remainingLabel.Text =
                Program.FormatTimeSpanText(Math.Ceiling(remainingSeconds));
            elapsedLabel.Text = string.Format(
                CultureInfo.InvariantCulture,
                "経過 {0} / 予定 {1}",
                Program.FormatTimeSpanText(Math.Floor(elapsedSeconds)),
                scheduledTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            int progressValue = (int)Math.Floor(1000 * elapsedSeconds / totalSeconds);
            if (progressValue > progressBar.Maximum)
            {
                progressValue = progressBar.Maximum;
            }
            progressBar.Value = progressValue;
        }

        /// <summary>
        /// 時間が来たときの処理です。テストでなければスリープさせます。
        /// </summary>
        private void CompleteCountdown()
        {
            countdownTimer.Stop();
            stopwatch.Stop();
            isCounting = false;
            SetControlsEnabled(false);
            remainingLabel.Text = "00:00:00";
            elapsedLabel.Text = string.Format(
                CultureInfo.InvariantCulture,
                "経過 {0} / 予定 {1}",
                Program.FormatTimeSpanText(totalSeconds),
                scheduledTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            progressBar.Value = progressBar.Maximum;

            if (dryRunCheckBox.Checked)
            {
                statusLabel.Text = "テスト完了。実際にはスリープしませんでした。";
                if (closeAfterDryRun)
                {
                    Close();
                }
                return;
            }

            statusLabel.Text = "スリープします。";
            Refresh();
            Thread.Sleep(500);

            // Suspend = スリープ。Hibernate = 休止状態で、こちらは使わない。
            bool sleepSucceeded = Application.SetSuspendState(
                PowerState.Suspend, false, false);
            if (sleepSucceeded)
            {
                // スリープから復帰すると、この続きが実行される。
                statusLabel.Text = "復帰しました: " + DateTime.Now.ToString(
                    "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }
            else
            {
                statusLabel.Text = "スリープへの移行に失敗しました。";
            }
        }
    }
}
