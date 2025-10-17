using ClosedXML.Excel;
using Moq;
using PDF_downloader;
using PDF_downloader.Interfaces;
using System.Net;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace CoordinatorTester;

public class CoordinatorTester: IDisposable
{
    // Sample URLs for different test scenarios
    
    string SecondaryUrlValid = "https://www.a2a.eu/en/sustainability/sustainability-reports";
    string PrimaryUrlInvalid = "https://invalid-primary-url.com/document.pdf";
    string SecondaryUrlInvalid = "https://invalid-secondary-url.com/document.pdf";

    // Example file names
    string PrimaryNameValid = "BR50042";
    string SecondaryNameValid = "BR50043";

    string excelOutputPath = "..\\..\\..\\list_of_Downloads.xlsx";
    string excelInputPath = "..\\..\\..\\..\\PDF_downloader\\GRI_2017_2020.xlsx";


    // runs after each test
    public void Dispose()
    {
        string[] paths = { excelOutputPath, "..\\..\\..\\TestSmallBatch.xlsx", "..\\..\\..\\TestEmptyUrls.xlsx" };
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
    private void CreateTestExcel(string path, List<(string name, string primary, string secondary)> data)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");

        ws.Cell(1, 1).Value = "BRnum";
        ws.Cell(1, 2).Value = "pdf_downloaded";
        ws.Cell(1, 3).Value = "Link_Used";

        for (int i = 0; i < data.Count; i++)
        {
            ws.Cell(i + 2, 1).Value = data[i].name;
            ws.Cell(i + 2, 2).Value = data[i].primary;
            ws.Cell(i + 2, 3).Value = data[i].secondary;
        }

        workbook.SaveAs(path);
    }

    [Fact]
    public void Coordinator_ShouldCreateDownloaders_FromExcel()
    {
        // Arrange
        var httpMock = new Mock<IHttpService>();
        var fileMock = new Mock<IFileService>();

        var coordinator = new Coordinator(httpMock.Object, fileMock.Object);
        coordinator.excelFilePath = excelInputPath;
        // Act
        var task = coordinator.Coordinating();

        // We only want to verify downloaders are created from Excel,
        // so we await the part until downloaders are filled
        // For this, make a Coordinator extension that exposes downloaders (or use reflection),
        // but since no code changes allowed, we just check indirectly by the output Excel file presence

        task.Wait(); // Wait for the task to complete
        // Console.clear() breaks the test. 

        // Assert
        // Summary Excel file should exist indicating downloaders created and processed
        Assert.True(File.Exists(excelOutputPath));
    }
    [Fact]
    public async Task Coordinator_ShouldWriteCorrectSummaryStatus()
    {
        // Arrange
        var httpMock = new Mock<IHttpService>();
        var fileMock = new Mock<IFileService>();

        // Setup HttpService to always return a valid PDF response
        var bytes = new byte[] { 1, 2, 3 };
        httpMock.Setup(h => h.GetAsync(It.IsAny<string>())).ReturnsAsync(() =>
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        });

        var coordinator = new Coordinator(httpMock.Object, fileMock.Object);
        coordinator.excelFilePath = excelInputPath;

        // Act
        await coordinator.Coordinating();
        
        using var workbook = new XLWorkbook(excelOutputPath);
        var worksheet = workbook.Worksheet("MySheet");

        // First row is header, so check row 2 data for correctness
        var pdfDownloaded = worksheet.Cell(2, 2).GetValue<string>();
        var linkUsed = worksheet.Cell(2, 3).GetValue<string>();

        // Assert
        Assert.Equal("Yes", pdfDownloaded);
        Assert.True(linkUsed == "used Pdf_URL" || linkUsed == "used Report Html Address");
    }

    [Fact]
    public async Task Coordinator_ShouldProcessAllEntries_WhenLessThanBatchSize()
    {
        // Arrange
        var httpMock = new Mock<IHttpService>();
        var fileMock = new Mock<IFileService>();

        var bytes = new byte[] { 1, 2, 3 };
        httpMock.Setup(h => h.GetAsync(It.IsAny<string>())).ReturnsAsync(() =>
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        });

        var testExcelPath = "..\\..\\..\\TestSmallBatch.xlsx";
        CreateTestExcel(testExcelPath, new List<(string, string, string)>
    {
        ("BR1", "Primary1", "Secondary1"),
        ("BR2", "Primary2", "Secondary2"),
        ("BR3", "Primary3", "Secondary3")  // 3 entries < batch size 10
    });

        var coordinator = new Coordinator(httpMock.Object, fileMock.Object);
        coordinator.excelFilePath = testExcelPath;

        // Act
        await coordinator.Coordinating();

        // Assert
        // Verify file write was called 3 times, one for each download
        fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Exactly(3));
    }
    [Theory]
    [InlineData("", "")]                // Both empty
    [InlineData("PrimaryValid", "")]   // Secondary empty
    [InlineData("", "SecondaryValid")] // Primary empty
    public async Task Coordinator_ShouldHandleEmptyUrls(string primaryUrl, string secondaryUrl)
    {
        // Arrange
        var httpMock = new Mock<IHttpService>();
        var fileMock = new Mock<IFileService>();
        var testExcelPath = "..\\..\\..\\TestEmptyUrls.xlsx";
        var coordinator = new Coordinator(httpMock.Object, fileMock.Object);
        coordinator.excelFilePath = testExcelPath;

        // Act
        httpMock.Setup(h => h.GetAsync(It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException());

        CreateTestExcel(testExcelPath, new List<(string, string, string)>
    {
        ("BREmpty", primaryUrl, secondaryUrl)
    });
        await coordinator.Coordinating();

        // Assert
        fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
    }
}
