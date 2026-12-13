using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Droute.Launcher.Classes
{
    /// <summary>
    /// Launches a process in a suspended state and queues native DLL loads via APC before the entry point runs.
    /// </summary>
    public static class PhoenixLauncher
    {
        /// <summary>
        /// Starts the specified executable and loads the given native modules in order.
        /// </summary>
        public static Process Start(string fileName, params string[] modules)
        {
            return Start(new ProcessStartInfo(fileName), (IEnumerable<string>)modules);
        }

        /// <summary>
        /// Starts a process using the specified start info and loads the given native modules in order.
        /// </summary>
        public static Process Start(ProcessStartInfo startInfo, params string[] modules)
        {
            return Start(startInfo, (IEnumerable<string>)modules);
        }

        /// <summary>
        /// Starts a process using the specified start info and loads the given native modules in order.
        /// </summary>
        public static Process Start(ProcessStartInfo startInfo, IEnumerable<string> modules)
        {
            if (startInfo == null)
                throw new ArgumentNullException(nameof(startInfo));

            if (modules == null)
                throw new ArgumentNullException(nameof(modules));

            if (string.IsNullOrWhiteSpace(startInfo.FileName))
                throw new ArgumentException("FileName must be specified.", nameof(startInfo));

            string exePath = Path.GetFullPath(startInfo.FileName);
            if (!File.Exists(exePath))
                throw new FileNotFoundException("Executable not found.", exePath);

            List<string> modulePaths = ResolveModules(modules);
            IntPtr loadLibraryAddr = ResolveLoadLibraryW();

            string workDir = string.IsNullOrWhiteSpace(startInfo.WorkingDirectory)
                ? Path.GetDirectoryName(exePath)
                : Path.GetFullPath(startInfo.WorkingDirectory);

            var commandLine = new StringBuilder();
            commandLine.Append('"').Append(exePath).Append('"');
            if (!string.IsNullOrWhiteSpace(startInfo.Arguments))
                commandLine.Append(' ').Append(startInfo.Arguments);

            uint creationFlags = NativeMethods.CREATE_SUSPENDED;
            if (startInfo.CreateNoWindow)
                creationFlags |= NativeMethods.CREATE_NO_WINDOW;

            var startupInfo = new NativeMethods.STARTUPINFO
            {
                cb = Marshal.SizeOf(typeof(NativeMethods.STARTUPINFO))
            };

            if (!NativeMethods.CreateProcessW(exePath, commandLine, IntPtr.Zero, IntPtr.Zero, false,
                creationFlags, IntPtr.Zero, workDir, ref startupInfo, out NativeMethods.PROCESS_INFORMATION processInfo))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to create process '{exePath}'.");
            }

            bool resumed = false;
            try
            {
                Logger.Debug($"event=launcher.process.created pid={processInfo.dwProcessId} suspended=true");
                foreach (string modulePath in modulePaths)
                {
                    QueueDllLoad(processInfo.hProcess, processInfo.hThread, loadLibraryAddr, modulePath);
                    Logger.Debug($"event=launcher.module.queued pid={processInfo.dwProcessId} path=\"{modulePath}\"");
                }

                if (NativeMethods.ResumeThread(processInfo.hThread) == NativeMethods.RESUME_THREAD_FAILED)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to resume main thread.");

                resumed = true;
                Logger.Info($"event=launcher.process.resumed pid={processInfo.dwProcessId} queued_modules={modulePaths.Count}");
                return Process.GetProcessById(unchecked((int)processInfo.dwProcessId));
            }
            finally
            {
                if (!resumed && processInfo.hProcess != IntPtr.Zero)
                {
                    if (NativeMethods.TerminateProcess(processInfo.hProcess, 1))
                        Logger.Debug($"event=launcher.process.terminated pid={processInfo.dwProcessId}");
                    else
                        Logger.Warning($"event=launcher.process.terminate_failed pid={processInfo.dwProcessId} win32_error={Marshal.GetLastWin32Error()}");
                }

                if (processInfo.hThread != IntPtr.Zero)
                    NativeMethods.CloseHandle(processInfo.hThread);

                if (processInfo.hProcess != IntPtr.Zero)
                    NativeMethods.CloseHandle(processInfo.hProcess);
            }
        }

        private static List<string> ResolveModules(IEnumerable<string> modules)
        {
            var resolved = new List<string>();
            foreach (string module in modules)
            {
                if (string.IsNullOrWhiteSpace(module))
                    continue;

                string fullPath = Path.GetFullPath(module);
                if (!File.Exists(fullPath))
                    throw new FileNotFoundException("Module not found.", fullPath);

                resolved.Add(fullPath);
            }

            return resolved;
        }

        private static IntPtr ResolveLoadLibraryW()
        {
            IntPtr kernel32 = NativeMethods.GetModuleHandleW("kernel32.dll");
            if (kernel32 == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to get kernel32.dll handle.");

            IntPtr procAddr = NativeMethods.GetProcAddress(kernel32, "LoadLibraryW");
            if (procAddr == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to resolve LoadLibraryW.");

            return procAddr;
        }

        private static void QueueDllLoad(IntPtr hProcess, IntPtr hThread, IntPtr loadLibraryAddr, string modulePath)
        {
            byte[] pathBytes = Encoding.Unicode.GetBytes(modulePath + "\0");
            var size = (UIntPtr)pathBytes.Length;

            IntPtr remoteBuffer = NativeMethods.VirtualAllocEx(hProcess, IntPtr.Zero, size,
                NativeMethods.MEM_COMMIT | NativeMethods.MEM_RESERVE, NativeMethods.PAGE_READWRITE);

            if (remoteBuffer == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"VirtualAllocEx failed for '{modulePath}'.");

            if (!NativeMethods.WriteProcessMemory(hProcess, remoteBuffer, pathBytes, size, out UIntPtr written) || written != size)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"WriteProcessMemory failed for '{modulePath}'.");

            if (NativeMethods.QueueUserAPC(loadLibraryAddr, hThread, remoteBuffer) == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"QueueUserAPC failed for '{modulePath}'.");
        }
    }
}
