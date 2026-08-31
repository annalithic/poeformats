using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System;
using PoeFormats.Util;
using PoeFormats.Rows;

namespace PoeFormats {
    public class Schema {

        public class Enumeration {
            public string name;
            public int indexing;
            public string[] values;
            public string file;
        }

        public class Table {
            public string name;
            public string file;
            public string[] attributes;
            public Column[] columns;

            public Table(string file, string name, Column[] columns, string[] attributes = null) {
                this.file = file;
                this.name = name;
                this.columns = columns;
                this.attributes = attributes;
            }

            public string ToGQL() {
                return ToGQL(columns);
            }

            public string ToGQL(Column[] cols, bool carriageReturn = true) {
                string newline = carriageReturn ? "\r\n" : "\n";
                string newlineIndent = newline + "  ";
                StringBuilder s = new StringBuilder("type ");
                s.Append(name);
                for(int i = 0; i < attributes.Length; i++) {
                    s.Append(" ");
                    s.Append(attributes[i]);
                }
                s.Append(" {");
                for (int i = 0; i < cols.Length; i++) {
                    var column = cols[i];
                    if (column.description != null) {
                        s.Append(newlineIndent);
                        s.Append(column.description);
                    }
                    s.Append(newlineIndent);
                    s.Append(column.ToString());
                }
                s.Append(newline);
                s.Append('}');
                return s.ToString();
            }
        }


        public class Column {
            public string name;
            public bool array;
            public enum Type {
                @bool,
                i32,
                f32,
                @string,
                rid,
                Row,
                Enum,
                Byte,
                u16,
                _
            }
            public Type type;
            public string references;
            public int offset;
            public string[] attributes;
            public string description;

            public bool unique;

            public int TypeSize() {
                switch (type) {
                    case Type.@bool:
                    case Type.Byte:
                        return 1;
                    case Type.u16:
                        return 2;
                    case Type.i32:
                    case Type.f32:
                    case Type.Enum:
                        return 4;

                    case Type.@string:
                    case Type.Row:
                        return 8;

                    case Type.rid:
                        return 16;

                    default: return 0;
                }
            }

            public int Size() {
                if (array) {
                    return 16;
                }
                return TypeSize();
            }

            public override string ToString() {
                if(attributes != null && attributes.Length > 0) {
                    StringBuilder s = new StringBuilder(name);
                    s.Append(": "); s.Append(TypeName());
                    for (int i = 0; i < attributes.Length; i++) {
                        s.Append(" "); s.Append(attributes[i]);
                    }
                    return s.ToString();
                }
                return $"{name}: {TypeName()}";
            }

            public string TypeName() {
                if (references != null) {
                    return array ? $"[{references}]" : references;
                } else {
                    return array ? $"[{type}]" : type.ToString();
                }
            }

            public Column(int offset) {
                type = Type.Byte;
                this.offset = offset;
            }

            public Column(JObject o, ref int unkCount) {
                name = o["name"].Value<string>();
                if (name == null) {
                    unkCount++;
                    name = $"unk{unkCount}";
                }
                array = o["array"].Value<bool>();
                switch (o["type"].Value<string>()) {
                    case "bool":
                        type = Type.@bool; break;
                    case "u16":
                        type = Type.u16; break;
                    case "i32":
                        type = Type.i32; break;
                    case "f32":
                        type = Type.f32; break;
                    case "string":
                        type = Type.@string; break;
                    case "enumrow":
                        type = Type.Enum;
                        if (o["references"] != null && o["references"].HasValues) {
                            references = o["references"]["table"].Value<string>();
                        }
                        break;
                    case "foreignrow":
                        type = Type.rid;
                        if (o["references"] != null && o["references"].HasValues) {
                            references = o["references"]["table"].Value<string>();
                        }
                        break;
                    case "row":
                        type = Type.Row; break;
                    default:
                        type = Type._; break;
                }
            }

            //TODO separate unsigned types lol
            public Column(string name, string columnType, string tableName, int offset, bool isEnum = false) {
                this.name = name;
                this.offset = offset;
                if (columnType.StartsWith('[')) {
                    array = true;
                    columnType = columnType.Substring(1, columnType.Length - 2);
                }
                switch (columnType) {
                    case "bool":
                        type = Type.@bool; break;
                    case "i16":
                    case "u16":
                        type = Type.u16; break;
                    case "i32":
                    case "u32":
                        type = Type.i32; break;
                    case "f32":
                        type = Type.f32; break;
                    case "string":
                        type = Type.@string; break;
                    case "rid":
                        type = Type.rid; break;
                    case "_":
                        type = Type._; break;
                    default:
                        type = isEnum ? Type.Enum : columnType == tableName ? Type.Row : Type.rid;
                        references = columnType; break;
                }
            }

