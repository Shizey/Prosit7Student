using System.Net.Sockets;
using System.IO;

namespace ManufacturingServer;

/// <summary>
/// Wrapper pour gérer une connexion client TCP individuelle
/// </summary>
public class ClientConnection : IDisposable
{
    private readonly Guid _clientId;
    private readonly TcpClient _tcpClient;
    private readonly StreamReader? _reader;
    private readonly StreamWriter? _writer;
    private readonly NetworkStream? _stream;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private bool _disposed;

    public Guid ClientId => _clientId;
    public bool IsConnected => _tcpClient.Connected && !_disposed;

    public ClientConnection(Guid clientId, TcpClient tcpClient)
    {
        _clientId = clientId;
        _tcpClient = tcpClient;
        _stream = tcpClient.GetStream();
        _reader = new StreamReader(_stream);
        _writer = new StreamWriter(_stream)
        {
            AutoFlush = true
        };
    }

    /// <summary>
    /// Envoie un message au client (thread-safe)
    /// </summary>
    public async Task<bool> SendAsync(string message)
    {
        if (_disposed || !_tcpClient.Connected)
        {
            return false;
        }

        await _sendLock.WaitAsync();
        try
        {
            if (_writer != null && _tcpClient.Connected && !_disposed)
            {
                await _writer.WriteLineAsync(message);
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            _sendLock.Release();
        }
    }

    /// <summary>
    /// Surveille la connexion pour détecter les déconnexions
    /// </summary>
    public async Task MonitorAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && !_disposed && _tcpClient.Connected)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10), ct);

                // Vérifier si la connexion est toujours active
                if (!_tcpClient.Connected)
                {
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;
        _writer?.Dispose();
        _reader?.Dispose();
        _stream?.Dispose();
        _tcpClient.Dispose();
        _sendLock.Dispose();
    }
}
