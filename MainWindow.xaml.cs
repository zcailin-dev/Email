using Email.Models;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using MimeKit;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Graphics;

namespace Email;

public sealed partial class MainWindow : Window
{
    /// <summary>服务商 → IMAP 主机</summary>
    private static readonly Dictionary<string, string> ImapHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["QQ"] = "imap.qq.com",
        ["163"] = "imap.163.com",
        ["126"] = "imap.126.com",
    };

    private readonly ObservableCollection<MailItem> _mails = new();
    private string _provider = "";
    private ImapClient? _imapClient;
    private IMailFolder? _inbox;

    public MainWindow()
    {
        InitializeComponent();

        AppWindow.Resize(new SizeInt32(1180, 760));

        MailList.ItemsSource = _mails;
        MailList.SelectedIndex = 0;

        Closed += (_, _) => _imapClient?.Dispose();

        // 滑动时把超出卡片的部分裁掉，看起来才是「翻页」
        Steps.SizeChanged += (_, _) => Steps.Clip = new RectangleGeometry
        {
            Rect = new Rect(0, 0, Steps.ActualWidth, Steps.ActualHeight)
        };
    }

    // ===================== 登录向导 =====================

    private void Provider_Checked(object sender, RoutedEventArgs e)
    {
        _provider = (sender as RadioButton)?.Tag?.ToString() ?? "";
        ValidateAccount();
    }

    private void Account_Changed(object sender, TextChangedEventArgs e) => ValidateAccount();

    private void ValidateAccount()
    {
        var email = EmailInput.Text.Trim();
        var ok = _provider.Length > 0 && email.Contains('@') && email.Contains('.');

        NextBtn.IsEnabled = ok;
        if (AccountHint is not null)
        {
            AccountHint.Text = ok
                ? "看起来没问题，点「下一步」"
                : "选好服务商、填好邮箱后，按钮才会亮起";
        }
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        AuthSubtitle.Text = $"将为 {EmailInput.Text.Trim()} 登录，请输入该邮箱生成的授权码。";
        SlideToAuth(true);
    }

    private void Back_Click(object sender, RoutedEventArgs e) => SlideToAuth(false);

    private void SlideToAuth(bool toAuth)
    {
        var duration = TimeSpan.FromMilliseconds(280);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        AnimateX(AccountTransform, toAuth ? -70 : 0, duration, ease);
        AnimateX(AuthTransform, toAuth ? 0 : 70, duration, ease);
        AnimateOpacity(StepAccount, toAuth ? 0 : 1, duration);
        AnimateOpacity(StepAuth, toAuth ? 1 : 0, duration);

        StepAccount.IsHitTestVisible = !toAuth;
        StepAuth.IsHitTestVisible = toAuth;
    }

    private static void AnimateX(TranslateTransform transform, double to, TimeSpan duration, EasingFunctionBase ease)
    {
        var animation = new DoubleAnimation
        {
            To = to,
            Duration = duration,
            EasingFunction = ease,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(animation, transform);
        Storyboard.SetTargetProperty(animation, "X");

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private static void AnimateOpacity(UIElement element, double to, TimeSpan duration)
    {
        var animation = new DoubleAnimation
        {
            To = to,
            Duration = duration,
            EnableDependentAnimation = true
        };
        Storyboard.SetTarget(animation, element);
        Storyboard.SetTargetProperty(animation, "Opacity");

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void Auth_Changed(object sender, RoutedEventArgs e)
        => LoginBtn.IsEnabled = AuthInput.Password.Length >= 6;

    private void ToggleAuthHelp_Click(object sender, RoutedEventArgs e)
        => AuthHelp.IsOpen = !AuthHelp.IsOpen;

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        var email = EmailInput.Text.Trim();
        var code = AuthInput.Password;

        LoginBtn.IsEnabled = false;
        AuthHelp.IsOpen = false;
        AuthSubtitle.Text = "正在连接邮箱…";

        try
        {
            _imapClient?.Dispose();
            _imapClient = new ImapClient();

            if (!ImapHosts.TryGetValue(_provider, out var host))
                throw new ArgumentException($"暂不支持的服务商：{_provider}");

            await _imapClient.ConnectAsync(host, 993, SecureSocketOptions.SslOnConnect);
            await _imapClient.AuthenticateAsync(email, code);

            _inbox = _imapClient.Inbox;
            await _inbox.OpenAsync(FolderAccess.ReadOnly);

            var items = await LoadSummariesAsync(_inbox, 30);

            _mails.Clear();
            foreach (var m in items) _mails.Add(m);

            WelcomePanel.Visibility = Visibility.Collapsed;
            MainPanel.Visibility = Visibility.Visible;
            StatusText.Text = $"{_provider} · {email} · 共 {items.Count} 封";

            if (items.Count > 0) MailList.SelectedIndex = 0;
            else ShowEmptyInbox();
        }
        catch (AuthenticationException)
        {
            ShowLoginError("登录失败", "授权码错误，或该邮箱没有开启 IMAP 服务");
        }
        catch (ImapCommandException ex)
        {
            ShowLoginError("服务器拒绝", ex.Message);
        }
        catch (Exception ex)
        {
            ShowLoginError("连接失败", ex.Message);
        }
        finally
        {
            AuthSubtitle.Text = $"将为 {email} 登录，请输入该邮箱生成的授权码。";
            LoginBtn.IsEnabled = AuthInput.Password.Length >= 6;
        }
    }

    private void ShowLoginError(string title, string message)
    {
        AuthHelp.Severity = InfoBarSeverity.Error;
        AuthHelp.Title = title;
        AuthHelp.Message = message;
        AuthHelp.IsOpen = true;
    }

    private void ShowEmptyInbox()
    {
        DetailSubject.Text = "收件箱是空的";
        DetailFrom.Text = "";
        DetailTo.Text = "";
        DetailDate.Text = "";
        DetailBody.Text = "这个邮箱里暂时没有邮件。";
    }

    /// <summary>只取最近 maxCount 封的摘要；最新 10 封顺带取正文，其余点开再取</summary>
    private static async Task<List<MailItem>> LoadSummariesAsync(
        IMailFolder inbox, int maxCount, CancellationToken ct = default)
    {
        if (inbox.Count == 0) return new List<MailItem>();

        var start = Math.Max(0, inbox.Count - maxCount);
        var summaries = await inbox.FetchAsync(
            start,
            inbox.Count - 1,
            MessageSummaryItems.Envelope | MessageSummaryItems.Flags | MessageSummaryItems.UniqueId,
            ct);

        var items = new List<MailItem>(summaries.Count);

        foreach (var s in summaries.Reverse())
        {
            var item = new MailItem
            {
                Uid = s.UniqueId.IsValid ? s.UniqueId.Id : 0u,
                FromName = s.Envelope?.From?.Mailboxes.FirstOrDefault()?.Name ?? "(未知发件人)",
                From = s.Envelope?.From?.Mailboxes.FirstOrDefault()?.Address ?? "",
                To = s.Envelope?.To is null
                    ? ""
                    : string.Join(", ", s.Envelope.To.Mailboxes.Select(a => $"{a.Name} <{a.Address}>")),
                Subject = s.Envelope?.Subject ?? "(无主题)",
                Date = s.Date.LocalDateTime.ToString("MM-dd HH:mm"),
                Preview = "",
                Body = ""
            };

            if (items.Count < 10 && s.UniqueId.IsValid)
            {
                try
                {
                    var message = await inbox.GetMessageAsync(s.UniqueId, ct);
                    var body = ToPlainText(message);
                    item.Body = body;
                    item.Preview = BuildPreview(body);
                }
                catch
                {
                    // 单封失败不影响整体
                }
            }

            items.Add(item);
        }

        return items;
    }

    /// <summary>优先取纯文本；只有 HTML 时，粗略去标签并解码实体</summary>
    private static string ToPlainText(MimeMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.TextBody))
            return message.TextBody!;

        var html = message.HtmlBody;
        if (string.IsNullOrWhiteSpace(html))
            return "";

        html = Regex.Replace(html, "<(script|style)[^>]*>.*?</\\1>", " ",
                              RegexOptions.IgnoreCase | RegexOptions.Singleline);
        html = Regex.Replace(html, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase);
        html = Regex.Replace(html, "</(p|div|tr|li|h[1-6])>", "\n", RegexOptions.IgnoreCase);
        html = Regex.Replace(html, "<[^>]+>", " ");
        html = WebUtility.HtmlDecode(html);
        html = Regex.Replace(html, "[ \t]+", " ");
        html = Regex.Replace(html, "\n\\s*\n+", "\n\n");
        return html.Trim();
    }

    private static string BuildPreview(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "";
        var flat = string.Join(" ", body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                         .Trim();
        return flat.Length <= 60 ? flat : flat[..60] + "…";
    }

    // ===================== 邮件列表 =====================

    private async void MailList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MailList.SelectedItem is not MailItem mail) return;

        DetailSubject.Text = mail.Subject;
        DetailFrom.Text = $"{mail.FromName} <{mail.From}>";
        DetailTo.Text = mail.To;
        DetailDate.Text = mail.Date;

        if (!string.IsNullOrWhiteSpace(mail.Body))
        {
            DetailBody.Text = mail.Body;
            return;
        }

        // 正文还没取：按需拉一次
        if (_inbox is null || mail.Uid == 0)
        {
            DetailBody.Text = "（这封邮件没有可显示的正文）";
            return;
        }

        DetailBody.Text = "正在加载正文…";
        try
        {
            var message = await _inbox.GetMessageAsync(new UniqueId(mail.Uid));
            var body = ToPlainText(message);
            mail.Body = body;

            // 选中的还是这封才更新，防止快速点击串内容
            if (MailList.SelectedItem == mail)
                DetailBody.Text = string.IsNullOrWhiteSpace(body) ? "（这封邮件没有正文）" : body;
        }
        catch (Exception ex)
        {
            DetailBody.Text = "加载正文失败：" + ex.Message;
        }
    }
}