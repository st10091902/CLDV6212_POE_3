using System.Net;
using System.Text.Json;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using ABCBackendFunctions.Models;

namespace ABCBackendFunctions.Functions
{
    public class UploadContractFileFunction
    {
        private readonly ILogger _logger;
        private readonly string _connectionString;
        private readonly string _fileShareName;

        public UploadContractFileFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<UploadContractFileFunction>();

            _connectionString = Environment.GetEnvironmentVariable("Storage_ConnectionString")
                ?? throw new InvalidOperationException("Storage_ConnectionString not configured.");

            _fileShareName = Environment.GetEnvironmentVariable("Storage_FileShareName")
                ?? "contracts";
        }

        [Function("UploadContractFile")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")]
            HttpRequestData req)
        {
            _logger.LogInformation("Processing UploadContractFile request...");

            var body = await new StreamReader(req.Body).ReadToEndAsync();

            FileUploadRequest? input;

            try
            {
                input = JsonSerializer.Deserialize<FileUploadRequest>(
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
                string.IsNullOrWhiteSpace(input.Base64File))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                bad.WriteString("FileName and Base64File are required.");
                return bad;
            }

            // Convert Base64 to bytes
            byte[] fileBytes;
            try
            {
                fileBytes = Convert.FromBase64String(input.Base64File);
            }
            catch
            {
                var badBase64 = req.CreateResponse(HttpStatusCode.BadRequest);
                badBase64.WriteString("Base64File is not valid base64.");
                return badBase64;
            }

            // Create File Share client
            var shareClient = new ShareClient(_connectionString, _fileShareName);
            await shareClient.CreateIfNotExistsAsync();

            // Use the root directory of the file share
            var rootDirectory = shareClient.GetRootDirectoryClient();

            // Create a file
            var fileClient = rootDirectory.GetFileClient(input.FileName);

            using (var stream = new MemoryStream(fileBytes))
            {
                await fileClient.CreateAsync(stream.Length);
                await fileClient.UploadAsync(stream);
            }

            var ok = req.CreateResponse(HttpStatusCode.OK);
            ok.WriteString($"File '{input.FileName}' uploaded to Azure File Share.");
            return ok;
        }
    }
}
