using System.Text.Json.Serialization;

namespace Organic.Models;

/// <summary>Dữ liệu webhook SePay gửi khi tài khoản ngân hàng có biến động số dư.</summary>
public class SePayWebhookModel
{
    [JsonPropertyName("id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long id { get; set; }

    [JsonPropertyName("gateway")]
    public string? gateway { get; set; }

    [JsonPropertyName("transactionDate")]
    public string? transaction_date { get; set; }

    [JsonPropertyName("accountNumber")]
    public string? account_number { get; set; }

    /// <summary>Mã thanh toán SePay tách được từ nội dung (ví dụ DH123).</summary>
    [JsonPropertyName("code")]
    public string? code { get; set; }

    /// <summary>Nội dung chuyển khoản gốc.</summary>
    [JsonPropertyName("content")]
    public string? content { get; set; }

    /// <summary>"in" là tiền vào, "out" là tiền ra.</summary>
    [JsonPropertyName("transferType")]
    public string? transfer_type { get; set; }

    [JsonPropertyName("transferAmount")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal transfer_amount { get; set; }

    [JsonPropertyName("referenceCode")]
    public string? reference_code { get; set; }

    [JsonPropertyName("description")]
    public string? description { get; set; }
}

/// <summary>Dữ liệu webhook Casso: một lần gọi có thể chứa nhiều giao dịch.</summary>
public class CassoWebhookModel
{
    [JsonPropertyName("error")]
    public int error { get; set; }

    [JsonPropertyName("data")]
    public List<CassoTransaction>? data { get; set; }
}

public class CassoTransaction
{
    [JsonPropertyName("id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long id { get; set; }

    [JsonPropertyName("tid")]
    public string? tid { get; set; }

    [JsonPropertyName("description")]
    public string? description { get; set; }

    [JsonPropertyName("amount")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal amount { get; set; }

    [JsonPropertyName("when")]
    public string? when { get; set; }

    [JsonPropertyName("bankName")]
    public string? bank_name { get; set; }

    [JsonPropertyName("bankSubAccId")]
    public string? bank_sub_acc_id { get; set; }
}
