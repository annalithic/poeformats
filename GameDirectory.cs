using System;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace PoeFormats {
    public static class GameDirectory {

        public static int game = 2;
        public static int versionIndex = 0;

        static string[] filelists;
        static string[] folders;

        static string[] versionsShort = {
            "5.5 ",
            "5.4 ",
            "5.0 ",
            "4.0 ",
            "3.0 ",
            "2.0 ",
            "1.0 "
        };

        public static Database data;

        public static void BuildData() {
            data = new Database();
        }

        public static void SetGame(string path) {
            if (path.Contains("/3.") || path.Contains("\\3.")) SetGame(1);
            else SetGame(2);
        }

        public static void SetGame(int game) {
            GameDirectory.game = game;
            if (game == 1) {
                folders = new string[] { 
                    @"E:/Extracted/PathOfExile/3.30",
                    @"E:/Extracted/PathOfExile/3.29.0",
                    @"E:/Extracted/PathOfExile/3.28.0",
                };
                filelists = new string[] { 
                    @"E:\Extracted\PathOfExile\3.30.txt",
                    @"E:\Extracted\PathOfExile\3.29.0.txt",
                    @"E:\Extracted\PathOfExile\3.28.0.txt"
                };
            } else {
                folders = new string[] {
                    @"C:/Extracted/PathOfExile/1.0.0",
                    @"E:/Extracted/PathOfExile/0.5.5f",
                    @"E:/Extracted/PathOfExile/0.5.5",
                    @"E:/Extracted/PathOfExile/0.5.4f",
                    @"E:/Extracted/PathOfExile/0.5.0",
                    @"E:/Extracted/PathOfExile/0.4.0",
                    @"E:/Extracted/PathOfExile/0.3.0",
                    @"E:/Extracted/PathOfExile/0.2.0",
                    @"E:/Extracted/PathOfExile/0.1.0"
                };

                filelists = new string[] {
                    @"E:\Extracted\PathOfExile\_FILES\1.0.0.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.5.5f.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.5.5.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.5.4f.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.5.0.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.4.0.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.3.0.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.2.0d.txt",
                    @"E:\Extracted\PathOfExile\_FILES\0.1.0.txt",
                };
            }
        }

        public static string GetGamePath(string path) {
            for (int i = 0; i < folders.Length; i++) {
                if (path.StartsWith(folders[i])) return folders[i];
            }
            return null;
        }

        public static (string gamePath, string filePath) GetRelativePath(string path) {
            for (int i = 0; i < folders.Length; i++) {
                string folder = folders[i];
                if (path.StartsWith(folder)) {
                    return (folder, path.Substring(folder.Length + 1));
                }
            }
            return (null, null);
        }

        public static List<string> GetDatFiles() {
            List<string> files = new List<string>();


            string datSearchLine = game == 1 ? "data/" : "data/balance/";
            Console.WriteLine(filelists[0]);
            using (TextReader r = new StreamReader(filelists[0])) {
                string line = r.ReadLine();
                while(!line.StartsWith(datSearchLine)) line = r.ReadLine();
                while(line.StartsWith(datSearchLine)) {
                    if(line.IndexOf('/', datSearchLine.Length + 1) == -1 && Path.GetExtension(line) == ".datc64") {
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

        public static IEnumerable<string> GetUITextFiles() {
            return Directory.EnumerateFiles(Path.Combine(folders[versionIndex], "art"), "*.txt");
        }

        public static string GetDatPath(string tablename) {

            //return $@"E:\Extracted\PathOfExile\0.1.0\data\{tablename}.datc64";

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

        public static void WriteFileHistory() {

            Console.WriteLine("Reading Files...");
            Dictionary<string,int> fileHistory = new Dictionary<string,int>();
            for (int i = 0; i < folders.Length; i++) {
                Console.WriteLine(folders[i]);
                foreach (string file in File.ReadAllLines(Path.Combine(folders[i], "files.txt"))) {
                    string fileRelative = file.Substring(folders[i].Length + 1);
                    if (!fileHistory.ContainsKey(fileRelative)) fileHistory[fileRelative] = 1 << i;
                    else fileHistory[fileRelative] += 1 << i;
                }
            }

            Console.WriteLine("Sorting files...");
            string[] filenames = new string[fileHistory.Count];
            {
                int i = 0;
                foreach(string file in fileHistory.Keys) {
                    filenames[i] = file;
                    i++;
                }
            }
            Array.Sort(filenames);

            Console.WriteLine("Writing history...");
            using (TextWriter w = new StreamWriter(File.Open(@"E:\Extracted\PathOfExile\filehistory.txt", FileMode.Create))) {
                foreach (string file in filenames) {
                    StringBuilder s = new StringBuilder(file.Length + 48);
                    int history = fileHistory[file];
                    for (int i = folders.Length - 1; i >= 0; i--) {
                        if ((history & (1 << i)) > 0) {
                            s.Append(versionsShort[i]);
                        } else {
                            s.Append("    ");
                        }
                    }
                    s.Append(file);
                    w.WriteLine(s.ToString());
                }
            }
        }
    }
}
