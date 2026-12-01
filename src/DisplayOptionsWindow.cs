using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace KeyPaw
{
    internal sealed class DisplayOptionsWindow : Window
    {
        private readonly Slider widthSlider, opacitySlider;
        internal int PetWidth { get { return (int)widthSlider.Value; } }
        internal int PetOpacity { get { return (int)opacitySlider.Value; } }

        internal DisplayOptionsWindow(int width, int opacity, Action<int, int> preview)
        {
            Title = "大小和透明度";
            Width = 388;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            FontSize = 14;
            Background = PetTheme.Solid(0xF3F7F6);

            var layout = new StackPanel { Margin = new Thickness(22, 21, 22, 18) };
            layout.Children.Add(SliderField("桌宠宽度", " px", Settings.MinWidth, Settings.MaxWidth, width, out widthSlider));
            layout.Children.Add(SliderField("不透明度", "%", 0, 100, opacity, out opacitySlider));
            widthSlider.ValueChanged += (sender, args) => preview(PetWidth, PetOpacity);
            opacitySlider.ValueChanged += (sender, args) => preview(PetWidth, PetOpacity);

            layout.Children.Add(new TextBlock
            {
                Text = "拖动滑块实时预览。设为 0% 后，可从托盘恢复。",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                Foreground = PetTheme.Solid(0x465E60),
                Margin = new Thickness(0, 2, 0, 16)
            });
            var buttons = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Orientation = Orientation.Horizontal };
            var cancel = new Button { Content = "取消", MinWidth = 76, MinHeight = 32, IsCancel = true };
            var save = new Button
            {
                Content = "保存", MinWidth = 84, MinHeight = 32, IsDefault = true,
                Background = PetTheme.Solid(0xC4E9D9), Margin = new Thickness(8, 0, 0, 0)
            };
            save.Click += (sender, args) => DialogResult = true;
            buttons.Children.Add(cancel);
            buttons.Children.Add(save);
            layout.Children.Add(buttons);
            Content = layout;
        }

        private static UIElement SliderField(string label, string unit, int min, int max, int value, out Slider slider)
        {
            var group = new StackPanel { Margin = new Thickness(0, 0, 0, 13) };
            var heading = new DockPanel { LastChildFill = false };
            var labelText = new TextBlock { Text = label, FontWeight = FontWeights.SemiBold };
            var amount = new TextBlock
            {
                Text = value.ToString(CultureInfo.InvariantCulture) + unit,
                FontWeight = FontWeights.SemiBold,
                Foreground = PetTheme.Solid(0x225B52)
            };
            DockPanel.SetDock(amount, Dock.Right);
            heading.Children.Add(labelText);
            heading.Children.Add(amount);

            slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                Value = value,
                SmallChange = 1,
                LargeChange = 10,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                IsMoveToPointEnabled = true,
                Margin = new Thickness(0, 9, 0, 0)
            };
            AutomationProperties.SetName(slider, label);
            slider.ValueChanged += (sender, args) => amount.Text = args.NewValue.ToString("0", CultureInfo.InvariantCulture) + unit;
            group.Children.Add(heading);
            group.Children.Add(slider);
            return group;
        }
    }
}
