using Moq;
using PDF_downloader;
using PDF_downloader.Interfaces;
using System.Net;
using System.Net.Http.Headers;
using Xunit;

namespace DownloadTester
{
    public class DownloaderTests
    {
        // Sample URLs for different test scenarios
        string PrimaryUrlValid = "http://cdn12.a1.net/m/resources/media/pdf/A1-Umwelterkl-rung-2016-2017.pdf";
        string SecondaryUrlValid = "https://www.a2a.eu/en/sustainability/sustainability-reports";
        string PrimaryUrlInvalid = "https://invalid-primary-url.com/document.pdf";
        string SecondaryUrlInvalid = "https://invalid-secondary-url.com/document.pdf";

        // Example file names
        string PrimaryNameValid = "BR50042";
        string SecondaryNameValid = "BR50043";

        // Simulate a successful HTTP PDF response
        private HttpResponseMessage CreatePdfResponse(byte[] contentBytes)
        {
            var content = new ByteArrayContent(contentBytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        // Simulate a valid HTTP response that is *not* a PDF (e.g., HTML)
        private HttpResponseMessage CreateNonPdfResponse()
        {
            var content = new ByteArrayContent(new byte[] { 9, 9 });
            content.Headers.ContentType = new MediaTypeHeaderValue("text/html");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        // Build the full file path for where the PDF would be saved
        private string GetFullFilePath(string fileName)
        {
            return $"C:\\Users\\SPAC-O-5\\Desktop\\TestDownload\\{fileName}.pdf";
        }

        // Test: Successful download from a valid primary URL
        [Fact]
        public async Task Download_ShouldSucceed_WhenPrimaryUrlIsValid()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();
            var bytes = new byte[] { 1, 2, 3 };

            // Act
            // Mock a successful HTTP GET request for the valid primary URL,
            // returning a simulated PDF file (with correct content type and bytes).
            httpMock.Setup(h => h.GetAsync(PrimaryUrlValid))
                    .ReturnsAsync(CreatePdfResponse(bytes));

            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlValid, SecondaryUrlInvalid, GetFullFilePath(PrimaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.True(downloader.Status);              // download was successful
            Assert.True(downloader.LinkChoice);         // used primary link
            fileMock.Verify(f => f.WriteAllBytesAsync(GetFullFilePath(PrimaryNameValid), It.Is<byte[]>(b => b.SequenceEqual(bytes))), Times.Once); // verify file write once
            httpMock.Verify(h => h.GetAsync(PrimaryUrlValid), Times.Once); // verify primary URL was called once
        }

        // Test: Fallback to secondary URL when primary fails
        [Fact]
        public async Task Download_ShouldFallbackToSecondaryAndSucceed_WhenPrimaryFails()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();
            var bytes = new byte[] { 4, 5, 6 };

            // Act
            // Mock a failed HTTP GET request for the invalid primary URL,
            // simulating a network or server error (e.g. 404, timeout, etc.).
            httpMock.Setup(h => h.GetAsync(PrimaryUrlInvalid))
                    .ThrowsAsync(new HttpRequestException("Primary failed"));

            httpMock.Setup(h => h.GetAsync(SecondaryUrlValid))
                    .ReturnsAsync(CreatePdfResponse(bytes));

            var downloader = new Downloader(SecondaryNameValid, PrimaryUrlInvalid, SecondaryUrlValid, GetFullFilePath(SecondaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.True(downloader.Status);              // download was successful
            Assert.False(downloader.LinkChoice);         // used secondary link
            fileMock.Verify(f => f.WriteAllBytesAsync(GetFullFilePath(SecondaryNameValid), It.Is<byte[]>(b => b.SequenceEqual(bytes))), Times.Once);
            httpMock.Verify(h => h.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(s => s.GetAsync(SecondaryUrlValid), Times.Once);
        }

        // Test: Both URLs fail to respond (throw exception), download should fail
        [Fact]
        public async Task Download_ShouldNotWrite_WhenRequestFailedForBoth()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();

            // Act
            // Mock a failed HTTP GET request for any unspecified URL
            // simulate a general network or server, such as 404 and timeout failure.
            // By throwing an HttpRequestException.
            httpMock.Setup(h => h.GetAsync(It.IsAny<string>()))
                    .ThrowsAsync(new HttpRequestException());

            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlInvalid, SecondaryUrlInvalid, GetFullFilePath(PrimaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.False(downloader.Status);             // download failed
            Assert.False(downloader.LinkChoice);         // neither link worked
            fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            httpMock.Verify(h => h.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(s => s.GetAsync(SecondaryUrlInvalid), Times.Once);
        }

        // Test: Primary returns no PDF, secondary returns valid PDF
        [Fact]
        public async Task Download_PrimaryUrlShouldNotWritePdf_WhenPrimaryFailsAndSecondarySucceeds()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();
            var bytes = new byte[] { 7, 8, 9 };

            // Act
            httpMock.Setup(h => h.GetAsync(PrimaryUrlInvalid))
                    .ReturnsAsync(CreateNonPdfResponse());

            httpMock.Setup(h => h.GetAsync(SecondaryUrlValid))
                    .ReturnsAsync(CreatePdfResponse(bytes));

            var downloader = new Downloader(SecondaryNameValid, PrimaryUrlInvalid, SecondaryUrlValid, GetFullFilePath(SecondaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.True(downloader.Status);              // download succeeded from fallback
            Assert.False(downloader.LinkChoice);         // used secondary
            fileMock.Verify(f => f.WriteAllBytesAsync(GetFullFilePath(SecondaryNameValid), It.Is<byte[]>(b => b.SequenceEqual(bytes))), Times.Once);
            httpMock.Verify(h => h.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(h => h.GetAsync(SecondaryUrlValid), Times.Once);
        }

        // Test: Both URLs return no PDF. download should fail
        [Fact]
        public async Task Download_BothShouldNotWritePdf_WhenBothAreInvalidWithGoodRequest()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();

            // Act
            httpMock.Setup(h => h.GetAsync(It.IsAny<string>()))
                    .ReturnsAsync(CreateNonPdfResponse());

            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlInvalid, SecondaryUrlInvalid, GetFullFilePath(PrimaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.False(downloader.Status);             // download failed
            Assert.False(downloader.LinkChoice);         // no valid link used
            fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            httpMock.Verify(s => s.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(s => s.GetAsync(SecondaryUrlInvalid), Times.Once);
        }

        // Test: Secondary URL is empty, primary fails. no download
        [Fact]
        public async Task Download_ShouldNotWritePdf_WhenSecondaryUrlIsEmptyAndPrimaryFails()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();

            // Act
            httpMock.Setup(h => h.GetAsync(PrimaryUrlInvalid))
                    .ThrowsAsync(new HttpRequestException());

            var downloader = new Downloader(
                SecondaryNameValid,
                PrimaryUrlInvalid,
                "", // intentionally blank secondary URL
                GetFullFilePath(SecondaryNameValid),
                httpMock.Object,
                fileMock.Object
            );

            await downloader.Download();

            // Assert
            Assert.False(downloader.Status);             // download failed
            Assert.False(downloader.LinkChoice);         // fallback was skipped due to empty secondary URL
            fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            httpMock.Verify(s => s.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(s => s.GetAsync(It.Is<string>(url => string.IsNullOrWhiteSpace(url))), Times.Never);
        }

        // Test: Primary and secondary both throw exception. download fails
        [Fact]
        public async Task Download_ShouldNotWritePdf_WhenSecondaryFailsAfterPrimaryFails()
        {
            // Arrange
            var httpMock = new Mock<IHttpService>();
            var fileMock = new Mock<IFileService>();

            // Act
            httpMock.Setup(h => h.GetAsync(PrimaryUrlInvalid))
                    .ThrowsAsync(new HttpRequestException("primary fail"));

            httpMock.Setup(h => h.GetAsync(SecondaryUrlInvalid))
                    .ThrowsAsync(new HttpRequestException("secondary fail"));

            var downloader = new Downloader(PrimaryNameValid, PrimaryUrlInvalid, SecondaryUrlInvalid, GetFullFilePath(PrimaryNameValid), httpMock.Object, fileMock.Object);

            await downloader.Download();

            // Assert
            Assert.False(downloader.Status);             // total failure
            Assert.False(downloader.LinkChoice);         // no link worked
            fileMock.Verify(f => f.WriteAllBytesAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
            httpMock.Verify(s => s.GetAsync(PrimaryUrlInvalid), Times.Once);
            httpMock.Verify(s => s.GetAsync(SecondaryUrlInvalid), Times.Once);
        }
    }
}
