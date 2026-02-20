using System.Net.Sockets;
using System.IO;

namespace MonitoringClient;

/// <summary>
/// Wrapper pour le client TCP avec gestion de reconnexion automatique
/// </summary>
public class TcpClientWrapper : IDisposable
{
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private NetworkStream? _stream;
    private bool _disposed;

    public bool IsConnected => _tcpClient?.Connected == true && !_disposed;

    /// <summary>
    /// Connecte au serveur TCP
    /// </summary>
    public async Task<bool> ConnectAsync(string host, int port, TimeSpan? timeout = null)
    {
        try
        {
            _tcpClient = new TcpClient();
            var connectTimeout = timeout ?? TimeSpan.FromSeconds(10);

            var connectTask = _tcpClient.ConnectAsync(host, port);
            var timeoutTask = Task.Delay(connectTimeout);

            var completedTask = await Task.WhenAny(connectTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                Dispose();
                return false;
            }

            await connectTask; // Lever les exceptions si nécessaire

            _stream = _tcpClient.GetStream();
            _reader = new StreamReader(_stream);
            _writer = new StreamWriter(_stream) { AutoFlush = true };

            return true;
        }
        catch
        {
            Dispose();
            return false;
        }
    }

    /// <summary>
    /// Lit un message du serveur
    /// </summary>
    public async Task<string?> ReadMessageAsync(CancellationToken ct)
    {
        if (_disposed || !IsConnected || _reader == null)
        {
            return null;
        }

        try
        {
            return await _reader.ReadLineAsync(ct);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Envoie un message au serveur
    /// </summary>
    public async Task<bool> SendMessageAsync(string message)
    {
        if (_disposed || !IsConnected)
        {
            return false;
        }

        try
        {
            await _writer!.WriteLineAsync(message);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Déconnecte du serveur
    /// </summary>
    public void Disconnect()
    {
        Dispose();
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;
        _writer?.Dispose();
        _reader?.Dispose();
        _stream?.Dispose();
        _tcpClient?.Dispose();
    }
}
