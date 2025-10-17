using ClosedXML.Excel;
using Moq;
using PDF_downloader;
using PDF_downloader.Interfaces;
using PDF_downloader.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IntegrationTest.Coordination
{
    public class CoordinationIntegrationTest
    {
        string excelInputPath = "..\\..\\..\\..\\PDF_downloader\\GRI_2017_2020.xlsx";
        string excelOutputPath = "..\\..\\..\\list_of_Downloads.xlsx";

        

        [Fact]
        public async Task Coordinator_ShouldWriteCorrectSummerizeStatus()
        {
            IHttpService httpService = new HttpService(new HttpClient());
            IFileService fileService = new FileService();
            var coordinator = new Coordinator(httpService, fileService);
            coordinator.excelFilePath = excelInputPath;

            await coordinator.Coordinating();

            // Assert output Excel exists
            Assert.True(File.Exists(excelOutputPath));

            using var resultWorkbook = new XLWorkbook(excelOutputPath);
            var resultSheet = resultWorkbook.Worksheet("MySheet");

            // Row 2 should have results for "TestCompany"
            var name = resultSheet.Cell(2, 1).GetValue<string>();
            var pdfDownloaded = resultSheet.Cell(2, 2).GetValue<string>();
            var linkUsed = resultSheet.Cell(2, 3).GetValue<string>();

            Assert.Equal("BR50041", name);
            Assert.Equal("No", pdfDownloaded);
            Assert.Equal("N/A", linkUsed);
            //Assert.True(linkUsed == "used Pdf_URL" || linkUsed == "used Report Html Address");

            // Cleanup
            File.Delete(excelOutputPath);
        }

        [Fact]
        public async Task Coordinator_CreatesCorrectNumberOfDownloaders()
        {
            // Arrange
            IHttpService http = new HttpService(new HttpClient());
            IFileService file = new FileService();
            string tempExcelPath = "..\\..\\..\\temp_test_excel.xlsx";

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.AddWorksheet("Sheet1");
                ws.Cell(1, 1).Value = "BRnum";
                ws.Cell(1, 2).Value = "Pdf_URL";
                ws.Cell(1, 3).Value = "Report Html Address";

                ws.Cell(2, 1).Value = "TestCompany";
                ws.Cell(2, 2).Value = "http://example.com/file.pdf";
                ws.Cell(2, 3).Value = "http://example.com/html";

                workbook.SaveAs(tempExcelPath);
            }

            var coordinator = new Coordinator(http, file)
            {
                excelFilePath = tempExcelPath
            };

            // Act
            await coordinator.Coordinating();

            // Assert: Check if output Excel has the row
            var resultPath = Path.Combine("..\\..\\..\\list_of_Downloads.xlsx");
            using (var resultWorkbook = new XLWorkbook(resultPath))
            {
                var ws = resultWorkbook.Worksheet(1);
                Assert.Equal("TestCompany", ws.Cell(2, 1).GetString());
            }
            // Cleanup
            File.Delete(tempExcelPath);
            File.Delete("..\\..\\..\\list_of_Downloads.xlsx");
        }

        [Fact]
        public async Task Coordinator_MarksDownloadAsSuccessful_WhenHttpSucceeds()
        {
            // Arrange
            IHttpService http = new HttpService(new HttpClient());
            IFileService file = new FileService();
            string tempExcelPath = "..\\..\\..\\temp_test_excel.xlsx";
            string PrimaryUrlValid = "http://cdn12.a1.net/m/resources/media/pdf/A1-Umwelterkl-rung-2016-2017.pdf";

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.AddWorksheet("Sheet1");
                ws.Cell(1, 1).Value = "BRnum";
                ws.Cell(1, 2).Value = "Pdf_URL";
                ws.Cell(1, 3).Value = "Report Html Address";

                ws.Cell(2, 1).Value = "SuccessCompany";
                ws.Cell(2, 2).Value = PrimaryUrlValid;
                ws.Cell(2, 3).Value = "http://example.com/html";

                workbook.SaveAs(tempExcelPath);
            }

            var coordinator = new Coordinator(http, file)
            {
                excelFilePath = tempExcelPath
            };

            // Act
            await coordinator.Coordinating();

            // Assert: Check output Excel has "Yes"
            using (var resultWorkbook = new XLWorkbook("..\\..\\..\\list_of_Downloads.xlsx"))
            {
                var ws = resultWorkbook.Worksheet(1);
                Assert.Equal("Yes", ws.Cell(2, 2).GetString());
                Assert.Equal("used Pdf_URL", ws.Cell(2, 3).GetString());
            }
            // Cleanup
            File.Delete(tempExcelPath);
            File.Delete("..\\..\\..\\list_of_Downloads.xlsx");
        }

        [Fact]
        public async Task Coordinator_MarksDownloadAsFailed_WhenHttpFails()
        {
            // Arrange
            IHttpService http = new HttpService(new HttpClient());
            IFileService file = new FileService();
            string tempExcelPath = "..\\..\\..\\temp_test_excel.xlsx";

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.AddWorksheet("Sheet1");
                ws.Cell(1, 1).Value = "BRnum";
                ws.Cell(1, 2).Value = "Pdf_URL";
                ws.Cell(1, 3).Value = "Report Html Address";

                ws.Cell(2, 1).Value = "FailCompany";
                ws.Cell(2, 2).Value = "http://example.com/fail.pdf";
                ws.Cell(2, 3).Value = "http://example.com/html";

                workbook.SaveAs(tempExcelPath);
            }

            var coordinator = new Coordinator(http, file)
            {
                excelFilePath = tempExcelPath
            };

            // Act
            await coordinator.Coordinating();

            // Assert: Check output Excel has "No"
            using (var resultWorkbook = new XLWorkbook("..\\..\\..\\list_of_Downloads.xlsx"))
            {
                var ws = resultWorkbook.Worksheet(1);
                Assert.Equal("No", ws.Cell(2, 2).GetString());
                Assert.Equal("N/A", ws.Cell(2, 3).GetString());
            }
            // Cleanup
            File.Delete(tempExcelPath);
            File.Delete("..\\..\\..\\list_of_Downloads.xlsx");
        }

        [Theory]
        [InlineData("BR50041")]
        [InlineData("BR50042")]
        [InlineData("BR50043")]
        public async Task Coordinator_WritesCorrectBRnum_ToOutputExcel(string brnum)
        {
            // Arrange
            IHttpService http = new HttpService(new HttpClient());
            IFileService file = new FileService();

            string tempExcelPath = "..\\..\\..\\temp_test_excel.xlsx";

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.AddWorksheet("Sheet1");
                ws.Cell(1, 1).Value = "BRnum";
                ws.Cell(1, 2).Value = "Pdf_URL";
                ws.Cell(1, 3).Value = "Report Html Address";

                ws.Cell(2, 1).Value = brnum;
                ws.Cell(2, 2).Value = "http://irrelevant";
                ws.Cell(2, 3).Value = "http://irrelevant";

                workbook.SaveAs(tempExcelPath);
            }

            var coordinator = new Coordinator(http, file)
            {
                excelFilePath = tempExcelPath
            };

            // Act
            await coordinator.Coordinating();

            // Assert: verify BRnum in output
            using (var outputWorkbook = new XLWorkbook("..\\..\\..\\list_of_Downloads.xlsx"))
            {
                var sheet = outputWorkbook.Worksheet(1);
                var actualBrnum = sheet.Cell(2, 1).GetString();

                Assert.Equal(brnum, actualBrnum);
            }

            // Cleanup
            File.Delete(tempExcelPath);
            File.Delete("..\\..\\..\\list_of_Downloads.xlsx");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("@!#%")]
        [InlineData("CompanyNameWithAnExtremelyLongName_That_ShouldStillBeHandled_Correctly_EvenIfItIsRidiculouslyVerbose")]
        public async Task Coordinator_HandlesEdgeCaseBRnums_AndWritesToOutput(string brnum)
        {
            // Arrange
            IHttpService http = new HttpService(new HttpClient());
            IFileService file = new FileService();

            string tempExcelPath = "..\\..\\..\\temp_test_excel.xlsx";

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.AddWorksheet("Sheet1");
                ws.Cell(1, 1).Value = "BRnum";
                ws.Cell(1, 2).Value = "Pdf_URL";
                ws.Cell(1, 3).Value = "Report Html Address";

                ws.Cell(2, 1).Value = brnum; // test value
                ws.Cell(2, 2).Value = "http://notused";
                ws.Cell(2, 3).Value = "http://notused";

                workbook.SaveAs(tempExcelPath);
            }

            var coordinator = new Coordinator(http, file)
            {
                excelFilePath = tempExcelPath
            };

            // Act
            await coordinator.Coordinating();

            // Assert
            var outputPath = "..\\..\\..\\list_of_Downloads.xlsx";

            using (var outputWorkbook = new XLWorkbook(outputPath))
            {
                var ws = outputWorkbook.Worksheet(1);
                var outputBrnum = ws.Cell(2, 1).GetString();

                // ClosedXML treats null and empty as ""
                var expected = brnum ?? "";
                Assert.Equal(expected, outputBrnum);
            }

            // Cleanup
            File.Delete(tempExcelPath);
            File.Delete(outputPath);
        }
    }
}
