namespace Email.Models;

/// <summary>一封邮件的展示模型（目前用示例数据，接 IMAP 后替换来源）</summary>
public sealed class MailItem
{
    public string From { get; init; } = "";
    public string FromName { get; init; } = "";
    public string To { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Date { get; init; } = "";
    public string Preview { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsUnread { get; init; }

    /// <summary>IMAP 唯一 ID，用于按需取正文</summary>
    public uint Uid { get; init; }
}
