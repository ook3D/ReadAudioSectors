using System.Xml.Linq;

namespace AudioWorldSectorsReader
{
    class Program
    {
        const int NUM_SECTORS_X = 100;
        const int NUM_SECTORS_Y = 100;
        const int NUM_SECTORS = NUM_SECTORS_X * NUM_SECTORS_Y;

        struct audSector
        {
            public byte numHighwayNodes;
            public byte tallestBuilding;
            public byte numBuildings;
            public byte numTrees;
            public bool isWaterSector;
        }

        static void Main(string[] args)
        {
            Console.WriteLine("Choose mode:");
            Console.WriteLine("  1 = Write XML from .dat");
            Console.WriteLine("  2 = Read XML and write to .dat");
            Console.Write("Enter 1 or 2: ");
            string? mode = Console.ReadLine()?.Trim();

            string xmlPath = "C:/Users/iansp/Desktop/audio/output.xml";
            string? datPath = "C:/Users/iansp/Desktop/audio/audioworldsectorsinfo.dat";
            string rebuiltPath = "C:/Users/iansp/Desktop/audio/new/audioworldsectorsinfo.dat";

            switch (mode)
            {
                case "1":
                    var sectors = ReadSectors(datPath);
                    WriteSectorsToXmlFile(sectors, xmlPath);
                    Console.WriteLine($"Successfully wrote XML to: {xmlPath}");
                    break;

                case "2":
                    Console.WriteLine("Reading XML from: " + xmlPath);
                    ExportXmlToBinary(xmlPath, rebuiltPath);
                    Console.WriteLine($"Successfully wrote binary to: {rebuiltPath}");
                    break;

                default:
                    Console.WriteLine("Invalid option.");
                    break;
            }
        }

        static audSector[] ReadSectors(string path)
        {
            audSector[] sectors = new audSector[NUM_SECTORS];

            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(fs))
            {
                for (int i = 0; i < NUM_SECTORS; i++)
                {
                    byte numHighwayNodes = reader.ReadByte();
                    byte tallestBuilding = reader.ReadByte();
                    byte numBuildings = reader.ReadByte();
                    byte bitfield = reader.ReadByte();

                    sectors[i] = new audSector
                    {
                        numHighwayNodes = numHighwayNodes,
                        tallestBuilding = tallestBuilding,
                        numBuildings = numBuildings,
                        numTrees = (byte)(bitfield >> 1),
                        isWaterSector = (bitfield & 0x1) != 0
                    };
                }
            }
            return sectors;
        }

        static void WriteSectorsToXmlFile(audSector[] sectors, string outputPath)
        {
            var root = new XElement("Sectors");

            for (int i = 0; i < sectors.Length; i++)
            {
                int x = i % NUM_SECTORS_X;
                int y = i / NUM_SECTORS_X;
                var sector = sectors[i];

                var sectorElement = new XElement("Sector",
                    new XAttribute("Index", i),
                    new XAttribute("X", x),
                    new XAttribute("Y", y),
                    new XElement("HighwayNodes",    new XAttribute("value", sector.numHighwayNodes)),
                    new XElement("TallestBuilding", new XAttribute("value", sector.tallestBuilding)),
                    new XElement("NumBuildings",    new XAttribute("value", sector.numBuildings)),
                    new XElement("NumTrees",        new XAttribute("value", sector.numTrees)),
                    new XElement("IsWaterSector",   new XAttribute("value", sector.isWaterSector))
                );
                root.Add(sectorElement);
            }
            var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
            doc.Save(outputPath);
        }

        static void ExportXmlToBinary(string xmlPath, string outputDatPath)
        {
            var doc = XDocument.Load(xmlPath);
            var sectors = doc.Root?.Elements("Sector");

            if (sectors == null)
            {
                throw new Exception("No sectors found in XML.");
            }

            using (var fs = new FileStream(outputDatPath, FileMode.Create, FileAccess.Write))
            using (var writer = new BinaryWriter(fs))
            {
                foreach (var sector in sectors)
                {
                    byte highwayNodes =         byte.Parse(sector.Element("HighwayNodes")       ?.Attribute("value")?.Value ?? "0");
                    byte tallestBuilding =      byte.Parse(sector.Element("TallestBuilding")    ?.Attribute("value")?.Value ?? "0");
                    byte numBuildings =         byte.Parse(sector.Element("NumBuildings")       ?.Attribute("value")?.Value ?? "0");
                    byte numTrees =             byte.Parse(sector.Element("NumTrees")           ?.Attribute("value")?.Value ?? "0");
                    bool isWaterSector =        bool.Parse(sector.Element("IsWaterSector")      ?.Attribute("value")?.Value ?? "false");

                    byte bitfield = (byte)((numTrees << 1) | (isWaterSector ? 1 : 0));

                    writer.Write(highwayNodes);
                    writer.Write(tallestBuilding);
                    writer.Write(numBuildings);
                    writer.Write(bitfield);
                }
            }
        }
    }
}
