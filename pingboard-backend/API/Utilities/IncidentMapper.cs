using API.Models;
using DataAccess.Entities;

namespace API.Utilities
{
    // Used by both the incidents and the dashboard services. An incident must be loaded with its Monitor
    // (and SuspectedDeploy, if it has one).
    public static class IncidentMapper
    {
        public static IncidentResponseModel ToResponse(Incident incident, DateTime now)
        {
            var model = new IncidentResponseModel();
            Fill(model, incident, now);
            return model;
        }

        public static IncidentDetailModel ToDetailResponse(Incident incident, DateTime now, List<CheckResultModel> checks)
        {
            var model = new IncidentDetailModel { Checks = checks };
            Fill(model, incident, now);
            return model;
        }

        // Copies the fields both incident models share.
        private static void Fill(IncidentResponseModel model, Incident incident, DateTime now)
        {
            model.Id = incident.Id;
            model.MonitorId = incident.MonitorId;
            model.MonitorName = incident.Monitor!.Name!;
            model.MonitorUrl = incident.Monitor.Url!;
            model.StartedAt = incident.StartedAt;
            model.ResolvedAt = incident.ResolvedAt;
            model.IsOngoing = incident.ResolvedAt is null;
            model.DurationSeconds = (long)Math.Max(0, ((incident.ResolvedAt ?? now) - incident.StartedAt).TotalSeconds);
            model.ErrorType = incident.ErrorType;
            model.ErrorMessage = incident.ErrorMessage;
            model.SuspectedDeploy = incident.SuspectedDeploy is null ? null : ToDeployResponse(incident.SuspectedDeploy);
        }

        private static SuspectedDeployModel ToDeployResponse(Deploy deploy)
        {
            return new SuspectedDeployModel
            {
                Id = deploy.Id,
                CommitSha = deploy.CommitSha!,
                CommitMessage = deploy.CommitMessage!,
                AuthorName = deploy.AuthorName!,
                Branch = deploy.Branch!,
                CommitUrl = deploy.CommitUrl!,
                Source = deploy.Source,
                DeployedAt = deploy.DeployedAt
            };
        }
    }
}
