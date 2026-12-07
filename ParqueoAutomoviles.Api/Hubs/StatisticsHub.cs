using Microsoft.AspNetCore.SignalR;

namespace ParqueoAutomoviles.Api.Hubs;

public sealed class StatisticsHub : Hub
{
    public static string GetParkingGroupName(long parkingId) => $"parking-{parkingId}";

    public Task SubscribeToParking(long parkingId)
    {
        if (parkingId <= 0)
        {
            throw new HubException("El id del parqueo debe ser positivo.");
        }

        return Groups.AddToGroupAsync(Context.ConnectionId, GetParkingGroupName(parkingId));
    }

    public Task UnsubscribeFromParking(long parkingId)
    {
        if (parkingId <= 0)
        {
            throw new HubException("El id del parqueo debe ser positivo.");
        }

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetParkingGroupName(parkingId));
    }
}
