using Moq;
using PDF_downloader;
using PDF_downloader.Interfaces;
using PDF_downloader.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IntegrationTest.Download
{
    public class DownloadIntegrationTest
    {
        // Sample URLs for different test scenarios
        string PrimaryUrlValid = "http://cdn12.a1.net/m/resources/media/pdf/A1-Umwelterkl-rung-2016-2017.pdf";
        string SecondaryUrlInvalid = "https://invalid-secondary-url.com/document.pdf";
        string SecondaryUrlValid = "http://www.abc.net.au/corp/annual-report/2017/home.html";
        string PrimaryUrlInvalid = "https://invalid-primary-url.com/document.pdf";

        // Example file names
        string PrimaryNameValid = "BR50042";
        string SecondaryNameValid = "BR50059";

        [Fact]
        public async Task Download_ShouldSucceed_WhenPrimaryUrlIsValid()
        {
            // Arrange
            IHttpService httpService = new HttpService(new HttpClient());
            IFileService fileService = new FileService();
            string filePath = $"C:\\Users\\SPAC-O-5\\Desktop\\TestDownload\\{PrimaryNameValid}.pdf";
            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlValid, SecondaryUrlInvalid, filePath, httpService, fileService);

            // Act
            await downloader.Download();

            bool doesFileExist = File.Exists(filePath);
            FileInfo fileInfo = new FileInfo(filePath);
            string extenstion = fileInfo.Extension;
            bool doesFileHaveContent = fileInfo.Length > 0;

            // Assert
            Assert.True(downloader.Status);
            Assert.True(downloader.LinkChoice);
            Assert.True(doesFileExist);
            Assert.Equal(".pdf", extenstion);
            Assert.True(doesFileHaveContent);

            // cleanup
            //File.Delete(filePath);
        }
        [Fact]
        public async Task Download_ShouldNotWrite_WhenRequestFailedForBoth()
        {
            // Arrange
            IHttpService httpService = new HttpService(new HttpClient());
            IFileService fileService = new FileService();
            string filePath = $"C:\\Users\\SPAC-O-5\\Desktop\\TestDownload\\{PrimaryNameValid}.pdf";
            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlInvalid, SecondaryUrlInvalid, filePath, httpService, fileService);

            // Act
            File.Delete(filePath); // Ensure no pre-existing file

            await downloader.Download();
            bool doesFileExist = File.Exists(filePath);

            // Assert
            Assert.False(downloader.Status);
            Assert.False(downloader.LinkChoice);
            Assert.False(doesFileExist);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Downloader_DoesNotAttemptFallback_When_ReportHtmlUrlIsInvalid(string reportHtmlUrl)
        {
            // Arrange: PdfUrl will fail, fallback is invalid
            IHttpService httpService = new HttpService(new HttpClient());
            IFileService fileService = new FileService();

            var downloader = new Downloader(
                name: "BR50000",
                pdfUrl: "http://example.com/pdf", // fails
                reportHtmlUrl: reportHtmlUrl,     // null/empty/whitespace
                filePath: "unused_path.pdf",
                httpService,
                fileService
            );

            // Act
            await downloader.Download();

            // Assert: Status should be false, fallback not attempted
            Assert.False(downloader.Status);
            Assert.False(downloader.LinkChoice); // should not be set to Pdf or Html
        }
    }
}
