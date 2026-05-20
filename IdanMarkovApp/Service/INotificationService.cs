using IdanMarkovApp.Model;

namespace IdanMarkovApp.Service
{
    public interface INotificationService
    {
        Task RequestPermissionAsync();
        Task ScheduleForHobbyAsync(Hobby hobby);
        Task CancelForHobbyAsync(Hobby hobby);
        Task ScheduleWeeklyDigestAsync(bool enable);
    }
}
