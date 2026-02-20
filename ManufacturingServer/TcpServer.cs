using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace ManufacturingServer;

/// <summary>
/// Serveur TCP qui écoute les connexions entrantes et diffuse les messages de progression
/// </summary>
public class TcpServer
{
    private readonly TcpListener _listener;
    private readonly ConcurrentDictionary<Guid, ClientConnection> _clients = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly int _port;
    private bool _isRunning;

    public TcpServer(int port)
    {
        _port = port;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    /// <summary>
    /// Démarre le serveur et commence à accepter les connexions
    /// </summary>
    public Task StartAsync()
    {
        if (_isRunning)
        {
            Console.WriteLine($"[SERVEUR] Le serveur est déjà en cours d'exécution sur le port {_port}");
            return Task.CompletedTask;
        }

        _listener.Start();
        _isRunning = true;
        Console.WriteLine($"[SERVEUR] Écoute sur le port {_port}...");

        _ = Task.Run(() => AcceptConnectionsAsync(_cts.Token));

        _ = Task.Run(() => SendHeartbeatAsync(_cts.Token));

        return Task.CompletedTask;
    }

    /// <summary>
    /// Accepte les connexions entrantes de manière asynchrone
    /// </summary>
    private async Task AcceptConnectionsAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _isRunning)
        {
            try
            {
                var tcpClient = await _listener.AcceptTcpClientAsync();
                var clientId = Guid.NewGuid();

                var connection = new ClientConnection(clientId, tcpClient);
                _clients[clientId] = connection;

                Console.WriteLine($"[SERVEUR] Client connecté: {clientId} ({tcpClient.Client.RemoteEndPoint})");

                // Envoyer message de statut
                await connection.SendAsync($"STATUS|CONNECTED|{DateTime.UtcNow:O}");

                // Surveiller la déconnexion
                _ = Task.Run(() => MonitorConnectionAsync(clientId, connection, ct));
            }
            catch (ObjectDisposedException)
            {
                // Listener arrêté
                break;
            }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested)
                {
                    Console.WriteLine($"[SERVEUR] Erreur lors de l'acceptation: {ex.Message}");
                }
            }
        }
    }

    /// <summary>
    /// Surveille l'état de connexion d'un client
    /// </summary>
    private async Task MonitorConnectionAsync(Guid clientId, ClientConnection connection, CancellationToken ct)
    {
        try
        {
            await connection.MonitorAsync(ct);
        }
        catch
        {
            // Connexion terminée
        }
        finally
        {
            if (_clients.TryRemove(clientId, out _))
            {
                connection.Dispose();
                Console.WriteLine($"[SERVEUR] Client déconnecté: {clientId}");
            }
        }
    }

    /// <summary>
    /// Envoie périodiquement des heartbeat pour maintenir les connexions actives
    /// </summary>
    private async Task SendHeartbeatAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _isRunning)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), ct);
                await BroadcastAsync($"HEARTBEAT|{DateTime.UtcNow:O}");
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Diffuse un message à tous les clients connectés
    /// </summary>
    public async Task BroadcastAsync(string message)
    {
        var disconnectedClients = new List<Guid>();

        foreach (var kvp in _clients)
        {
            var success = await kvp.Value.SendAsync(message);
            if (!success)
            {
                disconnectedClients.Add(kvp.Key);
            }
        }

        // Nettoyer les clients déconnectés
        foreach (var clientId in disconnectedClients)
        {
            if (_clients.TryRemove(clientId, out var conn))
            {
                conn.Dispose();
                Console.WriteLine($"[SERVEUR] Client déconnecté (erreur envoi): {clientId}");
            }
        }
    }

    /// <summary>
    /// Diffuse un message de progression à tous les clients
    /// </summary>
    public async Task BroadcastProgressAsync(int current, int total, string message)
    {
        var progressMessage = $"PROGRESS|{current}|{total}|{DateTime.UtcNow:O}|{message}";
        await BroadcastAsync(progressMessage);
    }

    /// <summary>
    /// Arrête le serveur
    /// </summary>
    public async Task StopAsync()
    {
        _isRunning = false;
        _cts.Cancel();

        // Déconnecter tous les clients
        foreach (var kvp in _clients)
        {
            kvp.Value.Dispose();
        }
        _clients.Clear();

        _listener.Stop();
        await Task.Delay(100); // Attendre que les tâches se terminent
        Console.WriteLine("[SERVEUR] Serveur arrêté");
    }
}
