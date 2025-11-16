using System.Globalization;
using ClickHouse.Driver.ADO;
using Dapper;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using Minio;
using Minio.DataModel.Args;

namespace reports_api;

public class ReportService(IMinioClient minioClient)
{
    private const string BucketName = "reports";

    public async Task<byte[]?> GenerateReport(int userId, ReportSource reportSource, CancellationToken ct)
    {
        var data = await FetchReportDataFromClickHouse(userId, reportSource, ct);

        return GeneratePdfReport(data);
    }
    public async Task<ReportResponse> GetOrGenerateReport(int userId, ReportSource reportSource, CancellationToken ct)
    {
        await EnsureBucketExists(ct);

        var reportKey = GenerateReportKey(userId);
        var urlExists = await CheckUrlExists(reportKey, ct);

        if (urlExists)
        {
            return new ReportResponse(GenerateCdnUrl(reportKey), reportKey, true);
        }

        var data = await FetchReportDataFromClickHouse(userId, reportSource, ct);

        var file = GeneratePdfReport(data);
        
        await UploadReportToMinio(reportKey, file, ct);

        var cdnUrl = GenerateCdnUrl(reportKey);

        return new ReportResponse(cdnUrl, reportKey, false);
    }

    private async Task EnsureBucketExists(CancellationToken ct)
    {
        var exists = await minioClient.BucketExistsAsync(new BucketExistsArgs().WithBucket(BucketName), ct);

        if (!exists)
        {
            await minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(BucketName), ct);

            var policyJson = $@"{{
                ""Version"": ""2012-10-17"",
                ""Statement"": [
                    {{
                        ""Effect"": ""Allow"",
                        ""Principal"": {{
                            ""AWS"": [
                                ""*""
                            ]
                        }},
                        ""Action"": [
                            ""s3:GetObject""
                        ],
                        ""Resource"": [
                            ""arn:aws:s3:::{BucketName}/*""
                        ]
                    }}
                ]
            }}";

            await minioClient.SetPolicyAsync(new SetPolicyArgs().WithBucket(BucketName).WithPolicy(policyJson), ct);
        }
    }

    private static string GenerateReportKey(int userId)
    {
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd");
        return $"reports/{date}/report_user_{userId}.pdf";
    }

    private async Task<bool> CheckUrlExists(string reportKey, CancellationToken ct)
    {
        try
        {
            _ = await minioClient.StatObjectAsync(
                new StatObjectArgs().WithBucket(BucketName).WithObject(reportKey),
                ct);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string GenerateCdnUrl(string reportKey) => $"http://localhost:9000/reports/{reportKey}";

    private static async Task<List<CrmEmgJoined>> FetchReportDataFromClickHouse(
        int userId,
        ReportSource reportSource,
        CancellationToken ct)
    {
        await using var connection = new ClickHouseConnection("Host=olap_db;Protocol=http;Port=8123;Username=default");

        var dataSource = reportSource switch
        {
            ReportSource.Airflow => "crm_emg_joined",
            ReportSource.Debezium => "report_vitrine",
            _ => throw new ArgumentOutOfRangeException()
        };

        var result = await connection.QueryAsync<CrmEmgJoined>(
            new CommandDefinition(
                commandText: @$"SELECT 
                    user_id UserId,
                    name Name,
                    phone Phone,
                    email Email,
                    prosthesis_type ProsthesisType,
                    muscle_group MuscleGroup,
                    signal_frequency SignalFrequency,
                    signal_duration SignalDuration,
                    signal_amplitude SignalAmplitude,
                    signal_time SignalTime,
                    created_at CreatedAt
                  FROM {dataSource}
                  WHERE user_id = @userId",
                parameters: new { userId = userId },
                cancellationToken: ct));

        return result.ToList();
    }

    private byte[] GeneratePdfReport(List<CrmEmgJoined> data)
    {
        using var pdfStream = new MemoryStream();
        using var writer = new PdfWriter(pdfStream);
        using var pdf = new PdfDocument(writer.SetSmartMode(true));
        using var document = new Document(pdf, PageSize.A4, immediateFlush: true);

        var titleParagraph = new Paragraph("EMG REPORT")
            .SetFontSize(24)
            .SimulateBold()
            .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER);
        document.Add(titleParagraph);

        // user info
        var firstRecord = data.FirstOrDefault();
        if (firstRecord != null)
        {
            var userInfo = new Table(2).SetWidth(iText.Layout.Properties.UnitValue.CreatePercentValue(100));
        
            userInfo.AddCell(new Cell().Add(new Paragraph("Name:")).SimulateBold());
            userInfo.AddCell(new Cell().Add(new Paragraph(firstRecord.Name ?? "N/A")));
        
            userInfo.AddCell(new Cell().Add(new Paragraph("Email:")).SimulateBold());
            userInfo.AddCell(new Cell().Add(new Paragraph(firstRecord.Email ?? "N/A")));
        
            userInfo.AddCell(new Cell().Add(new Paragraph("Phone:")).SimulateBold());
            userInfo.AddCell(new Cell().Add(new Paragraph(firstRecord.Phone ?? "N/A")));
        
            userInfo.AddCell(new Cell().Add(new Paragraph("Prosthesis Type:")).SimulateBold());
            userInfo.AddCell(new Cell().Add(new Paragraph(firstRecord.ProsthesisType ?? "N/A")));
        
            document.Add(userInfo);
        }
        
        document.Add(new Paragraph("\n"));
        
        // data
        var table = new Table(8).SetWidth(iText.Layout.Properties.UnitValue.CreatePercentValue(100));
        
        foreach (var header in new[] { "Muscle Group", "Frequency", "Duration", "Amplitude", "Signal Time", "Created At", "Prosthesis", "Status" })
        {
            table.AddCell(new Cell().Add(new Paragraph(header)).SimulateBold());
        }
        
        foreach (var record in data)
        {
            table.AddCell(new Cell().Add(new Paragraph(record.MuscleGroup ?? "N/A")));
            table.AddCell(new Cell().Add(new Paragraph(record.SignalFrequency.ToString(CultureInfo.InvariantCulture))));
            table.AddCell(new Cell().Add(new Paragraph(record.SignalDuration.ToString())));
            table.AddCell(new Cell().Add(new Paragraph(record.SignalAmplitude.ToString(CultureInfo.InvariantCulture))));
            table.AddCell(new Cell().Add(new Paragraph(record.SignalTime.ToString("yyyy-MM-dd HH:mm:ss"))));
            table.AddCell(new Cell().Add(new Paragraph(record.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"))));
            table.AddCell(new Cell().Add(new Paragraph(record.ProsthesisType ?? "N/A")));
        }
        
        document.Add(table);

        document.Close();
        
        return pdfStream.ToArray();
    }

    private async Task UploadReportToMinio(string reportKey, byte[] file, CancellationToken ct)
    {
        using var stream = new MemoryStream(file);

        await minioClient.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(BucketName)
                .WithObject(reportKey)
                .WithStreamData(stream)
                .WithObjectSize(stream.Length)
                .WithContentType("application/pdf"),
            ct);
    }
}

public sealed class CrmEmgJoined
{
    public int UserId { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string ProsthesisType { get; set; }
    public string MuscleGroup { get; set; }
    public decimal SignalFrequency { get; set; }
    public long SignalDuration { get; set; }
    public decimal SignalAmplitude { get; set; }
    public DateTime SignalTime { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record ReportResponse(string ReportUrl, string ReportName, bool IsFromCache);

public enum ReportSource { Airflow, Debezium }