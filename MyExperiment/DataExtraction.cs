using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Canvas.Parser;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml.Spreadsheet;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;
using MyExperiment.Interfaces;

namespace MyExperiment
{
    /// <summary>
    /// The DataExtraction class implements the IDataExtraction interface and provides methods to extract and process data
    /// from various file types such as text, CSV, JSON, XML, PDF, DOCX, XLSX, etc.
    /// </summary>
    public class DataExtraction : IDataExtraction
    {
        #region Configuration and Directory Methods

        /// <summary>
        /// Loads the configuration from the appsettings.json file.
        /// </summary>
        /// <returns>Configuration object that holds the settings from appsettings.json.</returns>
        public static IConfiguration LoadConfiguration()
        {
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.SetBasePath(Directory.GetCurrentDirectory());
            configurationBuilder.AddJsonFile("appsettings.json");

            return configurationBuilder.Build();
        }

        /// <summary>
        /// Ensures that the directory specified by the path exists.
        /// If the directory does not exist, it will be created.
        /// </summary>
        /// <param name="directoryPath">The path of the directory to check and create if necessary.</param>
        public static void EnsureDirectoryExists(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
        }

        #endregion

        #region Extraction Methods

        /// <summary>
        /// Extracts data from a file based on its extension.
        /// It routes the extraction process to the appropriate method depending on the file type.
        /// </summary>
        /// <param name="filePath">The path of the file to extract data from.</param>
        /// <returns>A list of strings representing the extracted data from the file.</returns>
        public List<string> ExtractDataFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path must not be null or empty.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File does not exist: {filePath}");

            var fileExtension = Path.GetExtension(filePath).ToLowerInvariant();

            return fileExtension switch
            {
                ".txt" => ExtractDataFromText(filePath),
                ".csv" => ExtractDataFromCsv(filePath),
                ".json" => ExtractDataFromJson(filePath),
                ".xml" => ExtractDataFromXml(filePath),
                ".html" or ".htm" => ExtractDataFromHtml(filePath),
                ".md" => ExtractDataFromMarkdown(filePath),
                ".pdf" => ExtractDataFromPdf(filePath),
                ".docx" => ExtractDataFromDocx(filePath),
                ".xlsx" => ExtractDataFromXlsx(filePath),
                _ => ExtractRawData(filePath)
            };
        }

        #endregion

        #region File Type Specific Extraction Methods

        public List<string> ExtractDataFromText(string filePath) =>
            File.ReadLines(filePath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

        public List<string> ExtractDataFromCsv(string filePath) =>
            File.ReadLines(filePath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

        public List<string> ExtractDataFromJson(string filePath)
        {
            try
            {
                var json = File.ReadAllText(filePath);
                var parsed = JsonConvert.DeserializeObject<List<string>>(json);
                return parsed ?? new List<string> { "Error: JSON is null or invalid format." };
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                return new List<string> { $"JSON parse error: {ex.Message}" };
            }
            catch (Exception ex)
            {
                return new List<string> { $"Error reading JSON: {ex.Message}" };
            }
        }

        public List<string> ExtractDataFromXml(string filePath)
        {
            try
            {
                var xml = XDocument.Load(filePath);
                return xml.Descendants()
                    .Where(e => !string.IsNullOrWhiteSpace(e.Value))
                    .Select(e => $"{e.Name}: {e.Value.Trim()}")
                    .ToList();
            }
            catch (Exception ex)
            {
                return new List<string> { $"Error reading XML: {ex.Message}" };
            }
        }

        /// <summary>
        /// Extracts data from an XML (.xml) file.
        /// </summary>
        /// <param name="filePath">The path of the XML file to extract data from.</param>
        /// <returns>A list of strings representing the XML elements and their values.</returns>
        /// <summary>
        /// Extracts data from a PDF (.pdf) file.
        /// </summary>
        /// <param name="filePath">The path of the PDF file to extract data from.</param>
        /// <returns>A list of strings representing the extracted text from the PDF.</returns>
        public List<string> ExtractDataFromPdf(string filePath)
        {
            var textData = new List<string>();
            try
            {
                using var reader = new PdfReader(filePath);
                using var pdfDoc = new PdfDocument(reader);

                for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
                {
                    var pageText = PdfTextExtractor.GetTextFromPage(
                        pdfDoc.GetPage(i),
                        new SimpleTextExtractionStrategy()
                    );
                    if (!string.IsNullOrWhiteSpace(pageText))
                        textData.Add(pageText.Trim());
                }
            }
            catch (Exception ex)
            {
                textData.Add($"Error reading PDF: {ex.Message}");
            }

            return textData;
        }

        /// <summary>
        /// Extracts raw data from an unsupported or binary file type.
        /// </summary>
        /// <param name="filePath">The path of the file to extract raw data from.</param>
        /// <returns>A list of strings representing the first few bytes of the file in hexadecimal format.</returns>
        public List<string> ExtractRawData(string filePath)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                string hex = BitConverter.ToString(bytes.Take(100).ToArray());
                return new List<string> { $"Raw Content (first 100 bytes): {hex}" };
            }
            catch (Exception ex)
            {
                return new List<string> { $"Error reading raw file: {ex.Message}" };
            }
        }

