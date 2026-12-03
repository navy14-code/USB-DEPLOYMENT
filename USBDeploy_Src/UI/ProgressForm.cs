using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using USBDeploy.Models;
using USBDeploy.Services;

namespace USBDeploy.UI
{
    public static class ProgressForm
    {
        public static int RunPrepareSysprep(string setupDir, Manifest manifest, SetupConfig cfg)
        {
            int exitCode = 0;

            var form = new Form
            {
                Text = "USB Deployment",
                ClientSize = new Size(490, 215),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ControlBox = false,
                TopMost = true,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = Color.White,
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application
            };

            var topBar = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.FromArgb(37, 99, 235) };
            var pic = new PictureBox { Size = new Size(56, 56), Location = new Point(24, 28), SizeMode = PictureBoxSizeMode.Zoom, Image = UiHelpers.MakeStatusCircleIcon("copy") };
            var lblTitle = new Label { Text = "Đang chuẩn bị cấu hình OOBE...", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), Location = new Point(94, 26), Size = new Size(374, 28) };
            var lblSub = new Label { Text = "Hệ thống sẽ tự động khởi động lại sau khi hoàn tất thiết lập.", Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(95, 56), Size = new Size(374, 40) };
            var lblStep = new Label { Text = "Đang kiểm tra tính toàn vẹn bộ cài trên USB...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(24, 116), Size = new Size(442, 22) };

            var footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
            footerPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(226, 232, 240) });
            var lblFoot = new Label { Text = "Vui lòng không rút USB...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(100, 116, 139), AutoSize = true, Location = new Point(24, 18) };
            footerPanel.Controls.Add(lblFoot);

            var btnClose = new Button { Text = "Đóng", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Size = new Size(96, 32), Location = new Point(370, 11), BackColor = Color.FromArgb(220, 38, 38), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => form.Close();
            footerPanel.Controls.Add(btnClose);

            form.Controls.Add(lblTitle);
            form.Controls.Add(lblSub);
            form.Controls.Add(lblStep);
            form.Controls.Add(pic);
            form.Controls.Add(footerPanel);
            form.Controls.Add(topBar);

            form.Shown += (s, e) =>
            {
                var bg = new Thread(() =>
                {
                    try
                    {
                        SysprepService.PrepareAndReboot(setupDir, manifest, cfg, step =>
                        {
                            form.BeginInvoke((Action)(() => { lblStep.Text = step; }));
                        });

                        form.BeginInvoke((Action)(() =>
                        {
                            topBar.BackColor = Color.FromArgb(22, 163, 74);
                            pic.Image = UiHelpers.MakeStatusCircleIcon("ok");
                            lblTitle.Text = "Hoàn tất thiết lập! Đang khởi động lại...";
                            lblTitle.ForeColor = Color.FromArgb(21, 128, 61);
                            lblStep.Text = "Giữ nguyên USB để tự động cài đặt sau khi khởi động lại.";
                            lblFoot.Text = "Đang khởi động lại Windows...";
                        }));
                    }
                    catch (Exception ex)
                    {
                        exitCode = 1;
                        form.BeginInvoke((Action)(() =>
                        {
                            form.ControlBox = true;
                            topBar.BackColor = Color.FromArgb(220, 38, 38);
                            pic.Image = UiHelpers.MakeStatusCircleIcon("err");
                            lblTitle.Text = "Chuẩn bị OOBE thất bại";
                            lblTitle.ForeColor = Color.FromArgb(185, 28, 28);
                            lblSub.Text = ex.Message;
                            lblStep.Text = "Quá trình Sysprep đã bị hủy để đảm bảo an toàn.";
                            lblFoot.Text = "Vui lòng kiểm tra lại tệp nguồn trên USB.";
                            btnClose.Visible = true;
                        }));
                    }
                }) { IsBackground = true };
                bg.Start();
            };

            form.ShowDialog();
            return exitCode;
        }

        public static int RunStage1AndLaunch(string exeDir, string setupDir, Manifest manifest, SetupConfig cfg)
        {
            int exitCode = 0;

            var form = new Form
            {
                Text = "USB Deployment",
                ClientSize = new Size(490, 235),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ControlBox = false,
                TopMost = true,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = Color.White,
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application
            };

            var topBar = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.FromArgb(37, 99, 235) };
            var pic = new PictureBox { Size = new Size(56, 56), Location = new Point(24, 30), SizeMode = PictureBoxSizeMode.Zoom, Image = UiHelpers.MakeStatusCircleIcon("copy") };
            var lblTitle = new Label { Text = "Đang sao chép dữ liệu...", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), Location = new Point(94, 28), Size = new Size(374, 28) };
            var lblSub = new Label { Text = "Vui lòng giữ nguyên USB cho đến khi hoàn tất.", Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(95, 58), Size = new Size(374, 38) };
            var lblStep = new Label { Text = "Đang chuẩn bị sao chép vào C:\\SetupTemp...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(24, 114), Size = new Size(442, 22) };

            double barRatio = 0.05;
            Color barColor = Color.FromArgb(37, 99, 235);
            var barPanel = new Panel { Location = new Point(24, 142), Size = new Size(442, 12), BackColor = Color.FromArgb(226, 232, 240) };
            barPanel.Paint += (s, e) =>
            {
                int w = (int)Math.Max(0, Math.Min(barPanel.Width, Math.Round(barPanel.Width * barRatio)));
                if (w > 0)
                    using (var br = new SolidBrush(barColor)) e.Graphics.FillRectangle(br, 0, 0, w, barPanel.Height);
            };

            var footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252) };
            footerPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(226, 232, 240) });
            var lblCountdown = new Label { Text = "Đang xử lý...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(100, 116, 139), AutoSize = true, Location = new Point(24, 18) };
            footerPanel.Controls.Add(lblCountdown);

            var btnClose = new Button { Text = "Đóng", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Size = new Size(104, 32), Location = new Point(362, 11), BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => form.Close();
            footerPanel.Controls.Add(btnClose);

            form.Controls.Add(lblTitle);
            form.Controls.Add(lblSub);
            form.Controls.Add(lblStep);
            form.Controls.Add(barPanel);
            form.Controls.Add(pic);
            form.Controls.Add(footerPanel);
            form.Controls.Add(topBar);

            var countdownTimer = new System.Windows.Forms.Timer { Interval = 200 };
            string rootDrive = Path.GetPathRoot(exeDir);
            DateTime countdownEnd = DateTime.Now;

            countdownTimer.Tick += (s, e) =>
            {
                if (!Directory.Exists(rootDrive)) { countdownTimer.Stop(); form.Close(); return; }
                double remMs = (countdownEnd - DateTime.Now).TotalMilliseconds;
                if (remMs <= 0) { countdownTimer.Stop(); form.Close(); return; }
                barRatio = remMs / 15000.0;
                barPanel.Invalidate();
                int remSec = (int)Math.Ceiling(remMs / 1000.0);
                lblCountdown.Text = string.Format("Tự động đóng sau {0} giây (hoặc ngay khi rút USB)", remSec);
            };

            form.FormClosed += (s, e) => { try { countdownTimer.Stop(); countdownTimer.Dispose(); } catch { } };

            form.Shown += (s, e) =>
            {
                var bg = new Thread(() =>
                {
                    try
                    {
                        CopyService.CopySelectedToTemp(setupDir, manifest, cfg, (stepText, pct) =>
                        {
                            form.BeginInvoke((Action)(() =>
                            {
                                lblStep.Text = stepText;
                                barRatio = pct;
                                barPanel.Invalidate();
                            }));
                        });

                        form.BeginInvoke((Action)(() =>
                        {
                            NativeMethods.MessageBeep(0x00000040);
                            form.ControlBox = true;
                            topBar.BackColor = Color.FromArgb(22, 163, 74);
                            pic.Image = UiHelpers.MakeStatusCircleIcon("ok");
                            lblTitle.Text = "Hoàn tất sao chép! Có thể rút USB";
                            lblTitle.ForeColor = Color.FromArgb(21, 128, 61);
                            lblSub.Text = "Vui lòng rút USB để sử dụng cho máy tiếp theo. Quá trình cài đặt đang tiếp tục chạy ngầm.";
                            lblStep.Text = "Trạng thái: An toàn để rút USB (Safe to Unplug)";
                            lblStep.ForeColor = Color.FromArgb(21, 128, 61);
                            barColor = Color.FromArgb(22, 163, 74);
                            barRatio = 1.0;
                            barPanel.Invalidate();
                            btnClose.Visible = true;
                            form.AcceptButton = btnClose;
                            countdownEnd = DateTime.Now.AddSeconds(15);
                            lblCountdown.Text = "Tự động đóng sau 15 giây (hoặc ngay khi rút USB)";
                            countdownTimer.Start();
                        }));
                    }
                    catch (Exception ex)
                    {
                        exitCode = 1;
                        form.BeginInvoke((Action)(() =>
                        {
                            form.ControlBox = true;
                            topBar.BackColor = Color.FromArgb(220, 38, 38);
                            pic.Image = UiHelpers.MakeStatusCircleIcon("err");
                            lblTitle.Text = "Sao chép dữ liệu thất bại";
                            lblTitle.ForeColor = Color.FromArgb(185, 28, 28);
                            lblSub.Text = ex.Message;
                            lblStep.Text = "Vui lòng kiểm tra kết nối USB hoặc dung lượng ổ đĩa.";
                            barColor = Color.FromArgb(220, 38, 38);
                            barRatio = 1.0;
                            barPanel.Invalidate();
                            lblCountdown.Text = "Không thể tiếp tục triển khai.";
                            btnClose.BackColor = Color.FromArgb(220, 38, 38);
                            btnClose.Visible = true;
                        }));
                    }
                }) { IsBackground = true };
                bg.Start();
            };

            form.ShowDialog();
            return exitCode;
        }
    }
}
