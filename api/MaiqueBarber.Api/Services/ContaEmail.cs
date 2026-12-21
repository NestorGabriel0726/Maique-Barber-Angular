using System.Net.Http.Headers;

namespace MaiqueBarber.Api.Services;

public interface IContaEmail
{
    bool Disponivel { get; }
    Task Enviar(string destino, string assunto, string mensagem);
}

public sealed class ContaEmail(HttpClient http, IConfiguration config) : IContaEmail
{
    public bool Disponivel => config.GetValue("ContaEmail:Enabled", false)
        && !string.IsNullOrWhiteSpace(config["ContaEmail:ResendApiKey"])
        && !string.IsNullOrWhiteSpace(config["ContaEmail:From"]);

    public async Task Enviar(string destino, string assunto, string mensagem)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["ContaEmail:ResendApiKey"]);
        request.Content = JsonContent.Create(new
        {
            from = config["ContaEmail:From"],
            to = new[] { destino },
            subject = assunto,
            text = mensagem
        });
        // Não encaminha a resposta do provedor, pois pode incluir endereço pessoal.
        using var result = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (!result.IsSuccessStatusCode) throw new HttpRequestException("O provedor não aceitou o envio.");
    }
}
