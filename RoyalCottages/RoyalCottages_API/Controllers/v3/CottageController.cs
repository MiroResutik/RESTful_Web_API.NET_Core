using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalCottage_DTO;
using RoyalCottages_API.Data;
using RoyalCottages_API.Models;
using RoyalCottages_API.Services.IServices;
using System.Collections;

namespace RoyalCottages_API.Controllers.v3
{
    // Route attribute to specify the base route for the controller
    [Route("api/v{version:apiVersion}/cottage")]
    [ApiVersion("3.0")]
    [ApiController]
    //[Authorize] // Authorize attribute to restrict access to authenticated users
    [AllowAnonymous] // Allow anyone to access - only for development phase
    public class CottageController : ControllerBase
    {
        // Access the Database - access entity framework core
        private readonly ApplicationDbContext _db;

        // Access the Image Service - access the image service for image upload and deletion
        private readonly IImageService _imageService;

        // Access the Mapper - access AutoMapper
        private readonly IMapper _mapper;

        // Constructor for Database - dependency injection
        public CottageController(ApplicationDbContext db, IMapper mapper, IImageService imageService)
        {
            _db = db;
            _mapper = mapper;
            _imageService = imageService;
        }
        // Endpoint to get all Cottages with filtering, sorting, and pagination
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<CottageDTO>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<IEnumerable<CottageDTO>>>> GetCottages(
            [FromQuery] string? filterBy,
            [FromQuery] string? filterQuery, // Accept filterBy and filterQuery as query parameters for filtering the cottages
            [FromQuery] string? sortBy, // Accept sortBy as a query parameter for sorting the cottages
            [FromQuery] string? sortOrder = "asc",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20) // Accept page and pageSize as query parameters for pagination
        {
            if (page < 1) page = 1; // Ensure that the page number is at least 1
            if (pageSize < 1) pageSize = 20; // Ensure that the page size is at least 1
            if (pageSize > 100) pageSize = 100; // Ensure that the page size does not exceed 100

            // Get all cottages from the database using linq query operation
            var cottagesQuery = _db.Cottage
                .Include(c => c.Images)
                .AsQueryable();
            // var cottagesQuery = _db.Cottage.AsQueryable(); // Old query

            // Apply filtering based on the filterBy and filterQuery parameters if they are provided
            if (!string.IsNullOrEmpty(filterQuery) && (!string.IsNullOrEmpty(filterBy)))
            {
                // Apply filtering based on the filterBy parameter
                switch (filterBy.ToLower())
                {
                    case "id":
                        if (int.TryParse(filterQuery, out int id))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Id == id);
                        }
                        break;
                    case "name":
                        cottagesQuery = cottagesQuery.Where(u => u.Name.ToLower().Contains(filterQuery.ToLower()));
                        break;
                    case "details":
                        cottagesQuery = cottagesQuery.Where(u => u.Details.ToLower().Contains(filterQuery.ToLower()));
                        break;
                    case "rate":
                        if (double.TryParse(filterQuery, out double rate))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Rate == rate);
                        }
                        break;
                    case "occupancy":
                        if (int.TryParse(filterQuery, out int occupancy))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Occupancy == occupancy);
                        }
                        break;
                    case "minrate":
                        if (double.TryParse(filterQuery, out double minRate))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Rate >= minRate);
                        }
                        break;
                    case "maxrate":
                        if (double.TryParse(filterQuery, out double maxRate))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Rate <= maxRate);
                        }
                        break;
                    case "minoccupancy":
                        if (int.TryParse(filterQuery, out int minOccupancy))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Occupancy >= minOccupancy);
                        }
                        break;
                    case "maxoccupancy":
                        if (int.TryParse(filterQuery, out int maxOccupancy))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.Occupancy <= maxOccupancy);
                        }
                        break;
                    case "minsqmeters":
                        if (int.TryParse(filterQuery, out int minSqMeters))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.SqMeters >= minSqMeters);
                        }
                        break;
                    case "maxsqmeters":
                        if (int.TryParse(filterQuery, out int maxSqMeters))
                        {
                            cottagesQuery = cottagesQuery.Where(u => u.SqMeters <= maxSqMeters);
                        }
                        break;
                }

            }

            // Apply sorting based on the sortBy and sortOrder parameters if they are provided
            if (!string.IsNullOrEmpty(sortBy))
            {
                // Determine if the sort order is descending based on the sortOrder parameter
                var isDescending = sortOrder?.ToLower() == "desc";

                // Apply sorting based on the sortBy parameter using a switch expression
                cottagesQuery = sortBy.ToLower() switch
                {
                    "name" => isDescending ? cottagesQuery.OrderByDescending(u => u.Name)
                    : cottagesQuery.OrderBy(u => u.Name),
                    "rate" => isDescending ? cottagesQuery.OrderByDescending(u => u.Rate)
                    : cottagesQuery.OrderBy(u => u.Rate),
                    "occupancy" => isDescending ? cottagesQuery.OrderByDescending(u => u.Occupancy)
                    : cottagesQuery.OrderBy(u => u.Occupancy),
                    "sqmeters" => isDescending ? cottagesQuery.OrderByDescending(u => u.SqMeters)
                    : cottagesQuery.OrderBy(u => u.SqMeters),
                    "id" => isDescending ? cottagesQuery.OrderByDescending(u => u.Id)
                    : cottagesQuery.OrderBy(u => u.Id),
                    _ => cottagesQuery.OrderBy(u => u.Id)
                };
            }
            else
            {
                cottagesQuery = cottagesQuery.OrderBy(u => u.Id);
            }

            // Calculate the number of records to skip based on the page number and page size for pagination
            var skip = (page - 1) * pageSize;

            // Calculate the total number of records in the cottagesQuery for pagination metadata
            var totalCount = await cottagesQuery.CountAsync();

            // Calculate the total number of pages based on the total count and page size
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            // Retrieve the cottages from the database with pagination applied using Skip and Take methods    
            var cottages = await cottagesQuery.Skip(skip).Take(pageSize).ToListAsync();

            // Map the cottages to CottageDTO objects and return them in an ApiResponse object with a 200 status code and a success message
            var dtoResponseCottage = _mapper.Map<List<CottageDTO>>(cottages);

            // Build a message string to include in the ApiResponse object with pagination and filtering information
            var messageBuilder = new System.Text.StringBuilder();

            // Append the number of cottages retrieved, the current page, total pages, and total records to the message
            messageBuilder.Append($"Successfully retrieved {dtoResponseCottage.Count} cottage(s)");
            messageBuilder.Append($"(Page {page} of {totalPages}, {totalCount} total records");

            // Append filtering information to the message if filterBy and filterQuery are provided
            if (!string.IsNullOrEmpty(filterQuery) && (!string.IsNullOrEmpty(filterBy)))
            {
                messageBuilder.Append($"(filtered by {filterBy}: '{filterQuery}'");
            }

            // Append sorting information to the message if sortBy is provided
            if (!string.IsNullOrEmpty(sortBy))
            {
                messageBuilder.Append($"(sorted by {sortBy}: '{sortOrder?.ToLower() ?? "asc"}'");
            }

            // Append closing parentheses to the message
            Response.Headers.Append("Pagination_CurrentPage", page.ToString());
            Response.Headers.Append("Pagination_PageSize", pageSize.ToString());
            Response.Headers.Append("Pagination_TotalCount", totalCount.ToString());
            Response.Headers.Append("Pagination_TotalPages", totalPages.ToString());

            // Return the cottages with a 200 status code and a success message
            var response = ApiResponse<IEnumerable<CottageDTO>>.Ok(dtoResponseCottage, messageBuilder.ToString());
            return Ok(response);
        }
        
        // Endpoint to get  Cottage by Id
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ApiResponse<CottageDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CottageDTO>>> GetCottageById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return NotFound(ApiResponse<object>.NotFound("Cottage ID must be greater than 0"));

                }

                // Get cottage by ID using linq query operation and include Images
                var cottage = await _db.Cottage
                    .Include(c => c.Images)
                    .FirstOrDefaultAsync(x => x.Id == id);
                //var cottage = await _db.Cottage.FirstOrDefaultAsync(x => x.Id == id); // Old Query

                // Check if cottage is populated
                if (cottage == null)
                {
                    return NotFound(ApiResponse<object>.NotFound($"Cottage with ID {id} was not found!"));
                    //return NotFound($"Cottage with ID {id} was not found!");
                }

                // Return the cottage with a 200 status code and a success message
                return Ok(ApiResponse<CottageDTO>.Ok(_mapper.Map<CottageDTO>(cottage), "Records retrieved successfully"));

            }
            catch (Exception ex)
            {
                // Return a 500 status code and an error message
                var errorResponse = ApiResponse<object>.Error(500, "An error occurred while retrieving cottage with ID", ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        // Endpoint to create Cottage
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<CottageDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<CottageDTO>>> CreateCottage(
            [FromForm] CottageCreateDTO cottageDTO)
        {
            // List to keep track of uploaded image URLs for cleanup in case of an error
            var uploadedImageUrls = new List<string>();

            try
            {
                // Validate the incoming cottageDTO for null and required fields
                if (cottageDTO == null || string.IsNullOrWhiteSpace(cottageDTO.Name))
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "Cottage name and data are required."));
                }

                // Check duplicate cottage name
                var duplicateCottage = await _db.Cottage.AnyAsync(
                    c => c.Name.ToLower() == cottageDTO.Name.Trim().ToLower());

                // Return a conflict response if a duplicate cottage name exists
                if (duplicateCottage)
                {
                    return Conflict(
                        ApiResponse<object>.Conflict(
                            $"A Cottage with the name '{cottageDTO.Name}' already exists."));
                }

                // Support the new multiple-image property.
                // Retain the old single-image property for backward compatibility.
                var imageFiles = cottageDTO.Images?
                    .Where(image => image != null && image.Length > 0)
                    .ToList() ?? new List<IFormFile>();

                // If no files were uploaded, check if the old single-image property is provided.
                if (imageFiles.Count == 0 && cottageDTO.Image != null)
                {
                    imageFiles.Add(cottageDTO.Image);
                }

                // Limit the number of images per cottage.
                if (imageFiles.Count > 10)
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "You can upload a maximum of 10 images per cottage."));
                }

                // Validate the primary image index.
                if (imageFiles.Count > 0 &&
                    (cottageDTO.PrimaryImageIndex < 0 ||
                     cottageDTO.PrimaryImageIndex >= imageFiles.Count))
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "The selected primary image is invalid."));
                }

                // Validate every file before uploading any of them.
                foreach (var image in imageFiles)
                {
                    if (!_imageService.ValidateImage(image))
                    {
                        return BadRequest(
                            ApiResponse<object>.BadRequest(
                                "One or more images are invalid. Allowed formats: jpg, jpeg, png. Maximum size: 5MB per image."));
                    }
                }

                // Map cottage details.
                var cottage = _mapper.Map<Cottage>(cottageDTO);

                // Avoid mapping upload properties into the entity.
                cottage.Images = new List<CottageImage>();
                cottage.CreatedDate = DateTime.UtcNow;
                cottage.UpdatedDate = null;

                // Begin a database transaction to ensure atomicity of the operation.
                await using var transaction =
                    await _db.Database.BeginTransactionAsync();

                // Upload each image and create its database record.
                for (int i = 0; i < imageFiles.Count; i++)
                {
                    // Upload the image and get its URL.
                    var imageUrl = await _imageService.UploadImageAsync(imageFiles[i]);

                    // Keep track of uploaded image URLs for cleanup in case of an error.
                    uploadedImageUrls.Add(imageUrl);

                    // Create a CottageImage record for the uploaded image.
                    var cottageImage = new CottageImage
                    {
                        Cottage = cottage,
                        ImageUrl = imageUrl,
                        IsPrimary = i == cottageDTO.PrimaryImageIndex,
                        DisplayOrder = i,
                        CreatedDate = DateTime.UtcNow
                    };

                    // Add the CottageImage record to the cottage's Images collection.
                    cottage.Images.Add(cottageImage);
                }

                // If no file was uploaded, retain support for an external image URL.
                if (imageFiles.Count == 0 &&
                    !string.IsNullOrWhiteSpace(cottageDTO.ImageUrl))
                {
                    // Trim the external image URL and set it as the cottage's ImageUrl.
                    cottage.ImageUrl = cottageDTO.ImageUrl.Trim();

                    // Create a CottageImage record for the external image URL.
                    cottage.Images.Add(new CottageImage
                    {
                        Cottage = cottage,
                        ImageUrl = cottage.ImageUrl,
                        IsPrimary = true,
                        DisplayOrder = 0,
                        CreatedDate = DateTime.UtcNow
                    });
                }

                // Set the cottage's legacy ImageUrl to the primary gallery image.
                if (imageFiles.Count > 0)
                {
                    cottage.ImageUrl =
                        cottage.Images.First(image => image.IsPrimary).ImageUrl;
                }

                await _db.Cottage.AddAsync(cottage);
                await _db.SaveChangesAsync();

                // Prepare the response before committing the transaction.
                var cottageDTOResponse = _mapper.Map<CottageDTO>(cottage);

                // Commit the transaction after all operations are successful.
                await transaction.CommitAsync();

                // Return the created cottage with a 201 status code and a success message
                var response = ApiResponse<CottageDTO>.CreatedAt(
                    cottageDTOResponse,
                    "Cottage created successfully with its image gallery.");

                // Return the created cottage with a 201 status code and the location of the new resource
                return CreatedAtAction(
                    nameof(GetCottageById),
                    new { id = cottage.Id },
                    response);
            }
            catch (Exception ex)
            {
                // Clean up files if the database operation fails.
                foreach (var imageUrl in uploadedImageUrls)
                {
                    try
                    {
                        await _imageService.DeleteImageAsync(imageUrl);
                    }
                    catch
                    {
                        // Log cleanup failures in production.
                    }
                }

                var errorResponse = ApiResponse<object>.Error(
                    500,
                    "An error occurred while creating the cottage.",
                    ex.Message);

                return StatusCode(500, errorResponse);
            }
        }

        //Old Endpoint to create Cottage
        /*
        [HttpPost]
        [Consumes("multipart/form-data")] // Specify that the endpoint consumes multipart/form-data for file uploads
        //[Authorize(Roles = "Admin")] // Authorize attribute to restrict access to users with the "Customer" or "Admin" roles
        [ProducesResponseType(typeof(ApiResponse<CottageDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ApiResponse<CottageDTO>>> CreateCottage([FromForm]CottageCreateDTO cottageDTO)
        {
            try
            {
                if (cottageDTO == null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Cottage data is required"));

                }
                // Check for duplicate cottage name (case-insensitive) excluding the current cottage being updated
                var duplicateCottage = await _db.Cottage.FirstOrDefaultAsync(v => v.Name.ToLower() == cottageDTO.Name.ToLower());

                // Check if a duplicate cottage exists
                if (duplicateCottage != null)
                {
                    return Conflict(ApiResponse<object>.Conflict($"A Cottage with the name '{cottageDTO.Name}' already exists!!!"));
                }

                // Convert to cottage object for _db
                Cottage cottage = _mapper.Map<Cottage>(cottageDTO);

                // Validate the image file if it is provided in the request
                if (cottageDTO.Image != null)
                {
                    // Validate the image file using the _imageService.ValidateImage method
                    if (!_imageService.ValidateImage(cottageDTO.Image))
                    {
                        return BadRequest(ApiResponse<object>.BadRequest("Invalid image file. Allowed formats: jpg, jpeg, png. Max size 5MB"));
                    }

                    // Upload the image file using the _imageService.UploadImageAsync method and set the ImageUrl property of the cottage object
                    cottage.ImageUrl = await _imageService.UploadImageAsync(cottageDTO.Image);
                }

                // Create Cottage and send it and save it in DB
                await _db.Cottage.AddAsync(cottage);
                await _db.SaveChangesAsync();

                // Return the created cottage with a 201 status code and a success message
                var response = ApiResponse<CottageDTO>.CreatedAt(_mapper.Map<CottageDTO>(cottage), "Cottage created successfully");

                // Return the created cottage with a 201 status code and the location of the new resource
                return CreatedAtAction(nameof(GetCottageById), new { id = cottage.Id }, response);

            }
            catch (Exception ex)
            {
                var errorResponse = ApiResponse<object>.Error(500, "An error occurred while creating cottage", ex.Message);
                return StatusCode(500, errorResponse);
            }
        }
        */

        // Endpoint to update Cottage and manage its image gallery
        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<CottageDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CottageDTO>>> UpdateCottage(
            int id,
            [FromForm] CottageUpdateDTO cottageDTO)
        {
            var uploadedImageUrls = new List<string>();

            try
            {
                // 1. Validate the request
                if (cottageDTO == null)
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest("Cottage data is required."));
                }

                if (id != cottageDTO.Id)
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "Cottage ID in URL does not match Cottage ID in request body."));
                }

                if (string.IsNullOrWhiteSpace(cottageDTO.Name))
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest("Cottage name is required."));
                }

                // 2. Load the existing cottage and its image gallery
                var existingCottage = await _db.Cottage
                    .Include(c => c.Images)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (existingCottage == null)
                {
                    return NotFound(
                        ApiResponse<object>.NotFound(
                            $"Cottage with ID {id} was not found."));
                }

                // 3. Check for duplicate cottage names
                var cottageName = cottageDTO.Name.Trim();

                var duplicateCottage = await _db.Cottage.AnyAsync(c =>
                    c.Id != id &&
                    c.Name.ToLower() == cottageName.ToLower());

                if (duplicateCottage)
                {
                    return Conflict(
                        ApiResponse<object>.Conflict(
                            $"A cottage with the name '{cottageName}' already exists."));
                }

                // 4. Collect uploaded images.
                // Support the old single Image property for backward compatibility.
                var imageFiles = cottageDTO.Images?
                    .Where(image => image != null && image.Length > 0)
                    .ToList() ?? new List<IFormFile>();

                if (imageFiles.Count == 0 && cottageDTO.Image != null &&
                    cottageDTO.Image.Length > 0)
                {
                    imageFiles.Add(cottageDTO.Image);
                }

                // 5. Validate uploaded images
                foreach (var image in imageFiles)
                {
                    if (!_imageService.ValidateImage(image))
                    {
                        return BadRequest(
                            ApiResponse<object>.BadRequest(
                                "One or more images are invalid. Allowed formats: jpg, jpeg, png. Maximum size: 5MB per image."));
                    }
                }

                if (cottageDTO.PrimaryImageIndex.HasValue &&
                    (cottageDTO.PrimaryImageIndex.Value < 0 ||
                     cottageDTO.PrimaryImageIndex.Value >= imageFiles.Count))
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "The selected new primary image is invalid."));
                }

                // 6. Check that requested image deletions belong to this cottage
                var imagesToDelete = existingCottage.Images
                    .Where(image =>
                        cottageDTO.ImageIdsToDelete.Contains(image.Id))
                    .ToList();

                var invalidImageIds = cottageDTO.ImageIdsToDelete
                    .Except(imagesToDelete.Select(image => image.Id))
                    .ToList();

                if (invalidImageIds.Count > 0)
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "One or more selected images do not belong to this cottage."));
                }

                // 7. Work out how many images will remain
                var remainingImageCount =
                    existingCottage.Images.Count - imagesToDelete.Count;

                if (remainingImageCount + imageFiles.Count > 10)
                {
                    return BadRequest(
                        ApiResponse<object>.BadRequest(
                            "A maximum of 10 images is allowed per cottage."));
                }

                // 8. Keep track of the current primary image
                var currentPrimaryImage = existingCottage.Images
                    .FirstOrDefault(image => image.IsPrimary);

                // 9. Start a database transaction
                await using var transaction =
                    await _db.Database.BeginTransactionAsync();

                // 10. Support older cottages that only have ImageUrl
                // and do not yet have a CottageImages record.
                if (!existingCottage.Images.Any() &&
                    !string.IsNullOrWhiteSpace(existingCottage.ImageUrl))
                {
                    var legacyImage = new CottageImage
                    {
                        Cottage = existingCottage,
                        ImageUrl = existingCottage.ImageUrl,
                        IsPrimary = true,
                        DisplayOrder = 0,
                        CreatedDate = DateTime.UtcNow
                    };

                    existingCottage.Images.Add(legacyImage);
                    currentPrimaryImage = legacyImage;
                }

                // 11. Update cottage details
                existingCottage.Name = cottageName;
                existingCottage.Details = cottageDTO.Details;
                existingCottage.Rate = cottageDTO.Rate;
                existingCottage.SqMeters = cottageDTO.SqMeters;
                existingCottage.Occupancy = cottageDTO.Occupancy;
                existingCottage.UpdatedDate = DateTime.UtcNow;

                // 12. Remove selected images from the gallery
                var deletedImageUrls = new List<string>();

                foreach (var image in imagesToDelete)
                {
                    deletedImageUrls.Add(image.ImageUrl);
                    existingCottage.Images.Remove(image);
                    _db.CottageImages.Remove(image);
                }

                // 13. Upload and add new images
                var newlyUploadedImages = new List<CottageImage>();

                for (int i = 0; i < imageFiles.Count; i++)
                {
                    var imageUrl = await _imageService.UploadImageAsync(imageFiles[i]);

                    uploadedImageUrls.Add(imageUrl);

                    var cottageImage = new CottageImage
                    {
                        Cottage = existingCottage,
                        ImageUrl = imageUrl,
                        IsPrimary = false,
                        DisplayOrder = existingCottage.Images.Count,
                        CreatedDate = DateTime.UtcNow
                    };

                    existingCottage.Images.Add(cottageImage);
                    newlyUploadedImages.Add(cottageImage);
                }

                // 14. Determine which image should be primary
                CottageImage? selectedPrimaryImage = null;

                // Option A: An existing image was selected as primary
                if (cottageDTO.PrimaryImageId.HasValue)
                {
                    selectedPrimaryImage = existingCottage.Images
                        .FirstOrDefault(image =>
                            image.Id == cottageDTO.PrimaryImageId.Value);

                    if (selectedPrimaryImage == null)
                    {
                        return BadRequest(
                            ApiResponse<object>.BadRequest(
                                "The selected primary image does not exist or has been removed."));
                    }
                }
                // Option B: A newly uploaded image was selected as primary
                else if (cottageDTO.PrimaryImageIndex.HasValue &&
                         newlyUploadedImages.Count > 0)
                {
                    selectedPrimaryImage =
                        newlyUploadedImages[cottageDTO.PrimaryImageIndex.Value];
                }
                // Option C: Keep the current primary image if it still exists
                else if (currentPrimaryImage != null &&
                         existingCottage.Images.Contains(currentPrimaryImage))
                {
                    selectedPrimaryImage = currentPrimaryImage;
                }
                // Option D: Select the first remaining image
                else
                {
                    selectedPrimaryImage = existingCottage.Images
                        .OrderBy(image => image.DisplayOrder)
                        .FirstOrDefault();
                }

                // 15. Update primary image and display order
                var orderedImages = existingCottage.Images
                    .OrderBy(image => image.DisplayOrder)
                    .ToList();

                // Put the selected primary image first
                if (selectedPrimaryImage != null)
                {
                    orderedImages.Remove(selectedPrimaryImage);
                    orderedImages.Insert(0, selectedPrimaryImage);
                }

                for (int i = 0; i < orderedImages.Count; i++)
                {
                    orderedImages[i].IsPrimary =
                        orderedImages[i] == selectedPrimaryImage;

                    orderedImages[i].DisplayOrder = i;
                }

                // 16. Synchronise the legacy ImageUrl property
                existingCottage.ImageUrl =
                    selectedPrimaryImage?.ImageUrl;

                // 17. Save database changes
                await _db.SaveChangesAsync();

                // 18. Commit the database transaction
                await transaction.CommitAsync();

                // 19. Delete removed physical files only after the DB commit
                foreach (var imageUrl in deletedImageUrls.Distinct())
                {
                    try
                    {
                        await _imageService.DeleteImageAsync(imageUrl);
                    }
                    catch
                    {
                        // Log cleanup failures in production.
                        // Do not report the database update as failed.
                    }
                }

                // 20. Return the updated cottage with its image gallery
                var cottageResponse = _mapper.Map<CottageDTO>(existingCottage);

                var response = ApiResponse<CottageDTO>.Ok(
                    cottageResponse,
                    "Cottage and image gallery updated successfully.");

                return Ok(response);
            }
            catch (Exception ex)
            {
                // Remove newly uploaded files if the update fails
                foreach (var imageUrl in uploadedImageUrls)
                {
                    try
                    {
                        await _imageService.DeleteImageAsync(imageUrl);
                    }
                    catch
                    {
                        // Log cleanup failures in production.
                    }
                }

                var errorResponse = ApiResponse<object>.Error(
                    500,
                    "An error occurred while updating the cottage.",
                    ex.Message);

                return StatusCode(500, errorResponse);
            }
        }

        //Old Endpoint to update Cottage
        /*
        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")] // Specify that the endpoint consumes multipart/form-data for file uploads
        //[Authorize(Roles = "Admin")] // Authorize attribute to restrict access to users with the "Customer" or "Admin" roles
        [ProducesResponseType(typeof(ApiResponse<CottageDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<CottageDTO>>> UpdateCottage(int id,[FromForm] CottageUpdateDTO cottageDTO)
        {
            try
            {
                if (cottageDTO == null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Cottage data is required"));

                }
                // Check if the ID in the URL matches the ID in the request body
                if (id != cottageDTO.Id)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Cottage ID in URL does not match Cottage ID in request body!!!"));

                }

                // Validate the image file if it is provided in the request
                if (cottageDTO.Image != null && !_imageService.ValidateImage(cottageDTO.Image))
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Invalid image file. Allowed formats: jpg, jpeg, png. Max size 5MB"));
                }

                // Get the existing cottage from the database
                var existingCottage = await _db.Cottage.FirstOrDefaultAsync(v => v.Id == id);

                // Check if the existing cottage is null
                if (existingCottage == null)
                {
                    return NotFound(ApiResponse<object>.NotFound($"Cottage with ID {id} was not found!"));
                }

                // Check for duplicate cottage name (case-insensitive) excluding the current cottage being updated
                var duplicateCottage = await _db.Cottage.FirstOrDefaultAsync(v => v.Name.ToLower() == cottageDTO.Name.ToLower() && v.Id != id);

                // Check if a duplicate cottage exists
                if (duplicateCottage != null)
                {
                    return Conflict(ApiResponse<object>.Conflict($"A Cottage with the name '{cottageDTO.Name}' already exists!!!"));

                }

                // Store the old image URL before updating the cottage
                var oldImageUrl = existingCottage.ImageUrl;

                // Map the updated properties from the DTO to the existing cottage entity
                _mapper.Map(cottageDTO, existingCottage);

                // Update the UpdatedDate property to the current date and time
                existingCottage.UpdatedDate = DateTime.UtcNow;

                // If a new image is provided, upload it and update the ImageUrl property
                if (cottageDTO.Image!= null)
                {
                    // Upload the new image and update the ImageUrl property of the existing cottage
                    existingCottage.ImageUrl = await _imageService.UploadImageAsync(cottageDTO.Image);

                    // Update the ImageUrl property of the DTO to reflect the new image URL
                    cottageDTO.ImageUrl = existingCottage.ImageUrl;

                    // Delete the old image if it exists and is different from the new image
                    if (!string.IsNullOrEmpty(oldImageUrl) && oldImageUrl!= existingCottage.ImageUrl)
                    {
                        await _imageService.DeleteImageAsync(oldImageUrl); // Delete the old image from the image service
                    }
                }

                // Save the changes to the database
                await _db.SaveChangesAsync();

                // Return the updated cottage with a 200 status code and a success message
                var response = ApiResponse<CottageDTO>.Ok(_mapper.Map<CottageDTO>(cottageDTO), "Cottage updated successfully");

                // Return the updated cottage with a 200 status code
                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = ApiResponse<object>.Error(500, "An error occurred while updating cottage", ex.Message);
                return StatusCode(500, errorResponse);
            }
        }
        */

        // Endpoint to delete Cottage 
        [HttpDelete("{id:int}")]
        //[Authorize(Roles = "Admin")] // Authorize attribute to restrict access to users with the"Admin" roles
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<object>>> DeleteCottage(int id)
        {
            try
            {
                // Get the existing cottage from the database
                var existingCottage = await _db.Cottage.FirstOrDefaultAsync(v => v.Id == id);

                // Check if the existing cottage is null
                if (existingCottage == null)
                {
                    return NotFound(ApiResponse<object>.NotFound($"Cottage with ID {id} was not found!"));
                }

                // Delete the image associated with the cottage if it exists
                if (!string.IsNullOrEmpty(existingCottage.ImageUrl))
                {
                    await _imageService.DeleteImageAsync(existingCottage.ImageUrl);
                }
                

                // Remove the existing cottage from the database
                _db.Cottage.Remove(existingCottage);

                await _db.SaveChangesAsync();

                // Return a 200 status code and a success message
                var response = ApiResponse<object>.NoContent("Cottage deleted successfully");
                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = ApiResponse<object>.Error(500, "An error occurred while deleting the cottage", ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

    }
}
