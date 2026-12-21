using System.Text.Json.Serialization;

namespace Savior.Modules.Visitors.Domain;

public sealed class VisitorPassRequest
{
    [JsonPropertyName("fullName")] public string FullName { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("phone")] public string Phone { get; set; } = "";
    [JsonPropertyName("organization")] public string Organization { get; set; } = "";
    [JsonPropertyName("designation")] public string Designation { get; set; } = "";
    [JsonPropertyName("idType")] public string IdType { get; set; } = "Aadhaar Card";
    [JsonPropertyName("idNumber")] public string IdNumber { get; set; } = "";
    [JsonPropertyName("vehicleNumber")] public string VehicleNumber { get; set; } = "";
    [JsonPropertyName("departmentToVisit")] public string DepartmentToVisit { get; set; } = "";
    [JsonPropertyName("purposeOfVisit")] public string PurposeOfVisit { get; set; } = "";
    [JsonPropertyName("preferredDate")] public string PreferredDate { get; set; } = "";
    [JsonPropertyName("requestedTime")] public string RequestedTime { get; set; } = "";
    [JsonPropertyName("visitHours")] public string VisitHours { get; set; } = "";
    [JsonPropertyName("hostEmployee")] public string HostEmployee { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("idProofFileName")] public string IdProofFileName { get; set; } = "";
    [JsonPropertyName("idProofMimeType")] public string IdProofMimeType { get; set; } = "";
    [JsonPropertyName("idProofDataUrl")] public string IdProofDataUrl { get; set; } = "";
    [JsonPropertyName("idProofFileSizeBytes")] public long IdProofFileSizeBytes { get; set; }
    [JsonPropertyName("additionalIdFileName")] public string AdditionalIdFileName { get; set; } = "";
    [JsonPropertyName("additionalIdMimeType")] public string AdditionalIdMimeType { get; set; } = "";
    [JsonPropertyName("additionalIdDataUrl")] public string AdditionalIdDataUrl { get; set; } = "";
    [JsonPropertyName("additionalIdFileSizeBytes")] public long AdditionalIdFileSizeBytes { get; set; }
    [JsonPropertyName("visitorPhotoFileName")] public string VisitorPhotoFileName { get; set; } = "";
    [JsonPropertyName("visitorPhotoMimeType")] public string VisitorPhotoMimeType { get; set; } = "";
    [JsonPropertyName("visitorPhotoDataUrl")] public string VisitorPhotoDataUrl { get; set; } = "";
    [JsonPropertyName("visitorPhotoFileSizeBytes")] public long VisitorPhotoFileSizeBytes { get; set; }
    [JsonPropertyName("visitorAddress")] public string VisitorAddress { get; set; } = "";
    [JsonPropertyName("city")] public string City { get; set; } = "";
    [JsonPropertyName("state")] public string State { get; set; } = "";
    [JsonPropertyName("country")] public string Country { get; set; } = "India";
    [JsonPropertyName("pincode")] public string Pincode { get; set; } = "";
}

public sealed class VisitorPassItem
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("visitorUsername")] public string VisitorUsername { get; set; } = "";
    [JsonPropertyName("fullName")] public string FullName { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("phone")] public string Phone { get; set; } = "";
    [JsonPropertyName("organization")] public string Organization { get; set; } = "";
    [JsonPropertyName("purposeOfVisit")] public string PurposeOfVisit { get; set; } = "";
    [JsonPropertyName("departmentToVisit")] public string DepartmentToVisit { get; set; } = "";
    [JsonPropertyName("preferredDate")] public string PreferredDate { get; set; } = "";
    [JsonPropertyName("requestedTime")] public string RequestedTime { get; set; } = "";
    [JsonPropertyName("visitHours")] public string VisitHours { get; set; } = "";
    [JsonPropertyName("photoDataUrl")] public string PhotoDataUrl { get; set; } = "";
    [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "pending_approval";
    [JsonPropertyName("approvedBy")] public string ApprovedBy { get; set; } = "";
    [JsonPropertyName("requestedAt")] public string RequestedAt { get; set; } = "";
    [JsonPropertyName("approvedAt")] public string? ApprovedAt { get; set; }
    [JsonPropertyName("confirmedAt")] public string? ConfirmedAt { get; set; }
    [JsonPropertyName("idType")] public string IdType { get; set; } = "";
    [JsonPropertyName("idNumber")] public string IdNumber { get; set; } = "";
    [JsonPropertyName("masked")] public bool Masked { get; set; } = true;
}

public sealed class VisitorPassCreateRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Organization { get; set; } = "";
    public string Designation { get; set; } = "";
    public string IdType { get; set; } = "Aadhaar Card";
    public string IdNumber { get; set; } = "";
    public string DepartmentToVisit { get; set; } = "";
    public string PurposeOfVisit { get; set; } = "";
    public string PreferredDate { get; set; } = "";
    public string RequestedTime { get; set; } = "";
    public string VisitHours { get; set; } = "";
    public string HostEmployee { get; set; } = "";
    public string Notes { get; set; } = "";
}
