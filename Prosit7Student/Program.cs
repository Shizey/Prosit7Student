using System;
using System.ComponentModel;
using System.IO;
using System.Threading;

class Program
{
    private static BackgroundWorker worker;
    private static string filePath = "";

    static void Main(string[] args)
    {
        filePath = "progress.txt";

        // Initialize and start the BackgroundWorker
        worker = new BackgroundWorker();
        worker.WorkerReportsProgress = true;
        worker.DoWork += Worker_DoWork;
        worker.ProgressChanged += Worker_ProgressChanged;
        worker.RunWorkerAsync();

        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }

    private static void Worker_DoWork(object sender, DoWorkEventArgs e)
    {
        int progress = ReadProgress();
        for (int i = progress; i < 1000; i++)
        {
            (sender as BackgroundWorker).ReportProgress(i);
            SaveProgress(i);
            Thread.Sleep(2000);
        }
    }

    private static void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
    {
        // Display the progress in the console
        Console.WriteLine($"Progress: {e.ProgressPercentage}/1000");
    }

    public static int ReadProgress()
    {
        try
        {
            // Read the entire content of the file
            string content = File.ReadAllText(filePath);

            // Convert the content to an integer
            int number = int.Parse(content);

            // Display the integer
            Console.WriteLine("The read integer is: " + number);
            return number;
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("File not found.");
            return 0;
        }
        catch (FormatException)
        {
            Console.WriteLine("The file content is not a valid integer.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("An error occurred: " + ex.Message);
            return 0;
        }
    }

    static void SaveProgress(int progress)
    {
        try
        {
            File.WriteAllText(filePath, progress.ToString());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error saving progress: " + ex.Message);
        }
    }
}
