using System;

namespace Droute.Core.Installation
{
    /// <summary>
    /// Files required for a full installation, supplied by the caller.
    /// </summary>
    public sealed class InstallationFiles
    {
        public byte[] NativeLibrary { get; }

        public byte[] WeaveLibrary { get; }

        public byte[] SquirrelHook { get; }

        public string SquirrelConfig { get; }

        private InstallationFiles(byte[] nativeLibrary, byte[] weaveLibrary, byte[] squirrelHook, string squirrelConfig)
        {
            if (nativeLibrary == null || nativeLibrary.Length == 0)
                throw new ArgumentException("Native library is required.", nameof(nativeLibrary));

            if (squirrelHook == null || squirrelHook.Length == 0)
                throw new ArgumentException("Squirrel hook is required.", nameof(squirrelHook));

            if (string.IsNullOrWhiteSpace(squirrelConfig))
                throw new ArgumentException("Squirrel config is required.", nameof(squirrelConfig));

            if (weaveLibrary == null || weaveLibrary.Length == 0)
                throw new ArgumentException("Weave library is required.", nameof(weaveLibrary));

            NativeLibrary = nativeLibrary;
            WeaveLibrary = weaveLibrary;
            SquirrelHook = squirrelHook;
            SquirrelConfig = squirrelConfig;
        }

        /// <summary>
        /// Uses the supplied buffers without copying; keep them unchanged during installation.
        /// </summary>
        public static InstallationFiles FromBytes(byte[] nativeLibrary, byte[] weaveLibrary,
            byte[] squirrelHook, string squirrelConfig)
            => new InstallationFiles(nativeLibrary, weaveLibrary, squirrelHook, squirrelConfig);
    }
}
