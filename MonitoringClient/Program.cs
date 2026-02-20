namespace MonitoringClient;

class Program
{
    static async Task Main(string[] args)
    {
        // Arguments: host et port
        var host = args.Length > 0 ? args[0] : "localhost";
        var portArg = args.Length > 1 ? args[1] : "5000";

        if (!int.TryParse(portArg, out var port))
        {
            Console.WriteLine($"Erreur: Port invalide '{portArg}'");
            return;
        }

        Console.WriteLine("===========================================");
        Console.WriteLine("  MonitoringClient - TCP Socket Client");
        Console.WriteLine("===========================================");
        Console.WriteLine($"Serveur: {host}:{port}");
        Console.WriteLine("===========================================");

        var display = new ProgressDisplay();
        var cts = new CancellationTokenSource();

        // Gérer Ctrl+C
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\n[CLIENT] Arrêt demandé...");
            cts.Cancel();
        };

        // Boucle de reconnexion automatique
        while (!cts.Token.IsCancellationRequested)
        {
            var client = new TcpClientWrapper();

            try
            {
                Console.WriteLine($"[CLIENT] Connexion à {host}:{port}...");

                if (await client.ConnectAsync(host, port))
                {
                    Console.WriteLine($"[CLIENT] Connecté à {host}:{port}");
                    Console.WriteLine("[CLIENT] En attente de messages...\n");

                    // Boucle de lecture des messages
                    while (!cts.Token.IsCancellationRequested && client.IsConnected)
                    {
                        var message = await client.ReadMessageAsync(cts.Token);

                        if (message == null)
                        {
                            Console.WriteLine("\n[CLIENT] Connexion perdue");
                            break;
                        }

                        display.DisplayMessage(message);
                    }

                    client.Disconnect();
                }
                else
                {
                    Console.WriteLine($"[CLIENT] Impossible de se connecter à {host}:{port}");
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CLIENT] Erreur: {ex.Message}");
            }
            finally
            {
                client.Dispose();
            }

            // Reconnexion après délai (sauf si annulation)
            if (!cts.Token.IsCancellationRequested)
            {
                Console.WriteLine("\n[CLIENT] Tentative de reconnexion dans 5 secondes...");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), cts.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        Console.WriteLine("[CLIENT] Client arrêté");
    }
}
