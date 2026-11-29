using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinFormsApp2.Data;

namespace WinFormsApp2.Controls
{
    /// <summary>
    /// GDI+ Statistics Panel driven by real SQL Server queries:
    /// - Total Lights, Lights On, Lights Off (from ExecuteScalar)
    /// - Lights per Room horizontal bar chart (from GROUP BY RoomName)
    /// </summary>
    public class LightingStatsPanel : Control
    {
        private int totalLights;
        private int lightsOn;
        private int lightsOff;
        private Dictionary<string, int> lightsPerRoom = new Dictionary<string, int>();

        public LightingStatsPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.Transparent;
        }

        public void SetStatistics(int total, int onCount, int offCount, Dictionary<string, int> perRoom)
        {
            totalLights = total;
            lightsOn = onCount;
            lightsOff = offCount;
            lightsPerRoom = perRoom ?? new Dictionary<string, int>();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bgRect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath bgPath = RoundedPanel.GetRoundedRectPath(bgRect, 16))
            using (SolidBrush bgBrush = new SolidBrush(AppColors.CardBackground))
            using (Pen borderPen = new Pen(AppColors.Border, 1f))
            {
                g.FillPath(bgBrush, bgPath);
                g.DrawPath(borderPen, bgPath);
            }

            using (Font titleFont = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(AppColors.PrimaryText))
            {
                g.DrawString("Lighting Statistics (SQL Server Live)", titleFont, titleBrush, 16, 12);
            }

            // Left side: On vs Off summary & ratio bar
            int leftWidth = Math.Max(260, (int)(Width * 0.42));
            DrawOnOffSummary(g, new Rectangle(16, 44, leftWidth - 24, Height - 58));

            // Right side: Lights per Room bar chart (GROUP BY)
            DrawLightsPerRoom(g, new Rectangle(leftWidth + 10, 44, Width - leftWidth - 26, Height - 58));
        }

        private void DrawOnOffSummary(Graphics g, Rectangle area)
        {
            if (area.Width <= 40 || area.Height <= 40) return;

            using (Font labelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 8.5f))
            using (SolidBrush textBrush = new SolidBrush(AppColors.PrimaryText))
            using (SolidBrush mutedBrush = new SolidBrush(AppColors.SecondaryText))
            using (SolidBrush onBrush = new SolidBrush(Color.FromArgb(34, 230, 168)))
            using (SolidBrush offBrush = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                g.DrawString($"Total Lights: {totalLights}", labelFont, textBrush, area.X, area.Y + 4);
                g.DrawString($"Lights On — {lightsOn}", subFont, onBrush, area.X, area.Y + 32);
                g.DrawString($"Lights Off — {lightsOff}", subFont, offBrush, area.X + 130, area.Y + 32);

                int barY = area.Y + 62;
                int barH = 22;
                Rectangle track = new Rectangle(area.X, barY, area.Width, barH);
                using (GraphicsPath trackPath = RoundedPanel.GetRoundedRectPath(track, 10))
                using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(36, 29, 72)))
                {
                    g.FillPath(trackBrush, trackPath);
                }

                if (totalLights > 0 && lightsOn > 0)
                {
                    int onW = Math.Max(14, (int)Math.Round(area.Width * ((double)lightsOn / totalLights)));
                    Rectangle onRect = new Rectangle(area.X, barY, Math.Min(onW, area.Width), barH);
                    using (GraphicsPath onPath = RoundedPanel.GetRoundedRectPath(onRect, 10))
                    {
                        g.FillPath(onBrush, onPath);
                    }
                }

                int pct = totalLights > 0 ? (int)Math.Round(100.0 * lightsOn / totalLights) : 0;
                g.DrawString($"{pct}% Active", subFont, mutedBrush, area.X, barY + 32);
            }
        }

        private void DrawLightsPerRoom(Graphics g, Rectangle area)
        {
            if (area.Width <= 40 || area.Height <= 40) return;

            using (Font headerFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font rowFont = new Font("Segoe UI", 8.5f))
            using (SolidBrush textBrush = new SolidBrush(AppColors.PrimaryText))
            using (SolidBrush mutedBrush = new SolidBrush(AppColors.SecondaryText))
            {
                g.DrawString("Lights per Room (GROUP BY)", headerFont, textBrush, area.X, area.Y + 4);

                if (lightsPerRoom.Count == 0)
                {
                    g.DrawString("No room lighting data loaded.", rowFont, mutedBrush, area.X, area.Y + 34);
                    return;
                }

                int maxCount = 1;
                foreach (var kv in lightsPerRoom)
                {
                    if (kv.Value > maxCount) maxCount = kv.Value;
                }

                Color[] palette =
                {
                    Color.FromArgb(168, 85, 247),
                    Color.FromArgb(59, 130, 246),
                    Color.FromArgb(34, 211, 238),
                    Color.FromArgb(34, 197, 94),
                    Color.FromArgb(245, 158, 11)
                };

                int y = area.Y + 28;
                int rowH = 22;
                int labelW = 115;
                int countW = 32;
                int barMaxW = Math.Max(40, area.Width - labelW - countW - 10);
                int idx = 0;

                foreach (var kv in lightsPerRoom)
                {
                    if (y + rowH > area.Bottom) break;

                    g.DrawString(kv.Key, rowFont, textBrush, area.X, y + 2);

                    Rectangle bgBar = new Rectangle(area.X + labelW, y + 4, barMaxW, 14);
                    using (GraphicsPath bgPath = RoundedPanel.GetRoundedRectPath(bgBar, 6))
                    using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(36, 29, 72)))
                    {
                        g.FillPath(bgBrush, bgPath);
                    }

                    if (kv.Value > 0)
                    {
                        int fillW = Math.Max(10, (int)Math.Round(barMaxW * ((double)kv.Value / maxCount)));
                        Rectangle fillBar = new Rectangle(area.X + labelW, y + 4, fillW, 14);
                        using (GraphicsPath fillPath = RoundedPanel.GetRoundedRectPath(fillBar, 6))
                        using (SolidBrush fillBrush = new SolidBrush(palette[idx % palette.Length]))
                        {
                            g.FillPath(fillBrush, fillPath);
                        }
                    }

                    g.DrawString(kv.Value.ToString(), rowFont, mutedBrush, area.X + labelW + barMaxW + 8, y + 2);
                    y += rowH;
                    idx++;
                }
            }
        }
    }
}
