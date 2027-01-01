using CareBridge.BillingService.Application.DTOs;
using CareBridge.BillingService.Application.Interfaces;
using CareBridge.BillingService.Domain.Entities;
using CareBridge.BillingService.Domain.Enums;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;

namespace CareBridge.BillingService.Application.Services;

public static class PreAuthorizationValidator
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".txt"
    };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const int MaxFileCount = 5;

    public static void Validate(CreatePreAuthorizationDto dto, IReadOnlyCollection<UploadedFileDto>? documents)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.EstimatedCost <= 0)
        {
            errors["EstimatedCost"] = ["Estimated cost must be greater than zero."];
        }

        if (dto.RequestDate < today.AddYears(-1) || dto.RequestDate > today.AddYears(1))
        {
            errors["RequestDate"] = ["Request date must be within one year of today."];
        }

        if (documents is { Count: > 0 })
        {
            if (documents.Count > MaxFileCount)
            {
                errors["Documents"] = [$"You can upload at most {MaxFileCount} supporting documents."];
            }
            else
            {
                foreach (var file in documents)
                {
                    var ext = Path.GetExtension(file.FileName);
                    if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                    {
                        errors["Documents"] = ["Unsupported file type. Allowed types: .pdf, .png, .jpg, .jpeg, .txt."];
                        break;
                    }
                    if (file.Length <= 0 || file.Length > MaxFileSizeBytes)
                    {
                        errors["Documents"] = ["Each supporting document must be between 1 byte and 5 MB."];
                        break;
                    }
                }
            }
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Pre-authorization validation failed.", errors);
        }
    }
}

public class PreAuthorizationAppService : IPreAuthorizationService
{
    private readonly IBillingRepository _repo;
    private readonly IPatientInternalClient _patientClient;
    private readonly IFileStorageService _fileStorage;

    public PreAuthorizationAppService(
        IBillingRepository repo,
        IPatientInternalClient patientClient,
        IFileStorageService fileStorage)
    {
        _repo = repo;
        _patientClient = patientClient;
        _fileStorage = fileStorage;
    }

