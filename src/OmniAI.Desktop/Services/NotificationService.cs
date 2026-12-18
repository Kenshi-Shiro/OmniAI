using System;
using Avalonia.Controls.Notifications;

namespace OmniAI.Desktop.Services;

public class NotificationService
{
    private readonly WindowNotificationManager _notificationManager;

    public NotificationService(WindowNotificationManager notificationManager)
    {
        _notificationManager = notificationManager;
    }

    public void ShowSuccess(string message)
    {
        _notificationManager.Show(new Notification(Guid.NewGuid().ToString(), message, NotificationType.Success));
    }

    public void ShowError(string message)
    {
        _notificationManager.Show(new Notification(Guid.NewGuid().ToString(), message, NotificationType.Error));
    }

    public void ShowInfo(string message)
    {
        _notificationManager.Show(new Notification(Guid.NewGuid().ToString(), message, NotificationType.Information));
    }
}