            public Column(string name, Column.Type type, int offset, bool array) {
                this.name = name;
                this.type = type;
                this.offset = offset;
                this.array = array;
            }
        }


        public Dictionary<string, Table> tables;
        public Dictionary<string, Enumeration> enums;
        public Dictionary<string, string> lowerToTitleCase;

        public bool TryGetEnum(string name, out Enumeration e) {
            if (lowerToTitleCase.ContainsKey(name)) name = lowerToTitleCase[name];
            if (enums.ContainsKey(name)) {
                e = enums[name];
                return true;
            }
            e = null;
            return false;
        }

        public bool TryGetTable(string name, out Table table) {
            if (lowerToTitleCase.ContainsKey(name)) name = lowerToTitleCase[name];
            if (tables.ContainsKey(name)) {
                table = tables[name];
                return true;
            }
            table = null;
            return false;
        }

        public Table GetTable(string name) {
            if (lowerToTitleCase.ContainsKey(name)) name = lowerToTitleCase[name];
            if (tables.ContainsKey(name)) return tables[name];
            return null;
        }

        public Schema(string schemaPath, bool poe2 = true) {
            tables = new Dictionary<string, Table>();
            enums = new Dictionary<string, Enumeration>();
            lowerToTitleCase = new Dictionary<string, string>();

            if (Directory.Exists(schemaPath)) {
                foreach (string path in Directory.EnumerateFiles(schemaPath, "*.gql"))
                    ParseGql(path);
                //do subfolders second so they can overwrite
                foreach (string folder in Directory.EnumerateDirectories(schemaPath)) 
                    if(poe2 || !folder.Contains("poe2"))
                        foreach (string path in Directory.EnumerateFiles(folder, "*.gql", SearchOption.AllDirectories))
                            ParseGql(path);

                

            } else if (File.Exists(schemaPath)) {
                string ext = Path.GetExtension(schemaPath);
                if (ext == ".json") {
                    ParseJson(schemaPath);
                }
                else if (ext == ".gql") {
                    ParseGql(schemaPath);
                }

            }
            //convert enum rids
            foreach(var table in tables.Values) {
                int offetAdjust = 0;
                var columns = table.columns;
                for (int i = 0; i < columns.Length; i++) {
                    Column col = columns[i];
                    col.offset += offetAdjust;
                    if (col.type == Column.Type.rid && col.references != null && enums.ContainsKey(col.references)) {
                        col.type = Column.Type.Enum;
                        if(!col.array) offetAdjust -= 12;
                    }
                }
            }

        }

        void ParseJson(string path) {
            string filename = Path.GetFileNameWithoutExtension(path);
            using (StreamReader reader = File.OpenText(path)) {
                JObject o = (JObject)JToken.ReadFrom(new JsonTextReader(reader));
                foreach (JObject table in o["tables"].Value<JArray>()) {
                    JArray c = (JArray)table["columns"];
                    Column[] columns = new Column[c.Count];
                    int unkCount = 0;
                    for (int i = 0; i < columns.Length; i++) {
                        columns[i] = new Column((JObject)c[i], ref unkCount);
                    }
                    string tableName = table["name"].Value<string>().ToLower();
                    tables[tableName] = new Table(filename, tableName, columns);
                    //should we keep capitalization in dat names? I cant think of a reason
                }
                foreach (JObject enumeration in o["enumerations"].Value<JArray>()) {
                    Enumeration e = new Enumeration();
                    e.indexing = enumeration["indexing"].Value<int>();
                    var enumerators = enumeration["enumerators"].Value<JArray>();

                    e.values = new string[enumerators.Count];
                    for (int i = 0; i < e.values.Length; i++)
                        e.values[i] = enumerators[i].Value<string>();

                    enums[enumeration["name"].Value<string>().ToLower()] = e;
                    //should we keep capitalization in dat names? I cant think of a reason
                }
            }
        }

        void ParseGql(string path) {
            GqlReader r = new GqlReader(File.ReadAllText(path));
            ParseGql(r, Path.GetFileNameWithoutExtension(path));
        }

