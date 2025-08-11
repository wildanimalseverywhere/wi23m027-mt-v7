using wi23m027.v7.shared.Models;

namespace wi23m027.v7.shared.Engines
{
    public interface IExtraktorEngine
    {
        Task<List<ArchiveAuditEntry>> GetAuditLogsAsync(DateTime from, DateTime to, bool fromCache = false, List<string>? userIds = null, List<string>? entityTypes = null, List<AuditOperation>? operations = null, List<AuditAction>? actions = null,
            int count = 10, bool resolveFields = false, string orderBy = "createdon", QueryOperator entityTypeQueryOperator = QueryOperator.IS);
    }
}