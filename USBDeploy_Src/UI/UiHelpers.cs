using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Text;
using USBDeploy.Models;
using USBDeploy.Services;

namespace USBDeploy.UI
{
    public static class UiHelpers
    {
        public static Image MakeStatusCircleIcon(string kind)
        {
            var bmp = new Bitmap(56, 56);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color bg = kind == "ok" ? Color.FromArgb(22, 163, 74)
                         : (kind == "err" ? Color.FromArgb(220, 38, 38) : Color.FromArgb(37, 99, 235));
                using (var br = new SolidBrush(bg))
                {
                    g.FillEllipse(br, 2, 2, 52, 52);
                }
                using (var pen = new Pen(Color.White, 4.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    if (kind == "ok")
                    {
                        g.DrawLines(pen, new[] { new Point(16, 29), new Point(25, 38), new Point(40, 19) });
                    }
                    else if (kind == "err")
                    {
                        g.DrawLine(pen, 18, 18, 38, 38);
                        g.DrawLine(pen, 38, 18, 18, 38);
                    }
                    else
                    {
                        g.DrawLine(pen, 28, 14, 28, 33);
                        g.DrawLine(pen, 19, 25, 28, 34);
                        g.DrawLine(pen, 37, 25, 28, 34);
                        g.DrawLine(pen, 17, 40, 39, 40);
                    }
                }
            }
            return bmp;
        }

        public static Image MakeBadgeIcon(string badgeText, Color bgColor)
        {
            var bmp = new Bitmap(24, 24);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var br = new SolidBrush(bgColor))
                {
                    g.FillEllipse(br, 1, 1, 22, 22);
                }
                float fontSize = badgeText.Length >= 3 ? 6.2f : (badgeText.Length == 2 ? 7.5f : 9.5f);
                using (var fnt = new Font("Segoe UI", fontSize, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(badgeText, fnt, Brushes.White, new RectangleF(1, 1, 22, 22), sf);
                }
            }
            return bmp;
        }

        public static Image ResolveItemIcon(AppItem item, string setupDir, string relOverride)
        {
            try
            {
                string targetRel = relOverride;
                if (string.IsNullOrEmpty(targetRel))
                {
                    if (item.variants != null && item.variants.Count > 0) targetRel = item.variants[0].file;
                    else if (!string.IsNullOrEmpty(item.installer)) targetRel = item.installer;
                    else if (!string.IsNullOrEmpty(item.offlineInstaller)) targetRel = item.offlineInstaller;
                    else if (!string.IsNullOrEmpty(item.onlineInstaller)) targetRel = item.onlineInstaller;
                }

                if (!string.IsNullOrEmpty(targetRel) &&
                    (item.type == "exe" || item.type == "chrome" || item.type == "office" || item.type == "unikey" || item.type == "auto_exe"))
                {
                    string found = ConfigService.FindFileInDir(setupDir, targetRel);
                    if (found == null && item.type == "chrome" && !string.IsNullOrEmpty(item.onlineInstaller))
                        found = ConfigService.FindFileInDir(setupDir, item.onlineInstaller);
                    if (found != null)
                    {
                        using (var ico = Icon.ExtractAssociatedIcon(found))
                        {
                            if (ico != null) return ico.ToBitmap();
                        }
                    }
                }

                if (item.type == "fonts") return MakeBadgeIcon("Aa", Color.FromArgb(79, 70, 229));
                if (item.type == "msi") return MakeBadgeIcon("MSI", Color.FromArgb(13, 148, 136));
                if (item.id == "RUN_SYSPREP") return MakeBadgeIcon("OS", Color.FromArgb(37, 99, 235));
                if (item.id == "PURGE_OFFICE_OEM") return MakeBadgeIcon("!", Color.FromArgb(217, 119, 6));
                if (item.id == "SYSTEM_TWEAKS") return MakeBadgeIcon("PC", Color.FromArgb(71, 85, 105));
            }
            catch { }
            return MakeBadgeIcon("APP", Color.FromArgb(100, 116, 139));
        }

        public static string NormalizeSearch(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string decomposed = input.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
    }
}
