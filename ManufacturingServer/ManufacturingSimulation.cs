namespace ManufacturingServer;

/// <summary>
/// Simule le processus de fabrication avec persistance et diffusion de progression
/// </summary>
public class ManufacturingSimulation
{
    private readonly TcpServer _tcpServer;
    private readonly string _dataPath;
    private readonly int _totalItems;
    private readonly int _intervalMs;
    private readonly CancellationTokenSource _cts = new();
    private Task? _simulationTask;
    private int _currentProgress;

    public ManufacturingSimulation(TcpServer tcpServer, string dataPath, int totalItems = 1000, int intervalMs = 2000)
    {
        _tcpServer = tcpServer;
        _dataPath = dataPath;
        _totalItems = totalItems;
        _intervalMs = intervalMs;
        _currentProgress = LoadProgress();
    }

    /// <summary>
    /// Charge la progression depuis le fichier de persistance
    /// </summary>
    private int LoadProgress()
    {
        try
        {
            if (File.Exists(_dataPath))
            {
                string content = File.ReadAllText(_dataPath).Trim();
                int number = int.Parse(content);
                Console.WriteLine($"[SIMULATION] The read integer is: {number}");
                return Math.Min(number, _totalItems);
            }
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("[SIMULATION] File not found.");
            return 0;
        }
        catch (FormatException)
        {
            Console.WriteLine("[SIMULATION] The file content is not a valid integer.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SIMULATION] An error occurred: {ex.Message}");
            return 0;
        }

        return 0;
    }

    /// <summary>
    /// Sauvegarde la progression dans le fichier
    /// </summary>
    private void SaveProgress()
    {
        try
        {
            var directory = Path.GetDirectoryName(_dataPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(_dataPath, _currentProgress.ToString());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SIMULATION] Erreur lors de la sauvegarde: {ex.Message}");
        }
    }

    /// <summary>
    /// Démarre la simulation de fabrication
    /// </summary>
    public void Start()
    {
        if (_simulationTask != null && !_simulationTask.IsCompleted)
        {
            Console.WriteLine("[SIMULATION] Simulation déjà en cours");
            return;
        }

        Console.WriteLine($"[SIMULATION] Démarrage simulation: {_currentProgress}/{_totalItems} items");

        _simulationTask = Task.Run(async () => await RunSimulationAsync(_cts.Token));
    }

    /// <summary>
    /// Boucle principale de simulation
    /// </summary>
    private async Task RunSimulationAsync(CancellationToken ct)
    {
        for (_currentProgress = LoadProgress(); _currentProgress < _totalItems && !ct.IsCancellationRequested; _currentProgress++)
        {
            try
            {
                var message = $"Progress: {_currentProgress}/{_totalItems}";

                Console.WriteLine($"[SIMULATION] {message}");

                await _tcpServer.BroadcastProgressAsync(_currentProgress, _totalItems, message);

                SaveProgress();

                await Task.Delay(_intervalMs, ct);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("[SIMULATION] Simulation annulée");
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SIMULATION] Erreur: {ex.Message}");
                await _tcpServer.BroadcastAsync($"ERROR|SIMULATION|{ex.Message}");
            }
        }

        if (_currentProgress >= _totalItems && !ct.IsCancellationRequested)
        {
            Console.WriteLine("[SIMULATION] Production terminée!");
            await _tcpServer.BroadcastAsync($"STATUS|COMPLETED|{DateTime.UtcNow:O}");
        }
    }

    /// <summary>
    /// Arrête la simulation
    /// </summary>
    public async Task StopAsync()
    {
        _cts.Cancel();

        if (_simulationTask != null)
        {
            await _simulationTask;
        }

        Console.WriteLine($"[SIMULATION] Simulation arrêtée. Progression finale: {_currentProgress}/{_totalItems}");
    }

    /// <summary>
    /// Réinitialise la progression à zéro
    /// </summary>
    public void Reset()
    {
        _currentProgress = 0;
        SaveProgress();
        Console.WriteLine("[SIMULATION] Progression réinitialisée");
    }
}
