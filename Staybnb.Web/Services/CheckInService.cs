using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Services;

public interface ICheckInService
{
    Task<CheckInWizardViewModel?> GetWizardAsync(int bookingId, string guestId, int? requestedStep);
    Task<ServiceResult> AcceptRulesAsync(int bookingId, string guestId);
    Task<ServiceResult> SaveArrivalAsync(string guestId, CheckInArrivalViewModel model);
    Task<ServiceResult> UploadDocumentAsync(int bookingId, string guestId, string documentType, IFormFile file);
    Task<ServiceResult> SubmitAsync(int bookingId, string guestId);
    Task<ServiceResult> ReviewDocumentAsync(int documentId, string hostId, bool approve, string? note);
}

/// <summary>Multi-step guest check-in: rules -> arrival details -> documents -> submit -> host verification.</summary>
public class CheckInService : ICheckInService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _files;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;

    public CheckInService(ApplicationDbContext db, IFileStorageService files, IActivityLogService log, INotificationService notify)
    {
        _db = db;
        _files = files;
        _log = log;
        _notify = notify;
    }

    public async Task<CheckInWizardViewModel?> GetWizardAsync(int bookingId, string guestId, int? requestedStep)
    {
        var booking = await LoadBookingAsync(bookingId, guestId);
        if (booking == null) return null;
        if (booking.Status != BookingStatus.Approved && booking.Status != BookingStatus.CheckedIn
            && booking.Status != BookingStatus.Completed) return null;

        var checkIn = await GetOrCreateCheckInAsync(booking);
        var steps = CheckInProcessSteps.Parse(checkIn.CheckInProcess!.StepsJson);

        var readOnly = booking.Status != BookingStatus.Approved
                       || checkIn.Status is CheckInStatus.AwaitingVerification or CheckInStatus.Verified or CheckInStatus.Completed;

        var step = Math.Clamp(requestedStep ?? checkIn.CurrentStep, 1, Math.Max(1, checkIn.CurrentStep));
        if (readOnly) step = requestedStep is >= 1 and <= 4 ? requestedStep.Value : 4;

        return new CheckInWizardViewModel
        {
            Booking = booking,
            CheckIn = checkIn,
            PropertyTitle = booking.Property!.Title,
            CheckInTitle = checkIn.CheckInProcess.Title,
            Rules = steps.Rules,
            RequiredDocuments = steps.RequiredDocuments,
            Step = step,
            ReadOnly = readOnly
        };
    }

    public async Task<ServiceResult> AcceptRulesAsync(int bookingId, string guestId)
    {
        var (checkIn, error) = await LoadEditableAsync(bookingId, guestId);
        if (checkIn == null) return ServiceResult.Fail(error!);

        checkIn.RulesAcceptedAt = DateTime.UtcNow;
        if (checkIn.Status == CheckInStatus.NotStarted) checkIn.Status = CheckInStatus.InProgress;
        checkIn.CurrentStep = Math.Max(checkIn.CurrentStep, 2);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SaveArrivalAsync(string guestId, CheckInArrivalViewModel model)
    {
        var (checkIn, error) = await LoadEditableAsync(model.BookingId, guestId);
        if (checkIn == null) return ServiceResult.Fail(error!);
        if (checkIn.RulesAcceptedAt == null) return ServiceResult.Fail("Please accept the house rules first.");

        checkIn.ArrivalTime = model.ArrivalTime.Trim();
        checkIn.ContactPhone = model.ContactPhone.Trim();
        checkIn.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
        checkIn.CurrentStep = Math.Max(checkIn.CurrentStep, 3);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UploadDocumentAsync(int bookingId, string guestId, string documentType, IFormFile file)
    {
        var (checkIn, error) = await LoadEditableAsync(bookingId, guestId);
        if (checkIn == null) return ServiceResult.Fail(error!);
        if (checkIn.CurrentStep < 3) return ServiceResult.Fail("Complete the earlier steps first.");

        var steps = CheckInProcessSteps.Parse(checkIn.CheckInProcess!.StepsJson);
        if (!steps.RequiredDocuments.Contains(documentType))
            return ServiceResult.Fail("That document type is not required for this property.");

        var validation = await _files.ValidateDocumentAsync(file);
        if (validation != null) return ServiceResult.Fail(validation);

        var storedName = await _files.SaveGuestDocumentAsync(file);

        // One document per required type: replace any previous upload.
        var existing = checkIn.Documents.Where(d => d.DocumentType == documentType).ToList();
        foreach (var old in existing)
        {
            _files.DeleteGuestDocument(old.FileName);
            _db.GuestDocuments.Remove(old);
        }

        var original = Path.GetFileName(file.FileName);
        checkIn.Documents.Add(new GuestDocument
        {
            DocumentType = documentType,
            FileName = storedName,
            OriginalFileName = original.Length > 200 ? original[..200] : original,
            Status = DocumentStatus.Pending
        });

        await _db.SaveChangesAsync();

        // Log the event only - never the document contents or stored path.
        await _log.LogAsync(guestId, "GuestDocumentUploaded", ActivityType.CheckIn,
            $"Booking #{bookingId}, type '{documentType}'");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SubmitAsync(int bookingId, string guestId)
    {
        var (checkIn, error) = await LoadEditableAsync(bookingId, guestId);
        if (checkIn == null) return ServiceResult.Fail(error!);
        if (checkIn.RulesAcceptedAt == null || string.IsNullOrWhiteSpace(checkIn.ArrivalTime))
            return ServiceResult.Fail("Complete the rules and arrival details steps first.");

        var steps = CheckInProcessSteps.Parse(checkIn.CheckInProcess!.StepsJson);
        var missing = steps.RequiredDocuments.Where(r => checkIn.Documents.All(d => d.DocumentType != r)).ToList();
        if (missing.Count > 0) return ServiceResult.Fail("Please upload: " + string.Join(", ", missing) + ".");

        // Documents rejected earlier must be replaced before resubmitting.
        if (checkIn.Documents.Any(d => d.Status == DocumentStatus.Rejected))
            return ServiceResult.Fail("Replace the rejected document(s) before submitting.");

        checkIn.SubmittedAt = DateTime.UtcNow;
        checkIn.CurrentStep = 4;
        checkIn.Status = steps.RequiredDocuments.Count == 0 ? CheckInStatus.Verified : CheckInStatus.AwaitingVerification;
        await _db.SaveChangesAsync();

        var booking = await _db.Bookings.Include(b => b.Property).FirstAsync(b => b.Id == bookingId);
        await _log.LogAsync(guestId, "CheckInSubmitted", ActivityType.CheckIn, $"Booking #{bookingId}");
        await _notify.NotifyAsync(booking.Property!.HostId, "Guest check-in submitted",
            $"A guest submitted their check-in for '{booking.Property.Title}'. Please verify their documents.",
            NotificationType.CheckIn, $"/Host/BookingDetails/{bookingId}");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ReviewDocumentAsync(int documentId, string hostId, bool approve, string? note)
    {
        var document = await _db.GuestDocuments
            .Include(d => d.GuestCheckIn!).ThenInclude(c => c.Documents)
            .Include(d => d.GuestCheckIn!).ThenInclude(c => c.CheckInProcess)
            .Include(d => d.GuestCheckIn!).ThenInclude(c => c.Booking!).ThenInclude(b => b.Property)
            .FirstOrDefaultAsync(d => d.Id == documentId);

        var checkIn = document?.GuestCheckIn;
        var booking = checkIn?.Booking;
        // Ownership check: only the host of this booking's property may verify.
        if (document == null || checkIn == null || booking?.Property?.HostId != hostId)
            return ServiceResult.Fail("Document not found.");
        if (booking.Status != BookingStatus.Approved) return ServiceResult.Fail("This booking is no longer awaiting check-in.");

        document.Status = approve ? DocumentStatus.Verified : DocumentStatus.Rejected;
        document.ReviewedAt = DateTime.UtcNow;
        document.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : (note.Trim().Length > 250 ? note.Trim()[..250] : note.Trim());

        var steps = CheckInProcessSteps.Parse(checkIn.CheckInProcess!.StepsJson);
        var allVerified = steps.RequiredDocuments.All(r =>
            checkIn.Documents.Any(d => d.DocumentType == r && d.Status == DocumentStatus.Verified));

        if (!approve)
            checkIn.Status = CheckInStatus.ActionRequired;
        else if (allVerified)
            checkIn.Status = CheckInStatus.Verified;

        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, approve ? "GuestDocumentVerified" : "GuestDocumentRejected", ActivityType.CheckIn,
            $"Booking #{booking.Id}, document #{document.Id}");

        if (!approve)
        {
            await _notify.NotifyAsync(booking.GuestId, "Document needs attention",
                $"Your {document.DocumentType} for '{booking.Property.Title}' was rejected. Please upload a new one.",
                NotificationType.CheckIn, $"/CheckIn/Index/{booking.Id}?step=3");
        }
        else if (allVerified)
        {
            await _notify.NotifyAsync(booking.GuestId, "Check-in verified",
                $"Your documents for '{booking.Property.Title}' were verified. You're all set!",
                NotificationType.CheckIn, $"/Bookings/Details/{booking.Id}");
        }

        return ServiceResult.Ok();
    }

    // ----- helpers -----

    private Task<Booking?> LoadBookingAsync(int bookingId, string guestId) =>
        _db.Bookings.Include(b => b.Property).Include(b => b.GuestCheckIn)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.GuestId == guestId); // ownership check

    private async Task<GuestCheckIn> GetOrCreateCheckInAsync(Booking booking)
    {
        var checkIn = await _db.GuestCheckIns
            .Include(c => c.Documents).Include(c => c.CheckInProcess)
            .FirstOrDefaultAsync(c => c.BookingId == booking.Id);
        if (checkIn != null) return checkIn;

        var process = await _db.CheckInProcesses.FirstOrDefaultAsync(p => p.PropertyId == booking.PropertyId);
        if (process == null)
        {
            process = new CheckInProcess
            {
                PropertyId = booking.PropertyId,
                Title = "Check-in process",
                StepsJson = CheckInProcessSteps.Default().ToJson()
            };
            _db.CheckInProcesses.Add(process);
            await _db.SaveChangesAsync();
        }

        checkIn = new GuestCheckIn
        {
            BookingId = booking.Id,
            CheckInProcessId = process.Id,
            Status = CheckInStatus.NotStarted,
            CurrentStep = 1
        };
        _db.GuestCheckIns.Add(checkIn);
        await _db.SaveChangesAsync();
        checkIn.CheckInProcess = process;
        return checkIn;
    }

    private async Task<(GuestCheckIn? CheckIn, string? Error)> LoadEditableAsync(int bookingId, string guestId)
    {
        var booking = await LoadBookingAsync(bookingId, guestId);
        if (booking == null) return (null, "Booking not found.");
        if (booking.Status != BookingStatus.Approved) return (null, "Check-in is only available for approved bookings.");

        var checkIn = await GetOrCreateCheckInAsync(booking);
        if (checkIn.Status is CheckInStatus.AwaitingVerification or CheckInStatus.Verified or CheckInStatus.Completed)
            return (null, "Your check-in has already been submitted.");

        return (checkIn, null);
    }
}
