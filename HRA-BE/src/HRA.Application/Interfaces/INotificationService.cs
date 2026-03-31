using HRA.Application.DTOs.Notifications;

namespace HRA.Application.Interfaces;

public interface INotificationService
{
    Task CreateAsync(string userId, string title, string message, string notificationType, string? actionUrl = null);
    Task<NotificationListResponse> GetUserNotificationsAsync(string userId, int page = 1, int pageSize = 50);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(Guid notificationId, string userId);
    Task MarkAllReadAsync(string userId);
}
