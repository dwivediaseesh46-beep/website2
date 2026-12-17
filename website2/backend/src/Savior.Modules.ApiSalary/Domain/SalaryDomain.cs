using System.Text.Json.Serialization;

namespace Savior.Modules.ApiSalary.Domain;

public sealed class SalaryStructure
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("basicSalary")]
    public decimal BasicSalary { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "INR";

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("updatedId")]
    public string UpdatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";

    [JsonPropertyName("updatedDate")]
    public string UpdatedDate { get; set; } = "";

    [JsonPropertyName("createdAt")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = "";

    [JsonPropertyName("deletedAt")]
    public string? DeletedAt { get; set; }
}

public sealed class SalaryComponent
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("structureId")]
    public string StructureId { get; set; } = "";

    [JsonPropertyName("componentType")]
    public string ComponentType { get; set; } = "earning";

    [JsonPropertyName("componentName")]
    public string ComponentName { get; set; } = "";

    [JsonPropertyName("amountType")]
    public string AmountType { get; set; } = "fixed";

    [JsonPropertyName("value")]
    public decimal Value { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public sealed class PayrollRun
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("period")]
    public string Period { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "draft";

    [JsonPropertyName("totalGross")]
    public decimal TotalGross { get; set; }

    [JsonPropertyName("totalDeductions")]
    public decimal TotalDeductions { get; set; }

    [JsonPropertyName("totalNet")]
    public decimal TotalNet { get; set; }

    [JsonPropertyName("employeeCount")]
    public int EmployeeCount { get; set; }

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = "";

    [JsonPropertyName("createdId")]
    public string CreatedId { get; set; } = "";

    [JsonPropertyName("createdDate")]
    public string CreatedDate { get; set; } = "";
}

public static class SalaryValues
{
    public static readonly string[] SalaryComponentTypes = ["earning", "deduction"];
    public static readonly string[] SalaryAmountTypes = ["fixed", "percentage"];
    public static readonly string[] PayrollStatuses = ["draft", "processing", "completed", "locked"];
}
