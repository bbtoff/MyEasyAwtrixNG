// Themes, fenetres de question et petites touches d'affichage
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace MonHorloge
{
    public partial class Main
    {
        // Les couleurs du theme clair servent de noms ; les autres themes les traduisent
        static readonly string[] Keys_ = { "#F1F3F7", "#FEFEFE", "#FDFDFD", "#1C2230", "#5A6275", "#6B7386", "#E8EBF2", "#2952E3", "#C3C9D6", "#B9C0CF", "#DDE2EC", "#1B7A45", "#B3261E", "#1E9E58", "#DCE4FF", "#7FA0FF" };
        static readonly string[] Dark = { "#12141A", "#1D2029", "#14171E", "#ECEFF6", "#A3ABBD", "#8C94A7", "#2C313D", "#4468F0", "#4D5467", "#454C5E", "#2C313D", "#62D392", "#FF8F85", "#2BA864", "#2B3760", "#8CA8FF" };
        static readonly string[] Gray = { "#383C45", "#484D58", "#3C404A", "#F5F6F8", "#CBD0DA", "#B4BAC6", "#5B616E", "#4A6BE6", "#7C8392", "#7C8392", "#5B616E", "#8DE5B2", "#FFB8B0", "#2BA864", "#5A6A9C", "#A9BEFF" };
        static string theme = "Clair";
        static string C(string c) { int i = theme == "Clair" ? -1 : Array.IndexOf(Keys_, c.ToUpper()); return i < 0 ? c : (theme == "Gris" ? Gray : Dark)[i]; }
        static string ThemeFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonHorloge", "theme.txt"); } }
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

        void LoadTheme()
        {
            try { theme = File.ReadAllText(ThemeFile).Trim(); }
            catch { object v = null; try { v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1); } catch { } theme = v is int && (int)v == 0 ? "Sombre" : "Clair"; }
            if (!new[] { "Clair", "Gris", "Sombre" }.Contains(theme)) theme = "Clair"; ApplyTheme(); SourceInitialized += (o, e) => TitleBar(this);
        }
        void ApplyTheme()
        {
            var x = Theme + Extra + "</ResourceDictionary>"; foreach (var k in Keys_) x = x.Replace(k, C(k));
            Resources = (ResourceDictionary)XamlReader.Parse(x); Background = B("#F1F3F7"); Foreground = B("#1C2230"); TitleBar(this);
        }
        static void TitleBar(Window w) { try { var h = new WindowInteropHelper(w).Handle; int v = theme == "Clair" ? 0 : 1; if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref v, 4); } catch { } }
        async Task SetTheme(string t)
        {
            theme = t; try { Directory.CreateDirectory(Path.GetDirectoryName(ThemeFile)); File.WriteAllText(ThemeFile, t); } catch { }
            ApplyTheme(); if (clock != null) await ShowClock(); else ShowFinder(false);
        }
        UIElement ThemePicker()
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var t in new[] { "Clair", "Gris", "Sombre" }) { var n = t; var r = new RadioButton { Content = t, GroupName = "theme", IsChecked = t == theme, Style = (Style)Resources["Tab"], FontSize = 13, Padding = new Thickness(10, 5, 10, 5) }; r.Checked += async (o, e) => await Try(() => SetTheme(n)); p.Children.Add(r); }
            return new Border { Background = B("#DDE2EC"), CornerRadius = new CornerRadius(9), Padding = new Thickness(2), Child = p, VerticalAlignment = VerticalAlignment.Center };
        }
        // Question dans le style de l'appli ; Echap et Entree gardent le choix prudent
        bool Dialog(string title, string text, string yes, string no)
        {
            var w = new Window { Title = "MyEasyAwtrixNG", Owner = this, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = B("#FEFEFE"), Foreground = Foreground, Resources = Resources, FontFamily = FontFamily, FontSize = 14 };
            w.SourceInitialized += (o, e) => TitleBar(w); w.Content = DialogBody(title, text, yes, no, w); return w.ShowDialog() == true;
        }
        UIElement DialogBody(string title, string text, string yes, string no, Window w)
        {
            var y = new Button { Content = yes }; var n = new Button { Content = no, Style = (Style)Resources["Go"], IsCancel = true, IsDefault = true, Margin = new Thickness(8, 0, 0, 0) }; if (w != null) y.Click += (o, e) => w.DialogResult = true;
            var b = Row(y, n); b.HorizontalAlignment = HorizontalAlignment.Right; var t = T(text, 14, false, "#5A6275"); t.LineHeight = 21; var c = Col(T(title, 19, true, null), M(t, 0, 8, 0, 20), b); c.Width = 420; return M(c, 26, 22, 26, 22);
        }
        const string WebTitle = "Attention, salle des machines !";
        const string WebText = "Ici se trouvent les vrais réglages de l'horloge : Wi-Fi, mises à jour, remise à zéro… On regarde, on se balade, mais on ne fait pas n'importe quoi :)\n\nDans le doute, demande à un grand qui s'y connaît.";
        Task OpenWeb()
        {
            if (Dialog(WebTitle, WebText, "Promis, je fais attention", "Je reste ici")) System.Diagnostics.Process.Start("http://" + clock.Host + "/"); return Task.FromResult(0);
        }
        // Petit mot de bienvenue en LED sur la page de recherche
        static int[] HelloFrame(double t)
        {
            string[] g = { "111 010 100 101 111 1", "100 101 100 101 010 1", "111 111 100 101 010 1", "001 101 100 101 010 0", "111 101 111 111 010 1" }; var px = new int[256];
            for (int y = 0; y < 5; y++) for (int x = 0; x < g[y].Length; x++) if (g[y][x] == '1') px[(y + 1) * 32 + x + 6] = Hue((x / 26.0 - t * .25) % 1); return px;
        }
        static int Hue(double h) { h = (h + 1) % 1 * 6; Func<double, int> f = n => { double k = (n + h) % 6; return (int)(255 * (1 - Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))))); }; return f(5) << 16 | f(3) << 8 | f(1); }

        const string Extra = @"
