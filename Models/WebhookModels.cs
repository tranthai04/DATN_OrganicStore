using System.Text.Json.Serialization;

namespace Organic.Models;

/// <summary>Dữ liệu webhook SePay gửi khi tài khoản ngân hàng có biến động số dư.</summary>
public class SePayWebhookModel
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long Id { get; set; }

    public string? Gateway { get; set; }
    public string? TransactionDate { get; set; }
    public string? AccountNumber { get; set; }

    /// <summary>Mã thanh toán SePay tách được từ nội dung (ví dụ DH123).</summary>
    public string? Code { get; set; }

    /// <summary>Nội dung chuyển khoản gốc.</summary>
    public string? Content { get; set; }

    /// <summary>"in" là tiền vào, "out" là tiền ra.</summary>
    public string? TransferType { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal TransferAmount { get; set; }

    public string? ReferenceCode { get; set; }
    public string? Description { get; set; }
}

/// <summary>Dữ liệu webhook Casso: một lần gọi có thể chứa nhiều giao dịch.</summary>
public class CassoWebhookModel
{
    public int Error { get; set; }
    public List<CassoTransaction>? Data { get; set; }
}

public class CassoTransaction
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long Id { get; set; }

    public string? Tid { get; set; }
    public string? Description { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Amount { get; set; }

    public string? When { get; set; }
    public string? BankName { get; set; }
    public string? BankSubAccId { get; set; }
}
