using PoeFormats.Util;
using System;
using System.Collections.Generic;
using System.IO;

namespace PoeFormats {
    public class TgmNew {
        public byte version;

        public short sizeX;
        public short sizeY;
        public short sizeZ;

        public Subtile[] subtiles;
        
        public List<PoeModel> models;

        public class Subtile {
            public byte flags;
            public BBox bbox;
            public short unk;

            public class Data {
                public short modelIndex;
                public short shapeCount;
                public int vertCount; //?
                public int idxCount;
                public int idxOffset;
                public int unk1;
                public int unk2;
                public Shape[] shapes;

                public Data(BinaryReader r) {
                    modelIndex = r.ReadInt16();
                    shapeCount = r.ReadInt16();
                    vertCount = r.ReadInt32();
                    idxCount = r.ReadInt32();
                    idxOffset = r.ReadInt32();
                    unk1 = r.ReadInt32();
                    unk2 = r.ReadInt32();
                }

                public class Shape {
                    public short idx;
                    public BBox bbox;
                    public int idxOffset;
                    public int idxCount;
                }

                public void ReadShapes(BinaryReader r, bool isGround) {
                    shapes = new Shape[shapeCount];
                    for(int i = 0; i < shapeCount; i++) {
                        var shape = new Shape();
                        shape.idx = r.ReadInt16();
                        if (!isGround) r.Seek(4);
                        shape.bbox = r.ReadBBox();
                        shape.idxOffset = r.ReadInt32();
                        shape.idxCount = r.ReadInt32();
                    }
                }
            }

            

            public Data data;
            public Data groundData;

            public Subtile(BinaryReader r) {
                flags = r.ReadByte();
                if (flags == 0) return;
                bbox = r.ReadBBox();
                unk = r.ReadInt16();
                if ((flags & 1) > 0) {
                    data = new Data(r);
                }
                if ((flags & 2) > 0) {
                    groundData = new Data(r);
                }
                if ((flags & 1) > 0) {
                    data.ReadShapes(r, false);
                }
                if ((flags & 2) > 0) {
                    groundData.ReadShapes(r, true);
                }
            }
        }

        public TgmNew(string path) : this(new BinaryReader(File.OpenRead(path))) { }

        public TgmNew(BinaryReader r) {
            version = r.ReadByte();

            sizeX = r.ReadInt16();
            sizeY = r.ReadInt16();
            sizeZ = r.ReadInt16();

            subtiles = new Subtile[sizeX * sizeY];
            for (int i = 0; i < subtiles.Length; i++) {
                subtiles[i] = new Subtile(r);
            }
            models = new List<PoeModel>();
            while (r.BaseStream.Position < r.BaseStream.Length - 1) {
                r.ReadByte();
                models.Add(new PoeModel(r));
            }
        }

    }
}
