using AsmResolver.PE;
using AsmResolver.PE.Builder;
using AsmResolver.PE.File;
using AsmResolver.PE.Imports;
using System;
using System.IO;
using System.Diagnostics;
using System.Threading;

namespace Droute.Core.Installation
{
    internal static class PatchFiles
    {
        public static void CopySystemProxy(string destPath, string fileName = PatchInstaller.ProxyFileName)
        {
            if (!Environment.Is64BitOperatingSystem)
                throw new PlatformNotSupportedException("Droute requires 64-bit Windows.");

            string sourceFolder = Environment.Is64BitProcess
                ? Environment.GetFolderPath(Environment.SpecialFolder.System)
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Sysnative");

            File.Copy(Path.Combine(sourceFolder, fileName), destPath, true);
        }

        public static void AddLibraryImport(string filePath)
        {
            var peFile = PEFile.FromFile(filePath);
            var peImage = PEImage.FromFile(peFile);

            var nativeLibrary = new ImportedModule(PatchInstaller.NativeLibraryFileName);
            nativeLibrary.Symbols.Add(new ImportedSymbol(0, "DllMain"));
            peImage.Imports.Add(nativeLibrary);

            var builder = new TemplatedPEFileBuilder() { TrampolineImports = true };

            peFile = builder.CreateFile(peImage);
            peFile.Write(filePath);
        }

        public static void PublishStagedFile(string stagedPath, string destinationPath)
        {
            if (string.IsNullOrEmpty(stagedPath))
                throw new ArgumentException("Staged file path is required.", nameof(stagedPath));

            if (string.IsNullOrEmpty(destinationPath))
                throw new ArgumentException("Destination file path is required.", nameof(destinationPath));

            if (!File.Exists(stagedPath))
                throw new FileNotFoundException("Staged file was not created.", stagedPath);

            var clock = Stopwatch.StartNew();
            for (;;)
            {
                try
                {
                    if (File.Exists(destinationPath))
                        File.Replace(stagedPath, destinationPath, null, true);
                    else
                        File.Move(stagedPath, destinationPath);

                    return;
                }
                catch (IOException ex) when ((ex.HResult & 0xffff) == 32 || (ex.HResult & 0xffff) == 33)
                {
                    if (clock.ElapsedMilliseconds >= 5000)
                        throw;

                    Thread.Sleep(100);
                }
            }
        }

        internal static void Stage(Action<int, string> onProgress, int percent, string message)
        {
            try { onProgress?.Invoke(percent, message); }
            catch (Exception ex) { Trace.WriteLine(ex); }
        }

        internal static void Warn(Action<string> onWarning, string message)
            => Write(onWarning, message);

        internal static void Info(Action<string> onInfo, string message)
            => Write(onInfo, message);

        internal static void Ok(Action<string> onOk, string message)
            => Write(onOk, message);

        private static void Write(Action<string> callback, string message)
        {
            try { callback?.Invoke(message); }
            catch (Exception ex) { Trace.WriteLine(ex); }
        }

        internal static bool RemoveFile(string path, Action<string> onInfo)
        {
            if (!File.Exists(path))
                return false;

            Info(onInfo, $"Removing {Path.GetFileName(path)}...");
            File.Delete(path);
            return true;
        }

        internal static void Cleanup(string path, Action<string> onWarning)
        {
            if (path == null || !File.Exists(path)) return;

            try { File.Delete(path); }
            catch (Exception ex)
            {
                Trace.WriteLine(ex);
                Warn(onWarning, $"Unable to remove temporary file {path}: {ex.Message}");
            }
        }

        internal static string CreateStagingSuffix()
            => $".droute.{Guid.NewGuid():N}.tmp";
    }
}
