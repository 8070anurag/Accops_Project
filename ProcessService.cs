using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;

namespace App.Net
{
    public class ProcessService : IProcessService
    {
        // Default system processes that can never be removed
        private readonly List<string> defaultExcluded = new List<string>
        {
            "systemd","bash","sh","sudo","sshd",
            "init","login","MyApp","dotnet"
        };

        // User-added excluded processes
        private readonly List<string> userExcluded = new List<string>();

        // C# Event for exclude list actions
        public event EventHandler<ExcludeEventArgs> OnExcludeEvent;

        private void RaiseExcludeEvent(string name, string action, int pid = 0)
        {
            OnExcludeEvent?.Invoke(this, new ExcludeEventArgs(name, action, pid));
        }

        // Check if process is in either list
        public bool IsExcluded(string name)
        {
            return defaultExcluded.Contains(name) || userExcluded.Contains(name);
        }

        // Add process to exclude list
        public void AddToExcludeList(string processName)
        {
            if (!userExcluded.Contains(processName))
            {
                userExcluded.Add(processName);
                RaiseExcludeEvent(processName, "ADDED");
            }
            else
            {
                Console.WriteLine($"'{processName}' is already in the exclude list.");
            }
        }

        // Remove process from exclude list (only user-added)
        public void RemoveFromExcludeList(string processName)
        {
            if (defaultExcluded.Contains(processName))
            {
                Console.WriteLine($"Cannot remove '{processName}' — it is a system-protected process.");
                return;
            }

            if (userExcluded.Remove(processName))
            {
                RaiseExcludeEvent(processName, "REMOVED");
            }
            else
            {
                Console.WriteLine($"'{processName}' is not in the exclude list.");
            }
        }

        // Get full exclude list
        public List<string> GetExcludeList()
        {
            var all = new List<string>(defaultExcluded);
            all.AddRange(userExcluded);
            return all;
        }

        private string RunCommand(string command)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "/bin/bash",
                Arguments = "-c \"" + command.Replace("\"","\\\"") + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            var process = Process.Start(psi);

            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();

            process.WaitForExit();

            if(!string.IsNullOrEmpty(error))
                Console.WriteLine("[ERROR] " + error);

            return output.Trim();
        }

        private string RunSudo(string cmd)
        {
            return RunCommand("sudo " + cmd);
        }

        // FIXED controller activation
        private void EnableControllers()
        {
            RunSudo("bash -c \"echo '+cpu +memory' > /sys/fs/cgroup/cgroup.subtree_control 2>/dev/null\"");
        }

        private List<int> GetUserPids(string username)
        {
            string output = RunSudo($"pgrep -u {username}");

            if(string.IsNullOrEmpty(output))
                return new List<int>();

            return output.Split('\n').Select(int.Parse).ToList();
        }

        private List<int> GetPidsByName(string name)
        {
            string output = RunSudo($"pgrep {name}");

            if(string.IsNullOrEmpty(output))
                return new List<int>();

            return output.Split('\n').Select(int.Parse).ToList();
        }

        private string GetProcessName(int pid)
        {
            return RunSudo($"ps -p {pid} -o comm=");
        }

        public void RestrictProcessCPU(int pid,string name)
        {
            if(IsExcluded(name)) return;

            EnableControllers();

            string path=$"/sys/fs/cgroup/limit_{pid}";

            RunSudo($"mkdir -p {path}");

            // 20% CPU limit
            RunSudo($"bash -c \"echo '20000 100000' > {path}/cpu.max\"");

            RunSudo($"bash -c \"echo {pid} > {path}/cgroup.procs\"");

            Console.WriteLine($"[CPU RESTRICTED] PID {pid}");
        }

        public void RestrictProcessMemory(int pid,string name)
        {
            if(IsExcluded(name)) return;

            EnableControllers();

            string path=$"/sys/fs/cgroup/limit_{pid}";

            RunSudo($"mkdir -p {path}");

            // 512MB limit
            RunSudo($"bash -c \"echo 536870912 > {path}/memory.max\"");

            RunSudo($"bash -c \"echo {pid} > {path}/cgroup.procs\"");

            Console.WriteLine($"[MEMORY RESTRICTED] PID {pid}");
        }

        public void RestrictProcessResources(int pid,string name)
        {
            RestrictProcessCPU(pid,name);
            RestrictProcessMemory(pid,name);

            Console.WriteLine($"[CPU + MEMORY RESTRICTED] PID {pid}");
        }

        public void RestrictAllProcessesByName(string name)
        {
            var pids=GetPidsByName(name);

            foreach(var pid in pids)
                RestrictProcessResources(pid,name);
        }

        public void RemoveRestriction(int pid)
        {
            RunSudo($"bash -c \"echo {pid} > /sys/fs/cgroup/cgroup.procs\"");
            RunSudo($"rm -rf /sys/fs/cgroup/limit_{pid}");

            Console.WriteLine($"[RESTRICTION REMOVED] PID {pid}");
        }

        public void SuspendProcess(int pid)
        {
            string name = GetProcessName(pid);

            if(IsExcluded(name))
            {
                // Fire BLOCKED event
                RaiseExcludeEvent(name, "BLOCKED", pid);
                return;
            }

            RunSudo($"kill -STOP {pid}");
            Console.WriteLine($"[SUSPENDED] {pid}");
        }

        public void SuspendProcess(string username)
        {
            foreach(var pid in GetUserPids(username))
                SuspendProcess(pid);
        }

        public void ResumeProcess(int pid)
        {
            string name = GetProcessName(pid);

            if(IsExcluded(name))
            {
                // Fire BLOCKED event
                RaiseExcludeEvent(name, "BLOCKED", pid);
                return;
            }

            RunSudo($"kill -CONT {pid}");
            Console.WriteLine($"[RESUMED] {pid}");
        }

        public void ResumeProcess(string username)
        {
            foreach(var pid in GetUserPids(username))
                ResumeProcess(pid);
        }

        public void BlockProcess(string name)
        {
            RunSudo($"pkill -STOP {name}");
            Console.WriteLine($"[BLOCKED] {name}");
        }

        public void BlockProcessForUser(string name,string user)
        {
            RunSudo($"pkill -STOP -u {user} {name}");
            Console.WriteLine($"[BLOCKED] {name} for user {user}");
        }
    }
}
