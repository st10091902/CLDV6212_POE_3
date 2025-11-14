using System.Net;
using System.Text.Json;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using ABCBackendFunctions.Models;

namespace ABCBackendFunctions.Functions
{
    public class StoreCustomerFunction
    {
        private readonly ILogger _logger;
        private readonly string _connectionString;
        private readonly string _customersTableName;

        public StoreCustomerFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<StoreCustomerFunction>();

            _connectionString = Environment.GetEnvironmentVariable("Storage_ConnectionString")
                                ?? throw new InvalidOperationException("Storage_ConnectionString not configured.");

            _customersTableName = Environment.GetEnvironmentVariable("Storage_TableCustomers")
                                  ?? "Customers";
        }

        [Function("StoreCustomer")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")]
            HttpRequestData req)
        {
            _logger.LogInformation("Processing StoreCustomer request...");

            // Read body
            var body = await new StreamReader(req.Body).ReadToEndAsync();

            CustomerRequest? input;

            try
            {
                input = JsonSerializer.Deserialize<CustomerRequest>(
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
                string.IsNullOrWhiteSpace(input.Name) ||
                string.IsNullOrWhiteSpace(input.Email))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                bad.WriteString("Name and Email are required.");
                return bad;
            }

            var tableClient = new TableClient(_connectionString, _customersTableName);
            await tableClient.CreateIfNotExistsAsync();

            var entity = new TableEntity("CUSTOMER", Guid.NewGuid().ToString())
            {
                ["Name"] = input.Name,
                ["Email"] = input.Email,
                ["Address"] = input.Address ?? "",
                ["CreatedOn"] = DateTime.UtcNow
            };

            await tableClient.AddEntityAsync(entity);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.WriteString("Customer stored successfully in Azure Table Storage.");
            return response;
        }
    }
}
