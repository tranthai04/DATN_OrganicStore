using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Organic.Helpers;

/// <summary>
/// Đọc số thập phân (decimal) gửi lên từ form theo chuẩn quốc tế — dấu chấm là dấu thập phân.
/// Trình duyệt luôn gửi số kiểu "12000.5" trong khi app đang dùng văn hóa vi-VN
/// (nơi dấu chấm là dấu phân tách hàng nghìn, nếu đọc theo vi-VN thì 12000.00 thành 1.200.000).
/// </summary>
public class SoThapPhanBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var ketQua = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (ketQua == ValueProviderResult.None) return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, ketQua);
        var chuoi = ketQua.FirstValue;

        if (string.IsNullOrWhiteSpace(chuoi))
        {
            // Bỏ trống: decimal = 0, decimal? = null (giống cách binding mặc định)
            bindingContext.Result = ModelBindingResult.Success(bindingContext.ModelType == typeof(decimal?) ? null : 0m);
        }
        else if (decimal.TryParse(chuoi, NumberStyles.Number, CultureInfo.InvariantCulture, out var so))
        {
            bindingContext.Result = ModelBindingResult.Success(so);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"Giá trị '{chuoi}' không phải là số hợp lệ.");
            bindingContext.Result = ModelBindingResult.Failed();
        }
        return Task.CompletedTask;
    }
}

/// <summary>Đăng <see cref="SoThapPhanBinder"/> cho mọi kiểu decimal và decimal? trong toàn app.</summary>
public class SoThapPhanBinderProvider : IModelBinderProvider
{
    private readonly SoThapPhanBinder _binder = new();

    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var laSoThapPhan = !context.Metadata.IsComplexType
            && (context.Metadata.ModelType == typeof(decimal) || context.Metadata.ModelType == typeof(decimal?));
        return laSoThapPhan ? _binder : null;
    }
}