<Style TargetType='RadioButton'><Setter Property='Foreground' Value='#1C2230'/><Setter Property='VerticalContentAlignment' Value='Center'/></Style>
<Style TargetType='Expander'><Setter Property='Foreground' Value='#5A6275'/></Style>
<Style TargetType='ToolTip'><Setter Property='Background' Value='#FEFEFE'/><Setter Property='Foreground' Value='#1C2230'/><Setter Property='BorderBrush' Value='#B9C0CF'/></Style>
<Style TargetType='PasswordBox'><Setter Property='Background' Value='#FDFDFD'/><Setter Property='Foreground' Value='#1C2230'/><Setter Property='CaretBrush' Value='#1C2230'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='PasswordBox'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='#B9C0CF' BorderThickness='1.5' CornerRadius='8'><ScrollViewer x:Name='PART_ContentHost'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#2952E3'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Thumb' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Border Background='#C3C9D6' CornerRadius='4' Margin='2,0'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollBar'><Style.Triggers><Trigger Property='Orientation' Value='Vertical'><Setter Property='Width' Value='12'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Border Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource Thumb}' MinHeight='36'/></Track.Thumb></Track></Border></ControlTemplate></Setter.Value></Setter></Trigger></Style.Triggers></Style>
<Style x:Key='Knob' TargetType='Thumb'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Thumb'><Ellipse Width='20' Height='20' Fill='White' Stroke='#2952E3' StrokeThickness='5'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Slider'><Setter Property='Cursor' Value='Hand'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Grid Height='26' Background='Transparent'><Border Height='6' CornerRadius='3' Background='#C3C9D6'/><Track x:Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='6' CornerRadius='3' Background='#2952E3'/></Grid></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False' Opacity='0'/></Track.IncreaseRepeatButton><Track.Thumb><Thumb Style='{StaticResource Knob}'/></Track.Thumb></Track></Grid><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ProgressBar'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ProgressBar'><Grid><Border x:Name='PART_Track' CornerRadius='3' Background='{TemplateBinding Background}'/><Border x:Name='PART_Indicator' CornerRadius='3' HorizontalAlignment='Left' Background='{TemplateBinding Foreground}'/></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ComboBoxItem'><Setter Property='Foreground' Value='#1C2230'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border x:Name='b' Padding='10,7' CornerRadius='6' Background='Transparent'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#DCE4FF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ComboBox'><Setter Property='Foreground' Value='#1C2230'/><Setter Property='FontSize' Value='14'/><Setter Property='MinHeight' Value='38'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'><Grid><ToggleButton Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'><ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='#FDFDFD' BorderBrush='#B9C0CF' BorderThickness='1.5' CornerRadius='8'><Path Data='M0,0 L5,5 L10,0' Stroke='#5A6275' StrokeThickness='2' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border></ControlTemplate></ToggleButton.Template></ToggleButton>
<ContentPresenter x:Name='c' Margin='11,0,32,0' VerticalAlignment='Center' IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}'/><TextBox x:Name='PART_EditableTextBox' Visibility='Collapsed' Margin='2,2,32,2' BorderThickness='0' VerticalAlignment='Center'/>
<Popup x:Name='PART_Popup' AllowsTransparency='True' IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' Focusable='False'><Border Background='#FEFEFE' BorderBrush='#B9C0CF' BorderThickness='1' CornerRadius='8' Padding='4' Margin='0,4,0,0' MinWidth='{TemplateBinding ActualWidth}' MaxHeight='300'><ScrollViewer VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer></Border></Popup></Grid>
<ControlTemplate.Triggers><Trigger Property='IsEditable' Value='True'><Setter TargetName='PART_EditableTextBox' Property='Visibility' Value='Visible'/><Setter TargetName='c' Property='Visibility' Value='Collapsed'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";
    }
}
