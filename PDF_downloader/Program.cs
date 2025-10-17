
using PDF_downloader.Services;

namespace PDF_downloader
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Coordinator coordinator = new Coordinator(new HttpService(new HttpClient()), new FileService());

            await coordinator.Coordinating();
        }
    }
}
