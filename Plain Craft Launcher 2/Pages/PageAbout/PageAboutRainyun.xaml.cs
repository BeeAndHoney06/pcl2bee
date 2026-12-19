using System.Windows.Input;

namespace PCL;

public partial class PageAboutRainyun
{
    private const string RainyunUrl = "https://www.rainyun.com/Golden22_";

    public PageAboutRainyun()
    {
        InitializeComponent();
    }

    private void BtnRainyun_Click(object sender, MouseButtonEventArgs e)
        => ModBase.OpenWebsite(RainyunUrl);
}