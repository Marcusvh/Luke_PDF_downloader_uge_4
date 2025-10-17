using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PDF_downloader.Interfaces
{
    public interface IHttpService
    {
        Task<HttpResponseMessage> GetAsync(string url);
    }
}
