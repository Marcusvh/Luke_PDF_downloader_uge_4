using PDF_downloader.Interfaces;

namespace PDF_downloader
{
    public class Downloader
    {
        private readonly IHttpService _httpService;
        private readonly IFileService _fileService;
        private readonly string _filePath;

        public string Name { get; set; }
        public string PdfUrl { get; set; }
        public string ReportHtmlUrl { get; set; }
        public bool IsDownloading { get; private set; }
        public bool Status { get; private set; }
        public bool LinkChoice { get; private set; }

        public Downloader(string name, string pdfUrl, string reportHtmlUrl,string filePath, IHttpService httpService, IFileService fileService)
        {
            Name = name;
            PdfUrl = pdfUrl;
            ReportHtmlUrl = reportHtmlUrl;
            IsDownloading = false;
            Status = false;
            LinkChoice = false;
            _filePath = filePath;
            _httpService = httpService;
            _fileService = fileService;
        }

        public async Task Download()
        {
            IsDownloading = true;

            try
            {
                HttpResponseMessage response = await _httpService.GetAsync(PdfUrl);
                response.EnsureSuccessStatusCode();

                if (response.Content.Headers.ContentType?.MediaType == "application/pdf")
                {
                    byte[] pdfBytes = await response.Content.ReadAsByteArrayAsync();
                    await _fileService.WriteAllBytesAsync(_filePath, pdfBytes);

                    Status = true;
                    LinkChoice = true;
                    IsDownloading = false;
                    return;   
                }
            }
            catch
            {
                
            }

            
            try
            {
                if (!string.IsNullOrWhiteSpace(ReportHtmlUrl))
                {

                    HttpResponseMessage response = await _httpService.GetAsync(ReportHtmlUrl);
                    response.EnsureSuccessStatusCode();

                    if (response.Content.Headers.ContentType?.MediaType == "application/pdf")
                    {
                        byte[] pdfBytes = await response.Content.ReadAsByteArrayAsync();
                        await _fileService.WriteAllBytesAsync(_filePath, pdfBytes);

                        Status = true;
                        LinkChoice = false;
                    }
                    else
                    {
                        Status = false;
                    }
                }
                else
                {
                    Status = false;
                }
            }
            catch
            {
                Status = false;
            }
            finally
            {
                IsDownloading = false;
            }
        }
    }
}
