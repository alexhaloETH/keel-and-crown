using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Alexhalo.Worktrees
{
    static class Shell
    {
        public static string Run(string file, string arguments, string directory)
        {
            var info = new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            Process process;
            try
            {
                process = Process.Start(info);
            }
            catch (Win32Exception)
            {
                throw new InvalidOperationException($"Couldn't start {file}. Is it on the PATH?");
            }
            using (process)
            {
                var errors = process.StandardError.ReadToEndAsync();
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException($"{file} {arguments} failed:\n{errors.Result}{output}".TrimEnd());
                return output;
            }
        }
    }
}
