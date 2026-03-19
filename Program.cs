using System;
using System.Linq;
using System.Threading;
using App.Net;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("==========================================");
        Console.WriteLine("       === Linux Process Manager ===      ");
        Console.WriteLine("==========================================");
        Console.WriteLine();

        while (true)
        {
            Console.WriteLine("Choose an option:");
            Console.WriteLine("  1. Suspend and Resume Process Manually");
            Console.WriteLine("  2. System Monitoring (Auto-restrict)");
            Console.WriteLine("  3. Exit");
            Console.WriteLine();
            Console.Write("Enter choice (1/2/3): ");

            string choice = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(choice))
                continue;

            switch (choice.Trim())
            {
                case "1":
                    ManualMode();
                    break;

                case "2":
                    MonitoringMode();
                    break;

                case "3":
                    Console.WriteLine("Exiting...");
                    return;

                default:
                    Console.WriteLine("Invalid choice. Please enter 1, 2, or 3.\n");
                    break;
            }
        }
    }

    // Event handler for exclude list events
    static void OnExcludeEvent(object sender, ExcludeEventArgs e)
    {
        switch (e.Action)
        {
            case "ADDED":
                Console.WriteLine($"[EVENT] Process '{e.ProcessName}' added to exclude list.");
                break;

            case "REMOVED":
                Console.WriteLine($"[EVENT] Process '{e.ProcessName}' removed from exclude list.");
                break;

            case "BLOCKED":
                Console.WriteLine(
                    $"[EVENT] BLOCKED — '{e.ProcessName}' (PID {e.PID}) is in the exclude list. Cannot suspend/resume.");
                break;
        }
    }

    // ========== OPTION 1: Manual Suspend / Resume ==========
    static void ManualMode()
    {
        IProcessService service = new ProcessService();
        service.OnExcludeEvent += OnExcludeEvent;

        Console.WriteLine("\n--- Manual Suspend / Resume Mode ---");
        Console.WriteLine("Type 'help' for commands, 'back' to return to menu.\n");

        while (true)
        {
            Console.Write("\nadmin@manual> ");

            string input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            var parts = input.Split(' ',
                StringSplitOptions.RemoveEmptyEntries);

            string command = parts[0].ToLower();

            try
            {
                switch (command)
                {
                    case "help":
                        Console.WriteLine("\nManual Mode Commands:\n");
                        Console.WriteLine("  suspend <pid>            - Suspend a process by PID");
                        Console.WriteLine("  suspend-user <username>  - Suspend all processes of a user");
                        Console.WriteLine("  resume <pid>             - Resume a process by PID");
                        Console.WriteLine("  resume-user <username>   - Resume all processes of a user");
                        Console.WriteLine("  exclude-add <name>       - Add process to exclude list");
                        Console.WriteLine("  exclude-remove <name>    - Remove process from exclude list");
                        Console.WriteLine("  exclude-list             - Show all excluded processes");
                        Console.WriteLine("  help                     - Show this help");
                        Console.WriteLine("  back                     - Return to main menu\n");
                        break;

                    case "suspend":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: suspend <pid>");
                            break;
                        }
                        service.SuspendProcess(int.Parse(parts[1]));
                        break;

                    case "suspend-user":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: suspend-user <username>");
                            break;
                        }
                        service.SuspendProcess(parts[1]);
                        break;

                    case "resume":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: resume <pid>");
                            break;
                        }
                        service.ResumeProcess(int.Parse(parts[1]));
                        break;

                    case "resume-user":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: resume-user <username>");
                            break;
                        }
                        service.ResumeProcess(parts[1]);
                        break;

                    // Exclude list commands
                    case "exclude-add":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: exclude-add <processname>");
                            break;
                        }
                        service.AddToExcludeList(parts[1]);
                        break;

                    case "exclude-remove":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: exclude-remove <processname>");
                            break;
                        }
                        service.RemoveFromExcludeList(parts[1]);
                        break;

                    case "exclude-list":
                        var list = service.GetExcludeList();
                        Console.WriteLine("\nExcluded Processes:");
                        foreach (var name in list)
                            Console.WriteLine($"  - {name}");
                        Console.WriteLine();
                        break;

                    case "back":
                        Console.WriteLine("Returning to main menu...\n");
                        return;

                    default:
                        Console.WriteLine("Unknown command. Type 'help' for available commands.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }
        }
    }

    // ========== OPTION 2: System Monitoring (Auto-restrict) ==========
    static void MonitoringMode()
    {
        IProcessService service = new ProcessService();
        service.OnExcludeEvent += OnExcludeEvent;

        Console.WriteLine("\n--- System Monitoring Mode ---");
        Console.WriteLine("Auto-monitoring started in background.");
        Console.WriteLine("Type 'help' for commands, 'back' to return to menu.\n");

        // Start monitoring thread
        SystemMonitorService monitor =
            new SystemMonitorService(service);

        Thread monitorThread =
            new Thread(new ThreadStart(monitor.StartMonitoring));

        monitorThread.IsBackground = true;
        monitorThread.Start();

        // CLI LOOP
        while (true)
        {
            Console.Write("\nadmin@monitor> ");

            string input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            var parts = input.Split(' ',
                StringSplitOptions.RemoveEmptyEntries);

            string command = parts[0].ToLower();

            try
            {
                switch (command)
                {
                    case "help":
                        PrintMonitorHelp();
                        break;

                    // Suspend
                    case "suspend":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: suspend <pid>");
                            break;
                        }
                        service.SuspendProcess(int.Parse(parts[1]));
                        break;

                    case "suspend-user":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: suspend-user <username>");
                            break;
                        }
                        service.SuspendProcess(parts[1]);
                        break;

                    // Resume
                    case "resume":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: resume <pid>");
                            break;
                        }
                        service.ResumeProcess(int.Parse(parts[1]));
                        break;

                    case "resume-user":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: resume-user <username>");
                            break;
                        }
                        service.ResumeProcess(parts[1]);
                        break;

                    // Restrict CPU
                    case "restrict-cpu":
                        if (parts.Length < 3)
                        {
                            Console.WriteLine("Usage: restrict-cpu <pid> <processname>");
                            break;
                        }
                        service.RestrictProcessCPU(
                            int.Parse(parts[1]),
                            parts[2]);
                        break;

                    // Restrict Memory
                    case "restrict-mem":
                        if (parts.Length < 3)
                        {
                            Console.WriteLine("Usage: restrict-mem <pid> <processname>");
                            break;
                        }
                        service.RestrictProcessMemory(
                            int.Parse(parts[1]),
                            parts[2]);
                        break;

                    // Restrict both
                    case "restrict":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: restrict <processname>");
                            break;
                        }
                        service.RestrictAllProcessesByName(parts[1]);
                        break;

                    // Remove restriction
                    case "remove-restrict":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: remove-restrict <pid>");
                            break;
                        }
                        service.RemoveRestriction(
                            int.Parse(parts[1]));
                        break;

                    // Block process
                    case "block-process":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: block-process <processname>");
                            break;
                        }
                        service.BlockProcess(parts[1]);
                        break;

                    // Block process for user
                    case "block-process-user":
                        if (parts.Length < 3)
                        {
                            Console.WriteLine("Usage: block-process-user <processname> <username>");
                            break;
                        }
                        service.BlockProcessForUser(
                            parts[1],
                            parts[2]);
                        break;

                    // Exclude list commands
                    case "exclude-add":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: exclude-add <processname>");
                            break;
                        }
                        service.AddToExcludeList(parts[1]);
                        break;

                    case "exclude-remove":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Usage: exclude-remove <processname>");
                            break;
                        }
                        service.RemoveFromExcludeList(parts[1]);
                        break;

                    case "exclude-list":
                        var list = service.GetExcludeList();
                        Console.WriteLine("\nExcluded Processes:");
                        foreach (var name in list)
                            Console.WriteLine($"  - {name}");
                        Console.WriteLine();
                        break;

                    // Back to menu
                    case "back":
                        Console.WriteLine("Stopping monitor and returning to menu...\n");
                        return;

                    default:
                        Console.WriteLine("Unknown command. Type 'help' for commands.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }
        }
    }

    static void PrintMonitorHelp()
    {
        Console.WriteLine("\nMonitoring Mode Commands:\n");

        Console.WriteLine("  suspend <pid>");
        Console.WriteLine("  suspend-user <username>");

        Console.WriteLine("  resume <pid>");
        Console.WriteLine("  resume-user <username>");

        Console.WriteLine("  restrict-cpu <pid> <processname>");
        Console.WriteLine("  restrict-mem <pid> <processname>");

        Console.WriteLine("  restrict <processname>");

        Console.WriteLine("  remove-restrict <pid>");

        Console.WriteLine("  block-process <processname>");
        Console.WriteLine("  block-process-user <processname> <username>");

        Console.WriteLine("  exclude-add <processname>");
        Console.WriteLine("  exclude-remove <processname>");
        Console.WriteLine("  exclude-list");

        Console.WriteLine("  help");
        Console.WriteLine("  back  - Return to main menu\n");
    }
}

