using System.Diagnostics;

namespace LlamaCppConfigurator;

/// <summary>
/// 封装 llama.cpp 进程的启动与停止，并实时转发标准输出/错误输出。
/// </summary>
public class ProcessRunner
{
    private Process? _proc;

    /// <summary>收到一行输出（已包含 stdout 与 stderr）</summary>
    public event Action<string>? OutputReceived;
    /// <summary>进程已退出</summary>
    public event Action? Exited;

    public bool IsRunning => _proc != null && !_proc.HasExited;

    public void Start(string exePath, List<string> args, string? workingDir)
    {
        var psi = new ProcessStartInfo(exePath)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        if (!string.IsNullOrWhiteSpace(workingDir))
            psi.WorkingDirectory = workingDir;

        foreach (var a in args)
            psi.ArgumentList.Add(a);

        _proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        _proc.OutputDataReceived += (_, e) => { if (e.Data != null) OutputReceived?.Invoke(e.Data); };
        _proc.ErrorDataReceived += (_, e) => { if (e.Data != null) OutputReceived?.Invoke(e.Data); };
        _proc.Exited += (_, _) => Exited?.Invoke();
        _proc.Start();
        _proc.BeginOutputReadLine();
        _proc.BeginErrorReadLine();
    }

    public void Stop()
    {
        if (_proc == null) return;
        try
        {
            if (!_proc.HasExited)
            {
                _proc.CloseMainWindow();
                if (!_proc.HasExited)
                    _proc.Kill();
            }
        }
        catch { /* 进程可能已自行结束 */ }
    }
}
