using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using USBDeploy.Models;
using USBDeploy.Services;

namespace USBDeploy.UI
{
    public static class DeployResultForm
    {
        public static int RunStage2(string workDir, string cfgPath)
        {
            try { if (File.Exists(ConfigService.LogPath)) File.Delete(ConfigService.LogPath); } catch { }
            AppInstaller.WriteLog("Bắt đầu cài đặt từ " + workDir, "INFO");

            Manifest manifest = ConfigService.LoadEmbeddedManifest();
            SetupConfig cfg = ConfigService.LoadOrRestoreConfig(cfgPath, ConfigService.ConfigPath);
            if (cfg == null) cfg = ConfigService.LoadOrRestoreConfig(cfgPath, ConfigService.BackupConfigPath);
            if (cfg == null)
            {
                AppInstaller.WriteLog("Không đọc được tệp cấu hình SetupConfig.json.", "ERROR");
                MessageBox.Show("Không đọc được danh sách phần mềm cần cài (SetupConfig.json).",
                    "USB Deployment", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            var allItems = ConfigService.MergeAllItems(manifest, cfg);
            var selectedRaw = allItems.Where(i => cfg.selected.Contains(i.id)).ToList();
            var orderedItems = new List<AppItem>();
            orderedItems.AddRange(selectedRaw.Where(i => i.phase != "end"));
            var endList = selectedRaw.Where(i => i.phase == "end").ToList();
            orderedItems.AddRange(endList.Where(i => i.type == "purge_office_oem"));
            orderedItems.AddRange(endList.Where(i => i.type != "purge_office_oem"));

            int finalExitCode = 0;

            var form = new Form
            {
                Text = "USB Deployment",
                ClientSize = new Size(650, 500),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = true,
                ControlBox = false,
                TopMost = false,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = Color.FromArgb(241, 245, 249),
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application
            };

            var topBar = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Color.FromArgb(37, 99, 235) };
            var headerPanel = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };

            var lblTitle = new Label { Text = "Đang cài đặt phần mềm...", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), Location = new Point(18, 12), AutoSize = true };
            var lblSub = new Label { Text = "Vui lòng không tắt máy trong quá trình cài đặt", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(100, 116, 139), Location = new Point(19, 41), AutoSize = true };
            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSub);
            headerPanel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(226, 232, 240) });

            var listPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12), BackColor = Color.FromArgb(241, 245, 249) };
            var lv = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            lv.Columns.Add("Hạng mục", 215);
            lv.Columns.Add("Trạng thái", 112);
            lv.Columns.Add("Chi tiết", 285);

            var rowMap = new Dictionary<string, ListViewItem>();
            foreach (var it in orderedItems)
            {
                var lvi = new ListViewItem(it.name) { UseItemStyleForSubItems = false };
                var stSub = lvi.SubItems.Add("Đang chờ");
                stSub.ForeColor = Color.FromArgb(100, 116, 139);
                lvi.SubItems.Add("");
                lv.Items.Add(lvi);
                rowMap[it.id] = lvi;
            }
            listPanel.Controls.Add(lv);

            var footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Color.White };
            footerPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(226, 232, 240) });
            var lblStatus = new Label { Text = "Đang khởi tạo...", Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(18, 23), AutoSize = true };
            footerPanel.Controls.Add(lblStatus);

            var btnRetry = new Button { Text = "Thử lại mục lỗi", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Size = new Size(124, 34), Location = new Point(268, 16), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            btnRetry.FlatAppearance.BorderSize = 0;
            footerPanel.Controls.Add(btnRetry);

            var btnOpenDir = new Button { Text = "Mở thư mục bộ cài", Font = new Font("Segoe UI", 9f), Size = new Size(142, 34), Location = new Point(398, 16), BackColor = Color.FromArgb(241, 245, 249), ForeColor = Color.FromArgb(30, 41, 59), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            btnOpenDir.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnOpenDir.Click += (s, e) => { try { Process.Start("explorer.exe", workDir); } catch { } };
            footerPanel.Controls.Add(btnOpenDir);

            var btnClose = new Button { Text = "Đóng", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Size = new Size(86, 34), Location = new Point(546, 16), BackColor = Color.FromArgb(226, 232, 240), ForeColor = Color.FromArgb(30, 41, 59), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Visible = false };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => form.Close();
            footerPanel.Controls.Add(btnClose);

            form.Controls.Add(listPanel);
            form.Controls.Add(headerPanel);
            form.Controls.Add(topBar);
            form.Controls.Add(footerPanel);

            var autoCloseTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            int closeRem = 10;
            autoCloseTimer.Tick += (s, e) =>
            {
                closeRem--;
                if (closeRem <= 0) { autoCloseTimer.Stop(); form.Close(); return; }
                lblStatus.Text = string.Format("Tự động đóng sau {0} giây • Báo cáo: C:\\SetupReport.txt", closeRem);
            };
            form.FormClosed += (s, e) => { try { autoCloseTimer.Stop(); autoCloseTimer.Dispose(); } catch { } };

            var resultsMap = new Dictionary<string, ItemResult>();
            var orderList = orderedItems.Select(x => x.id).ToList();

            Action<string, string, string> setRowUi = (id, statusLabel, detailText) =>
            {
                if (form.IsDisposed) return;
                form.BeginInvoke((Action)(() =>
                {
                    if (!rowMap.ContainsKey(id)) return;
                    var lvi = rowMap[id];
                    lvi.SubItems[1].Text = statusLabel;
                    lvi.SubItems[2].Text = detailText ?? "";
                    switch (statusLabel)
                    {
                        case "Đang cài...":
                            lvi.SubItems[1].ForeColor = Color.FromArgb(37, 99, 235);
                            lvi.SubItems[1].Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                            break;
                        case "Thành công":
                            lvi.SubItems[1].ForeColor = Color.FromArgb(21, 128, 61);
                            lvi.SubItems[1].Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                            break;
                        case "Đã có sẵn":
                            lvi.SubItems[1].ForeColor = Color.FromArgb(3, 105, 161);
                            lvi.SubItems[1].Font = new Font("Segoe UI", 9f, FontStyle.Regular);
                            break;
                        case "Thất bại":
                            lvi.SubItems[1].ForeColor = Color.FromArgb(180, 83, 9);
                            lvi.SubItems[1].Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                            break;
                        case "Lỗi":
                            lvi.SubItems[1].ForeColor = Color.FromArgb(185, 28, 28);
                            lvi.SubItems[1].Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                            break;
                        default:
                            lvi.SubItems[1].ForeColor = Color.FromArgb(100, 116, 139);
                            break;
                    }
                    try { lvi.EnsureVisible(); } catch { }
                }));
            };

            Action<string, string, string, string, string> setResult = (id, name, status, detail, manual) =>
            {
                resultsMap[id] = new ItemResult
                {
                    Id = id, Name = name, Status = status, Detail = detail, ManualInstaller = manual ?? ""
                };
                AppInstaller.WriteLog(name + ": " + detail, status);
                if ((status == "FAILED" || status == "ERROR") && !string.IsNullOrEmpty(manual))
                    AppInstaller.WriteLog("  -> Tệp cài tay: " + manual, "WARN");

                string uiLabel = status == "SUCCESS" ? "Thành công"
                               : (status == "SKIPPED" ? "Đã có sẵn"
                               : (status == "FAILED" ? "Thất bại" : "Lỗi"));
                string uiDetail = !string.IsNullOrEmpty(manual) ? detail + " | " + Path.GetFileName(manual) : detail;
                setRowUi(id, uiLabel, uiDetail);
            };

            Action<List<AppItem>> executeBatchAsync = batchToRun =>
            {
                form.ControlBox = false;
                btnRetry.Visible = false;
                btnOpenDir.Visible = false;
                btnClose.Visible = false;
                topBar.BackColor = Color.FromArgb(37, 99, 235);
                lblTitle.Text = "Đang cài đặt phần mềm...";
                lblTitle.ForeColor = Color.FromArgb(15, 23, 42);
                lblSub.Text = "Vui lòng không tắt máy trong quá trình cài đặt";
                lblStatus.Text = string.Format("Đang xử lý {0} mục...", batchToRun.Count);

                var bg = new Thread(() =>
                {
                    ConfigService.RunCommandCapture("powershell.exe",
                        "-NoProfile -ExecutionPolicy Bypass -Command \"Get-NetAdapter -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Disabled' } | Enable-NetAdapter -Confirm:$false -ErrorAction SilentlyContinue\"");

                    foreach (var it in batchToRun)
                        AppInstaller.ExecuteItem(it, workDir, cfg, setRowUi, setResult);

                    try { NativeMethods.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }

                    var allRes = orderList.Where(id => resultsMap.ContainsKey(id)).Select(id => resultsMap[id]).ToList();
                    int succ = allRes.Count(r => r.Status == "SUCCESS");
                    int skip = allRes.Count(r => r.Status == "SKIPPED");
                    int fail = allRes.Count(r => r.Status == "FAILED");
                    int err = allRes.Count(r => r.Status == "ERROR");
                    int probs = fail + err;

                    AppInstaller.WriteReport(allRes, succ, skip, fail, err);

                    if (probs == 0 && File.Exists(ConfigService.ReportPath) && File.Exists(ConfigService.LogPath))
                    {
                        finalExitCode = 0;
                        try { if (File.Exists(ConfigService.ConfigPath)) File.Delete(ConfigService.ConfigPath); } catch { }
                        try { if (File.Exists(ConfigService.BackupConfigPath)) File.Delete(ConfigService.BackupConfigPath); } catch { }

                        form.BeginInvoke((Action)(() =>
                        {
                            form.ControlBox = true;
                            topBar.BackColor = Color.FromArgb(22, 163, 74);
                            lblTitle.Text = "Hoàn tất cài đặt";
                            lblTitle.ForeColor = Color.FromArgb(21, 128, 61);
                            lblSub.Text = string.Format("Thành công: {0} • Đã có sẵn: {1} • Không có lỗi", succ, skip);
                            btnClose.Text = "Đóng ngay";
                            btnClose.BackColor = Color.FromArgb(22, 163, 74);
                            btnClose.ForeColor = Color.White;
                            btnClose.Visible = true;
                            closeRem = 10;
                            lblStatus.Text = "Tự động đóng sau 10 giây • Báo cáo: C:\\SetupReport.txt";
                            autoCloseTimer.Start();
                        }));
                    }
                    else
                    {
                        finalExitCode = 1;
                        form.BeginInvoke((Action)(() =>
                        {
                            form.ControlBox = true;
                            topBar.BackColor = Color.FromArgb(217, 119, 6);
                            lblTitle.Text = "Cài đặt hoàn tất (có mục chưa đạt)";
                            lblTitle.ForeColor = Color.FromArgb(180, 83, 9);
                            lblSub.Text = string.Format("Có {0} mục thất bại/lỗi. Đã giữ lại C:\\SetupTemp để cài lại.", probs);
                            lblStatus.Text = string.Format("Thành công: {0} • Thất bại/Lỗi: {1}", succ + skip, probs);
                            btnRetry.Visible = true;
                            btnOpenDir.Visible = true;
                            btnClose.Text = "Đóng";
                            btnClose.BackColor = Color.FromArgb(226, 232, 240);
                            btnClose.ForeColor = Color.FromArgb(30, 41, 59);
                            btnClose.Visible = true;
                        }));
                    }
                }) { IsBackground = true };
                bg.Start();
            };

            btnRetry.Click += (s, e) =>
            {
                var failedIds = orderList.Where(id => resultsMap.ContainsKey(id) &&
                    (resultsMap[id].Status == "FAILED" || resultsMap[id].Status == "ERROR")).ToList();
                if (failedIds.Count > 0)
                {
                    AppInstaller.WriteLog("Người dùng chọn thử lại " + failedIds.Count + " mục lỗi...", "INFO");
                    executeBatchAsync(orderedItems.Where(i => failedIds.Contains(i.id)).ToList());
                }
            };

            form.Shown += (s, e) => executeBatchAsync(orderedItems);
            form.ShowDialog();

            if (finalExitCode == 0 && File.Exists(ConfigService.ReportPath) && File.Exists(ConfigService.LogPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"timeout /t 2 /nobreak >nul & rmdir /s /q C:\\SetupTemp\"",
                    WorkingDirectory = @"C:\",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            return finalExitCode;
        }
    }
}
