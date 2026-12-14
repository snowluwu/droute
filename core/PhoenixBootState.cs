using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Droute.Core
{
    [DataContract]
    internal sealed class PhoenixBootState : IExtensibleDataObject
    {
        // phoenix increments the stored count before considering fallback on start three.
        private const int FailedStartsBeforeFallback = 2;

        [DataMember(Name = "schema", IsRequired = true)]
        private int Schema { get; set; }

        [DataMember(Name = "version", IsRequired = true)]
        private string Version { get; set; }

        [DataMember(Name = "attempts", IsRequired = true)]
        private int Attempts { get; set; }

        public ExtensionDataObject ExtensionData { get; set; }

        internal static int ResetFailedStarts(Discord discord)
        {
            string path = Path.Combine(discord.RootDirectory, "phoenix", "boot-state");
            if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                return 0;

            using (var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                var serializer = new DataContractJsonSerializer(typeof(PhoenixBootState));
                var state = Read(input, serializer);
                string build = Path.GetFileName(Path.GetDirectoryName(discord.ExecutablePath));
                if (state == null || state.Schema != 1 || build != "phoenix-" + state.Version ||
                    state.Attempts < FailedStartsBeforeFallback || discord.IsRunning())
                    return 0;

                int attempts = state.Attempts;
                state.Attempts = 0;
                state.Save(path, serializer);
                return attempts;
            }
        }

        private static PhoenixBootState Read(Stream input, DataContractJsonSerializer serializer)
        {
            if (input.Length > 16384)
                return null;

            // the framework JSON reader accepts some truncated objects.
            using (var reader = new StreamReader(input, System.Text.Encoding.UTF8, true, 1024, true))
            {
                if (!reader.ReadToEnd().TrimEnd().EndsWith("}", StringComparison.Ordinal))
                    return null;
            }

            input.Position = 0;
            return (PhoenixBootState)serializer.ReadObject(input);
        }

        private void Save(string path, DataContractJsonSerializer serializer)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = File.Open(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    serializer.WriteObject(output, this);
                File.Replace(temp, path, null);
            }
            finally { File.Delete(temp); }
        }
    }
}
