using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;

// PeakCall class
class PeakCall
{
    public string GeneName { get; set; }
    public string Chromosome { get; set; }
    public int Start { get; set; }
    public int End { get; set; }
    public double FoldChange { get; set; }
    public double PValue { get; set; }

    public PeakCall(string geneName, string chromosome, int start, int end, double foldChange, double pValue)
    {
        GeneName = geneName;
        Chromosome = chromosome;
        Start = start;
        End = end;
        FoldChange = foldChange;
        PValue = pValue;
    }
}

// OverlappingPeak class
class OverlappingPeak
{
    public string Chromosome { get; set; }
    public int Start { get; set; }
    public int End { get; set; }
    public List<string> GeneNames { get; set; }
    public Dictionary<string, double> FoldChangesBySet { get; set; }
    public Dictionary<string, double> PValuesBySet { get; set; }

    public OverlappingPeak(string chromosome, int start, int end)
    {
        Chromosome = chromosome;
        Start = start;
        End = end;
        GeneNames = new List<string>();
        FoldChangesBySet = new Dictionary<string, double>();
        PValuesBySet = new Dictionary<string, double>();
    }
}

// Main Program
class Program
{
    static void Main(string[] args)
    {
        // Check if configuration file is provided
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: PeakAlignment <config.json>");
            return;
        }

        // Read configuration file
        var configPath = args[0];
        if (!File.Exists(configPath))
        {
            Console.WriteLine($"Configuration file not found: {configPath}");
            return;
        }

        var config = JsonSerializer.Deserialize<Config>(File.ReadAllText(configPath));

        // Validate configuration
        if (config == null || config.InputFileList == null || config.OutputDirectory == null || config.TargetGroups == null)
        {
            Console.WriteLine("Invalid configuration file.");
            return;
        }

        // Create output directory if it doesn't exist
        Directory.CreateDirectory(config.OutputDirectory);

        // Load peak call data from the file list
        var fileDictionaries = new Dictionary<string, Dictionary<int, PeakCall>>();
        if (!File.Exists(config.InputFileList))
        {
            Console.WriteLine($"Input file list not found: {config.InputFileList}");
            return;
        }

        var inputFiles = File.ReadAllLines(config.InputFileList);
        foreach (var filePath in inputFiles)
        {
            if (string.IsNullOrWhiteSpace(filePath)) continue;

            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var tokens = fileName.Split('_');
            if (tokens.Length < 2)
            {
                Console.WriteLine($"Invalid file name format: {fileName}");
                continue;
            }

            var dictionaryName = $"{tokens.First()}_{tokens.Last()}";
            PopulatePeakCallsFromFile(filePath, dictionaryName, fileDictionaries);
        }

        // Find 4-way overlaps
        var fourWayOverlaps = FindOverlappingPeaks(fileDictionaries);

        // Get dictionary names
        var dictionaryNames = fileDictionaries.Keys.ToList();

        // Filter overlaps for each target group
        var groupOverlaps = new Dictionary<string, Dictionary<int, OverlappingPeak>>();
        foreach (var group in config.TargetGroups)
        {
            groupOverlaps[group.Key] = FilterGroupSpecificOverlaps(fileDictionaries, group.Value, fourWayOverlaps);
        }

