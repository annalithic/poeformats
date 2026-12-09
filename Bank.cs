using System;
using PoeFormats.Util;
using System.IO;
using System.Text;

namespace PoeFormats {
    public class Bank {

        public string[] banks;

        public Bank(string path) {
            using (BinaryReader r = new BinaryReader(File.OpenRead(path))) {
                banks = new string[r.ReadInt32()];
                r.Seek(4);
                for (int i = 0; i < banks.Length; i++) {
                    banks[i] = Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
                }
            }
            Array.Sort(banks);
        }
    }
}