        //the return is kinda funky
        public string ParseGql(GqlReader r, string file = null) {
            string table = null;
            string token = r.GetNextToken();
            while(token != null) {
                if (token == "type") {
                    table = r.GetNextToken();
                    List<Column> columns = new List<Column>();
                    List<string> attributes = new List<string>();
                    int offset = 0;

                    token = r.GetNextToken();
                    while (token != "{") {
                        attributes.Add(token);
                        token = r.GetNextToken();
                    }
                    token = r.GetNextToken();
                    Column currentColumn = null;
                    List<string> currentAttributes = new List<string>();
                    bool hasRefAttribute = false;
                    bool hasIntervalAttribute = false;
                    bool isUnique = false;
                    string nextDescription = null;
                    while (token != "}") {
                        if (token[token.Length - 1] == ':') {
                            if(currentColumn != null) {
                                currentColumn.attributes = currentAttributes.ToArray();
                                currentAttributes.Clear();
                                if(hasRefAttribute) {
                                    hasRefAttribute = false;
                                    currentColumn.type = Column.Type.i32;
                                }
                                currentColumn.unique = isUnique;
                                isUnique = false;


                                columns.Add(currentColumn);
                                offset += currentColumn.Size();

                                if (hasIntervalAttribute) {
                                    Column column2 = new Column(offset);
                                    column2.name = currentColumn.name + "_max";
                                    column2.type = currentColumn.type;
                                    column2.offset = offset;
                                    columns.Add(column2);

                                    currentColumn.name = currentColumn.name + "_min";
                                    offset += currentColumn.Size();
                                    hasIntervalAttribute = false;
                                }
                            }
                            string column = token.Substring(0, token.Length - 1);
                            string columnType = r.GetNextToken();
                            //bool isEnum = enums.ContainsKey(columnType[0] == '[' ? columnType.Substring(1, columnType.Length - 2) : columnType);
                            currentColumn = new Column(column, columnType, table, offset, false);
                            if (nextDescription != null) {
                                currentColumn.description = nextDescription;
                                nextDescription = null;
                            }
                        } else {
                            if (token.StartsWith('"')) nextDescription = token;
                            else {
                                if (token.StartsWith("@ref")) hasRefAttribute = true;
                                else if (token.StartsWith("@interval")) hasIntervalAttribute = true;
                                else if (token.StartsWith("@unique")) 
                                    isUnique = true;
                                currentAttributes.Add(token);
                            }
                        }
                        token = r.GetNextToken();
                    }
                    if (currentColumn != null) {
                        currentColumn.attributes = currentAttributes.ToArray();
                        if (hasRefAttribute) {
                            hasRefAttribute = false;
                            currentColumn.type = Column.Type.i32;
                        }
                        currentColumn.unique = isUnique;
                        columns.Add(currentColumn);
                        offset += currentColumn.Size();
                    }
                    if (enums.ContainsKey(table)) {
                        enums.Remove(table);
                        enums.Remove(table.ToLower());
                    }
                    tables[table] = new Table(file, table, columns.ToArray(), attributes.ToArray());
                    lowerToTitleCase[table.ToLower()] = table;
                    //schema[table.ToLower()] = schema[table];


                } else if (token == "enum") {
                    string enumName = r.GetNextToken();
                    int indexing = r.GetNextToken() == "@indexing(first: 1)" ? 1 : 0;
                    while (token != "{") {
                        token = r.GetNextToken();
                    }
                    token = r.GetNextToken();
                    List<string> enumValues = new List<string>();
                    while (token != "}") {
                        enumValues.Add(token);
                        token = r.GetNextToken();
                    }
                    if(!tables.ContainsKey(enumName)) {
                        enums[enumName] = new Enumeration() { name = enumName, file = file, indexing = indexing, values = enumValues.ToArray() };
                        lowerToTitleCase[enumName.ToLower()] = enumName;
                    }

                }


                token = r.GetNextToken();
            }
            return table;
        }

        
        public static Dictionary<string, string> SplitGqlTypes(string path, Dictionary<string, string> types = null) {
            if(types == null) types = new Dictionary<string, string>();

            if (!path.EndsWith(".gql")) {
                foreach(string gqlPath in Directory.EnumerateFiles(path, "*.gql")) {
                    SplitGqlTypes(gqlPath, types);
                    
                }
                return types;
            }
            string s = File.ReadAllText(path);
            GqlReader r = new GqlReader(s);
            string token = r.GetNextToken();
            while(token != null) {
                if (token == "type" || token == "enum") {
                    int tableStart = r.wordStart;
                    string table = r.GetNextToken();
                    while (token != "}") {
                        token = r.GetNextToken();
                    }
                    int tableEnd = r.wordEnd;
                    types[table] = s.Substring(tableStart, tableEnd - tableStart);
                }
                token = r.GetNextToken();
            }
            return types;
        }
        