        // Write overlaps to separate files
        WriteOverlapsToFiles(fourWayOverlaps, groupOverlaps, config.OutputDirectory, dictionaryNames);
    }

    // Configuration class
    class Config
    {
        public string InputFileList { get; set; }
        public string OutputDirectory { get; set; }
        public Dictionary<string, List<string>> TargetGroups { get; set; }
    }

    // Populate peak calls from a single file
    static void PopulatePeakCallsFromFile(string filePath, string dictionaryName, Dictionary<string, Dictionary<int, PeakCall>> fileDictionaries)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found: {filePath}");
            return;
        }

        var peakCallsDictionary = new Dictionary<int, PeakCall>();
        int peakID = 0;

        using (var reader = new StreamReader(filePath))
        {
            string line;

            // Skip the header line
            if ((line = reader.ReadLine()) == null)
            {
                Console.WriteLine($"File is empty: {filePath}");
                return;
            }

            while ((line = reader.ReadLine()) != null)
            {
                var lineTokens = line.Split('\t');
                if (lineTokens.Length < 13) continue;

                try
                {
                    var peakCall = new PeakCall(
                        lineTokens[3], // GeneName
                        lineTokens[0], // Chromosome
                        int.Parse(lineTokens[1]), // Start
                        int.Parse(lineTokens[2]), // End
                        double.Parse(lineTokens[11]), // FoldChange
                        double.Parse(lineTokens[12]) // PValue
                    );

                    peakCallsDictionary[peakID++] = peakCall;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing line in file {Path.GetFileName(filePath)}: {line}. Exception: {ex.Message}");
                }
            }
        }

        fileDictionaries[dictionaryName] = peakCallsDictionary;
    }

    // Find overlapping peaks
    static Dictionary<int, OverlappingPeak> FindOverlappingPeaks(Dictionary<string, Dictionary<int, PeakCall>> fileDictionaries)
    {
        var overlappingPeaks = new Dictionary<int, OverlappingPeak>();
        int overlapID = 0;

        var dictionaryNames = fileDictionaries.Keys.ToList();
        var baseDict = fileDictionaries[dictionaryNames[0]];

        foreach (var basePeak in baseDict.Values)
        {
            var geneNames = new List<string> { basePeak.GeneName };
            var foldChangesBySet = new Dictionary<string, double> { { dictionaryNames[0], basePeak.FoldChange } };
            var pValuesBySet = new Dictionary<string, double> { { dictionaryNames[0], basePeak.PValue } };

            var currentOverlappingPeaks = new List<PeakCall> { basePeak };

            for (int i = 1; i < dictionaryNames.Count; i++)
            {
                var currentDict = fileDictionaries[dictionaryNames[i]];
                var nextOverlappingPeaks = new List<PeakCall>();

                foreach (var currentPeak in currentDict.Values)
                {
                    if (currentOverlappingPeaks.Any(overlap =>
                        overlap.Chromosome == currentPeak.Chromosome &&
                        overlap.Start <= currentPeak.End &&
                        overlap.End >= currentPeak.Start))
                    {
                        nextOverlappingPeaks.Add(currentPeak);
                        foldChangesBySet[dictionaryNames[i]] = currentPeak.FoldChange;
                        pValuesBySet[dictionaryNames[i]] = currentPeak.PValue;
                        geneNames.Add(currentPeak.GeneName);
                    }
                }

                if (nextOverlappingPeaks.Count == 0)
                {
                    currentOverlappingPeaks.Clear();
                    break;
                }

                currentOverlappingPeaks = nextOverlappingPeaks;
            }

            if (currentOverlappingPeaks.Count > 0)
            {
                var newOverlap = new OverlappingPeak(basePeak.Chromosome, basePeak.Start, basePeak.End)
                {
                    GeneNames = geneNames.Distinct().ToList(),
                    FoldChangesBySet = foldChangesBySet,
                    PValuesBySet = pValuesBySet
                };

                overlappingPeaks[overlapID++] = newOverlap;
            }
        }

        return overlappingPeaks;
    }

    // Filter group-specific overlaps
    static Dictionary<int, OverlappingPeak> FilterGroupSpecificOverlaps(
        Dictionary<string, Dictionary<int, PeakCall>> fileDictionaries,
        List<string> groupDictionaryNames,
        Dictionary<int, OverlappingPeak> fourWayOverlaps)
    {
        var groupSpecificOverlaps = new Dictionary<int, OverlappingPeak>();
        int overlapID = 0;

        var groupDictionaries = groupDictionaryNames
            .Where(fileDictionaries.ContainsKey)
            .Select(name => fileDictionaries[name])
            .ToList();

        var baseDict = groupDictionaries[0];

        foreach (var basePeak in baseDict.Values)
        {
            var currentOverlappingPeaks = new List<PeakCall> { basePeak };

            for (int i = 1; i < groupDictionaries.Count; i++)
            {
                var currentDict = groupDictionaries[i];
                var nextOverlappingPeaks = new List<PeakCall>();

                foreach (var currentPeak in currentDict.Values)
                {
                    if (currentOverlappingPeaks.Any(overlap =>
                        overlap.Chromosome == currentPeak.Chromosome &&
                        overlap.Start <= currentPeak.End &&
                        overlap.End >= currentPeak.Start))
                    {
                        nextOverlappingPeaks.Add(currentPeak);
                    }
                }

                if (nextOverlappingPeaks.Count == 0)
                {
                    currentOverlappingPeaks.Clear();
                    break;
                }

                currentOverlappingPeaks = nextOverlappingPeaks;
            }

            if (currentOverlappingPeaks.Count > 0)
            {
                bool isInFourWay = fourWayOverlaps.Values.Any(overlap =>
                    overlap.Chromosome == basePeak.Chromosome &&
                    overlap.Start <= basePeak.End &&
                    overlap.End >= basePeak.Start);

                if (!isInFourWay)
                {
                    var newOverlap = new OverlappingPeak(basePeak.Chromosome, basePeak.Start, basePeak.End)
                    {
                        GeneNames = currentOverlappingPeaks.Select(p => p.GeneName).Distinct().ToList()
                    };

                    groupSpecificOverlaps[overlapID++] = newOverlap;
                }
            }
        }

        return groupSpecificOverlaps;
    }

    // Write overlaps to files
    static void WriteOverlapsToFiles(
        Dictionary<int, OverlappingPeak> fourWayOverlaps,
        Dictionary<string, Dictionary<int, OverlappingPeak>> groupOverlaps,
        string outputDirectory,
        List<string> dictionaryNames)
    {
        var fourWayFilePath = Path.Combine(outputDirectory, "FourWayOverlaps.csv");
        WriteOverlappingPeaksToCsv(fourWayOverlaps, fourWayFilePath, dictionaryNames);

        foreach (var group in groupOverlaps)
        {
            var groupFilePath = Path.Combine(outputDirectory, $"{group.Key}Overlaps.csv");
            WriteOverlappingPeaksToCsv(group.Value, groupFilePath, dictionaryNames);
        }
    }

    // Write overlaps to CSV
    static void WriteOverlappingPeaksToCsv(Dictionary<int, OverlappingPeak> overlappingPeaks, string outputFilePath, List<string> dictionaryNames)
    {
        using (var writer = new StreamWriter(outputFilePath))
        {
            // Write the header
            var header = "OverlapID,Chromosome,Start,End,GeneNames";
            foreach (var setName in dictionaryNames)
            {
                header += $",{setName}_FoldChange,{setName}_PValue";
            }
            writer.WriteLine(header);

            // Write each overlapping peak
            foreach (var overlapEntry in overlappingPeaks)
            {
                var overlapID = overlapEntry.Key;
                var overlap = overlapEntry.Value;

                var geneNames = string.Join(";", overlap.GeneNames);

                // Start the row with basic information
                var row = $"{overlapID},{overlap.Chromosome},{overlap.Start},{overlap.End},\"{geneNames}\"";

                // Add FoldChange and PValue for each set
                foreach (var setName in dictionaryNames)
                {
                    var foldChange = overlap.FoldChangesBySet.ContainsKey(setName) ? overlap.FoldChangesBySet[setName].ToString() : "";
                    var pValue = overlap.PValuesBySet.ContainsKey(setName) ? overlap.PValuesBySet[setName].ToString() : "";
                    row += $",{foldChange},{pValue}";
                }

                writer.WriteLine(row);
            }
        }
    }
}