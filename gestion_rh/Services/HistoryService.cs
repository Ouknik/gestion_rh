using gestion_rh.Data;
using gestion_rh.Models;

namespace gestion_rh.Services;

public class HistoryService(ApplicationDbContext context) : IHistoryService
{
    public async Task LogAsync(int actorId, string roleName, string actionType, string entityType, int? entityId, string description)
    {
        var entry = new ActionHistory
        {
            ActorId = actorId,
            RoleName = roleName,
            ActionType = actionType,
            EntityType = entityType,
            EntityId = entityId,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        context.ActionHistories.Add(entry);
        await context.SaveChangesAsync();
    }
}
