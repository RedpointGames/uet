namespace Redpoint.Uet.Configuration.Dynamic
{
    using System.Threading.Tasks;

    public interface IBuildGraphEmitContext
    {
        /// <summary>
        /// The current service provider.
        /// </summary>
        IServiceProvider Services { get; }

        /// <summary>
        /// Runs the specified block once across all providers.
        /// </summary>
        /// <param name="name">The unique name that determines whether something has run before.</param>
        /// <param name="runOnce"></param>
        /// <returns></returns>
        Task EmitOnceAsync(string name, Func<Task> runOnce);

        /// <summary>
        /// Filters out platforms that the current executor won't be able to run things on. This
        /// basically only filters out on the local executor (where you obviously can't run tasks
        /// that don't match your own platform).
        /// </summary>
        /// <param name="platform">The platform to consider.</param>
        /// <returns>Whether the platform that can actually be used.</returns>
        bool CanHostPlatformBeUsed(BuildConfigHostPlatform platform);

        /// <summary>
        /// If true, this build is running locally, and deployment steps that can't run should be filtered out instead of allowing them to fail the build.
        /// </summary>
        bool IsLocalBuild { get; }
    }
}
