using BDuong;
using System.Windows;
using System.Windows.Controls;

namespace BDuongStacks;

public partial class MainWindow
{
    bool pickingLook;
    readonly SharpCostBoard costsByMode=new();
    void ShowCosts(Options o)
    {
        ModeCosts.Visibility=Visibility.Collapsed;
        CostContext.Text="Chọn chế độ rồi thử độ nét để xem thời gian lọc GPU p95.";
        if(costsByMode.Last is not { } c || device!=c.Device || o.SharpAdapter!=c.Requested ||
            !adapters.Contains(c.Board))return;
        ModeCosts.Visibility=Visibility.Visible;
        CostLite.Text=costsByMode.Label(SharpMode.Lite);
        CostCompetitive.Text=costsByMode.Label(SharpMode.Competitive);
        CostAdaptive.Text=costsByMode.Label(SharpMode.Adaptive);
        CostUltra.Text=costsByMode.Label(SharpMode.Ultra);
        CostContext.Text=$"Lượt đo gần nhất · {c.Board.Model} · {c.Texture} → {c.Viewport>>>16}×{c.Viewport&65535} · {c.Plan.Fps} FPS tối đa · p95 lọc GPU · ↑ phóng nét";
        if((costsByMode.Impact(SharpModes.Current(o)) ?? costsByMode.ManualImpact(o)) is { } impact) CostContext.Text+="\n"+impact;
        if(costsByMode.Hint(SharpModes.Current(o)) is { } hint) CostContext.Text+="\n"+hint;
    }
    void QuickSharp(object sender,RoutedEventArgs e)
    {
        if(loading)return;
        var next=SharpModes.Select(prefs.Options,sender==QuickOriginal?SharpMode.Original:
            sender==QuickLite?SharpMode.Lite:
            sender==QuickCompetitive?SharpMode.Competitive:sender==QuickAdaptive?SharpMode.Adaptive:SharpMode.Ultra);
        ForgetProposal();
        EndSplit();
        prefs.Options=next;
        loading=true;
        try
        {
            SuperSharp.IsChecked=next.SuperSharp;
            UseLite.IsChecked=next.SharpLite;
            AllowScale.IsChecked=next.SharpUpscale;
            ProtectSharp.IsChecked=next.ProtectSharp;
            Denoise.IsChecked=next.CleanEdges;
            SharpStrength.Value=next.SharpLevel;
            SharpValue.Text=$"Độ nét {next.SharpLevel}%";
            LoadGrade(next.ColorGrade);
        }
        finally { loading=false; }
        session?.AdjustGrade(next,true);
        Summary();
        QueueSave();
    }

    void UpdateLookControls(Options o)
    {
        var quick=SharpModes.Current(o);
        void Mark(Button b,SharpMode mode)
        {
            var style=mode==quick?Glass.Style("Action"):(Style)FindResource(typeof(Button));
            if(b.Style!=style)b.Style=style;
        }
        Mark(QuickOriginal,SharpMode.Original);
        Mark(QuickLite,SharpMode.Lite);
        Mark(QuickCompetitive,SharpMode.Competitive);
        Mark(QuickAdaptive,SharpMode.Adaptive);
        Mark(QuickUltra,SharpMode.Ultra);
        ShowCosts(o);
        pickingLook = true;
        LookChoice.SelectedIndex = Array.FindIndex(SharpLook.Presets, p => p.Look == SharpLook.From(o))+1;
        pickingLook = false;
        LiveSplit.IsEnabled = o.SuperSharp && session?.CurrentSharp is { Enabled: true };
        if (!LiveSplit.IsEnabled) EndSplit();
        LinkGrade.IsEnabled = ReadGrade.IsEnabled = ClearGrade.IsEnabled = ClearBenchmarks.IsEnabled = device is { Online: true };
        GradeLinkInfo.Text = prefs.GameLooks.Count == 0 ?
            "Mở game trên Android rồi lưu bộ màu. Chỉ tự áp dụng khi đã bật GPU Super Sharp." :
            $"{prefs.GameLooks.Count} bộ màu theo game trên điện thoại này. Nạp để chỉnh, bấm Lưu cho game để cập nhật.";
    }