        /// <summary>
        /// Extracts data from a Markdown (.md) file.
        /// </summary>
        /// <param name="filePath">The path of the Markdown file to extract data from.</param>
        /// <returns>A list of strings containing the cleaned text from the Markdown file.</returns>
        public List<string> ExtractDataFromMarkdown(string filePath)
        {
            try
            {
                var markdown = File.ReadAllText(filePath);
                var clean = Regex.Replace(markdown, @"[#\*\-]+", " ")
                    .Replace("\n", " ")
                    .Trim();
                return new List<string> { clean };
            }
            catch (Exception ex)
            {
                return new List<string> { $"Error reading Markdown: {ex.Message}" };
            }
        }

        /// <summary>
        /// Extracts data from an HTML (.html) file.
        /// </summary>
        /// <param name="filePath">The path of the HTML file to extract data from.</param>
        /// <returns>A list of strings containing the cleaned text from the HTML file.</returns>
        public List<string> ExtractDataFromHtml(string filePath)
        {
            try
            {
                var html = File.ReadAllText(filePath);
                var clean = Regex.Replace(html, @"<[^>]+?>", " ")
                    .Replace("\n", " ")
                    .Trim();
                return new List<string> { clean };
            }
            catch (Exception ex)
            {
                return new List<string> { $"Error reading HTML: {ex.Message}" };
            }
        }

