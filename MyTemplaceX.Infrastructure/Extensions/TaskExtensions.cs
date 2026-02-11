namespace MyTemplaceX.Infrastructure.Extensions
{
    public static class TaskExtensions
    {
        public static Task<T?> AsTask<T>(this T? value)
        {
            return Task.FromResult(value);
        }

        public static Task<T> AsTaskNotNull<T>(this T? value)
        {
            return Task.FromResult(value);
        }
    }
}
