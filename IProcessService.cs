using System;

namespace App.Net
{
    // Event args for exclude list events
    public class ExcludeEventArgs : EventArgs
    {
        public string ProcessName { get; set; }
        public string Action { get; set; } // "ADDED", "REMOVED", "BLOCKED"
        public int PID { get; set; }

        public ExcludeEventArgs(string name, string action, int pid = 0)
        {
            ProcessName = name;
            Action = action;
            PID = pid;
        }
    }

    public interface IProcessService
    {
        // Events
        event EventHandler<ExcludeEventArgs> OnExcludeEvent;

        // Exclude list management
        void AddToExcludeList(string processName);
        void RemoveFromExcludeList(string processName);
        List<string> GetExcludeList();
        bool IsExcluded(string processName);

        // Process management
        void SuspendProcess(string username);
        void SuspendProcess(int pid);

        void ResumeProcess(string username);
        void ResumeProcess(int pid);

        void RestrictProcessCPU(int pid, string processname);
        void RestrictProcessMemory(int pid, string processname);

        void RestrictProcessResources(int pid, string processname);

        void RestrictAllProcessesByName(string processname);

        void RemoveRestriction(int pid);

        void BlockProcess(string processname);

        void BlockProcessForUser(string processname, string username);
    }
}
