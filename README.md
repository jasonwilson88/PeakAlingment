# PeakAlignment

**PeakAlignment** is a C# program designed to identify overlapping genomic peaks across multiple datasets. It supports dynamic configuration through a JSON file and outputs results in tab-delimited format. The program is flexible, allowing users to specify input files, output directories, and target groups for analysis. Currently supports 4-way overlap, plans to extend functionality.

---

## Features

- **4-Way Overlap Detection**: Identifies peaks that overlap across all datasets.
- **Group-Specific Filtering**: Filters overlaps specific to user-defined target groups.
- **Dynamic Configuration**: Uses a JSON configuration file for input and output paths, making it easy to customize.
- **Detailed Output**: Outputs fold changes and p-values for each dataset in separate columns for clarity.

---

## Requirements

- **.NET 6.0 or later**: Ensure you have the .NET SDK installed. You can download it from [Microsoft's .NET website](https://dotnet.microsoft.com/).

---

## Installation

1. Clone the repository:
   ```bash
   git clone https://github.com/yourusername/PeakAlignment.git
   cd PeakAlignment
   ```

2. Build the project:
   ```bash
   dotnet build --configuration Release
   ```

---

## Usage

1. **Prepare the Configuration File**

The program uses a `config.json` file to specify input files, output directories, and target groups. Below is an example configuration:

   ```json
   {
       "InputFileList": "PeakCalls.txt",
       "OutputDirectory": "./output",
       "TargetGroups": {
           "RelA": ["RelA_1", "RelA_2"],
           "MCM2": ["MCM2_1", "MCM2_2"]
       }
   }
   ```

   - **InputFileList**: Path to a text file containing the list of input files (one file path per line).
   - **OutputDirectory**: Directory where the output CSV files will be saved.
   - **TargetGroups**: Defines groups of datasets for group-specific filtering.

2. **Prepare the Input File List**

The `InputFileList` file (e.g., `PeakCalls.txt`) should contain the paths to the input files, one per line. Example:

   ```plaintext
   /path/to/RelA_1.tsv
   /path/to/RelA_2.tsv
   /path/to/MCM2_1.tsv
   /path/to/MCM2_2.tsv
   ```

3. **Run the Program**

Run the program by providing the path to the `config.json` file:

   ```bash
   ./bin/Release/net6.0/PeakAlignment config.json
   ```

---

## Output

The program generates the following CSV files in the specified output directory:

1. **FourWayOverlaps.csv**
    - Contains peaks that overlap across all datasets.
    - Includes fold changes and p-values for each dataset in separate columns.

2. **Group-Specific Overlap Files**
    - For each target group (e.g., `RelA`, `MCM2`), a separate CSV file is generated (e.g., `RelAOverlaps.csv`, `MCM2Overlaps.csv`).
    - These files contain peaks that overlap only within the specified group.

### Example Output Format

```csv
OverlapID,Chromosome,Start,End,GeneNames,RelA_1_FoldChange,RelA_1_PValue,RelA_2_FoldChange,RelA_2_PValue,MCM2_1_FoldChange,MCM2_1_PValue,MCM2_2_FoldChange,MCM2_2_PValue
0,chr1,100,200,"GeneA;GeneB",2.5,0.01,3.0,0.02,,,,
1,chr2,300,400,"GeneC",,,,1.5,0.05,2.0,0.03
```

---

## Example Workflow

1. **Prepare Input Files**

   Ensure your input files are in the correct format (tab-separated values with headers). Each file should contain columns like `Chromosome`, `Start`, `End`, `GeneName`, `FoldChange`, and `PValue`. Current implementation is to be run with output form CUT-RUN_Downstream_Analysis mergedrepswithstats tsv output. Can be run with other outputs, simply update tokens to match columns of input file in PopulatePeakCallsFromFile function. This issue will be updated. 

2. **Create the Input File List**

   The `InputFileList` file (e.g., `PeakCalls.txt`) should contain the paths to the input files, one per line. Example:

   ```plaintext
   /path/to/RelA_1.tsv
   /path/to/RelA_2.tsv
   /path/to/MCM2_1.tsv
   /path/to/MCM2_2.tsv
   ```

3. **Create the Configuration File**

   Define the input file list, output directory, and target groups in a JSON file named `config.json`. Example:

   ```json
   {
       "InputFileList": "PeakCalls.txt",
       "OutputDirectory": "./output",
       "TargetGroups": {
           "RelA": ["RelA_1", "RelA_2"],
           "MCM2": ["MCM2_1", "MCM2_2"]
       }
   }
   ```

4. **Run the Program**

   Run the program by providing the path to the `config.json` file and check net version:

   ```bash
   ./bin/Release/net6.0/PeakAlignment config.json
   ```

5. **Check the Output**

   Review the generated CSV files in the output directory specified in `config.json`. These files include:
   - `FourWayOverlaps.csv`: Contains peaks overlapping across all datasets.
   - Group-specific overlap files (e.g., `RelAOverlaps.csv`, `MCM2Overlaps.csv`).

---

## Troubleshooting

### Common Errors

1. **Invalid Configuration File**:
    - Ensure your `config.json` file matches the expected format.
    - Verify that the `InputFileList` key points to a valid file.

2. **File Not Found**:
    - Ensure all file paths in `PeakCalls.txt` are correct and accessible.

3. **Empty Output**:
    - Verify that the input files contain overlapping peaks.

---

## Contributing

Contributions are welcome! If you find a bug or have a feature request, please open an issue or submit a pull request.

---

## License

This project is licensed under the MIT License. See the `LICENSE` file for details.