using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Q99.Services.Security;

public sealed class ProcessSupervisor : IDisposable
{
    private IntPtr _jobHandle;
    private readonly List<Process> _processes = new();
    private readonly object _lock = new();
    private bool _disposed;

    public ProcessSupervisor()
    {
        _jobHandle = CreateJobObject(IntPtr.Zero, null);
        if (_jobHandle == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create Windows Job Object.");

        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
        info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;

        int size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(info, ptr, false);
            if (!SetInformationJobObject(_jobHandle, JobObjectExtendedLimitInformation, ptr, (uint)size))
                throw new InvalidOperationException("Failed to set Job Object limits.");
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    public Process StartManaged(
        string exePath,
        IEnumerable<string> args,
        string workingDir,
        Action<string>? onOutput,
        IReadOnlyDictionary<string, string>? envVars = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!File.Exists(exePath))
            throw new FileNotFoundException($"Missing core binary: {Path.GetFileName(exePath)}", exePath);

        CleanupExitedLocked();

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            WorkingDirectory = workingDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var arg in args)
            psi.ArgumentList.Add(arg);

        if (envVars != null)
        {
            foreach (var kv in envVars)
                psi.Environment[kv.Key] = kv.Value;
        }

        var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        try
        {
            if (onOutput != null)
            {
                proc.OutputDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) onOutput(e.Data); };
                proc.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) onOutput(e.Data); };
            }

            if (!proc.Start())
                throw new InvalidOperationException($"Failed to launch {Path.GetFileName(exePath)}");

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            lock (_lock)
            {
                if (_disposed)
                {
                    try { proc.Kill(entireProcessTree: true); } catch { }
                    proc.Dispose();
                    throw new ObjectDisposedException(nameof(ProcessSupervisor));
                }

                if (_jobHandle != IntPtr.Zero)
                    AssignProcessToJobObject(_jobHandle, proc.Handle);

                _processes.Add(proc);
            }

            return proc;
        }
        catch
        {
            proc.Dispose();
            throw;
        }
    }

    public void StopProcess(Process? proc)
    {
        if (proc == null) return;
        lock (_lock)
        {
            _processes.Remove(proc);
        }

        try
        {
            if (!proc.HasExited)
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(1000);
            }
        }
        catch { }
        finally
        {
            proc.Dispose();
        }
    }

    private void CleanupExitedLocked()
    {
        lock (_lock)
        {
            for (int i = _processes.Count - 1; i >= 0; i--)
            {
                var p = _processes[i];
                try
                {
                    if (p.HasExited)
                    {
                        p.Dispose();
                        _processes.RemoveAt(i);
                    }
                }
                catch
                {
                    p.Dispose();
                    _processes.RemoveAt(i);
                }
            }
        }
    }

    public void StopAll()
    {
        List<Process> snapshot;
        lock (_lock)
        {
            snapshot = new List<Process>(_processes);
            _processes.Clear();
        }

        foreach (var proc in snapshot)
        {
            try
            {
                if (!proc.HasExited)
                    proc.Kill(entireProcessTree: true);
            }
            catch { }
        }

        foreach (var proc in snapshot)
        {
            try
            {
                if (!proc.HasExited)
                    proc.WaitForExit(800);
            }
            catch { }
            finally
            {
                proc.Dispose();
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopAll();

        if (_jobHandle != IntPtr.Zero)
        {
            CloseHandle(_jobHandle);
            _jobHandle = IntPtr.Zero;
        }
    }

    #region Win32 Job Object
    private const int JobObjectExtendedLimitInformation = 9;
    private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr hJob, int infoClass, IntPtr lpInfo, uint cbLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }
    #endregion
}
