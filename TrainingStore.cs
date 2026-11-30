using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace FarmMacro
{
    public sealed class TrainingLibrary
    {
        const int MaximumModules = 100;
        readonly string folder;
        public TrainingLibrary() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FarmMacro", "training")) { }
        public TrainingLibrary(string folder)
        {
            if (String.IsNullOrWhiteSpace(folder)) throw new ArgumentException("Choose a taught-task folder.");
            this.folder = Path.GetFullPath(folder);
        }
        public string FolderPath { get { return folder; } }
        public string LastWarning { get; private set; }
        string ModulePath(string name)
        {
            byte[] hash;
            using (SHA256 algorithm = SHA256.Create()) hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(TrainingModule.NormalizeName(name)));
            StringBuilder filename = new StringBuilder(69);
            foreach (byte part in hash) filename.Append(part.ToString("x2"));
            return Path.Combine(folder, filename + ".json");
        }
        List<string> ModuleFiles()
        {
            List<string> files = new List<string>();
            if (!Directory.Exists(folder)) return files;
            foreach (string path in Directory.GetFiles(folder, "*.json"))
            {
                string stem = Path.GetFileNameWithoutExtension(path);
                bool valid = stem.Length == 64;
                foreach (char character in stem) if (!(character >= '0' && character <= '9' || character >= 'a' && character <= 'f')) valid = false;
                if (valid) files.Add(path);
            }
            return files;
        }
        public List<string> ListNames()
        {
            List<string> names = new List<string>(); int skipped = 0;
            foreach (string file in ModuleFiles())
            {
                try
                {
                    TrainingModule module = TrainingTransfer.Import(file);
                    if (!String.Equals(Path.GetFileName(file), Path.GetFileName(ModulePath(module.Name)), StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The task name does not match its file.");
                    names.Add(module.Name);
                }
                catch (Exception ex)
                {
                    if (TrainingTransfer.IsFatal(ex)) throw;
                    if (!(ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException)) throw;
                    skipped++;
                }
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            LastWarning = skipped == 0 ? null : skipped + " unreadable taught task(s) were skipped.";
            return names;
        }
        public void Save(TrainingModule module)
        {
            if (module == null) throw new ArgumentNullException("module");
            TrainingModule snapshot = module.Clone();
            byte[] bytes = TrainingTransfer.Serialize(snapshot);
            snapshot.Name = TrainingModule.NormalizeName(snapshot.Name);
            Directory.CreateDirectory(folder);
            using (FileStream libraryLock = new FileStream(Path.Combine(folder, ".library.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                string destination = ModulePath(snapshot.Name);
                if (!File.Exists(destination) && ModuleFiles().Count >= MaximumModules) throw new IOException("The taught-task library can contain at most 100 tasks.");
                TrainingTransfer.WriteAtomic(destination, bytes);
            }
        }
        public TrainingModule Load(string name)
        {
            string normalized = TrainingModule.NormalizeName(name);
            TrainingModule module = TrainingTransfer.Import(ModulePath(normalized));
            if (!String.Equals(module.Name, normalized, StringComparison.Ordinal)) throw new InvalidDataException("The task name does not match its file.");
            return module;
        }
        public void Delete(string name)
        {
            if (!Directory.Exists(folder)) return;
            using (FileStream libraryLock = new FileStream(Path.Combine(folder, ".library.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                File.Delete(ModulePath(name));
        }
    }

    public static class TrainingTransfer
    {
        public const int MaximumBytes = 8 * 1024 * 1024;
        static JavaScriptSerializer Serializer() { return new JavaScriptSerializer { MaxJsonLength = MaximumBytes, RecursionLimit = 32 }; }
        internal static bool IsFatal(Exception ex)
        {
            return ex is OutOfMemoryException || ex is StackOverflowException || ex is AccessViolationException || ex is System.Threading.ThreadAbortException;
        }
        internal static byte[] Serialize(TrainingModule module)
        {
            if (module == null) throw new ArgumentNullException("module");
            TrainingModule snapshot = module.Clone(); snapshot.ValidateDraft();
            snapshot.Name = TrainingModule.NormalizeName(snapshot.Name);
            if (snapshot.ProcessName != null) snapshot.ProcessName = snapshot.ProcessName.Trim();
            foreach (TrainingStage stage in snapshot.Stages)
            {
                stage.Name = TrainingModule.NormalizeName(stage.Name);
                foreach (MacroStep action in stage.Actions) action.Input = NativeInput.NormalizeInput(action.Input);
            }
            byte[] bytes = new UTF8Encoding(false, true).GetBytes(Serializer().Serialize(snapshot));
            if (bytes.Length > MaximumBytes) throw new ArgumentException("A taught-task file can be at most 8 MB.");
            return bytes;
        }
        static string FullPath(string filePath)
        {
            if (String.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Choose a taught-task file.");
            string path = Path.GetFullPath(filePath);
            if (String.IsNullOrEmpty(Path.GetFileName(path))) throw new ArgumentException("Choose a taught-task filename.");
            return path;
        }
        public static void Export(TrainingModule module, string filePath)
        {
            byte[] bytes = Serialize(module);
            string destination = FullPath(filePath);
            if (!Directory.Exists(Path.GetDirectoryName(destination))) throw new DirectoryNotFoundException("Choose an existing destination folder.");
            WriteAtomic(destination, bytes);
        }
        internal static void WriteAtomic(string destination, byte[] bytes)
        {
            string temporary = Path.Combine(Path.GetDirectoryName(destination), ".training-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(destination)) File.Replace(temporary, destination, null);
                else File.Move(temporary, destination);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        public static TrainingModule Import(string filePath)
        {
            string path = FullPath(filePath); byte[] bytes;
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                if (stream.Length > MaximumBytes) throw new InvalidDataException("A taught-task file can be at most 8 MB.");
                bytes = new byte[(int)stream.Length]; int offset = 0;
                while (offset < bytes.Length) { int read = stream.Read(bytes, offset, bytes.Length - offset); if (read == 0) throw new InvalidDataException("The taught-task file ended early."); offset += read; }
            }
            int bom = bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191 ? 3 : 0;
            try
            {
                string json = new UTF8Encoding(false, true).GetString(bytes, bom, bytes.Length - bom);
                JavaScriptSerializer serializer = Serializer();
                ValidateDocument(serializer.DeserializeObject(json) as Dictionary<string, object>);
                TrainingModule module = serializer.Deserialize<TrainingModule>(json);
                module.ValidateDraft(); module.Name = TrainingModule.NormalizeName(module.Name);
                if (module.ProcessName != null) module.ProcessName = module.ProcessName.Trim();
                foreach (TrainingStage stage in module.Stages)
                {
                    stage.Name = TrainingModule.NormalizeName(stage.Name);
                    foreach (MacroStep action in stage.Actions) action.Input = NativeInput.NormalizeInput(action.Input);
                }
                return module;
            }
            catch (Exception ex)
            {
                if (IsFatal(ex)) throw;
                throw new InvalidDataException("Invalid taught-task file: " + ex.Message, ex);
            }
        }
        static void ValidateDocument(Dictionary<string, object> document)
        {
            Keys(document, new[] { "Version", "Name", "ProcessName", "Stages" });
            if (Integer(document, "Version") != 1 || !(Required(document, "Name") is string)) throw new ArgumentException("Unsupported version or missing task name.");
            object process; if (document.TryGetValue("ProcessName", out process) && process != null && !(process is string)) throw new ArgumentException("The application name must be text.");
            IList stages = Required(document, "Stages") as IList;
            if (stages == null || stages.Count > TrainingModule.MaximumStages) throw new ArgumentException("Invalid taught-step list.");
            foreach (object item in stages)
            {
                Dictionary<string, object> stage = item as Dictionary<string, object>;
                Keys(stage, new[] { "Name", "Before", "After", "Actions", "TimeoutSeconds" });
                if (!(Required(stage, "Name") is string)) throw new ArgumentException("Each step must have a name.");
                Integer(stage, "TimeoutSeconds");
                object checkpoint;
                if (stage.TryGetValue("Before", out checkpoint) && checkpoint != null) Checkpoint(checkpoint as Dictionary<string, object>);
                if (stage.TryGetValue("After", out checkpoint) && checkpoint != null) Checkpoint(checkpoint as Dictionary<string, object>);
                IList actions = Required(stage, "Actions") as IList;
                if (actions == null || actions.Count > TrainingModule.MaximumActionsPerStage) throw new ArgumentException("Invalid recorded-event list.");
                foreach (object actionItem in actions)
                {
                    Dictionary<string, object> action = actionItem as Dictionary<string, object>;
                    Keys(action, new[] { "Input", "IsDown", "DelayMs", "X", "Y" });
                    if (!(Required(action, "Input") is string) || !(Required(action, "IsDown") is bool)) throw new ArgumentException("Each event needs an input and an explicit down/up value.");
                    Integer(action, "DelayMs");
                    NullableInteger(action, "X"); NullableInteger(action, "Y");
                }
            }
        }
        static void Checkpoint(Dictionary<string, object> checkpoint)
        {
            Keys(checkpoint, new[] { "X", "Y", "Width", "Height", "ClientWidth", "ClientHeight", "PngBase64", "ThresholdPercent" });
            foreach (string key in new[] { "X", "Y", "Width", "Height", "ClientWidth", "ClientHeight", "ThresholdPercent" }) Integer(checkpoint, key);
            object png = Required(checkpoint, "PngBase64");
            if (!(png is string) || ((string)png).Length > ((TrainingImages.MaxPngBytes + 2) / 3) * 4) throw new ArgumentException("The checkpoint image is missing or too large.");
        }
        static void Keys(Dictionary<string, object> document, string[] allowed)
        {
            if (document == null) throw new ArgumentException("Expected an object.");
            foreach (string key in document.Keys)
            {
                bool found = false;
                foreach (string expected in allowed) if (key == expected) { found = true; break; }
                if (!found) throw new ArgumentException("Unknown or incorrectly cased field: " + key + ".");
            }
        }
        static object Required(Dictionary<string, object> document, string key)
        {
            object value; if (!document.TryGetValue(key, out value)) throw new ArgumentException("Missing field: " + key + "."); return value;
        }
        static int Integer(Dictionary<string, object> document, string key)
        {
            object value = Required(document, key); if (!(value is int)) throw new ArgumentException(key + " must be a whole number."); return (int)value;
        }
        static void NullableInteger(Dictionary<string, object> document, string key)
        {
            object value; if (document.TryGetValue(key, out value) && value != null && !(value is int)) throw new ArgumentException(key + " must be a whole number or empty.");
        }
    }
}
