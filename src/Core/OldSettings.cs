using System.IO;

namespace LivePosition.Core
{
    public static class OldSettings
    {
        public static bool CarryOver(string folder, string oldName, string newName)
        {
            string from = Path.Combine(folder, oldName), to = Path.Combine(folder, newName);
            if (!File.Exists(from) || File.Exists(to)) return false;
            File.Copy(from, to);
            return true;
        }
    }
}
