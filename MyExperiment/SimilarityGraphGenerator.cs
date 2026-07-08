using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace MyExperiment
{
    /// <summary>
    /// Generates interactive HTML dashboard from similarity analysis CSV data.
    /// </summary>
    public class SimilarityGraphGenerator
    {
        #region Constants

        private const int MaxLines = 10000;

        #endregion

        #region Public Methods

        /// <summary>
        /// Generates an HTML dashboard from CSV similarity data.
        /// </summary>
        /// <param name="csvFilePath">Path to the input CSV file</param>
        /// <param name="outputHtmlPath">Path for the output HTML file</param>
        public static void GenerateDashboardHtml(string csvFilePath, string outputHtmlPath)
        {
            if (!File.Exists(csvFilePath))
                throw new FileNotFoundException($"CSV file not found: {csvFilePath}");

            try
            {
                using var writer = new StreamWriter(outputHtmlPath, false, Encoding.UTF8);
                using var reader = new StreamReader(csvFilePath);

                string headerLine = reader.ReadLine();
                if (string.IsNullOrEmpty(headerLine))
                    throw new Exception("CSV file contains no data.");

                var headers = headerLine.Split(',');
                int idxText1 = Array.IndexOf(headers, "Text1/Document1");
                int idxText2 = Array.IndexOf(headers, "Text2/Document2");
                int idxScore = Array.IndexOf(headers, "Cosine_Similarity");

                if (idxText1 < 0 || idxText2 < 0 || idxScore < 0)
                {
                    throw new Exception(
                        "CSV headers must include Text1/Document1, Text2/Document2, and Cosine_Similarity.");
                }

                var cestZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
                var cestTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, cestZone);

                double total = 0;
                double max = double.MinValue;
                double min = double.MaxValue;
                int countHigh = 0, countMedium = 0, countLow = 0;
                int totalRecords = 0;

                var labels = new List<string>();
                var values = new List<double>();
                var barColors = new List<string>();
                var comparisonLabels = new List<string>();

                WriteHtmlHeader(writer);

                string line;
                int lineCount = 0;
                var tempTableRows = new StringBuilder();

                while ((line = reader.ReadLine()) != null && lineCount < MaxLines)
                {
                    var parts = SplitCsvLine(line);
                    if (parts.Length != headers.Length)
                    {
                        continue;
                    }

                    if (!double.TryParse(parts[idxScore], NumberStyles.Any, CultureInfo.InvariantCulture,
                            out double score))
                    {
                        continue;
                    }

                    string text1 = parts[idxText1].Trim('"');
                    string text2 = parts[idxText2].Trim('"');
                    string category = score >= 0.8 ? "High" : score < 0.5 ? "Low" : "Medium";

                    if (category == "High")
                    {
                        countHigh++;
                        barColors.Add("#198754");
                    }
                    else if (category == "Medium")
                    {
                        countMedium++;
                        barColors.Add("#ffc107");
                    }
                    else
                    {
                        countLow++;
                        barColors.Add("#dc3545");
                    }

                    labels.Add($"Pair {lineCount + 1}");
                    values.Add(score);

                    string tooltipText1 = TruncateText(text1, 100);
                    string tooltipText2 = TruncateText(text2, 100);
                    comparisonLabels.Add($"{tooltipText1} vs {tooltipText2}");

                    string badgeClass = category switch
                    {
                        "High" => "badge bg-success",
                        "Medium" => "badge bg-warning text-dark",
                        "Low" => "badge bg-danger",
                        _ => "badge bg-secondary"
                    };

                    string displayText1 = TruncateText(text1, 50);
                    string displayText2 = TruncateText(text2, 50);

                    tempTableRows.AppendLine(
                        $"<tr>" +
                        $"<td>{lineCount + 1}</td>" +
                        $"<td title='{EscapeHtml(text1)}'>{EscapeHtml(displayText1)}</td>" +
                        $"<td title='{EscapeHtml(text2)}'>{EscapeHtml(displayText2)}</td>" +
                        $"<td>{score:F6}</td>" +
                        $"<td><span class='{badgeClass}'>{category}</span></td>" +
                        $"</tr>");

                    total += score;
                    max = Math.Max(max, score);
                    min = Math.Min(min, score);
                    totalRecords++;
                    lineCount++;

                    if (lineCount % 1000 == 0)
                    {
                        writer.Flush();
                    }
                }

                double avg = totalRecords > 0 ? total / totalRecords : 0;

                WriteHtmlBody(writer, totalRecords, avg, max, min, countHigh, countMedium, countLow,
                    cestTime, labels, values, barColors, comparisonLabels, tempTableRows.ToString(),
                    lineCount >= MaxLines, MaxLines);

                WriteHtmlFooter(writer);
                writer.Flush();
            }
            catch (OutOfMemoryException)
            {
                File.WriteAllText(outputHtmlPath,
                    "<html><body><h1>Dashboard Error</h1>" +
                    "<p>Insufficient memory to generate full dashboard. Please check the CSV file directly.</p>" +
                    "</body></html>");
                throw;
            }
        }

        #endregion

        #region HTML Generation Methods

        private static void WriteHtmlHeader(StreamWriter writer)
        {
            writer.WriteLine(@"<!DOCTYPE html>
<html lang='en'>
<head>
  <meta charset='UTF-8'>
  <meta name='viewport' content='width=device-width, initial-scale=1.0'>
  <title>Semantic Similarity Analysis</title>
  <script src='https://cdn.jsdelivr.net/npm/chart.js'></script>
  <link href='https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css' rel='stylesheet'>
  <style>
    body {
      background: white;
      color: #333;
      font-family: 'Segoe UI', sans-serif;
    }
    .card {
      background-color: #f8f9fa;
      border: none;
      border-radius: 8px;
      text-align: center;
      padding: 20px;
      margin-bottom: 15px;
    }
    .card h4 {
      font-size: 1.6rem;
      margin: 0;
    }
    .card p {
      font-size: 0.9rem;
      color: #555;
    }
    thead {
      background-color: #343a40;
      color: white;
    }
    .chart-container {
      position: relative;
      height: 400px;
      margin-bottom: 20px;
    }
    #barChart, #donutChart {
      max-height: 400px !important;
    }
    .table-responsive {
      max-height: 600px;
      overflow-y: auto;
    }
    .table td[title] {
      cursor: help;
    }
    .truncated {
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
      max-width: 200px;
    }
    @media (max-width: 768px) {
      .chart-container {
        height: 300px;
      }
      .card h4 {
        font-size: 1.2rem;
      }
    }
  </style>
</head>
<body>");
        }

        private static void WriteHtmlBody(StreamWriter writer, int totalRecords, double avg, double max, double min,
            int countHigh, int countMedium, int countLow, DateTime cestTime,
            List<string> labels, List<double> values, List<string> barColors, List<string> comparisonLabels,
            string tableRows, bool isLimited, int maxLines)
        {
            writer.WriteLine($@"  <div class='container-fluid py-4'>
    <div class='text-center mb-4'>
      <h2>📊 Semantic Similarity Analysis</h2>
      <p>Generated: {cestTime:dd/MM/yyyy HH:mm:ss} CEST</p>
    </div>
    
    <!-- Summary Cards -->
    <div class='row'>
      <div class='col-md-3 col-sm-6'><div class='card'><h4>{totalRecords}</h4><p>Total Comparisons</p></div></div>
      <div class='col-md-3 col-sm-6'><div class='card'><h4>{avg:F3}</h4><p>Average Similarity</p></div></div>
      <div class='col-md-3 col-sm-6'><div class='card'><h4>{max:F3}</h4><p>Maximum Score</p></div></div>
      <div class='col-md-3 col-sm-6'><div class='card'><h4>{min:F3}</h4><p>Minimum Score</p></div></div>
    </div>

    <!-- Charts Row -->
    <div class='row my-4'>
      <div class='col-lg-8 col-md-12'>
        <div class='chart-container'>
          <canvas id='barChart'></canvas>
        </div>
      </div>
      <div class='col-lg-4 col-md-12'>
        <div class='chart-container'>
          <canvas id='donutChart'></canvas>
        </div>
      </div>
    </div>

    <!-- Detailed Results Table -->
    <h4 class='mt-4'>🔍 Detailed Results</h4>");

            if (isLimited)
            {
                writer.WriteLine(
                    $"<div class='alert alert-warning'>Showing first {maxLines} rows due to memory optimization.</div>");
            }

            writer.WriteLine(@"    <div class='table-responsive'>
      <table class='table table-striped table-hover'>
        <thead class='sticky-top'>
          <tr>
            <th style='width: 5%'>#</th>
            <th style='width: 35%'>Text 1/Document 1</th>
            <th style='width: 35%'>Text 2/Document 2</th>
            <th style='width: 15%'>Similarity Score</th>
            <th style='width: 10%'>Category</th>
          </tr>
        </thead>
        <tbody>");

            writer.Write(tableRows);

            writer.WriteLine(@"        </tbody>
      </table>
    </div>
  </div>

  <script>
    // Prepare data with proper escaping");

            writer.WriteLine($"    const comparisonLabels = {ToJsonArray(comparisonLabels.ToArray())};");
            writer.WriteLine($"    const values = {ToJsonArray(values.ToArray())};");
            writer.WriteLine($"    const colors = {ToJsonArray(barColors.ToArray())};");
            writer.WriteLine($"    const pairLabels = {ToJsonArray(labels.ToArray())};");

            WriteChartScript(writer, countHigh, countMedium, countLow);
        }

        private static void WriteChartScript(StreamWriter writer, int countHigh, int countMedium, int countLow)
        {
            writer.WriteLine($@"
    // Bar Chart Configuration
    const barCtx = document.getElementById('barChart').getContext('2d');
    new Chart(barCtx, {{
        type: 'bar',
        data: {{
            labels: pairLabels,
            datasets: [{{
                label: 'Similarity Score',
                data: values,
                backgroundColor: colors,
                borderColor: colors.map(color => color + '80'),
                borderWidth: 1
            }}]
        }},
        options: {{
            responsive: true,
            maintainAspectRatio: false,
            plugins: {{
                legend: {{
                    display: false  
                }},
                title: {{
                    display: true,
                    text: 'Pairwise Similarity Scores',
                    font: {{
                        size: 16,
                        weight: 'bold'
                    }}
                }},
                tooltip: {{
                    callbacks: {{
                        title: function(context) {{
                            const index = context[0].dataIndex;
                            return comparisonLabels[index] || context[0].label;
                        }},
                        label: function(context) {{
                            return 'Similarity: ' + context.parsed.y.toFixed(4);
                        }}
                    }},
                    bodyFont: {{
                        size: 12
                    }},
                    titleFont: {{
                        size: 11
                    }},
                    maxWidth: 300,
                    displayColors: false
                }}
            }},
            scales: {{
                x: {{
                    ticks: {{
                        maxRotation: 45,
                        minRotation: 0,
                        font: {{
                            size: 10
                        }}
                    }}
                }},
                y: {{
                    beginAtZero: true,
                    max: 1,
                    ticks: {{
                        stepSize: 0.1,
                        font: {{
                            size: 11
                        }}
                    }},
                    title: {{
                        display: true,
                        text: 'Similarity Score'
                    }}
                }}
            }},
            interaction: {{
                intersect: false,
                mode: 'index'
            }}
        }}
    }});

    // Donut Chart Configuration
    const donutCtx = document.getElementById('donutChart').getContext('2d');
    new Chart(donutCtx, {{
        type: 'doughnut',
        data: {{
            labels: ['High (≥0.8)', 'Medium (0.5–0.8)', 'Low (<0.5)'],
            datasets: [{{
                data: [{countHigh}, {countMedium}, {countLow}],
                backgroundColor: ['#198754', '#ffc107', '#dc3545'],
                borderWidth: 2,
                borderColor: '#fff'
            }}]
        }},
        options: {{
            responsive: true,
            maintainAspectRatio: false,
            plugins: {{
                title: {{
                    display: true,
                    text: 'Similarity Category Distribution',
                    font: {{
                        size: 16,
                        weight: 'bold'
                    }}
                }},
                legend: {{
                    position: 'bottom',
                    labels: {{
                        padding: 15,
                        usePointStyle: true,
                        font: {{
                            size: 12
                        }}
                    }}
                }},
                tooltip: {{
                    callbacks: {{
                        label: function(context) {{
                            const total = context.dataset.data.reduce((a, b) => a + b, 0);
                            const percentage = ((context.raw / total) * 100).toFixed(1);
                            return context.label + ': ' + context.raw + ' (' + percentage + '%)';
                        }}
                    }}
                }}
            }}
        }}
    }});

    // Add search/filter functionality
    function addTableSearch() {{
        const searchInput = document.createElement('input');
        searchInput.type = 'text';
        searchInput.className = 'form-control mb-3';
        searchInput.placeholder = 'Search in table...';
        searchInput.addEventListener('input', function(e) {{
            const filter = e.target.value.toLowerCase();
            const tbody = document.querySelector('tbody');
            const rows = tbody.querySelectorAll('tr');
            
            rows.forEach(row => {{
                const text = row.textContent.toLowerCase();
                row.style.display = text.includes(filter) ? '' : 'none';
            }});
        }});
        
        const tableContainer = document.querySelector('.table-responsive');
        tableContainer.parentNode.insertBefore(searchInput, tableContainer);
    }}
    
    // Initialize search functionality
    document.addEventListener('DOMContentLoaded', addTableSearch);");
        }

        private static void WriteHtmlFooter(StreamWriter writer)
        {
            writer.WriteLine(@"  </script>
</body>
</html>");
        }

        #endregion

        #region Utility Methods

        private static string[] SplitCsvLine(string line)
        {
            var values = new List<string>();
            bool inQuotes = false;
            var sb = new StringBuilder();

            foreach (char c in line)
            {
                if (c == '\"')
                    inQuotes = !inQuotes;
                else if (c == ',' && !inQuotes)
                {
                    values.Add(sb.ToString());
                    sb.Clear();
                }
                else
                    sb.Append(c);
            }

            values.Add(sb.ToString());
            return values.ToArray();
        }

        /// <summary>
        /// Truncates text to specified length and adds ellipsis if needed.
        /// </summary>
        private static string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                return text;

            string truncated = text.Substring(0, maxLength);
            int lastSpace = truncated.LastIndexOf(' ');

            if (lastSpace > maxLength * 0.7)
            {
                truncated = truncated.Substring(0, lastSpace);
            }

            return truncated + "...";
        }

        /// <summary>
        /// Escapes HTML special characters for safe rendering.
        /// </summary>
        private static string EscapeHtml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        private static string ToJsonArray<T>(T[] array)
        {
            var jsonValues = array.Select(v =>
            {
                if (v == null) return "null";
                if (v is string s) return $"\"{EscapeForJson(s)}\"";
                if (v is double d) return d.ToString(CultureInfo.InvariantCulture);
                return v.ToString();
            });
            return $"[{string.Join(",", jsonValues)}]";
        }

        private static string EscapeForJson(string s)
        {
            if (string.IsNullOrEmpty(s))
                return string.Empty;

            return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }

        #endregion
    }
}