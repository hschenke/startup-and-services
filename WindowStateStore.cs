using System;
using System.Drawing;
using System.IO;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StartupAndServices
{
    internal static class WindowStateStore
    {
        private const string RegKeyPath = @"Software\StartupAndServices";
        private const string ValLeft = "Left";
        private const string ValTop = "Top";
        private const string ValWidth = "Width";
        private const string ValHeight = "Height";
        private const string ValMaximized = "Maximized";
        private const int Missing = int.MinValue;

        public static void Restore(Form form)
        {
            if (form == null) { return; }
            try
            {
                int left = SystemInterop.GetRegDword(Registry.CurrentUser, RegKeyPath, ValLeft, Missing);
                int top = SystemInterop.GetRegDword(Registry.CurrentUser, RegKeyPath, ValTop, Missing);
                int width = SystemInterop.GetRegDword(Registry.CurrentUser, RegKeyPath, ValWidth, Missing);
                int height = SystemInterop.GetRegDword(Registry.CurrentUser, RegKeyPath, ValHeight, Missing);
                int maximized = SystemInterop.GetRegDword(Registry.CurrentUser, RegKeyPath, ValMaximized, 0);

                if (width < form.MinimumSize.Width || height < form.MinimumSize.Height) { return; }

                Rectangle targetScreen = FindVisibleWorkingArea(left, top, width, height);
                if (!targetScreen.IsEmpty)
                {
                    int clampedW = Math.Min(width, targetScreen.Width);
                    int clampedH = Math.Min(height, targetScreen.Height);
                    form.StartPosition = FormStartPosition.Manual;
                    form.Bounds = new Rectangle(left, top, clampedW, clampedH);
                }
                else
                {
                    Rectangle primary = Screen.PrimaryScreen.WorkingArea;
                    form.Size = new Size(Math.Min(width, primary.Width), Math.Min(height, primary.Height));
                }

                if (maximized == 1) { form.WindowState = FormWindowState.Maximized; }
            }
            catch (SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        public static void Save(Form form, Rectangle normalBounds)
        {
            if (form == null) { return; }
            try
            {
                Rectangle bounds = ResolveBoundsToSave(form, normalBounds);
                bool validSize = bounds.Width >= form.MinimumSize.Width && bounds.Height >= form.MinimumSize.Height;
                if (!validSize || bounds.X <= -10000 || bounds.Y <= -10000) { return; }

                SystemInterop.SetRegDword(Registry.CurrentUser, RegKeyPath, ValLeft, bounds.X);
                SystemInterop.SetRegDword(Registry.CurrentUser, RegKeyPath, ValTop, bounds.Y);
                SystemInterop.SetRegDword(Registry.CurrentUser, RegKeyPath, ValWidth, bounds.Width);
                SystemInterop.SetRegDword(Registry.CurrentUser, RegKeyPath, ValHeight, bounds.Height);
                SystemInterop.SetRegDword(Registry.CurrentUser, RegKeyPath, ValMaximized, form.WindowState == FormWindowState.Maximized ? 1 : 0);
            }
            catch (SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        private static Rectangle ResolveBoundsToSave(Form form, Rectangle normalBounds)
        {
            if (form.WindowState == FormWindowState.Normal) { return form.Bounds; }
            if (normalBounds.Width >= form.MinimumSize.Width && normalBounds.Height >= form.MinimumSize.Height) { return normalBounds; }
            return form.RestoreBounds;
        }

        private static Rectangle FindVisibleWorkingArea(int left, int top, int width, int height)
        {
            if (left == Missing || top == Missing) { return Rectangle.Empty; }
            var titleStrip = new Rectangle(left + 40, top, Math.Max(80, width - 80), 40);
            foreach (Screen screen in Screen.AllScreens)
            {
                if (screen.WorkingArea.IntersectsWith(titleStrip)) { return screen.WorkingArea; }
            }
            return Rectangle.Empty;
        }
    }
}
