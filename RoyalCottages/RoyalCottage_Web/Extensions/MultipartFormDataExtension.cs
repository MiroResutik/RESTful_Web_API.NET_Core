using Microsoft.AspNetCore.Http;
using System.Collections;
using System.Globalization;
using System.Net.Http.Headers;

namespace RoyalCottage_Web.Extensions
{
    public static class MultipartFormDataExtension
    {
        // This extension method converts an object to MultipartFormDataContent for sending multipart/form-data requests.
        public static MultipartFormDataContent ToMultipartFormDataContent(
            this object obj)
        {
            // Create a new instance of MultipartFormDataContent to hold the form data
            var formContent = new MultipartFormDataContent();

            // Get the properties of the object using reflection
            var properties = obj.GetType().GetProperties();

            // Loop through each property of the object
            foreach (var property in properties)
            {
                var value = property.GetValue(obj);

                if (value == null)
                    continue;

                var propertyName = property.Name;

                // Handle a single uploaded file.
                if (value is IFormFile file)
                {
                    AddFile(formContent, propertyName, file);
                }
                // Handle collections such as List<IFormFile>
                // and List<int>.
                else if (value is IEnumerable collection &&
                         value is not string)
                {
                    // Loop through each item in the collection and add it to the form content.
                    foreach (var item in collection)
                    {
                        // Skip null items in the collection.
                        if (item == null)
                            continue;

                        // Handle a single uploaded file in the collection.
                        if (item is IFormFile collectionFile)
                        {
                            AddFile(
                                formContent,
                                propertyName,
                                collectionFile);
                        }
                        else
                        {
                            AddString(
                                formContent,
                                propertyName,
                                item);
                        }
                    }
                }
                // Handle normal properties such as Name,
                // Rate, Occupancy, ImageUrl and PrimaryImageIndex.
                else
                {
                    AddString(
                        formContent,
                        propertyName,
                        value);
                }
            }

            return formContent;
        }

        // This method adds a file to the MultipartFormDataContent.
        private static void AddFile(
            MultipartFormDataContent formContent,
            string propertyName,
            IFormFile file)
        {
            if (file.Length <= 0)
                return;

            // Create a StreamContent for the file and set its content type.
            var streamContent = new StreamContent(
                file.OpenReadStream());

            // Set the content type of the file based on its MIME type.
            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                MediaTypeHeaderValue.TryParse(
                    file.ContentType,
                    out var contentType))
            {
                streamContent.Headers.ContentType = contentType;
            }
            else
            {
                streamContent.Headers.ContentType =
                    new MediaTypeHeaderValue("application/octet-stream");
            }

            // Send each file using the same field name.
            // ASP.NET Core binds these to List<IFormFile>.
            var fileName = Path.GetFileName(
                file.FileName.Replace('\\', '/'));

            formContent.Add(
                streamContent,
                propertyName,
                fileName);
        }

        // This method adds a string value to the MultipartFormDataContent.
        private static void AddString(
            MultipartFormDataContent formContent,
            string propertyName,
            object value)
        {
            var stringValue = Convert.ToString(
                value,
                CultureInfo.InvariantCulture);

            formContent.Add(
                new StringContent(stringValue ?? string.Empty),
                propertyName);
        }
    }

}
