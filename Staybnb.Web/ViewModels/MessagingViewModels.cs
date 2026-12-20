using System.ComponentModel.DataAnnotations;
using Staybnb.Web.Models;

namespace Staybnb.Web.ViewModels;

public class ConversationSummaryViewModel
{
    public string OtherUserId { get; set; } = string.Empty;
    public string OtherUserName { get; set; } = string.Empty;
    public string LastMessage { get; set; } = string.Empty;
    public DateTime LastTimestamp { get; set; }
    public int UnreadCount { get; set; }
}

public class ConversationViewModel
{
    public string OtherUserId { get; set; } = string.Empty;
    public string OtherUserName { get; set; } = string.Empty;
    public List<Message> Messages { get; set; } = new();
}

public class SendMessageViewModel
{
    [Required]
    public string ReceiverId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Write a message first.")]
    [StringLength(2000)]
    public string Content { get; set; } = string.Empty;
}

public class NotificationsViewModel
{
    public List<Notification> Items { get; set; } = new();
    public Notification? Selected { get; set; }
    public string Filter { get; set; } = "all";
    public int AllCount { get; set; }
    public int UnreadCount { get; set; }
    public int ReadCount { get; set; }
}

public class NavCountersViewModel
{
    public int UnreadNotifications { get; set; }
    public int UnreadMessages { get; set; }
}
