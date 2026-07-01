using System.IO;
using System.Net;
using System.Text;
using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Services;

public class ReportService
{
    public string GenerateHtmlReport(IReadOnlyList<WaterSample> samples)
    {
        if (samples.Count == 0)
        {
            throw new InvalidOperationException("Нет данных для формирования отчёта.");
        }

        var reportsDirectory = Path.Combine(AppContext.BaseDirectory, "Reports");
        Directory.CreateDirectory(reportsDirectory);

        var fileName = $"water_quality_report_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        var filePath = Path.Combine(reportsDirectory, fileName);

        var html = BuildHtml(samples);

        File.WriteAllText(filePath, html, Encoding.UTF8);

        return filePath;
    }

    public string GenerateCsvReport(IReadOnlyList<WaterSample> samples)
    {
        if (samples.Count == 0)
        {
            throw new InvalidOperationException("Нет данных для экспорта.");
        }

        var reportsDirectory = Path.Combine(AppContext.BaseDirectory, "Reports");
        Directory.CreateDirectory(reportsDirectory);

        var fileName = $"water_quality_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        var filePath = Path.Combine(reportsDirectory, fileName);

        var csv = BuildCsv(samples);

        File.WriteAllText(filePath, csv, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        return filePath;
    }

    private static string BuildHtml(IReadOnlyList<WaterSample> samples)
    {
        var totalCount = samples.Count;
        var normalCount = samples.Count(sample => sample.OverallStatus == WaterStatus.Normal);
        var warningCount = samples.Count(sample => sample.OverallStatus == WaterStatus.Warning);
        var criticalCount = samples.Count(sample => sample.OverallStatus == WaterStatus.Critical);

        var latestSample = samples.First();

        return $$"""
        <!DOCTYPE html>
        <html lang="ru">
        <head>
            <meta charset="utf-8">
            <title>Отчёт контроля сточных вод</title>
            <style>
                body {
                    margin: 0;
                    padding: 32px;
                    background: #f6f8fb;
                    color: #111827;
                    font-family: "Segoe UI", Arial, sans-serif;
                }

                .page {
                    max-width: 1200px;
                    margin: 0 auto;
                }

                .header {
                    background: #ffffff;
                    border: 1px solid #e2e8f0;
                    border-radius: 18px;
                    padding: 28px;
                    margin-bottom: 20px;
                    box-shadow: 0 10px 24px rgba(15, 23, 42, 0.08);
                }

                h1 {
                    margin: 0;
                    font-size: 30px;
                }

                h2 {
                    margin-top: 0;
                }

                .subtitle {
                    margin-top: 8px;
                    color: #64748b;
                    font-size: 15px;
                    line-height: 1.5;
                }

                .section {
                    background: #ffffff;
                    border: 1px solid #e2e8f0;
                    border-radius: 18px;
                    padding: 24px;
                    margin-bottom: 20px;
                    box-shadow: 0 10px 24px rgba(15, 23, 42, 0.06);
                }

                .cards {
                    display: grid;
                    grid-template-columns: repeat(4, 1fr);
                    gap: 14px;
                    margin-top: 18px;
                }

                .card {
                    background: #f8fafc;
                    border: 1px solid #e2e8f0;
                    border-radius: 14px;
                    padding: 18px;
                }

                .card-title {
                    color: #64748b;
                    font-size: 13px;
                    margin-bottom: 8px;
                }

                .card-value {
                    font-size: 28px;
                    font-weight: 700;
                }

                table {
                    width: 100%;
                    border-collapse: collapse;
                    margin-top: 14px;
                    font-size: 13px;
                }

                th {
                    background: #f1f5f9;
                    color: #334155;
                    text-align: left;
                    padding: 10px;
                    border: 1px solid #e2e8f0;
                }

                td {
                    padding: 9px 10px;
                    border: 1px solid #e5e7eb;
                    vertical-align: top;
                }

                tr:nth-child(even) {
                    background: #f8fafc;
                }

                .status {
                    display: inline-block;
                    color: white;
                    font-weight: 600;
                    border-radius: 999px;
                    padding: 5px 10px;
                    min-width: 105px;
                    text-align: center;
                }

                .normal {
                    background: #16a34a;
                }

                .warning {
                    background: #f59e0b;
                }

                .critical {
                    background: #dc2626;
                }

                .empty {
                    background: #f0fdf4;
                    border: 1px solid #bbf7d0;
                    color: #166534;
                    border-radius: 12px;
                    padding: 14px 16px;
                    margin-top: 14px;
                }

                .footer {
                    color: #64748b;
                    font-size: 13px;
                    margin-top: 24px;
                }
            </style>
        </head>
        <body>
            <div class="page">
                <div class="header">
                    <h1>Отчёт по контролю качества сточных вод</h1>
                    <div class="subtitle">
                        Сформировано: {{DateTime.Now:dd.MM.yyyy HH:mm:ss}}<br>
                        Система онлайн-мониторинга химического состава сточных вод
                    </div>
                </div>

                <div class="section">
                    <h2>1. Общая сводка</h2>

                    <div class="cards">
                        <div class="card">
                            <div class="card-title">Всего измерений</div>
                            <div class="card-value">{{totalCount}}</div>
                        </div>

                        <div class="card">
                            <div class="card-title">Норма</div>
                            <div class="card-value">{{normalCount}}</div>
                        </div>

                        <div class="card">
                            <div class="card-title">Предупреждения</div>
                            <div class="card-value">{{warningCount}}</div>
                        </div>

                        <div class="card">
                            <div class="card-title">Превышения</div>
                            <div class="card-value">{{criticalCount}}</div>
                        </div>
                    </div>
                </div>

                <div class="section">
                    <h2>2. Последнее измерение</h2>
                    {{BuildLatestSampleTable(latestSample)}}
                </div>

                <div class="section">
                    <h2>3. Выявленные нарушения</h2>
                    {{BuildViolationsTable(samples)}}
                </div>

                <div class="section">
                    <h2>4. Статистика по показателям</h2>
                    {{BuildParameterSummaryTable(samples)}}
                </div>

                <div class="section">
                    <h2>5. История измерений</h2>
                    {{BuildHistoryTable(samples)}}
                </div>

                <div class="footer">
                    Отчёт сформирован автоматически на основе данных, полученных в режиме программной имитации онлайн-мониторинга.
                </div>
            </div>
        </body>
        </html>
        """;
    }

    private static string BuildCsv(IReadOnlyList<WaterSample> samples)
    {
        var latestSample = samples.First();
        var columns = latestSample.Parameters.ToList();

        var csv = new StringBuilder();

        csv.AppendLine("sep=;");

        var headers = new List<string>
        {
            "Время измерения"
        };

        headers.AddRange(columns.Select(parameter => parameter.Name));
        headers.Add("Общий статус");
        headers.Add("Нарушения");

        csv.AppendLine(string.Join(";", headers.Select(EscapeCsv)));

        foreach (var sample in samples)
        {
            var row = new List<string>
            {
                sample.MeasurementTime.ToString("dd.MM.yyyy HH:mm:ss")
            };

            foreach (var column in columns)
            {
                var parameter = sample.Parameters.FirstOrDefault(item => item.Key == column.Key);

                row.Add(parameter is null
                    ? ""
                    : FormatValue(parameter.Value, parameter.Unit));
            }

            row.Add(StatusToText(sample.OverallStatus));
            row.Add(BuildViolationsText(sample));

            csv.AppendLine(string.Join(";", row.Select(EscapeCsv)));
        }

        return csv.ToString();
    }

    private static string BuildLatestSampleTable(WaterSample sample)
    {
        var rows = new StringBuilder();

        var results = sample.CheckResults.Count > 0
            ? sample.CheckResults
            : sample.Parameters.Select(parameter => new ParameterCheckResult(
                parameter.Key,
                parameter.Name,
                parameter.Value,
                parameter.Unit,
                null,
                null,
                WaterStatus.Normal,
                "Проверка не выполнена"
            )).ToList();

        foreach (var result in results)
        {
            rows.AppendLine($"""
            <tr>
                <td>{Encode(result.Name)}</td>
                <td>{FormatValue(result.Value, result.Unit)}</td>
                <td>{BuildNormText(result.MinValue, result.MaxValue, result.Unit)}</td>
                <td>{BuildStatusBadge(result.Status)}</td>
                <td>{Encode(result.Message)}</td>
            </tr>
            """);
        }

        return $"""
        <table>
            <tr>
                <th>Показатель</th>
                <th>Значение</th>
                <th>Норма</th>
                <th>Статус</th>
                <th>Комментарий</th>
            </tr>
            {rows}
            <tr>
                <td><b>Общий статус</b></td>
                <td colspan="4">{BuildStatusBadge(sample.OverallStatus)}</td>
            </tr>
        </table>
        """;
    }

    private static string BuildViolationsTable(IReadOnlyList<WaterSample> samples)
    {
        var violations = samples
            .SelectMany(sample => sample.CheckResults
                .Where(result => result.Status != WaterStatus.Normal)
                .Select(result => new
                {
                    sample.MeasurementTime,
                    Result = result
                }))
            .ToList();

        if (violations.Count == 0)
        {
            return """
            <div class="empty">
                За выбранный период нарушений нормативных значений не выявлено.
            </div>
            """;
        }

        var rows = new StringBuilder();

        foreach (var violation in violations)
        {
            var result = violation.Result;

            rows.AppendLine($"""
            <tr>
                <td>{violation.MeasurementTime:dd.MM.yyyy HH:mm:ss}</td>
                <td>{Encode(result.Name)}</td>
                <td>{FormatValue(result.Value, result.Unit)}</td>
                <td>{BuildNormText(result.MinValue, result.MaxValue, result.Unit)}</td>
                <td>{BuildStatusBadge(result.Status)}</td>
                <td>{Encode(result.Message)}</td>
            </tr>
            """);
        }

        return $"""
        <table>
            <tr>
                <th>Время</th>
                <th>Показатель</th>
                <th>Значение</th>
                <th>Норма</th>
                <th>Статус</th>
                <th>Комментарий</th>
            </tr>
            {rows}
        </table>
        """;
    }

    private static string BuildParameterSummaryTable(IReadOnlyList<WaterSample> samples)
    {
        var latestSample = samples.First();
        var rows = new StringBuilder();

        foreach (var parameter in latestSample.Parameters)
        {
            var values = samples
                .SelectMany(sample => sample.Parameters)
                .Where(item => item.Key == parameter.Key)
                .Select(item => item.Value)
                .ToList();

            var warningCount = samples
                .SelectMany(sample => sample.CheckResults)
                .Count(result => result.Key == parameter.Key && result.Status == WaterStatus.Warning);

            var criticalCount = samples
                .SelectMany(sample => sample.CheckResults)
                .Count(result => result.Key == parameter.Key && result.Status == WaterStatus.Critical);

            if (values.Count == 0)
            {
                continue;
            }

            rows.AppendLine($"""
            <tr>
                <td>{Encode(parameter.Name)}</td>
                <td>{FormatValue(values.Min(), parameter.Unit)}</td>
                <td>{FormatValue(values.Average(), parameter.Unit)}</td>
                <td>{FormatValue(values.Max(), parameter.Unit)}</td>
                <td>{warningCount}</td>
                <td>{criticalCount}</td>
            </tr>
            """);
        }

        return $"""
        <table>
            <tr>
                <th>Показатель</th>
                <th>Минимум</th>
                <th>Среднее</th>
                <th>Максимум</th>
                <th>Предупреждения</th>
                <th>Превышения</th>
            </tr>
            {rows}
        </table>
        """;
    }

    private static string BuildHistoryTable(IReadOnlyList<WaterSample> samples)
    {
        var latestSample = samples.First();
        var columns = latestSample.Parameters.ToList();

        var header = new StringBuilder();
        header.AppendLine("<th>Время</th>");

        foreach (var parameter in columns)
        {
            header.AppendLine($"<th>{Encode(parameter.Name)}</th>");
        }

        header.AppendLine("<th>Статус</th>");

        var rows = new StringBuilder();

        foreach (var sample in samples)
        {
            rows.AppendLine("<tr>");
            rows.AppendLine($"<td>{sample.MeasurementTime:dd.MM.yyyy HH:mm:ss}</td>");

            foreach (var column in columns)
            {
                var value = sample.Parameters
                    .FirstOrDefault(parameter => parameter.Key == column.Key);

                rows.AppendLine(value is null
                    ? "<td>—</td>"
                    : $"<td>{FormatValue(value.Value, value.Unit)}</td>");
            }

            rows.AppendLine($"<td>{BuildStatusBadge(sample.OverallStatus)}</td>");
            rows.AppendLine("</tr>");
        }

        return $"""
        <table>
            <tr>
                {header}
            </tr>
            {rows}
        </table>
        """;
    }

    private static string BuildViolationsText(WaterSample sample)
    {
        var violations = sample.CheckResults
            .Where(result => result.Status != WaterStatus.Normal)
            .Select(result => $"{result.Name}: {StatusToText(result.Status)} ({FormatValue(result.Value, result.Unit)})")
            .ToList();

        if (violations.Count == 0)
        {
            return "Нарушений нет";
        }

        return string.Join("; ", violations);
    }

    private static string BuildStatusBadge(WaterStatus status)
    {
        var cssClass = status switch
        {
            WaterStatus.Normal => "normal",
            WaterStatus.Warning => "warning",
            WaterStatus.Critical => "critical",
            _ => "normal"
        };

        return $"<span class=\"status {cssClass}\">{StatusToText(status)}</span>";
    }

    private static string StatusToText(WaterStatus status)
    {
        return status switch
        {
            WaterStatus.Normal => "Норма",
            WaterStatus.Warning => "Предупреждение",
            WaterStatus.Critical => "Превышение",
            _ => "Неизвестно"
        };
    }

    private static string BuildNormText(double? minValue, double? maxValue, string unit)
    {
        if (minValue.HasValue && maxValue.HasValue)
        {
            return $"от {FormatValue(minValue.Value, unit)} до {FormatValue(maxValue.Value, unit)}";
        }

        if (maxValue.HasValue)
        {
            return $"до {FormatValue(maxValue.Value, unit)}";
        }

        if (minValue.HasValue)
        {
            return $"от {FormatValue(minValue.Value, unit)}";
        }

        return "Не задана";
    }

    private static string FormatValue(double value, string unit)
    {
        var formattedValue = value.ToString("0.##");

        if (string.IsNullOrWhiteSpace(unit))
        {
            return formattedValue;
        }

        return $"{formattedValue} {Encode(unit)}";
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string EscapeCsv(string value)
    {
        var safeValue = WebUtility.HtmlDecode(value);

        if (safeValue.Contains('"'))
        {
            safeValue = safeValue.Replace("\"", "\"\"");
        }

        return $"\"{safeValue}\"";
    }
}