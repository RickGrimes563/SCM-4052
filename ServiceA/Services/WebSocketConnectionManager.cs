using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace ServiceA.Services;

public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<Guid, WebSocket> _connections = new();

    private readonly ConcurrentDictionary<Guid, string> _subscriptions = new();

    public Guid AddConnection(WebSocket socket)
    {
        var id = Guid.NewGuid();
        _connections.TryAdd(id, socket);
        return id;
    }

    public bool Subscribe(Guid connectionId, string resourceId)
    {
        if (!_connections.ContainsKey(connectionId))
            return false;

        _subscriptions[connectionId] = resourceId;
        return true;
    }

    public void RemoveConnection(Guid id)
    {
        _connections.TryRemove(id, out _);
        _subscriptions.TryRemove(id, out _);
    }

    public async Task BroadcastAsync(object eventData)
    {
        var resourceProperty = eventData.GetType()
            .GetProperty("ResourceId");

        var resourceId = resourceProperty?.GetValue(eventData)?.ToString();

        if (string.IsNullOrWhiteSpace(resourceId))
            return;

        var json = System.Text.Json.JsonSerializer.Serialize(eventData);
        var bytes = Encoding.UTF8.GetBytes(json);

        foreach (var connection in _connections)
        {
            if (!_subscriptions.TryGetValue(connection.Key, out var subscribedResource)
                || subscribedResource != resourceId)
                continue;

            var socket = connection.Value;

            if (socket.State == WebSocketState.Open)
            {
                try
                {
                    await socket.SendAsync(
                        new ArraySegment<byte>(bytes),
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None);
                }
                catch
                {
                    RemoveConnection(connection.Key);
                }
            }
            else
            {
                RemoveConnection(connection.Key);
            }
        }
    }
}