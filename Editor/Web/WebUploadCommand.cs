using System;
using System.Diagnostics;
using System.Linq;
using System.Text;

public static class WebUploadCommand
{
    private const string Ssh = "ssh -o BatchMode=yes -o ConnectTimeout=20";

    public static string Run(string program, string folder, params string[] arguments)
    {
        ProcessStartInfo info = new ProcessStartInfo(program, string.Join(" ", arguments.Select(Quote)))
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
        info.EnvironmentVariables["GIT_SSH_COMMAND"] = Ssh;
        info.EnvironmentVariables["RSYNC_RSH"] = Ssh;

        StringBuilder output = new StringBuilder();
        StringBuilder errors = new StringBuilder();
        using Process process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, line) => output.AppendLine(line.Data);
        process.ErrorDataReceived += (_, line) => errors.AppendLine(line.Data);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new Exception($"{program} {arguments.FirstOrDefault()} failed: {errors.ToString().Trim()}");

        return output.ToString().Trim();
    }

    private static string Quote(string argument)
    {
        return "\"" + argument.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
