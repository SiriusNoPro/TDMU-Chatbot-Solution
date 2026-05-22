using Microsoft.AspNetCore.Mvc;

namespace api_gateway.Controllers
{
    [ApiController]
    [Route("api/{service}")]
    public class GatewayController : ControllerBase
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;

        public GatewayController(HttpClient http, IConfiguration config)
        {
            _http = http;
            _config = config;
        }

        [Route("{*path}")]
        [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE")]
        public async Task<IActionResult> Proxy(
            string service,
            string path)
        {
            var baseUrl = _config[$"Downstream:{service}"];
            if (baseUrl == null)
                return NotFound("Service not found");

            var trimmedBase = baseUrl.TrimEnd('/');
            var trimmedPath = (path ?? string.Empty).Trim('/');
            var url = string.IsNullOrEmpty(trimmedPath) ? trimmedBase : $"{trimmedBase}/{trimmedPath}";
            if (Request.QueryString.HasValue)
            {
                url += Request.QueryString.Value;
            }

            using var requestMessage = new HttpRequestMessage(new HttpMethod(Request.Method), url);
            if (Request.ContentLength > 0)
            {
                Request.EnableBuffering();
                using var buffer = new MemoryStream();
                await Request.Body.CopyToAsync(buffer);
                Request.Body.Position = 0;

                requestMessage.Content = new ByteArrayContent(buffer.ToArray());
                if (!string.IsNullOrWhiteSpace(Request.ContentType))
                {
                    requestMessage.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(Request.ContentType);
                }
            }

            foreach (var header in Request.Headers)
            {
                if (string.Equals(header.Key, "Host", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                {
                    requestMessage.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
                }
            }

            using var response = await _http.SendAsync(requestMessage);
            var content = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";

            Response.StatusCode = (int)response.StatusCode;
            foreach (var header in response.Headers)
            {
                Response.Headers[header.Key] = header.Value.ToArray();
            }

            foreach (var header in response.Content.Headers)
            {
                if (string.Equals(header.Key, "Content-Type", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Response.Headers[header.Key] = header.Value.ToArray();
            }

            Response.Headers.Remove("transfer-encoding");
            return new FileContentResult(content, contentType);
        }
    }

}
