using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Brushes = System.Windows.Media.Brushes;

namespace KeyPaw
{
    internal sealed class PetWindow : Window
    {
        private const string PetName = "猫爪同频";
        private const string InputUnavailable = "键鼠输入连接失败";
        private const uint IgnoreSizeZOrderAndActivation = 0x0001 | 0x0004 | 0x0010;
        private readonly Settings settings;
        private readonly PetArt art;
        private readonly Forms.NotifyIcon tray;
        private readonly Icon trayIcon;
        private readonly Forms.ContextMenuStrip trayMenu;
        private readonly KeyLabels keyLabels = new KeyLabels();
        private RawInput input;
        private DisplayOptionsWindow displayOptions;
        private bool acceptingInput;
        private IntPtr handle;
        private bool paused;
        private bool inputAvailable = true;
        private bool closed;
        private static readonly string[] SizeLabels = { "小", "中", "大" };
        private static readonly string[] SceneLabels = { "写实逐帧", "经典正面" };

        internal PetWindow(Settings settings)
        {
            this.settings = settings;
            art = new PetArt(settings);
            Title = PetName;
            Width = settings.DisplayWidth;
            Height = Width * PetArt.AspectHeight;
            Opacity = settings.WindowOpacity / 100.0;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            UseLayoutRounding = true;
            Topmost = settings.Topmost;
            Content = art;
            ContextMenu = new ContextMenu();
            ContextMenu.Opened += (sender, args) => PopulateWindowMenu();

            trayIcon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            trayMenu = new Forms.ContextMenuStrip();
            trayMenu.Opening += (sender, args) => PopulateTrayMenu();
            tray = new Forms.NotifyIcon { Text = PetName, Icon = trayIcon, ContextMenuStrip = trayMenu, Visible = true };
            tray.MouseDoubleClick += (sender, args) =>
            {
                if (args.Button == Forms.MouseButtons.Left)
                    ToggleVisibility();
            };

            IsVisibleChanged += (sender, args) => UpdateInput();
            Loaded += (sender, args) => PlaceWindow(settings.X, settings.Y);
            LocationChanged += (sender, args) =>
            {
                if (IsLoaded && IsVisible && displayOptions == null)
                    CapturePosition();
            };
        }

        protected override void OnSourceInitialized(EventArgs args)
        {
            base.OnSourceInitialized(args);
            var source = (HwndSource)PresentationSource.FromVisual(this);
            handle = source.Handle;
            input = new RawInput(source, OnKey, (x, y, buttons, wheel) =>
            {
                if (acceptingInput)
                    art.MouseInput(x, y, buttons, wheel);
            });
            UpdateInput();
        }

        private void OnKey(KeyStroke key)
        {
            if (!acceptingInput)
                return;
            keyLabels.Track(key);
            if (key.Released)
                return;
            bool printable = false;
            string label = settings.ShowKeyBubbles ? keyLabels.Describe(key, out printable) : null;
            art.Tap(label, printable);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
        {
            base.OnMouseLeftButtonDown(args);
            if (args.Handled || args.ButtonState != MouseButtonState.Pressed)
                return;
            args.Handled = true;
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                if (Mouse.LeftButton == MouseButtonState.Pressed)
                    throw;
            }
            CapturePosition();
            settings.Save();
        }

        protected override void OnClosed(EventArgs args)
        {
            closed = true;
            acceptingInput = false;
            if (displayOptions != null && displayOptions.IsVisible)
                displayOptions.Close();
            if (input != null)
                input.Dispose();
            art.Rest();
            settings.Save();
            tray.Visible = false;
            tray.Dispose();
            ClearTrayMenu();
            trayMenu.Dispose();
            if (trayIcon != null)
                trayIcon.Dispose();
            base.OnClosed(args);
        }

        internal void Reveal()
        {
            if (closed || IsVisible)
                return;
            Show();
            UpdateLayout();
            PlaceWindow(settings.X, settings.Y);
        }

        private void ToggleVisibility()
        {
            if (IsVisible)
                Hide();
            else
                Reveal();
        }