        public class GqlReader {
            public int wordStart;
            public int wordEnd;
            string s;
            int i;

            public GqlReader(string s) {
                this.s = s;
                i = 0;
            }


            //TODO some room for optimization
            public string GetNextToken() {
                Start:
                while(i < s.Length) {
                    if (char.IsWhiteSpace(s[i])) i++;
                    else break;
                }
                if (i >= s.Length) return null;

                
                wordStart = i;
                if (s[i] == '#') {
                    while (i < s.Length && s[i] != '\n') i++;
                    i--;
                } else if(s[i] == '"' && s[i + 1] == '"' && s[i] == '"') { //the triple quote multiline comment that only shows up once lol
                    i += 3;
                    while (!(s[i] == '"' && s[i + 1] == '"' && s[i] == '"')) i++;
                    i += 3;
                } else {
                    bool paren = false;
                    bool quote = false;
                    while (i < s.Length) {
                        char c = s[i];

                        if (c == '"') quote = !quote;
                        if (paren && c == ')')
                            paren = false;
                        else if (c == '(')
                            paren = true;
                        if (char.IsWhiteSpace(c) && !paren && !quote) break;
                        i++;
                    }
                }

                wordEnd = i;
                i++;
                return s.Substring(wordStart, wordEnd - wordStart);
            }
        }


        void WriteVariable(string columnName, string type, TextWriter w, List<string> readLines, bool array = false) {
            if (array) {
                w.WriteLine($"\t\tpublic {type.ToLower()}[] {columnName};");
                readLines.Add($"\t\t\t{columnName} = r.{type}Array();");
            }
            else {
                w.WriteLine($"\t\tpublic {type.ToLower()} {columnName};");
                readLines.Add($"\t\t\t{columnName} = r.{type}();");
            }

        }

        
        HashSet<string> reserved = new HashSet<string>() { "Object", "Override", "Event", "Double", "Class", "String", "Base" };

        public void GenerateGetAllMethod(string datFolder) {
            var datClassNames = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(@"F:\Extracted\PathOfExile\datclassnames.txt")) {
                string[] words = line.Split('\t');
                datClassNames[words[0]] = words[1];
            }
            foreach(string path in Directory.EnumerateFiles(datFolder, "*.dat64")) {
                string datName = Path.GetFileNameWithoutExtension(path);
                if (!tables.ContainsKey(datName)) continue;
                Console.WriteLine($"GetAll<Rows.{datClassNames[datName]}>();");
            }
        }

        string GetDatClassName(Dictionary<string, string> classNames, string tableName) {
            string tableNameLower = tableName.ToLower();
            if (!classNames.ContainsKey(tableNameLower)) {
                Console.WriteLine(tableNameLower);
                classNames[tableNameLower] = tableName;
            }
            
            return classNames[tableNameLower];
        }

