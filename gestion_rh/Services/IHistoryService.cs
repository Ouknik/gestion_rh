namespace gestion_rh.Services;

public interface IHistoryService
{
    Task LogAsync(int actorId, string roleName, string actionType, string entityType, int? entityId, string description);
}
