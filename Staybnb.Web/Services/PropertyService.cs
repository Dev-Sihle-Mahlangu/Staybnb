using Microsoft.EntityFrameworkCore;
using Staybnb.Web.Data;
using Staybnb.Web.Models;
using Staybnb.Web.ViewModels;

namespace Staybnb.Web.Services;

public interface IPropertyService
{
    /// <summary>
    /// Creates an inactive property, its images, amenities, a default check-in process and a Pending HostApplication.
    /// Fails (and saves nothing) if there is no valid image.
    /// </summary>
    Task<(ServiceResult Result, int ApplicationId)> SubmitApplicationAsync(string userId, string userName, PropertyFormViewModel model, bool additionalProperty);

    Task<ServiceResult> UpdatePropertyAsync(string hostId, PropertyFormViewModel model);
    Task<ServiceResult> ToggleActiveAsync(int propertyId, string hostId);
    Task<List<Amenity>> GetAmenitiesAsync();
}

public class PropertyService : IPropertyService
{
    private const int MaxImagesPerRequest = 10;
    private const int MaxImagesPerProperty = 15;

    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _files;
    private readonly IActivityLogService _log;
    private readonly INotificationService _notify;

    public PropertyService(ApplicationDbContext db, IFileStorageService files, IActivityLogService log, INotificationService notify)
    {
        _db = db;
        _files = files;
        _log = log;
        _notify = notify;
    }

    public Task<List<Amenity>> GetAmenitiesAsync() =>
        _db.Amenities.AsNoTracking().OrderBy(a => a.Name).ToListAsync();

