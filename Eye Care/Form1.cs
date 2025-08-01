using System;
using System.Collections.Generic;
using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace Eye_Care
{
    public partial class Form1 : Form
    {
        enum Phase { Idle, Work, Break }

        private Phase _phase = Phase.Idle;
        private DateTime _endAt;
        private readonly int _workSeconds = 1200; // 20 minutes
        private readonly int _breakSeconds = 20;  // 20 seconds break
        private int tickCount = 0;
        private bool balloonIsVisible = false; // Track balloon visibility
        private Queue<(string Title, string Text, int Timeout)> _notificationQueue = new Queue<(string, string, int)>(); // Notification queue

        public Form1()
        {
            InitializeComponent();

            // Set notify icon's icon - required for balloon tips
            notifyIcon1.Icon = SystemIcons.Application;
            notifyIcon1.Visible = true;
            notifyIcon1.Text = "Eye Care (20-20)";

            // Setup notify icon events
            notifyIcon1.MouseDoubleClick += notifyIcon1_MouseDoubleClick;
            notifyIcon1.BalloonTipClosed += NotifyIcon1_BalloonTipClosed;
            notifyIcon1.BalloonTipClicked += NotifyIcon1_BalloonTipClosed; // Handle click dismissal

            // Setup timer
            timer1.Interval = 1000;
            timer1.Tick += timer1_Tick;

            // Minimize to tray behavior
            this.Resize += (s, e) =>
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    ShowInTaskbar = false;
                    ShowNotification("Eye Care", "برنامه در پس‌زمینه اجرا می‌شود.", 1500);
                }
            };

            UpdateUi();
        }

        // Show notification with queuing to prevent overlaps
        private void ShowNotification(string title, string text, int timeout = 5000)
        {
            if (!balloonIsVisible)
            {
                try
                {
                    balloonIsVisible = true;
                    notifyIcon1.BalloonTipTitle = title;
                    notifyIcon1.BalloonTipText = text;
                    notifyIcon1.ShowBalloonTip(timeout);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Notification error: {ex.Message}");
                    balloonIsVisible = false; // Reset to allow retries
                    ProcessNotificationQueue(); // Try next notification
                }
            }
            else
            {
                _notificationQueue.Enqueue((title, text, timeout));
            }
        }

        // Process queued notifications
        private void ProcessNotificationQueue()
        {
            if (_notificationQueue.Count > 0 && !balloonIsVisible)
            {
                var (title, text, timeout) = _notificationQueue.Dequeue();
                ShowNotification(title, text, timeout);
            }
        }

        private void NotifyIcon1_BalloonTipClosed(object sender, EventArgs e)
        {
            balloonIsVisible = false;
            ProcessNotificationQueue();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (_phase == Phase.Idle || _phase == Phase.Break)
                StartWork();
            else
                StopAll();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (_phase == Phase.Break)
                StartWork();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Hide();
            ShowInTaskbar = false;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            var remaining = _endAt - DateTime.Now;

            if (remaining <= TimeSpan.Zero)
            {
                if (label1 != null)
                    label1.Text = "00:00";

                if (_phase == Phase.Work)
                    StartBreak();
                else if (_phase == Phase.Break)
                    StartWork();

                return;
            }

            if (label1 != null)
                label1.Text = $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";

            tickCount++;
            // هشدارهای دوره‌ای هر ۵ دقیقه حذف شده‌اند
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            Show();
            WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }

        private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            if (e.ClickedItem.Name == "startStopToolStripMenuItem")
                button1_Click(sender, EventArgs.Empty);
            else if (e.ClickedItem.Name == "exitToolStripMenuItem")
                Close();
        }

        private void StartWork()
        {
            _phase = Phase.Work;
            _endAt = DateTime.Now.AddSeconds(_workSeconds);
            tickCount = 0;
            timer1.Start();

            if (!Visible)
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                Activate();
            }

            ShowNotification("شروع کار", "۲۰ دقیقه کار کن؛ بعد ۲۰ ثانیه به دور نگاه کن.", 5000);

            UpdateUi();
        }

        private void StartBreak()
        {
            _phase = Phase.Break;
            _endAt = DateTime.Now.AddSeconds(_breakSeconds);
            tickCount = 0;

            try
            {
                SystemSounds.Exclamation.Play();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Sound error: {ex.Message}");
            }

            if (!Visible)
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                Activate();
            }

            // نمایش پیام فقط در پایان ۲۰ دقیقه
            ShowNotification("زمان استراحت", "۲۰ دقیقه به پایان رسید! ۲۰ ثانیه به نقطهٔ دور نگاه کن.", 5000);

            // نمایش MessageBox در پایان ۲۰ دقیقه
            if (InvokeRequired)
            {
                BeginInvoke((Action)(() =>
                {
                    MessageBox.Show("۲۰ دقیقه به پایان رسید! ۲۰ ثانیه به نقطهٔ دور نگاه کن.", "زمان استراحت", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            }
            else
            {
                MessageBox.Show("۲۰ دقیقه به پایان رسید! ۲۰ ثانیه به نقطهٔ دور نگاه کن.", "زمان استراحت", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            UpdateUi();
        }

        private void StopAll()
        {
            _phase = Phase.Idle;
            timer1.Stop();
            tickCount = 0;

            UpdateUi();

            ShowNotification("توقف", "تایمر متوقف شد.", 1500);
        }

        private void UpdateUi()
        {
            if (Start != null) Start.Visible = false;
            if (Finish != null) Finish.Visible = false;
            if (ReStart != null) ReStart.Visible = false;

            switch (_phase)
            {
                case Phase.Idle:
                    if (Start != null)
                    {
                        Start.Visible = true;
                        Start.Text = "شروع";
                    }
                    break;
                case Phase.Work:
                    if (Start != null)
                    {
                        Start.Visible = true;
                        Start.Text = "توقف";
                    }
                    break;
                case Phase.Break:
                    if (Finish != null) Finish.Visible = true;
                    if (ReStart != null) ReStart.Visible = true;
                    if (Start != null) Start.Visible = false;
                    break;
            }

            if (ReStart != null) ReStart.Enabled = (_phase == Phase.Break);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            notifyIcon1.Visible = false;
            notifyIcon1.Dispose(); // Clean up NotifyIcon
            base.OnFormClosing(e);
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Optional initialization if needed
        }
    }
}