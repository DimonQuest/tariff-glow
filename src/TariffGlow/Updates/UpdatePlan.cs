using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using TariffGlow.Infrastructure;

namespace TariffGlow.Updates
{
    /// <summary>
    /// План применения скачанного обновления. Передаётся helper-процессу
    /// через JSON-файл, чтобы не собирать длинную командную строку.
    /// </summary>
    [DataContract]
    public sealed class UpdatePlan
    {
        [DataMember(Name = "mode")]
        public string Mode { get; set; }

        [DataMember(Name = "parent_pid")]
        public int ParentProcessId { get; set; }

        [DataMember(Name = "source")]
        public string SourcePath { get; set; }

        [DataMember(Name = "target")]
        public string TargetPath { get; set; }

        [DataMember(Name = "version")]
        public string Version { get; set; }

        [DataMember(Name = "sha256")]
        public string Sha256 { get; set; }
    }

    public static class UpdatePlanStore
    {
        public static void Write(string path, UpdatePlan plan)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Не задан путь к плану обновления.", "path");
            }

            if (plan == null)
            {
                throw new ArgumentNullException("plan");
            }

            AtomicFile.Write(path, delegate(Stream stream)
            {
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(UpdatePlan));
                serializer.WriteObject(stream, plan);
            });
        }

        public static UpdatePlan Read(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Не задан путь к плану обновления.", "path");
            }

            string json = File.ReadAllText(path, Encoding.UTF8);
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                DataContractJsonSerializer serializer =
                    new DataContractJsonSerializer(typeof(UpdatePlan));
                return serializer.ReadObject(stream) as UpdatePlan;
            }
        }
    }
}
