namespace ManufacturingServer;

class Program
{
    static async Task Main(string[] args)
    {
        var portConfig = Environment.GetEnvironmentVariable("TCP_PORT") ?? "5000";
        var dataPathConfig = Environment.GetEnvironmentVariable("DATA_PATH") ?? "./data/progress.txt";
        var totalItemsConfig = Environment.GetEnvironmentVariable("TOTAL_ITEMS") ?? "1000";
        var intervalConfig = Environment.GetEnvironmentVariable("INTERVAL_MS") ?? "2000";

        if (!int.TryParse(portConfig, out var port))
        {
            Console.WriteLine($"[CONFIG] Port invalide: {portConfig}, utilisation du défaut: 5000");
            port = 5000;
        }

        if (!int.TryParse(totalItemsConfig, out var totalItems))
        {
            totalItems = 1000;
        }

        if (!int.TryParse(intervalConfig, out var intervalMs))
        {
            intervalMs = 2000;
        }

        Console.WriteLine("===========================================");
        Console.WriteLine("  ManufacturingServer - TCP Socket Server");
        Console.WriteLine("===========================================");
        Console.WriteLine($"Port TCP: {port}");
        Console.WriteLine($"Fichier données: {dataPathConfig}");
        Console.WriteLine($"Total items: {totalItems}");
        Console.WriteLine($"Intervalle: {intervalMs}ms");
        Console.WriteLine("===========================================");

        // Créer le serveur TCP
        var tcpServer = new TcpServer(port);

        // Créer la simulation
        var simulation = new ManufacturingSimulation(
            tcpServer,
            dataPathConfig,
            totalItems,
            intervalMs
        );

        // Démarrer le serveur
        await tcpServer.StartAsync();

        // Démarrer la simulation
        simulation.Start();

        Console.WriteLine("\nAppuyez sur Ctrl+C pour arrêter...\n");

        // Gérer l'arrêt gracieux
        var cts = new CancellationTokenSource();
        Console.CancelKeyPress += async (sender, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\n[MAIN] Arrêt en cours...");
            cts.Cancel();
            await simulation.StopAsync();
            await tcpServer.StopAsync();
            Environment.Exit(0);
        };

        // Attendre indéfiniment
        try
        {
            await Task.Delay(Timeout.Infinite, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Arrêt normal
        }
    }
}
