namespace MonitoringClient;

/// <summary>
/// Affiche la progression reçue du serveur
/// </summary>
public class ProgressDisplay
{
    private int _lastCurrent = 0;
    private int _lastTotal = 0;

    /// <summary>
    /// Parse et affiche un message reçu du serveur
    /// </summary>
    public void DisplayMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var parts = message.Split('|');
        var messageType = parts[0];

        switch (messageType)
        {
            case "PROGRESS":
                DisplayProgress(parts);
                break;

            case "STATUS":
                DisplayStatus(parts);
                break;

            case "HEARTBEAT":
                // Heartbeat - affichage silencieux avec point
                Console.Write(".");
                break;

            case "ERROR":
                DisplayError(parts);
                break;

            default:
                Console.WriteLine($"[CLIENT] Message inconnu: {message}");
                break;
        }
    }

    /// <summary>
    /// Affiche la progression
    /// </summary>
    private void DisplayProgress(string[] parts)
    {
        if (parts.Length < 5)
        {
            Console.WriteLine($"[CLIENT] Message PROGRESS invalide: {string.Join("|", parts)}");
            return;
        }

        if (!int.TryParse(parts[1], out var current))
        {
            current = _lastCurrent;
        }

        if (!int.TryParse(parts[2], out var total))
        {
            total = _lastTotal;
        }

        var timestamp = parts[3];
        var message = parts[4];

        _lastCurrent = current;
        _lastTotal = total;

        var percentage = total > 0 ? (current * 100.0 / total).ToString("F1") : "0.0";

        // Affichage avec retour à la ligne pour effet de progression
        Console.WriteLine();
        Console.WriteLine($"[CLIENT] Progression: {current}/{total} ({percentage}%) - {message}");
        DisplayProgressBar(current, total);
    }

    /// <summary>
    /// Affiche une barre de progression visuelle
    /// </summary>
    private void DisplayProgressBar(int current, int total)
    {
        const int barWidth = 40;
        var progress = total > 0 ? (double)current / total : 0;
        var filled = (int)(progress * barWidth);
        var empty = barWidth - filled;

        var bar = new string('=', filled) + new string(' ', empty);
        Console.WriteLine($"        [{bar}]");
    }

    /// <summary>
    /// Affiche un statut
    /// </summary>
    private void DisplayStatus(string[] parts)
    {
        if (parts.Length < 2)
        {
            return;
        }

        var status = parts[1];
        var timestamp = parts.Length > 2 ? parts[2] : "";

        Console.WriteLine();
        Console.WriteLine($"[CLIENT] Statut: {status}");

        if (status == "COMPLETED")
        {
            Console.WriteLine("[CLIENT] Production terminée!");
        }
    }

    /// <summary>
    /// Affiche une erreur
    /// </summary>
    private void DisplayError(string[] parts)
    {
        if (parts.Length < 3)
        {
            return;
        }

        var code = parts[1];
        var errorMessage = parts[2];

        Console.WriteLine();
        Console.WriteLine($"[CLIENT] Erreur [{code}]: {errorMessage}");
    }
}
