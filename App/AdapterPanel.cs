using System.Windows.Controls;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    GraphicsAdapter[] adapters = [];
    bool choosingGpu;
    void ShowAdapters(bool scan)
    {
        if (AdapterPicker == null) return;
        choosingGpu = true;
        try
        {
            if (scan) adapters = GraphicsDevices.List();
            var saved = prefs.Options.SharpAdapter;
            var device = GraphicsAdapter.Resolve(adapters,saved);
            var items = new List<string> { "Tự động · GPU mặc định" };
            items.AddRange(adapters.Select(d => d.Model));
            if (saved != null && device == null) items.Add("GPU đã lưu không khả dụng · dùng tự động");
            AdapterPicker.ItemsSource = items;
            AdapterPicker.SelectedIndex = saved == null ? 0 : device == null ? items.Count-1 : Array.IndexOf(adapters,device)+1;
        }
        finally { choosingGpu = false; }
        GpuDuel.Visibility = adapters.Length > 1 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        ShowActiveGpu();
    }

    void ShowActiveGpu()
    {
        var id = session?.CurrentSharp?.AdapterLuid;
        var actual = adapters.FirstOrDefault(d => d.Luid == id);
        var decoding = session?.CurrentSharp?.DecoderLuid;
        var decoder = adapters.FirstOrDefault(d=>d.Luid==decoding);
        var expected = GraphicsAdapter.Resolve(adapters,prefs.Options.SharpAdapter);
        AdapterStatus.Text = id == null ? "Chọn GPU dựng hình cho lần chiếu hoặc thử độ nét tiếp theo." :
            "Đang dựng hình · " + (actual?.Model ?? "GPU chưa nhận diện") +
            (prefs.Options.SharpAdapter != null && expected?.Luid != id ? " · khác lựa chọn, thử lại ở phiên sau." : "") +
            (decoding==null ? "\nChưa xác định GPU giải mã." : decoding==id ? "\nGiải mã và dựng hình trên cùng GPU." :
                "\nGiải mã trên GPU khác · " + (decoder?.Model ?? "chưa rõ tên") + ". Thử So hai GPU.");
    }

    void AdapterChanged(object sender, SelectionChangedEventArgs e)
    {
        int i = AdapterPicker.SelectedIndex;
        if (loading || choosingGpu || i<0 || i>adapters.Length) return;
        prefs.Options = prefs.Options with { SharpAdapter = i==0 ? null : adapters[i-1].Key };
        ForgetProposal();
        StudioResult.Text = "";
        ShowActiveGpu();
        QueueSave();
    }

    void CompareAdaptersClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (device is not { Online:true } || phone == null || !CanDiscover)
        {
            AdapterStatus.Text = "Kết nối điện thoại và dừng chiếu trước khi so GPU.";
            return;
        }
        var first = GraphicsAdapter.Resolve(adapters,prefs.Options.SharpAdapter);
        if (first == null) { AdapterStatus.Text = "Chọn GPU thứ nhất trong danh sách trước khi so."; return; }
        var menu = new ContextMenu { PlacementTarget = GpuDuel };
        foreach (var other in adapters.Where(g=>g.Luid != first.Luid))
        {
            var item = new MenuItem { Header = "So với " + other.Model };
            item.Click += async (_,_) =>
            {
                if (GraphicsAdapter.Resolve(adapters,prefs.Options.SharpAdapter) == first)
                    await MeasureNow(false,compareSharp:true,against:other);
            };
            menu.Items.Add(item);
        }
        menu.IsOpen = menu.HasItems;
    }
}