    public async Task<(ServiceResult Result, int ApplicationId)> SubmitApplicationAsync(
        string userId, string userName, PropertyFormViewModel model, bool additionalProperty)
    {
        var uploads = model.Images.Where(f => f != null && f.Length > 0).ToList();
        if (uploads.Count == 0)
            return (ServiceResult.Fail("At least one property image is required. An application without an image cannot be submitted."), 0);
        if (uploads.Count > MaxImagesPerRequest)
            return (ServiceResult.Fail($"You can upload at most {MaxImagesPerRequest} images."), 0);

        foreach (var file in uploads)
        {
            var error = await _files.ValidateImageAsync(file);
            if (error != null) return (ServiceResult.Fail(error), 0);
        }

        var savedUrls = new List<string>();
        try
        {
            foreach (var file in uploads) savedUrls.Add(await _files.SavePropertyImageAsync(file));

            var amenityIds = model.SelectedAmenityIds.Distinct().ToList();
            var amenities = await _db.Amenities.Where(a => amenityIds.Contains(a.Id)).ToListAsync();

            var property = new HostProperty
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                PricePerNight = model.PricePerNight,
                CleaningFee = model.CleaningFee,
                Address = model.Address.Trim(),
                City = model.City.Trim(),
                PropertyType = model.PropertyType,
                MaxGuests = model.MaxGuests,
                Bedrooms = model.Bedrooms,
                Beds = model.Beds,
                Bathrooms = model.Bathrooms,
                HostId = userId,
                IsActive = false, // becomes active only when an Admin approves the application
                Images = savedUrls.Select(u => new PropertyImage { ImageUrl = u }).ToList(),
                Amenities = amenities,
                CheckInProcess = new CheckInProcess
                {
                    Title = "Check-in process",
                    StepsJson = CheckInProcessSteps.Default().ToJson()
                }
            };

            var application = new HostApplication
            {
                ApplicationUserId = userId,
                Property = property,
                Status = ApplicationStatus.Pending
            };

            _db.HostApplications.Add(application);
            await _db.SaveChangesAsync();

            var action = additionalProperty ? "AdditionalPropertyApplicationSubmitted" : "HostApplicationSubmitted";
            await _log.LogAsync(userId, action, ActivityType.HostApplication,
                $"Application #{application.Id} for property #{property.Id}");

            await _notify.NotifyAsync(userId,
                additionalProperty ? "Additional Property Application Submitted" : "Host application received",
                $"Your application for '{property.Title}' has been received and is under review.",
                NotificationType.HostApplication, "/HostApplication/Status");

            await _notify.NotifyAdminsAsync("New host application",
                $"{userName} submitted an application for '{property.Title}'.",
                NotificationType.HostApplication, $"/Admin/ApplicationDetails/{application.Id}");

            return (ServiceResult.Ok(), application.Id);
        }
        catch
        {
            foreach (var url in savedUrls) _files.DeletePropertyImage(url);
            throw;
        }
    }

    public async Task<ServiceResult> UpdatePropertyAsync(string hostId, PropertyFormViewModel model)
    {
        var property = await _db.HostProperties
            .Include(p => p.Images).Include(p => p.Amenities).Include(p => p.Application)
            .FirstOrDefaultAsync(p => p.Id == model.Id && p.HostId == hostId); // ownership check
        if (property == null) return ServiceResult.Fail("Property not found.");
        if (property.Application is { Status: not ApplicationStatus.Approved })
            return ServiceResult.Fail("Only approved properties can be edited.");

        var removeIds = model.RemoveImageIds.Distinct().ToList();
        var toRemove = property.Images.Where(i => removeIds.Contains(i.Id)).ToList();
        var uploads = model.Images.Where(f => f != null && f.Length > 0).ToList();

        if (property.Images.Count - toRemove.Count + uploads.Count < 1)
            return ServiceResult.Fail("A property must keep at least one image.");
        if (property.Images.Count - toRemove.Count + uploads.Count > MaxImagesPerProperty)
            return ServiceResult.Fail($"A property can have at most {MaxImagesPerProperty} images.");

        foreach (var file in uploads)
        {
            var error = await _files.ValidateImageAsync(file);
            if (error != null) return ServiceResult.Fail(error);
        }

        var savedUrls = new List<string>();
        try
        {
            foreach (var file in uploads) savedUrls.Add(await _files.SavePropertyImageAsync(file));

            property.Title = model.Title.Trim();
            property.Description = model.Description.Trim();
            property.PricePerNight = model.PricePerNight;
            property.CleaningFee = model.CleaningFee;
            property.Address = model.Address.Trim();
            property.City = model.City.Trim();
            property.PropertyType = model.PropertyType;
            property.MaxGuests = model.MaxGuests;
            property.Bedrooms = model.Bedrooms;
            property.Beds = model.Beds;
            property.Bathrooms = model.Bathrooms;

            var amenityIds = model.SelectedAmenityIds.Distinct().ToList();
            property.Amenities.Clear();
            foreach (var amenity in await _db.Amenities.Where(a => amenityIds.Contains(a.Id)).ToListAsync())
                property.Amenities.Add(amenity);

            _db.PropertyImages.RemoveRange(toRemove);
            foreach (var url in savedUrls) property.Images.Add(new PropertyImage { ImageUrl = url });

            await _db.SaveChangesAsync();
        }
        catch
        {
            foreach (var url in savedUrls) _files.DeletePropertyImage(url);
            throw;
        }

        foreach (var image in toRemove) _files.DeletePropertyImage(image.ImageUrl);

        await _log.LogAsync(hostId, "PropertyUpdated", ActivityType.Property, $"Property #{property.Id}");
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ToggleActiveAsync(int propertyId, string hostId)
    {
        var property = await _db.HostProperties.Include(p => p.Application)
            .FirstOrDefaultAsync(p => p.Id == propertyId && p.HostId == hostId); // ownership check
        if (property == null) return ServiceResult.Fail("Property not found.");
        if (property.Application is { Status: not ApplicationStatus.Approved })
            return ServiceResult.Fail("This property cannot be activated until its application is approved.");

        property.IsActive = !property.IsActive;
        await _db.SaveChangesAsync();

        await _log.LogAsync(hostId, property.IsActive ? "PropertyActivated" : "PropertyDeactivated",
            ActivityType.Property, $"Property #{property.Id}");
        return ServiceResult.Ok();
    }
}
