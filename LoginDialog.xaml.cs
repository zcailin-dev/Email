using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MailClient.Views;

public sealed partial class LoginDialog : ContentDialog, INotifyPropertyChanged
{
    private bool _canLogin;

    public LoginDialog()
    {
        InitializeComponent();
        ViewModel = this;   // 简化 x:Bind；真实项目里换成独立的 LoginViewModel
    }

    /// <summary>给 x:Bind 用（x:Bind ViewModel.CanLogin）</summary>
    public LoginDialog ViewModel { get; }

    public bool CanLogin
    {
        get => _canLogin;
        private set
        {
            if (_canLogin == value) return;
            _canLogin = value;
            OnPropertyChanged();
        }
    }

    public string Provider { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string AuthCode { get; private set; } = "";

    /// <summary>外部预选服务商：QQ / 163 / 126</summary>
    public void SelectProvider(string tag)
    {
        switch (tag)
        {
            case "163": Provider163.IsChecked = true; break;
            case "126": Provider126.IsChecked = true; break;
            default: ProviderQQ.IsChecked = true; break;
        }
    }

    private void Provider_Checked(object sender, RoutedEventArgs e) => Validate();

    private void Input_Changed(object sender, RoutedEventArgs e) => Validate();

    private void Validate()
    {
        Provider =
            ProviderQQ.IsChecked == true ? "QQ" :
            Provider163.IsChecked == true ? "163" :
            Provider126.IsChecked == true ? "126" : "";

        Email = EmailBox.Text.Trim();
        AuthCode = AuthBox.Password;

        CanLogin = Provider.Length > 0
                && Email.Contains('@')
                && AuthCode.Length >= 6;

        if (HintText is not null)
        {
            HintText.Text = CanLogin
                ? "看起来没问题，点「登录」开始验证"
                : "填写完整后「登录」才会亮起";
        }
    }

    private void ShowHelp_Click(object sender, RoutedEventArgs e)
        => HelpTip.IsOpen = !HelpTip.IsOpen;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