        public void GenerateCode(string codePath) {
            Dictionary<string, string> datClassNames = new Dictionary<string, string>();
            foreach(string line in File.ReadAllLines(@"F:\Extracted\PathOfExile\datclassnames.txt")) {
                string[] words = line.Split();
                datClassNames[words[0]] = words[1];
            }

            using (TextWriter w = new StreamWriter(File.Create(codePath))) {
                w.WriteLine("namespace PoeFormats.Rows {"); w.WriteLine();
                foreach(string table in tables.Keys) {
                    List<string> readLines = new List<string>();
                    //if (!table.StartsWith("g")) continue;
                    var t = tables[table];

                    string className = GetDatClassName(datClassNames, t.name);
                    w.WriteLine($"\tpublic class {className} : Row {{");

                    int unkCount = 1;
                    var columns = tables[table].columns;
                    for (int i = 0; i < columns.Length; i++) {
                        var column = columns[i];
                        string columnName = column.name;
                        if (columnName == "_") {
                            columnName = $"unk{unkCount}";
                            unkCount++;
                        }
                        if(columnName.Length > 1 && char.IsUpper(columnName[0]) && !char.IsUpper(columnName[1]) && !reserved.Contains(columnName)) 
                            columnName = char.ToLower(columnName[0]) + columnName.Substring(1);
                        
                        switch (column.type) {
                            case Column.Type.@bool:
                                WriteVariable(columnName, "Bool",   w, readLines); break;
                            case Column.Type.u16:
                                WriteVariable(columnName, "UShort", w, readLines, column.array); break;
                            case Column.Type.i32:
                                WriteVariable(columnName, "Int",    w, readLines, column.array); break;
                            case Column.Type.f32:
                                WriteVariable(columnName, "Float",  w, readLines, column.array); break;
                            case Column.Type.@string:
                                WriteVariable(columnName, "String", w, readLines, column.array); break;
                            case Column.Type.rid:
                                if(column.references == null || column.references == "_") {
                                    if(column.array) {
                                        readLines.Add($"\t\t\tr.RefArray();");
                                    } else {
                                        readLines.Add($"\t\t\tr.Ref();");
                                    }
                                } else {
                                    string references = GetDatClassName(datClassNames, column.references);
                                    
                                    if (column.array) {
                                        w.WriteLine($"\t\tpublic {references}[] {columnName};");
                                        readLines.Add($"\t\t\t{columnName} = d.GetArray<{references}>(r.RefArray());");
                                    }
                                    else {
                                        w.WriteLine($"\t\tpublic {references} {columnName};");
                                        readLines.Add($"\t\t\t{columnName} = d.Get<{references}>(r.Ref());");
                                    }
                                    
                                }
                                break;
                            case Column.Type.Enum:
                                if (column.references == null || true) {
                                    if (column.array) {
                                        readLines.Add($"\t\t\tr.IntArray();");
                                    }
                                    else {
                                        readLines.Add($"\t\t\tr.Int();");
                                    }
                                }
                                else {
                                    string references = GetDatClassName(datClassNames, column.references);
                                    if (column.array) {
                                        w.WriteLine($"\t\tpublic {references}[] {columnName};");
                                        readLines.Add($"\t\t\t{columnName} = r.EnumArray<{references}>();");
                                    }
                                    else {
                                        w.WriteLine($"\t\tpublic {references} {columnName};");
                                        readLines.Add($"\t\t\t{columnName} = r.Enum<{references}>();");
                                    }


                                }
                                break;
                            case Column.Type.Row:
                                if (column.array) {
                                    w.WriteLine($"\t\tpublic {className}[] {columnName};");
                                    readLines.Add($"\t\t\t{columnName} = d.GetArray<{className}>(r.RowArray());");
                                }
                                else {
                                    w.WriteLine($"\t\tpublic {className} {columnName};");
                                    readLines.Add($"\t\t\t{columnName} = d.Get<{className}>(r.Row());");
                                }
                                break;
                            default:
                                if (column.array) {
                                    readLines.Add($"\t\t\tr.UnknownArray();");
                                }
                                else {
                                    Console.WriteLine($"{table} COLUMN {i} {column.name} TYPE {column.type.ToString()} NOT SUPPORTED");
                                }
                                break;

                        }
                    }

                    w.WriteLine();
                    w.WriteLine("\t\tpublic override void Read(Database d, DatReader r) {");
                    for (int i = 0; i < readLines.Count; i++) {
                        w.WriteLine(readLines[i]);
                    }
                    w.WriteLine("\t\t}");
                    w.WriteLine("\t}");
                    w.WriteLine();
                }
                foreach(string enumName in enums.Keys) {

                    //TODO should overwrite enums with tables when loading but whatever
                    if (TryGetTable(enumName, out var t)) continue;

                    //if (!File.Exists(Path.Combine(datFolder, enumName) + ".dat64")) continue;

                    Enumeration e = enums[enumName];


                    w.WriteLine($"\tpublic enum {enumName} {{");
                    for(int i = 0; i < e.indexing; i++) {
                        w.WriteLine($"\t\tINDEXING_{i},");
                    }
                    int unkCount = 1;
                    for (int i = 0; i < e.values.Length; i++) {
                        if (e.values.Length > i && e.values[i] != null && e.values[i] != "_") {
                            w.WriteLine($"\t\t{e.values[i]},");
                        } else {
                            w.WriteLine($"\t\tUNK_{unkCount},");
                            unkCount++;
                        }
                    }
                    w.WriteLine("\t}");
                    w.WriteLine();
                }
                w.WriteLine("}");
            }
        }
    }
}
