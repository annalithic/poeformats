using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoeFormats {
    public static class GameDirectory {

        static string currentFileList = @"E:\Extracted\PathOfExile\0.5.4f.txt";

        static string[] folders = { 
            @"C:\Extracted\PathOfExile\0.5.4f", 
            @"C:\Extracted\PathOfExile\0.5.0", 
            @"E:\Extracted\PathOfExile\0.4.0", 
            @"E:\Extracted\PathOfExile\0.3.0", 
            @"E:\Extracted\PathOfExile\0.2.0", 
            @"E:\Extracted\PathOfExile\0.1.0" 
        };

        public static List<string> GetDatFiles() {
            List<string> files = new List<string>();
            using (TextReader r = new StreamReader(currentFileList)) {
                string line = r.ReadLine();
                while(!line.StartsWith("data/balance/")) line = r.ReadLine();
                while(line.StartsWith("data/balance/")) {
                    if(line.IndexOf('/', "data/balance/".Length + 1) == -1 && Path.GetExtension(line) == ".datc64") {
                        files.Add(Path.GetFileNameWithoutExtension(line));
                    }
                    line = r.ReadLine();
                }
            }
            return files;
        }

        public static string Current() { return folders[0]; }

        public static string? GetPath(string gamePath) {
            if (TryGetPath(gamePath, out string? path)) return path;
            return null;
        }

        public static bool TryGetPath(string gamePath, out string? path) {
            foreach (var folder in folders) {
                string searchPath = Path.Combine(folder, gamePath);
                if (File.Exists(searchPath)) {
                    path = searchPath;
                    return true;
                }
            }
            path = null;
            return false;
        }

        public static string GetDatPath(string tablename) {
            foreach (var folder in folders) {
                string datFolder = Path.Combine(folder, "data");
                if (!Directory.Exists(datFolder)) continue;

                {
                    string balanceFolder = Path.Combine(datFolder, "balance");
                    if (Directory.Exists(balanceFolder)) datFolder = balanceFolder;
                }

                string datPath = Path.Combine(datFolder, tablename + ".datc64");
                if(File.Exists(datPath)) return datPath;
                
            }

            return null;
        }

    }
    
}