        private void TogglePause()
        {
            paused = !paused;
            UpdateInput();
        }

        private void UpdateInput()
        {
            if (closed || input == null)
                return;
            bool requested = IsVisible && !paused;
            inputAvailable = input.SetEnabled(requested);
            if (requested && inputAvailable && !acceptingInput)
                keyLabels.Reset();
            acceptingInput = requested && inputAvailable;
            if (acceptingInput)
                art.Resume();
            else
                art.Rest();
            tray.Text = !inputAvailable ? PetName + " · " + InputUnavailable
                : paused ? PetName + " · 已暂停" : PetName;
        }

        private void ToggleKeyBubbles()
        {
            settings.ShowKeyBubbles = !settings.ShowKeyBubbles;
            if (!settings.ShowKeyBubbles)
                art.ClearKeyboardBubbles();
            settings.Save();
        }

        private void ToggleTopmost()
        {
            settings.Topmost = Topmost = !Topmost;
            settings.Save();
        }

        private void SetSize(int index)
        {
            if (displayOptions != null || (settings.SizeIndex == index && !settings.CustomWidth.HasValue))
                return;
            settings.SizeIndex = index;
            settings.CustomWidth = null;
            Width = settings.DisplayWidth;
            Height = Width * PetArt.AspectHeight;
            // Size changes may also be selected from the tray while the pet is hidden.
            if (IsVisible)
                UpdateLayout();
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)(() =>
            {
                if (closed)
                    return;
                PlaceWindow(settings.X, settings.Y);
                settings.Save();
            }));
        }

        private void EditDisplay()
        {
            if (displayOptions != null)
            {
                displayOptions.Activate();
                return;
            }

            int originalWidth = settings.DisplayWidth;
            int originalOpacity = settings.WindowOpacity;
            int? originalX = settings.X;
            int? originalY = settings.Y;
            var dialog = new DisplayOptionsWindow(originalWidth, originalOpacity,
                (width, opacity) => PreviewDisplay(width, opacity, originalX, originalY));
            if (IsVisible)
                dialog.Owner = this;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (IsVisible)
                dialog.Loaded += (sender, args) => PositionDisplayOptions(dialog);
            displayOptions = dialog;
            try
            {
                bool saved = dialog.ShowDialog() == true;
                if (closed)
                    return;
                if (saved)
                {
                    if (dialog.PetWidth != originalWidth)
                    {
                        int preset = Array.IndexOf(Settings.Widths, dialog.PetWidth);
                        if (preset >= 0)
                        {
                            settings.SizeIndex = preset;
                            settings.CustomWidth = null;
                        }
                        else
                            settings.CustomWidth = dialog.PetWidth;
                    }
                    settings.WindowOpacity = dialog.PetOpacity;
                    if (IsVisible)
                        CapturePosition();
                    settings.Save();
                }
                else
                    PreviewDisplay(originalWidth, originalOpacity, originalX, originalY);
            }
            finally
            {
                displayOptions = null;
            }
        }

        private void PositionDisplayOptions(DisplayOptionsWindow dialog)
        {
            var dialogHandle = new WindowInteropHelper(dialog).Handle;
            WindowRect pet, options;
            if (!GetWindowRect(handle, out pet) || !GetWindowRect(dialogHandle, out options))
                return;
            Rectangle work = Forms.Screen.FromHandle(handle).WorkingArea;
            int width = options.Right - options.Left;
            int height = options.Bottom - options.Top;
            const int gap = 18;
            int x = pet.Left - width - gap;
            int y = pet.Top;
            if (x < work.Left)
                x = pet.Right + gap;
            if (x + width > work.Right)
            {
                x = pet.Left;
                y = pet.Top - height - gap;
                if (y < work.Top)
                    y = pet.Bottom + gap;
            }
            x = Math.Max(work.Left, Math.Min(work.Right - width, x));
            y = Math.Max(work.Top, Math.Min(work.Bottom - height, y));
            SetWindowPos(dialogHandle, IntPtr.Zero, x, y, 0, 0, IgnoreSizeZOrderAndActivation);
        }

        private void PreviewDisplay(int width, int opacity, int? x, int? y)
        {
            Opacity = opacity / 100.0;
            if (Width == width)
                return;
            Width = width;
            Height = width * PetArt.AspectHeight;
            if (IsVisible)
            {
                UpdateLayout();
                PlaceWindow(x, y, false);
            }
        }

        private void ResetPosition()
        {
            if (displayOptions != null)
                return;
            PlaceWindow(null, null);
            settings.Save();
        }

        private void PlaceWindow(int? x, int? y, bool savePosition = true)
        {
            WindowRect bounds;
            if (handle == IntPtr.Zero || !GetWindowRect(handle, out bounds))
                return;

            bool hasPosition = x.HasValue && y.HasValue;
            var screen = hasPosition ? Forms.Screen.FromPoint(new System.Drawing.Point(x.Value, y.Value))
                : Forms.Screen.PrimaryScreen;
            Rectangle work = screen.WorkingArea;
            int windowWidth = bounds.Right - bounds.Left;
            int windowHeight = bounds.Bottom - bounds.Top;
            int maxX = Math.Max(work.Left, work.Right - windowWidth);
            int maxY = Math.Max(work.Top, work.Bottom - windowHeight);
            int left = hasPosition ? Math.Max(work.Left, Math.Min(maxX, x.Value)) : Math.Max(work.Left, maxX - 18);
            int top = hasPosition ? Math.Max(work.Top, Math.Min(maxY, y.Value)) : Math.Max(work.Top, maxY - 16);
            if (SetWindowPos(handle, IntPtr.Zero, left, top, 0, 0, IgnoreSizeZOrderAndActivation) && savePosition)
                CapturePosition();
        }

        private void CapturePosition()
        {
            WindowRect bounds;
            if (handle != IntPtr.Zero && GetWindowRect(handle, out bounds))
            {
                settings.X = bounds.Left;
                settings.Y = bounds.Top;
            }
        }

        private IEnumerable<MenuEntry> MenuEntries(bool fromTray)
        {
            if (fromTray)
                yield return new MenuEntry(IsVisible ? "隐藏桌宠" : "显示桌宠", ToggleVisibility);
            if (!inputAvailable)
                yield return new MenuEntry(InputUnavailable);
            yield return new MenuEntry("暂停键鼠动画", TogglePause, paused);
            yield return new MenuEntry("显示键盘气泡", ToggleKeyBubbles, settings.ShowKeyBubbles);
            yield return new MenuEntry("显示键盘数据", () => ChangeAppearance(() => settings.ShowStats = !settings.ShowStats), settings.ShowStats);
            yield return new MenuEntry("外观") { Children = AppearanceOptions() };
            yield return new MenuEntry("展示动作")
            {
                Children = new[]
                {
                    new MenuEntry("眨眼", () => ShowAction(PetAction.Blink)),
                    new MenuEntry("打哈欠", () => ShowAction(PetAction.Yawn)),
                    new MenuEntry("喝咖啡", () => ShowAction(PetAction.Coffee)),
                    new MenuEntry("敲键盘", () => ShowAction(PetAction.Keyboard)),
                    new MenuEntry("操作鼠标", () => ShowAction(PetAction.Mouse))
                }
            };
            yield return new MenuEntry("始终置顶", ToggleTopmost, Topmost);
            yield return Choices("桌宠大小", SizeLabels, settings.CustomWidth.HasValue ? -1 : settings.SizeIndex, SetSize);
            yield return new MenuEntry("大小和透明度…", EditDisplay);
            yield return new MenuEntry("回到右下角", ResetPosition);
            yield return new MenuEntry(null);
            if (!fromTray)
                yield return new MenuEntry("隐藏到托盘", ToggleVisibility);
            yield return new MenuEntry("退出", Close);
        }

        private void ShowAction(PetAction action)
        {
            Reveal();
            art.Demonstrate(action);
        }

        private MenuEntry[] AppearanceOptions()
        {
            var options = new List<MenuEntry>
            {
                Choices("画面风格", SceneLabels, settings.PhotoStyle ? 0 : 1,
                    index => ChangeAppearance(() => settings.PhotoStyle = index == 0)),
                Choices(settings.PhotoStyle ? "数据面板配色" : "主题皮肤", Array.ConvertAll(PetTheme.All, theme => theme.Name),
                    settings.ThemeIndex, index => ChangeAppearance(() => settings.ThemeIndex = index))
            };
            if (settings.PhotoStyle)
                options.Add(Choices("写实猫咪", PhotoSkin.Names, settings.PhotoSkinIndex,
                    index => ChangeAppearance(() => settings.PhotoSkinIndex = index)));
            if (!settings.PhotoStyle)
            {
                options.Add(Choices("猫咪", PetCostume.Names, settings.CatIndex,
                    index => ChangeAppearance(() => settings.CatIndex = index)));
                options.Add(Choices("桌面设备", DeskEquipment.Names, settings.EquipmentIndex,
                    index => ChangeAppearance(() => settings.EquipmentIndex = index)));
                options.Add(new MenuEntry("戴墨镜", () => ChangeAppearance(() => settings.Glasses = !settings.Glasses), settings.Glasses));
                options.Add(new MenuEntry("戴耳机", () => ChangeAppearance(() => settings.Headphones = !settings.Headphones), settings.Headphones));
            }
            return options.ToArray();
        }

        private void ChangeAppearance(Action update)
        {
            update();
            art.ApplyAppearance(settings);
            settings.Save();
        }

        private static MenuEntry Choices(string label, string[] options, int selected, Action<int> choose)
        {
            var items = new MenuEntry[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                items[i] = new MenuEntry(options[i], () => choose(index), index == selected);
            }
            return new MenuEntry(label) { Children = items };
        }

        private void PopulateWindowMenu()
        {
            ContextMenu.Items.Clear();
            foreach (MenuEntry option in MenuEntries(false))
                ContextMenu.Items.Add(option.Label == null ? (object)new Separator() : CreateWindowItem(option));
        }

        private void PopulateTrayMenu()
        {
            ClearTrayMenu();
            foreach (MenuEntry option in MenuEntries(true))
                trayMenu.Items.Add(option.Label == null ? (Forms.ToolStripItem)new Forms.ToolStripSeparator() : CreateTrayItem(option));
        }

        private void ClearTrayMenu()
        {
            while (trayMenu.Items.Count != 0)
                trayMenu.Items[0].Dispose();
        }

        private static MenuItem CreateWindowItem(MenuEntry option)
        {
            var item = new MenuItem
            {
                Header = option.Label,
                IsEnabled = option.Command != null || option.Children != null,
                IsCheckable = option.Selected.HasValue,
                IsChecked = option.Selected.GetValueOrDefault()
            };
            if (option.Command != null)
                item.Click += (sender, args) => option.Command();
            if (option.Children != null)
                foreach (MenuEntry child in option.Children)
                    item.Items.Add(CreateWindowItem(child));
            return item;
        }

        private static Forms.ToolStripMenuItem CreateTrayItem(MenuEntry option)
        {
            var item = new Forms.ToolStripMenuItem(option.Label)
            {
                Enabled = option.Command != null || option.Children != null,
                Checked = option.Selected.GetValueOrDefault()
            };
            if (option.Command != null)
                item.Click += (sender, args) => option.Command();
            if (option.Children != null)
                foreach (MenuEntry child in option.Children)
                    item.DropDownItems.Add(CreateTrayItem(child));
            return item;
        }

        private sealed class MenuEntry
        {
            internal readonly string Label;
            internal readonly Action Command;
            internal readonly bool? Selected;
            internal MenuEntry[] Children;

            internal MenuEntry(string label, Action command = null, bool? selected = null)
            {
                Label = label;
                Command = command;
                Selected = selected;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr window, out WindowRect rect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}