    void ToggleSplit(object sender, RoutedEventArgs e) =>
        session?.CurrentSharp?.Split(LiveSplit.IsChecked == true ? (int)StudioSplit.Value : 0);

    void EndSplit()
    {
        if (LiveSplit.IsChecked != true) return;
        LiveSplit.IsChecked = false;
        session?.CurrentSharp?.Split(0);
    }

    void ChooseLook(object sender, SelectionChangedEventArgs e)
    {
        if (loading || pickingLook || LookChoice.SelectedIndex <= 0) return;
        var preset = SharpLook.Presets[LookChoice.SelectedIndex-1];
        bool lite=preset.Name=="Super Sharp Lite", adaptive=preset.Name=="Adaptive · Wi-Fi";
        UseLite.IsChecked=lite;
        AllowScale.IsEnabled=!lite;
        if(adaptive) ProtectSharp.IsChecked=Denoise.IsChecked=true;
        prefs.Options=prefs.Options with { SharpLite=lite, CleanEdges=Denoise.IsChecked==true,
            ProtectSharp=ProtectSharp.IsChecked==true };
        if (adaptive || lite || preset.Name is "FPS Competitive" or "Performance" or "Balanced" or "Ultra Sharp")
        {
            bool scale = adaptive || preset.Name is "Balanced" or "Ultra Sharp";
            AllowScale.IsChecked = scale;
            prefs.Options = prefs.Options with { SharpUpscale = scale };
        }
        LoadLook(preset.Look);
    }

    void LoadLook(SharpLook look)
    {
        prefs.Options = look.Apply(prefs.Options);
        LoadGrade(look.Color);
        SharpStrength.Value = prefs.Options.SharpLevel;
        RefreshGrade(true);
        QueueSave();
    }

    async void BindGrade(object sender, RoutedEventArgs e)
    {
        if (device is not { Online: true } d) return;
        var original = prefs;
        string? package;
        try { package = await GameTuning.Focus(d, life.Token); }
        catch (OperationCanceledException) { return; }
        if (device != d || original != prefs || closing) return;
        if (package == null) { GradeLinkInfo.Text = "Chưa nhận diện được ứng dụng. Mở game rồi thử lại."; return; }
        bool saved = prefs.GameLooks.TryGetValue(package, out var prior);
        if (sender == LinkGrade)
        {
            if (!saved && prefs.GameLooks.Count >= 128)
            {
                GradeLinkInfo.Text = "Đã đủ 128 liên kết. Bỏ bớt một liên kết trước.";
                return;
            }
            prefs.GameLooks[package] = SharpLook.From(prefs.Options) with
                { Usb=prior.Usb, Wifi=prior.Wifi, WifiLimit=prior.WifiLimit, Cable=prior.Cable, Networks=prior.Networks,
                  References=prior.References };
            session?.AdjustGrade(prefs.Options,false);
            GradeLinkInfo.Text = $"Đã lưu mức nét {prefs.Options.SharpLevel}% và màu cho {package}.";
        }
        else if (!saved) { GradeLinkInfo.Text = $"Chưa lưu màu cho {package}."; return; }
        else if(sender==ClearBenchmarks)
        {
            if(prior.References is not { Length:>0 })
            {
                GradeLinkInfo.Text=$"Không có mốc đo cho {package}.";
                return;
            }
            if(!WriteLook(package,prior with {References=null}))return;
            ForgetProposal(true);
            StudioResult.Text="";
            GradeLinkInfo.Text=$"Đã xóa các mốc đo của {package}. Giữ nguyên màu và cấu hình video.";
            return;
        }
        else if (sender == ReadGrade)
        {
            LoadLook(prior);
            GradeLinkInfo.Text = $"Đã nạp màu của {package} vào cấu hình chung.";
        }
        else
        {
            prefs.GameLooks.Remove(package);
            if (prefs.Options.SuperSharp) session?.CurrentSharp?.ChangeGame(prefs.Options);
            GradeLinkInfo.Text = $"Đã bỏ liên kết màu và tối ưu của {package}.";
        }
        Save();
    }
}
