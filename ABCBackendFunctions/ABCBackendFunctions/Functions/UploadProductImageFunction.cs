using System.Net;
using System.Text.Json;
using System.Text;
using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using ABCBackendFunctions.Models;

namespace ABCBackendFunctions.Functions
{
    public class UploadProductImageFunction
    {
        private readonly ILogger _logger;
        private readonly string _connectionString;
        private readonly string _blobContainer;

        public UploadProductImageFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<UploadProductImageFunction>();

            _connectionString = Environment.GetEnvironmentVariable("Storage_ConnectionString")
                ?? throw new InvalidOperationException("Storage_ConnectionString not configured.");

            _blobContainer = Environment.GetEnvironmentVariable("Storage_BlobContainer")
                ?? "product-images";
        }

        [Function("UploadProductImage")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")]
            HttpRequestData req)
        {
            _logger.LogInformation("Processing blob upload request...");

            var body = await new StreamReader(req.Body).ReadToEndAsync();

            ImageUploadRequest? input;

            try
            {
                input = JsonSerializer.Deserialize<ImageUploadRequest>(
                    body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                var badJson = req.CreateResponse(HttpStatusCode.BadRequest);
                badJson.WriteString("Invalid JSON format.");
                return badJson;
            }

            if (input == null ||
                string.IsNullOrWhiteSpace(input.FileName) ||
                string.IsNullOrWhiteSpace(input.Base64Image))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                bad.WriteString("FileName and Base64Image are required.");
                return bad;
            }

            // Convert base64 to byte array
            byte[] imageBytes;
            try
            {
                imageBytes = Convert.FromBase64String(input.Base64Image);
            }
            catch
            {
                var badBase64 = req.CreateResponse(HttpStatusCode.BadRequest);
                badBase64.WriteString("Base64Image is not valid base64.");
                return badBase64;
            }

            // Upload to blob storage
            var client = new BlobContainerClient(_connectionString, _blobContainer);
            await client.CreateIfNotExistsAsync();

            var blobClient = client.GetBlobClient(input.FileName);

            using (var stream = new MemoryStream(imageBytes))
            {
                await blobClient.UploadAsync(stream, overwrite: true);
            }

            var ok = req.CreateResponse(HttpStatusCode.OK);
            ok.WriteString($"Image '{input.FileName}' uploaded to Azure Blob Storage.");
            return ok;
        }
    }
}
