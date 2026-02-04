using System.Net;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace httpvalidaCpf
{
    public class FnValidaCpf
    {
        private readonly ILogger _logger;

        public FnValidaCpf(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<FnValidaCpf>();
        }

        [Function("fnvalidacpf")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            _logger.LogInformation("Iniciando a validação do CPF.");

            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var data = JsonSerializer.Deserialize<CpfRequest>(requestBody);

            if (data == null || string.IsNullOrEmpty(data.cpf))
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Por favor, informe o CPF.");
                return badResponse;
            }

            bool isValid = ValidaCpf(data.cpf);

            if (!isValid)
            {
                var invalidResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await invalidResponse.WriteStringAsync("CPF Inválido.");
                return invalidResponse;
            }

            var okResponse = req.CreateResponse(HttpStatusCode.OK);
            await okResponse.WriteStringAsync("CPF Válido.");
            return okResponse;
        }

        private bool ValidaCpf(string cpf)
        {
            if (string.IsNullOrEmpty(cpf)) return false;

            // Remove caracteres não numéricos
            cpf = new string(cpf.Where(char.IsDigit).ToArray());

            if (cpf.Length != 11) return false;

            // Elimina CPFs conhecidos inválidos (ex: 11111111111)
            if (cpf.Distinct().Count() == 1) return false;

            int[] multiplicador1 = new int[9] { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] multiplicador2 = new int[10] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

            string tempCpf = cpf.Substring(0, 9);
            int soma = 0;

            for (int i = 0; i < 9; i++)
                soma += int.Parse(tempCpf[i].ToString()) * multiplicador1[i];

            int resto = soma % 11;
            resto = resto < 2 ? 0 : 11 - resto;

            string digito = resto.ToString();
            tempCpf = tempCpf + digito;
            soma = 0;

            for (int i = 0; i < 10; i++)
                soma += int.Parse(tempCpf[i].ToString()) * multiplicador2[i];

            resto = soma % 11;
            resto = resto < 2 ? 0 : 11 - resto;
            digito = digito + resto.ToString();

            return cpf.EndsWith(digito);
        }
    }

    public class CpfRequest
    {
        public string cpf { get; set; }
    }
}