    public async Task<PreAuthorizationResponseDto> CreatePreAuthorizationAsync(
        CreatePreAuthorizationDto dto,
        IReadOnlyCollection<UploadedFileDto>? documents,
        CancellationToken cancellationToken = default)
    {
        PreAuthorizationValidator.Validate(dto, documents);

        var insurance = await _patientClient.EnsureInsuranceAsync(
            dto.PatientId,
            dto.InsuranceProvider.Trim(),
            dto.InsurancePolicyNumber.Trim(),
            dto.PolicyHolderName.Trim(),
            cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found.");

        var requestNumber = await _repo.GenerateNextPreAuthNumberAsync(cancellationToken);

        var preAuth = new PreAuthorization
        {
            RequestNumber = requestNumber,
            PatientId = insurance.PatientId,
            InsuranceDetailId = insurance.Id,
            RequestedProcedure = dto.RequestedProcedure.Trim(),
            ReasonForRequest = dto.ReasonForRequest.Trim(),
            EstimatedCost = dto.EstimatedCost,
            RequestDate = dto.RequestDate,
            Status = PreAuthorizationStatus.Pending,
            AdditionalNotes = string.IsNullOrWhiteSpace(dto.AdditionalNotes) ? null : dto.AdditionalNotes.Trim()
        };

        if (documents is { Count: > 0 })
        {
            foreach (var doc in documents)
            {
                var stored = await _fileStorage.SaveFileAsync(doc, cancellationToken);
                preAuth.Documents.Add(new PreAuthorizationDocument
                {
                    OriginalFileName = Path.GetFileName(doc.FileName),
                    StoredFileName = stored,
                    ContentType = doc.ContentType,
                    FileSizeBytes = doc.Length
                });
            }
        }

        await _repo.AddPreAuthAsync(preAuth, cancellationToken);
        return MapPreAuth(preAuth, insurance);
    }

    public async Task<PagedResultDto<PreAuthorizationResponseDto>> GetPreAuthorizationsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        int? patientId = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _repo.GetPreAuthsPagedAsync(safePage, safeSize, search?.Trim(), patientId, cancellationToken);
        var insuranceCache = new Dictionary<int, InsuranceLookupDto?>();

        foreach (var insId in items.Select(i => i.InsuranceDetailId).Distinct())
        {
            insuranceCache[insId] = await _patientClient.GetInsuranceByIdAsync(insId, cancellationToken);
        }

        var responseItems = items
            .Select(pa => MapPreAuth(pa, insuranceCache.GetValueOrDefault(pa.InsuranceDetailId)))
            .Where(dto =>
                string.IsNullOrWhiteSpace(search) ||
                dto.RequestNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                dto.PatientCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                dto.PatientName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                dto.InsuranceProvider.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                dto.RequestedProcedure.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new PagedResultDto<PreAuthorizationResponseDto>
        {
            Items = responseItems,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<PreAuthorizationResponseDto> GetPreAuthorizationByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var pa = await _repo.GetPreAuthByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Pre-authorization request with ID {id} was not found.");
        var ins = await _patientClient.GetInsuranceByIdAsync(pa.InsuranceDetailId, cancellationToken);
        return MapPreAuth(pa, ins);
    }

    public async Task<PreAuthorizationResponseDto> ApproveAsync(int id, string? notes, CancellationToken cancellationToken = default)
    {
        var pa = await _repo.GetPreAuthByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Pre-authorization request with ID {id} was not found.");

        if (pa.Status != PreAuthorizationStatus.Pending)
        {
            throw new ConflictException($"Pre-authorization is already {pa.Status}.");
        }

        pa.Status = PreAuthorizationStatus.Approved;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            pa.AdditionalNotes = notes.Trim();
        }
        await _repo.UpdatePreAuthAsync(pa, cancellationToken);

        var ins = await _patientClient.GetInsuranceByIdAsync(pa.InsuranceDetailId, cancellationToken);
        return MapPreAuth(pa, ins);
    }

    public async Task<PreAuthorizationResponseDto> DenyAsync(int id, string? notes, CancellationToken cancellationToken = default)
    {
        var pa = await _repo.GetPreAuthByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Pre-authorization request with ID {id} was not found.");

        if (pa.Status != PreAuthorizationStatus.Pending)
        {
            throw new ConflictException($"Pre-authorization is already {pa.Status}.");
        }

        pa.Status = PreAuthorizationStatus.Denied;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            pa.AdditionalNotes = notes.Trim();
        }
        await _repo.UpdatePreAuthAsync(pa, cancellationToken);

        var ins = await _patientClient.GetInsuranceByIdAsync(pa.InsuranceDetailId, cancellationToken);
        return MapPreAuth(pa, ins);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadDocumentAsync(
        int preAuthorizationId,
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var doc = await _repo.GetDocumentAsync(preAuthorizationId, documentId, cancellationToken)
            ?? throw new NotFoundException("Supporting document was not found.");
        var stream = await _fileStorage.OpenReadAsync(doc.StoredFileName, cancellationToken);
        return (stream, doc.ContentType, doc.OriginalFileName);
    }

    public async Task<PreAuthCountsDto> GetCountsAsync(CancellationToken cancellationToken = default)
    {
        var (pending, total) = await _repo.GetPreAuthCountsAsync(cancellationToken);
        return new PreAuthCountsDto
        {
            PendingCount = pending,
            TotalCount = total
        };
    }

    private static PreAuthorizationResponseDto MapPreAuth(PreAuthorization pa, InsuranceLookupDto? insurance) => new()
    {
        Id = pa.Id,
        RequestNumber = pa.RequestNumber,
        PatientId = pa.PatientId,
        PatientCode = insurance?.PatientCode ?? $"PAT-#{pa.PatientId}",
        PatientName = insurance?.PatientName ?? $"Patient #{pa.PatientId}",
        InsuranceProvider = insurance?.InsuranceProvider ?? "On File",
        InsurancePolicyNumber = insurance?.PolicyNumber ?? "-",
        PolicyHolderName = insurance?.PolicyHolderName ?? "-",
        RequestedProcedure = pa.RequestedProcedure,
        ReasonForRequest = pa.ReasonForRequest,
        EstimatedCost = pa.EstimatedCost,
        RequestDate = pa.RequestDate,
        Status = pa.Status.ToString(),
        AdditionalNotes = pa.AdditionalNotes,
        CreatedAt = pa.CreatedAt,
        Documents = pa.Documents.Select(d => new PreAuthorizationDocumentDto
        {
            Id = d.Id,
            OriginalFileName = d.OriginalFileName,
            ContentType = d.ContentType,
            FileSizeBytes = d.FileSizeBytes,
            CreatedAt = d.CreatedAt
        }).ToList()
    };
}

public class ClaimAppService : IClaimService
{
    private readonly IBillingRepository _repo;
    private readonly IPatientInternalClient _patientClient;
    private readonly IClinicalInternalClient _clinicalClient;

    public ClaimAppService(
        IBillingRepository repo,
        IPatientInternalClient patientClient,
        IClinicalInternalClient clinicalClient)
    {
        _repo = repo;
        _patientClient = patientClient;
        _clinicalClient = clinicalClient;
    }

    public async Task<PagedResultDto<ClaimResponseDto>> GetClaimsAsync(
        int page = 1,
        int pageSize = 20,
        int? patientId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, total) = await _repo.GetClaimsPagedAsync(safePage, safeSize, patientId, status, search, cancellationToken);

