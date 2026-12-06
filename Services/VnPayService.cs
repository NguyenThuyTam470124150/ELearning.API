using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ELearning.API.Services;

public interface IVnPayService
{
    string CreatePaymentUrl(string txnRef, decimal amount, string orderInfo, string ipAddress);
    bool ValidateSignature(IQueryCollection queryParams, string inputHash);
}

public class VnPayService : IVnPayService
{
    private readonly IConfiguration _config;

    public VnPayService(IConfiguration config)
    {
        _config = config;
    }

    public string CreatePaymentUrl(string txnRef, decimal amount, string orderInfo, string ipAddress)
    {
        var tmnCode = _config["VnPay:TmnCode"] ?? "DEMO_TMN_CODE";
        var hashSecret = _config["VnPay:HashSecret"] ?? "DEMO_VNPAY_HASH_SECRET_KEY_2026";
        var baseUrl = _config["VnPay:BaseUrl"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
        var returnUrl = _config["VnPay:ReturnUrl"] ?? "http://localhost:5173/payment-result";

        var vnpParams = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = tmnCode,
            ["vnp_Amount"] = ((long)(amount * 100)).ToString(),
            ["vnp_CreateDate"] = DateTime.UtcNow.AddHours(7).ToString("yyyyMMddHHmmss"),
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress,
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = orderInfo,
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = returnUrl,
            ["vnp_TxnRef"] = txnRef
        };

        var queryBuilder = new StringBuilder();
        foreach (var kv in vnpParams)
        {
            if (!string.IsNullOrEmpty(kv.Value))
            {
                queryBuilder.Append(WebUtility.UrlEncode(kv.Key))
                    .Append('=')
                    .Append(WebUtility.UrlEncode(kv.Value))
                    .Append('&');
            }
        }

        var rawData = queryBuilder.ToString().TrimEnd('&');
        var secureHash = ComputeHmacSha512(hashSecret, rawData);
        return $"{baseUrl}?{rawData}&vnp_SecureHash={secureHash}";
    }

    public bool ValidateSignature(IQueryCollection queryParams, string inputHash)
    {
        var hashSecret = _config["VnPay:HashSecret"] ?? "DEMO_VNPAY_HASH_SECRET_KEY_2026";
        var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var kv in queryParams)
        {
            if (kv.Key.StartsWith("vnp_") && kv.Key != "vnp_SecureHash" && kv.Key != "vnp_SecureHashType")
            {
                sorted[kv.Key] = kv.Value.ToString();
            }
        }

        var rawData = string.Join("&", sorted.Select(kv => $"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}"));
        var expectedHash = ComputeHmacSha512(hashSecret, rawData);
        return string.Equals(expectedHash, inputHash, StringComparison.OrdinalIgnoreCase);
    }

    private static string ComputeHmacSha512(string key, string data)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