        /// <summary>
        /// Extracts data from a DOCX (.docx) file.
        /// </summary>
        /// <param name="filePath">The path of the DOCX file to extract data from.</param>
        /// <returns>A list of strings representing the extracted text from the DOCX file.</returns>
        public List<string> ExtractDataFromDocx(string filePath)
        {
            var content = new List<string>();
            try
            {
                using var wordDoc = WordprocessingDocument.Open(filePath, false);
                var paragraphs = wordDoc.MainDocumentPart?.Document?.Body?.Descendants<Paragraph>();
                if (paragraphs != null)
                {
                    foreach (var para in paragraphs)
                    {
                        var text = string.Join(" ",
                            para.Descendants<DocumentFormat.OpenXml.Wordprocessing.Text>().Select(t => t.Text));
                        if (!string.IsNullOrWhiteSpace(text))
                            content.Add(text.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                content.Add($"Error reading DOCX: {ex.Message}");
            }

            return content;
        }

        /// <summary>
        /// Extracts data from an XLSX (.xlsx) file.
        /// </summary>
        /// <param name="filePath">The path of the XLSX file to extract data from.</param>
        /// <returns>A list of strings representing the extracted data from all worksheets in the XLSX file.</returns>
        public List<string> ExtractDataFromXlsx(string filePath)
        {
            var content = new List<string>();
            try
            {
                using var spreadsheetDocument = SpreadsheetDocument.Open(filePath, false);
                var workbookPart = spreadsheetDocument.WorkbookPart;

                if (workbookPart?.Workbook?.Sheets == null)
                {
                    content.Add("Error: No sheets found in the XLSX file.");
                    return content;
                }

                var sharedStringTablePart = workbookPart.GetPartsOfType<SharedStringTablePart>().FirstOrDefault();
                var sharedStringTable = sharedStringTablePart?.SharedStringTable;

                foreach (Sheet sheet in workbookPart.Workbook.Sheets.Cast<Sheet>())
                {
                    var worksheetPart = (WorksheetPart)workbookPart.GetPartById(sheet.Id!);
                    var worksheet = worksheetPart.Worksheet;
                    var sheetData = worksheet.GetFirstChild<SheetData>();

                    if (sheetData == null) continue;

                    content.Add($"--- Sheet: {sheet.Name} ---");

                    foreach (Row row in sheetData.Descendants<Row>())
                    {
                        var rowValues = new List<string>();

                        foreach (Cell cell in row.Descendants<Cell>())
                        {
                            string cellValue = GetCellValue(cell, sharedStringTable);
                            if (!string.IsNullOrWhiteSpace(cellValue))
                            {
                                rowValues.Add(cellValue.Trim());
                            }
                        }

                        if (rowValues.Count > 0)
                        {
                            content.Add(string.Join(" | ", rowValues));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                content.Add($"Error reading XLSX: {ex.Message}");
            }

            return content;
        }

        /// <summary>
        /// Helper method to get the actual value from a cell, handling different data types and shared strings.
        /// </summary>
        /// <param name="cell">The cell to extract the value from.</param>
        /// <param name="sharedStringTable">The shared string table for string lookups.</param>
        /// <returns>The string representation of the cell value.</returns>
        private string GetCellValue(Cell cell, SharedStringTable sharedStringTable)
        {
            if (cell.CellValue == null)
                return string.Empty;

            string value = cell.CellValue.InnerText;

            if (cell.DataType != null)
            {
                if (cell.DataType.Value == CellValues.SharedString)
                {
                    if (sharedStringTable != null && int.TryParse(value, out int stringIndex))
                    {
                        var sharedStringItem = sharedStringTable.Elements<SharedStringItem>()
                            .ElementAtOrDefault(stringIndex);
                        if (sharedStringItem != null)
                        {
                            return sharedStringItem.InnerText;
                        }
                    }
                }
                else if (cell.DataType.Value == CellValues.Boolean)
                {
                    return value == "1" ? "TRUE" : "FALSE";
                }
                else if (cell.DataType.Value == CellValues.Date)
                {
                    if (double.TryParse(value, out double dateValue))
                    {
                        try
                        {
                            var date = DateTime.FromOADate(dateValue);
                            return date.ToString("yyyy-MM-dd");
                        }
                        catch
                        {
                            return value;
                        }
                    }
                }
                else if (cell.DataType.Value == CellValues.Number)
                {
                    return value;
                }
            }

            return value;
        }

        #endregion

        #region Data Processing Methods

        /// <summary>
        /// Cleans extracted data by removing unwanted characters and normalizing text.
        /// </summary>
        /// <param name="data">The list of strings representing the raw extracted data.</param>
        /// <returns>A cleaned list of strings.</returns>
        public List<string> CleanData(List<string> data)
        {
            if (data == null || data.Count == 0)
            {
                Console.WriteLine("No data to clean.");
                return new List<string>();
            }

            var cleaned = new List<string>();

            foreach (var line in data)
            {
                string cleanedLine = line.Replace("\n", " ").Trim();
                cleanedLine = Regex.Replace(cleanedLine, @"\s+", " ");
                var sentences = Regex.Split(cleanedLine, @"(?<=[.!?])\s+");

                foreach (var s in sentences)
                {
                    var sentence = s.Trim().ToLowerInvariant();
                    if (Regex.IsMatch(sentence, @"^\d+\.\s*"))
                        sentence = Regex.Replace(sentence, @"^\d+\.\s*", "");

                    sentence = Regex.Replace(sentence, @"[^a-zA-Z0-9\s.,!?'-]", "");

                    if (!string.IsNullOrEmpty(sentence))
                        cleaned.Add(sentence);
                }
            }

            return cleaned;
        }

        /// <summary>
        /// Saves the extracted and cleaned data to a JSON file.
        /// </summary>
        /// <param name="outputFilePath">The path where the output JSON file will be saved.</param>
        /// <param name="data">The data to be saved as JSON.</param>
        /// <param name="type">The type of data being saved (e.g., "extracted" or "reference").</param>
        public void SaveDataToJson(string outputFilePath, List<string> data, string type)
        {
            if (string.IsNullOrWhiteSpace(outputFilePath))
                throw new ArgumentException("Output file path must not be null or empty.", nameof(outputFilePath));

            try
            {
                EnsureDirectoryExists(Path.GetDirectoryName(outputFilePath)!);

                var cleaned = data?
                    .Select(d => d?.Trim())
                    .Where(d => !string.IsNullOrEmpty(d))
                    .ToList() ?? new List<string>();

                var json = JsonConvert.SerializeObject(cleaned, Newtonsoft.Json.Formatting.Indented);

                File.WriteAllText(outputFilePath, json);
                Console.WriteLine($"Data saved to JSON file: {outputFilePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving JSON: {ex.Message}");
            }
        }

        #endregion
    }
}