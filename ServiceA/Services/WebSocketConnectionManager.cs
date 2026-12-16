
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace ServiceA.Services;

public class WebSocketConnectionManager
{
    private readonly ConcurrentDictionary<Guid, WebSocket> _connections = new();

    public Guid AddConnection(WebSocket socket)
    {
        var id = Guid.NewGuid();
        _connections.TryAdd(id, socket);
        return id;
    }

    public void RemoveConnection(Guid id)
    {
        _connections.TryRemove(id, out _);
    }

    public async Task BroadcastAsync(object eventData)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(eventData);
        var bytes = Encoding.UTF8.GetBytes(json);

        foreach (var connection in _connections)
        {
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
