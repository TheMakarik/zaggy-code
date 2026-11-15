namespace ZaggyCode.Modules.BackgroundManagement.Extensions;

public static class BackgroundTaskDtoExtensions
{
    public static BackgroundTask StartAsBackgroundTask(this BackgroundTaskStartDto dto)
    {
        var progress = new Progress<BackgroundProgressMove>();
        var task = Task.Run(() => dto.DelegateToStart(progress));
        return new BackgroundTask
        {
            Kind = dto.Kind,
            Task = task,
            HasNoProgress = dto.HasNoProgress,
            FirstDescription = dto.FirstDescription,
            Description = dto.Description,
            Progress = progress
        };
    }
}
