using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace api_gateway.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatGatewayController : ControllerBase
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ChatGatewayController(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    [HttpGet("quick-replies")]
    public IActionResult GetQuickReplies([FromQuery] string audience = "public")
    {
        var replies = string.Equals(audience, "admin", StringComparison.OrdinalIgnoreCase)
            ? new[]
            {
                new { text = "Tóm tắt ticket đang mở" },
                new { text = "Dịch vụ nào đang lỗi?" },
                new { text = "Kiểm tra trạng thái kết nối" },
                new { text = "Có cảnh báo nào mới không?" },
            }
            : new[]
            {
                new { text = "Lịch thi học kỳ 2" },
                new { text = "Đóng học phí qua App" },
                new { text = "Thủ tục bảo lưu" },
                new { text = "Phòng E1.101 ở đâu?" },
            };

        return Ok(replies);
    }

    public sealed class ChatMessageRequest
    {
        public string? Message { get; set; }
        public string? Audience { get; set; }
    }

    [HttpPost("messages")]
    public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request, CancellationToken cancellationToken)
    {
        var message = (request.Message ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return BadRequest(new { error = "message is required" });
        }

        var audience = (request.Audience ?? "public").Trim().ToLowerInvariant();
        var reply = await BuildReplyAsync(message, audience, cancellationToken);
        return Ok(reply);
    }

    private async Task<object> BuildReplyAsync(string message, string audience, CancellationToken cancellationToken)
    {
        var lower = message.ToLowerInvariant();

        if (audience == "admin")
        {
            if (lower.Contains("ticket"))
            {
                var total = await CountArrayAsync("Support", "/admin/tickets", cancellationToken);
                return new
                {
                    reply = total >= 0
                        ? $"Hiện gateway đang đọc được khoảng {total} ticket từ support-service. Bạn có thể mở trang Tickets để phân công, đổi trạng thái hoặc phản hồi ngay."
                        : "Tôi chưa đọc được danh sách ticket lúc này. Bạn nên kiểm tra support-service hoặc route gateway /api/support/admin/tickets.",
                    quickReplies = new[] { new { text = "Kiểm tra trạng thái kết nối" }, new { text = "Tóm tắt feedback mới" } },
                };
            }

            if (lower.Contains("feedback"))
            {
                var total = await CountArrayAsync("Support", "/admin/feedbacks", cancellationToken);
                return new
                {
                    reply = total >= 0
                        ? $"Hiện có khoảng {total} feedback quản trị có thể đọc qua gateway. Bạn có thể vào mục Feedback để xử lý chi tiết."
                        : "Chưa đọc được feedback từ support-service. Bạn nên kiểm tra route /api/support/admin/feedbacks.",
                    quickReplies = new[] { new { text = "Tóm tắt ticket đang mở" }, new { text = "Dịch vụ nào đang lỗi?" } },
                };
            }

            if (lower.Contains("kết nối") || lower.Contains("service") || lower.Contains("lỗi") || lower.Contains("health"))
            {
                var states = await Task.WhenAll(
                    ProbeAsync("Identity", cancellationToken),
                    ProbeAsync("Content", cancellationToken),
                    ProbeAsync("Schedule", cancellationToken),
                    ProbeAsync("Support", cancellationToken),
                    ProbeAsync("Map", cancellationToken));

                var lines = states.Select(item => $"- {item.name}: {(item.ok ? "OK" : "Mất kết nối")}");
                return new
                {
                    reply = "Trạng thái kết nối hiện tại:\n" + string.Join("\n", lines),
                    quickReplies = new[] { new { text = "Tóm tắt ticket đang mở" }, new { text = "Có cảnh báo nào mới không?" } },
                };
            }

            return new
            {
                reply = "Tôi có thể hỗ trợ kiểm tra ticket, feedback, trạng thái kết nối và gợi ý thao tác quản trị. Bạn hãy nêu rõ hơn yêu cầu để tôi trả về đúng module.",
                quickReplies = new[] { new { text = "Tóm tắt ticket đang mở" }, new { text = "Kiểm tra trạng thái kết nối" } },
            };
        }

        if (lower.Contains("học phí") || lower.Contains("thu hoc phi") || lower.Contains("đóng học phí") || lower.Contains("dong hoc phi"))
        {
            return new
            {
                reply = "Bạn có thể xem mục Học phí trong trang FAQ & Thủ tục hoặc kiểm tra cổng sinh viên để biết chính sách và phương thức thanh toán mới nhất.",
                quickReplies = new[] { new { text = "Các phương thức thanh toán" }, new { text = "Thủ tục nhập học" } },
            };
        }

        if (lower.Contains("thủ tục") || lower.Contains("thu tuc") || lower.Contains("bảo lưu") || lower.Contains("bao luu") || lower.Contains("nhập học") || lower.Contains("nhap hoc"))
        {
            var total = await CountArrayAsync("Content", "/procedures", cancellationToken);
            return new
            {
                reply = total >= 0
                    ? $"Hệ thống đang có khoảng {total} thủ tục công khai từ content-service. Bạn có thể mở trang FAQ & Thủ tục để xem chi tiết theo danh mục."
                    : "Tôi chưa đọc được dữ liệu thủ tục lúc này, nhưng bạn vẫn có thể vào trang FAQ & Thủ tục để kiểm tra nội dung công khai.",
                quickReplies = new[] { new { text = "Thủ tục bảo lưu" }, new { text = "Lịch thi học kỳ 2" } },
            };
        }

        if (lower.Contains("phòng") || lower.Contains("phong") || lower.Contains("ở đâu") || lower.Contains("ban do") || lower.Contains("bản đồ"))
        {
            var roomCode = ExtractRoomCode(message);
            return new
            {
                reply = roomCode is null
                    ? "Bạn có thể vào Tra cứu phòng hoặc Bản đồ / Tìm đường. Nếu cho tôi mã phòng cụ thể như E1.101, tôi sẽ gợi ý đúng hơn."
                    : $"Bạn có thể mở Tra cứu phòng hoặc Bản đồ / Tìm đường với mã {roomCode}. Hệ thống sẽ dùng map-service để hiển thị vị trí và lộ trình.",
                quickReplies = new[] { new { text = "Phòng E1.101 ở đâu?" }, new { text = "Lịch thi học kỳ 2" } },
            };
        }

        if (lower.Contains("lịch") || lower.Contains("thi") || lower.Contains("thời khóa biểu") || lower.Contains("thoi khoa bieu"))
        {
            var total = await CountArrayAsync("Schedule", "/entries", cancellationToken);
            return new
            {
                reply = total >= 0
                    ? $"schedule-service hiện đang trả về khoảng {total} dòng lịch học/lịch thi. Bạn có thể vào mục lịch học hoặc tra cứu trên cổng sinh viên để xem chi tiết."
                    : "Tôi chưa đọc được dữ liệu lịch học lúc này. Bạn có thể thử lại sau hoặc mở trực tiếp trang lịch học.",
                quickReplies = new[] { new { text = "Lịch thi học kỳ 2" }, new { text = "Phòng E1.101 ở đâu?" } },
            };
        }

        if (lower.Contains("mật khẩu") || lower.Contains("mat khau") || lower.Contains("quên") || lower.Contains("quen"))
        {
            return new
            {
                reply = "Bạn có thể dùng chức năng Quên mật khẩu ở trang đăng nhập. Nếu bạn dùng tài khoản liên kết, hãy thử đăng nhập SSO trước khi gửi ticket hỗ trợ.",
                quickReplies = new[] { new { text = "Đăng nhập SSO" }, new { text = "Tạo ticket hỗ trợ" } },
            };
        }

        return new
        {
            reply = "Tôi có thể hỗ trợ về FAQ, thủ tục, học phí, lịch học, tra cứu phòng và ticket hỗ trợ. Bạn hãy nêu rõ hơn chủ đề cần hỏi.",
            quickReplies = new[] { new { text = "Thủ tục bảo lưu" }, new { text = "Đóng học phí qua App" }, new { text = "Phòng E1.101 ở đâu?" } },
        };
    }

    private async Task<(string name, bool ok)> ProbeAsync(string service, CancellationToken cancellationToken)
    {
        var baseUrl = _config[$"Downstream:{service}"];
        if (string.IsNullOrWhiteSpace(baseUrl)) return (service, false);

        var url = service.Equals("Identity", StringComparison.OrdinalIgnoreCase)
            ? baseUrl.TrimEnd('/') + "/access-control/roles"
            : baseUrl.TrimEnd('/') + "/health";
        try
        {
            using var request = CreateGetRequest(url);
            using var response = await _http.SendAsync(request, cancellationToken);
            return (service, response.IsSuccessStatusCode);
        }
        catch
        {
            return (service, false);
        }
    }

    private async Task<int> CountArrayAsync(string service, string relativePath, CancellationToken cancellationToken)
    {
        var baseUrl = _config[$"Downstream:{service}"];
        if (string.IsNullOrWhiteSpace(baseUrl)) return -1;
        var url = $"{baseUrl.TrimEnd('/')}/{relativePath.TrimStart('/')}";

        try
        {
            using var request = CreateGetRequest(url);
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return -1;
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);
            var node = JsonNode.Parse(payload);
            if (node is JsonArray array) return array.Count;
            if (node?["items"] is JsonArray items) return items.Count;
            if (node?["data"] is JsonArray data) return data.Count;
            return -1;
        }
        catch
        {
            return -1;
        }
    }

    private HttpRequestMessage CreateGetRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (Request.Headers.TryGetValue("Authorization", out var authorization) && !string.IsNullOrWhiteSpace(authorization))
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization.ToArray());
        }

        return request;
    }

    private static string? ExtractRoomCode(string input)
    {
        var chars = input.ToUpperInvariant().ToCharArray();
        var token = new string(chars);
        var parts = token.Split(new[] { ' ', ',', ';', ':', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.FirstOrDefault(part => part.Count(char.IsDigit) >= 2 && part.Any(char.IsLetter));
    }
}
