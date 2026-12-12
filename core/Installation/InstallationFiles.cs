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

        private InstallationFiles(byte[] nativeLibrary, byte[] weaveLibrary)
        {
            if (nativeLibrary == null || nativeLibrary.Length == 0)
                throw new ArgumentException("Native library is required.", nameof(nativeLibrary));

            if (weaveLibrary == null || weaveLibrary.Length == 0)
                throw new ArgumentException("Weave library is required.", nameof(weaveLibrary));

            NativeLibrary = nativeLibrary;
            WeaveLibrary = weaveLibrary;
        }

        /// <summary>
        /// Uses the supplied buffers without copying; keep them unchanged during installation.
        /// </summary>
        public static InstallationFiles FromBytes(byte[] nativeLibrary, byte[] weaveLibrary)
            => new InstallationFiles(nativeLibrary, weaveLibrary);
    }
}
