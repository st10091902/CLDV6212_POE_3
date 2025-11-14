using System.Net;
using System.Text.Json;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using ABCBackendFunctions.Models;

namespace ABCBackendFunctions.Functions
{
    public class AddOrderToQueueFunction
    {
        private readonly ILogger _logger;
        private readonly string _connectionString;
        private readonly string _queueName;

        public AddOrderToQueueFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<AddOrderToQueueFunction>();

            _connectionString = Environment.GetEnvironmentVariable("Storage_ConnectionString")
                ?? throw new InvalidOperationException("Storage_ConnectionString not configured.");

            _queueName = Environment.GetEnvironmentVariable("Storage_QueueName")
                ?? "orders";
        }

        [Function("AddOrderToQueue")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")]
            HttpRequestData req)
        {
            _logger.LogInformation("Processing AddOrderToQueue request...");

            var body = await new StreamReader(req.Body).ReadToEndAsync();

            OrderQueueRequest? input;

            try
            {
                input = JsonSerializer.Deserialize<OrderQueueRequest>(
                    body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                bad.WriteString("Invalid JSON format.");
                return bad;
            }

            if (input == null || string.IsNullOrWhiteSpace(input.OrderId))
            {
                var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                bad.WriteString("OrderId is required.");
                return bad;
            }

            var queueClient = new QueueClient(_connectionString, _queueName);
            await queueClient.CreateIfNotExistsAsync();

            string message = JsonSerializer.Serialize(input);

            await queueClient.SendMessageAsync(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(message)));

            var ok = req.CreateResponse(HttpStatusCode.OK);
            ok.WriteString($"Order '{input.OrderId}' added to Azure Queue Storage.");
            return ok;
        }
    }
}
