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
        ShowActiveGpu();
    }

    void ShowActiveGpu()
    {
        var id = session?.CurrentSharp?.AdapterLuid;
        var actual = adapters.FirstOrDefault(d => d.Luid == id);
        var expected = GraphicsAdapter.Resolve(adapters,prefs.Options.SharpAdapter);
        AdapterStatus.Text = id == null ? "Chọn GPU dựng hình cho lần chiếu hoặc thử độ nét tiếp theo." :
            "Đang dựng hình · " + (actual?.Model ?? "GPU chưa nhận diện") +
            (prefs.Options.SharpAdapter != null && expected?.Luid != id ? " · khác lựa chọn, thử lại ở phiên sau." : "");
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
}
