using Hangfire;
using Hangfire.Common;

namespace GuessAWord.Web.Services
{
    public static class HangfireService
    {
        public static void DeleteExistingMethodJobs(string methodName, string queue, IReadOnlyList<int> hintIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(methodName);
            ArgumentException.ThrowIfNullOrWhiteSpace(queue);
            ArgumentNullException.ThrowIfNull(hintIds);

            if (hintIds.Count == 0)
            {
                return;
            }

            var monitor = JobStorage.Current.GetMonitoringApi();

            var jobsScheduled = monitor.ScheduledJobs(0, int.MaxValue).Where(x => MatchesHintJob(x.Value.Job, methodName, hintIds));

            foreach (var job in jobsScheduled)
            {
                BackgroundJob.Delete(job.Key);
            }

            var jobsEnqueued = monitor.EnqueuedJobs(queue, 0, int.MaxValue).Where(x => MatchesHintJob(x.Value.Job, methodName, hintIds));

            foreach (var job in jobsEnqueued)
            {
                BackgroundJob.Delete(job.Key);
            }

            var jobsProcessing = monitor.ProcessingJobs(0, int.MaxValue).Where(x => MatchesHintJob(x.Value.Job, methodName, hintIds));

            foreach (var job in jobsProcessing)
            {
                BackgroundJob.Delete(job.Key);
            }
        }

        private static bool MatchesHintJob(Job job, string methodName, IReadOnlyList<int> hintIds)
        {
            if (!string.Equals(job.Method.Name, methodName, StringComparison.Ordinal))
            {
                return false;
            }

            var parameters = job.Method.GetParameters();
            for (int i = 0; i < parameters.Length && i < job.Args.Count; i++)
            {
                if (job.Args[i] is int hintId && hintIds.Contains(hintId))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