        return new PagedResultDto<ClaimResponseDto>
        {
            Items = items.Select(MapClaim).ToList(),
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<PagedResultDto<ClaimResponseDto>> GetMyStatementsAsync(
        int patientUserId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByUserIdAsync(patientUserId, cancellationToken)
            ?? throw new NotFoundException("No patient profile is linked to your account.");

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, total) = await _repo.GetClaimsPagedAsync(safePage, safeSize, patient.Id, null, null, cancellationToken);

        return new PagedResultDto<ClaimResponseDto>
        {
            Items = items.Select(MapClaim).ToList(),
            TotalCount = total,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<ClaimResponseDto> GetClaimByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var claim = await _repo.GetClaimByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Claim with ID {id} was not found.");
        return MapClaim(claim);
    }

    public async Task<ClaimResponseDto> CreateClaimAsync(
        CreateClaimDto dto,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByIdAsync(dto.PatientId, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found.");

        if (dto.EncounterId.HasValue)
        {
            var encounter = await _clinicalClient.GetEncounterByIdAsync(dto.EncounterId.Value, cancellationToken)
                ?? throw new NotFoundException($"Encounter with ID {dto.EncounterId.Value} was not found.");

            if (encounter.PatientId != patient.Id)
            {
                throw new ValidationException("Selected encounter belongs to a different patient.");
            }
        }

        var claimNumber = await _repo.GenerateNextClaimNumberAsync(cancellationToken);
        var claim = new Claim
        {
            ClaimNumber = claimNumber,
            PatientId = patient.Id,
            PatientCode = patient.PatientCode,
            PatientName = patient.FullName,
            EncounterId = dto.EncounterId,
            PayerName = dto.PayerName.Trim(),
            ServiceDate = dto.ServiceDate,
            BilledAmount = decimal.Round(dto.BilledAmount, 2),
            PaidAmount = 0m,
            Status = ClaimStatus.Submitted,
            SubmittedByUserId = actorUserId
        };

        await _repo.AddClaimAsync(claim, cancellationToken);
        return MapClaim(claim);
    }

    public async Task<ClaimResponseDto> RecordPaymentAsync(
        int claimId,
        RecordPaymentDto dto,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        var claim = await _repo.GetClaimByIdAsync(claimId, cancellationToken)
            ?? throw new NotFoundException($"Claim with ID {claimId} was not found.");

        if (claim.Status == ClaimStatus.Denied)
        {
            throw new ConflictException("Cannot post payment to a denied claim.");
        }

        var remaining = claim.BilledAmount - claim.PaidAmount;
        if (dto.Amount > remaining)
        {
            throw new ValidationException($"Payment amount exceeds remaining claim balance (${remaining:0.00}).");
        }

        var payment = new Payment
        {
            ClaimId = claim.Id,
            Amount = decimal.Round(dto.Amount, 2),
            PaymentDate = dto.PaymentDate,
            Method = dto.Method,
            ReferenceNumber = dto.ReferenceNumber.Trim(),
            RecordedByUserId = actorUserId
        };

        claim.PaidAmount = decimal.Round(claim.PaidAmount + payment.Amount, 2);
        claim.Status = claim.PaidAmount >= claim.BilledAmount ? ClaimStatus.Paid : ClaimStatus.InProcess;

        await _repo.AddPaymentAndUpdateClaimAsync(payment, claim, cancellationToken);
        var reloaded = await _repo.GetClaimByIdAsync(claim.Id, cancellationToken);
        return MapClaim(reloaded!);
    }

    public async Task<ClaimResponseDto> DenyClaimAsync(int claimId, DenyClaimDto dto, CancellationToken cancellationToken = default)
    {
        var claim = await _repo.GetClaimByIdAsync(claimId, cancellationToken)
            ?? throw new NotFoundException($"Claim with ID {claimId} was not found.");

        if (claim.Status == ClaimStatus.Paid)
        {
            throw new ConflictException("Paid claims cannot be denied.");
        }

        claim.Status = ClaimStatus.Denied;
        claim.DenialReason = dto.DenialReason.Trim();
        await _repo.UpdateClaimAsync(claim, cancellationToken);
        return MapClaim(claim);
    }

    public async Task<BillingSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return await _repo.GetBillingSummaryAsync(cancellationToken);
    }

    private static ClaimResponseDto MapClaim(Claim c) => new()
    {
        Id = c.Id,
        ClaimNumber = c.ClaimNumber,
        PatientId = c.PatientId,
        PatientCode = c.PatientCode,
        PatientName = c.PatientName,
        EncounterId = c.EncounterId,
        PayerName = c.PayerName,
        ServiceDate = c.ServiceDate,
        BilledAmount = c.BilledAmount,
        PaidAmount = c.PaidAmount,
        Status = c.Status.ToString(),
        DenialReason = c.DenialReason,
        SubmittedByUserId = c.SubmittedByUserId,
        CreatedAt = c.CreatedAt,
        Payments = c.Payments.OrderByDescending(p => p.PaymentDate).Select(p => new PaymentResponseDto
        {
            Id = p.Id,
            ClaimId = p.ClaimId,
            Amount = p.Amount,
            PaymentDate = p.PaymentDate,
            Method = p.Method.ToString(),
            ReferenceNumber = p.ReferenceNumber,
            RecordedByUserId = p.RecordedByUserId,
            CreatedAt = p.CreatedAt
        }).ToList()
    };
}
